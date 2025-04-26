using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Pool;

[Serializable]
public class ParticleData: ILoadableResource
{
    public string Id { get; set; }
    public string Path { get; set; }
    public bool IsLoopable { get; set; }
    public string GetPath()
    {
        return Path;
    }
}

public class ParticleInfo
{
    public GameObject Prefab { get; set; }
    public bool IsLoopable { get; set; }
}

public class ParticleManager : Singleton<ParticleManager>
{
    private int defaultPoolCapacity = 10;
    private int maxPoolSize = 100;
    private Transform _poolRoot;
    private IDataLoader _dataProvider;
    private IDataRepository<ParticleData> _particleRepository;
    private IDataRepository<ParticleData> particleRepository => _particleRepository ??= DataManager.Instance.GetRepository<ParticleData>();
    private Dictionary<string, ParticleInfo> _particleInfoCache = new Dictionary<string, ParticleInfo>();
    private Dictionary<string, ObjectPool<ParticleSystem>> _particlePoolDict = new Dictionary<string, ObjectPool<ParticleSystem>>();
    private Dictionary<string, List<ParticleSystem>> _activeParticlesDict = new Dictionary<string, List<ParticleSystem>>();

    public void Initialize(IDataLoader dataProvider)
    {
        _dataProvider = dataProvider;
        
        GameObject poolRootObj = new GameObject("ParticlePool_Root");
        _poolRoot = poolRootObj.transform;

        GameObject.DontDestroyOnLoad(poolRootObj);
    }
    
    public void ShakeWhenParticle(float intensity = 0.5f)
    {
        CameraShakeEffect.Instance.StartShake(intensity, 0.5f, ShakeType.Random);
    }
    
    public async UniTask<ParticleSystem> PlayParticleWithDelayAsync(
        string particleId,
        Vector3 position,
        float delay,
        Quaternion rotation = default,
        Transform parent = null,
        bool forceLoop = false,
        bool changeRotation = false,
        Vector3? scale = null)
    {
        await UniTask.Delay((int)(delay * 1000));
        return await PlayParticleAsync(particleId, position, rotation, parent, forceLoop, changeRotation, scale);
    }


    public async UniTask<ParticleSystem> PlayLoopingParticleWithDelayAsync(
        string particleId,
        Vector3 position,
        float delay,
        Quaternion rotation = default,
        Transform parent = null,
        Vector3? scale = null)
    {
        await UniTask.Delay((int)(delay * 1000));
        return await PlayLoopingParticleAsync(particleId, position, rotation, parent, scale);
    }
    
    public async UniTask<ParticleSystem> PlayParticleAsync(
        string particleId,
        Vector3 position,
        Quaternion rotation = default,
        Transform parent = null,
        bool forceLoop = false,
        bool changeRotation = false,
        Vector3? scale = null)
    {
        ParticleInfo info = await GetOrLoadParticleInfoAsync(particleId);
        if (info == null)
        {
            Debug.LogWarning($"Failed to load particle info: {particleId}");
            return null;
        }

        if (!_particlePoolDict.TryGetValue(particleId, out ObjectPool<ParticleSystem> pool))
        {
            pool = CreateParticlePool(particleId);
            _particlePoolDict[particleId] = pool;
        }

        ParticleSystem particle = pool.Get();
        if (particle == null)
            return null;

        SetupParticleTransform(particle, position, rotation, parent, changeRotation, scale);
        ConfigureParticleLoop(particle, info.IsLoopable || forceLoop);
        TrackActiveParticle(particleId, particle);
        particle.Play();

        if (!info.IsLoopable && !forceLoop)
        {
            float duration = CalculateParticleDuration(particle);
            ReleaseParticleAfterDelayAsync(particle, duration).Forget();
        }

        return particle;
    }


    public UniTask<ParticleSystem> PlayLoopingParticleAsync(
        string particleId,
        Vector3 position,
        Quaternion rotation = default,
        Transform parent = null,
        Vector3? scale = null)
    {
        return PlayParticleAsync(particleId, position, rotation, parent, true, false, scale);
    }

    public void StopParticle(ParticleSystem particle, bool stopImmediately = false)
    {
        if (particle == null)
            return;

        ApplyStopBehavior(particle, stopImmediately);
        string particleId = GetParticleId(particle);
        RemoveFromActiveList(particleId, particle);
        ReleaseToPool(particleId, particle);
    }

    public void StopAllParticlesById(string particleId, bool stopImmediately = false)
    {
        if (!_activeParticlesDict.TryGetValue(particleId, out var activeList))
            return;

        ParticleSystem[] particlesToStop = activeList.ToArray();
        foreach (var particle in particlesToStop)
        {
            StopParticle(particle, stopImmediately);
        }
    }

    public void StopAllParticles(bool stopImmediately = false)
    {
        foreach (var entry in _activeParticlesDict)
        {
            StopAllParticlesById(entry.Key, stopImmediately);
        }
    }

    private async UniTask<ParticleInfo> GetOrLoadParticleInfoAsync(string particleId)
    {
        if (_particleInfoCache.TryGetValue(particleId, out ParticleInfo cachedInfo))
            return cachedInfo;

        if (_dataProvider == null)
        {
            Debug.LogError("ParticleDataProvider not initialized!");
            return null;
        }
        
        var particleData = particleRepository.FindById(c => c.Id, particleId);
        GameObject particleObject = await _dataProvider.LoadAsync<GameObject>(particleData.Path);
        var info = new ParticleInfo()
        {
            Prefab = particleObject,
            IsLoopable = particleData.IsLoopable,
        };

        if (particleObject != null)
            _particleInfoCache[particleId] = info;

        return info;
    }

    private ObjectPool<ParticleSystem> CreateParticlePool(string particleId)
    {
        if (!_activeParticlesDict.ContainsKey(particleId))
            _activeParticlesDict[particleId] = new List<ParticleSystem>();

        return new ObjectPool<ParticleSystem>(
            createFunc: () => CreateParticleInstance(particleId),
            actionOnGet: OnGetParticleFromPool,
            actionOnRelease: OnReleaseParticleToPool,
            actionOnDestroy: OnDestroyPooledParticle,
            defaultCapacity: defaultPoolCapacity,
            maxSize: maxPoolSize
        );
    }

    private ParticleSystem CreateParticleInstance(string particleId)
    {
        if (!_particleInfoCache.TryGetValue(particleId, out ParticleInfo info))
            return null;

        GameObject instance = GameObject.Instantiate(info.Prefab);
        instance.name = $"{particleId}_Particle";

        ParticleSystem particleSystem = instance.GetComponent<ParticleSystem>();
        if (particleSystem == null)
        {
            Debug.LogError($"Prefab for particle '{particleId}' does not have a ParticleSystem component.");
            GameObject.Destroy(instance);
            return null;
        }

        return particleSystem;
    }

    private void SetupParticleTransform(ParticleSystem particle, Vector3 position, Quaternion rotation,
        Transform parent, bool changeRotation, Vector3? scale = null)
    {
        var particleTr = particle.transform;
        particleTr.SetLocalPositionAndRotation(position, rotation);
        particleTr.SetParent(parent, false);
    
        if (!changeRotation && scale == null)
            return;
    
        // 메인 파티클의 Render alignment를 Local로 설정
        ParticleSystemRenderer renderer = particle.GetComponent<ParticleSystemRenderer>();
        renderer.alignment = ParticleSystemRenderSpace.Local;
        
        if(scale != null)
            renderer.transform.localScale = scale.Value;
        // 자식 파티클 시스템들의 Render alignment도 동일하게 설정
        ParticleSystemRenderer[] childRenderers = particle.GetComponentsInChildren<ParticleSystemRenderer>();
        foreach (var childRenderer in childRenderers)
        {
            if (childRenderer != renderer) // 메인 파티클 렌더러 제외
            {
                childRenderer.alignment = ParticleSystemRenderSpace.Local;
                if(scale != null)
                    childRenderer.transform.localScale = scale.Value;
            }
        }
    }
    
    private void ConfigureParticleLoop(ParticleSystem particle, bool shouldLoop)
    {
        // 메인 파티클 시스템의 loop 설정
        var mainModule = particle.main;
        mainModule.loop = shouldLoop;
    
        // 자식 파티클 시스템들의 loop도 동일하게 설정
        ParticleSystem[] childParticles = particle.GetComponentsInChildren<ParticleSystem>();
        foreach (var childParticle in childParticles)
        {
            if (childParticle != particle) // 메인 파티클 제외
            {
                var childMain = childParticle.main;
                childMain.loop = shouldLoop;
            }
        }
    }
    
    private void TrackActiveParticle(string particleId, ParticleSystem particle)
    {
        if (!_activeParticlesDict[particleId].Contains(particle))
            _activeParticlesDict[particleId].Add(particle);
    }

    private float CalculateParticleDuration(ParticleSystem particle)
    {
        var main = particle.main;
        return Mathf.Max(main.duration, main.startLifetimeMultiplier);
    }

    private async UniTaskVoid ReleaseParticleAfterDelayAsync(ParticleSystem particle, float delay)
    {
        if (particle == null)
            return;

        await UniTask.Delay((int)(delay * 1000));

        if (particle != null)
            StopParticle(particle, true);
    }

    private void ApplyStopBehavior(ParticleSystem particle, bool stopImmediately)
    {
        ParticleSystemStopBehavior behavior = stopImmediately
            ? ParticleSystemStopBehavior.StopEmittingAndClear
            : ParticleSystemStopBehavior.StopEmitting;

        particle.Stop(true, behavior);
    }

    private string GetParticleId(ParticleSystem particle)
    {
        foreach (var entry in _activeParticlesDict)
        {
            if (entry.Value.Contains(particle))
                return entry.Key;
        }
        return string.Empty;
    }

    private void RemoveFromActiveList(string particleId, ParticleSystem particle)
    {
        if (string.IsNullOrEmpty(particleId) ||
            !_activeParticlesDict.TryGetValue(particleId, out var activeList))
            return;

        activeList.Remove(particle);
    }

    private void ReleaseToPool(string particleId, ParticleSystem particle)
    {
        if (string.IsNullOrEmpty(particleId) ||
            !_particlePoolDict.TryGetValue(particleId, out var pool))
            return;

        pool.Release(particle);
    }

    private void OnGetParticleFromPool(ParticleSystem particle)
    {
        if (particle != null)
            particle.gameObject.SetActive(true);
    }

    private void OnReleaseParticleToPool(ParticleSystem particle)
    {
        if (particle == null)
            return;

        particle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        particle.gameObject.SetActive(false);

        if (_poolRoot != null)
            particle.transform.SetParent(_poolRoot);

        particle.transform.localPosition = Vector3.zero;
        particle.transform.localRotation = Quaternion.identity;
        particle.transform.localScale = Vector3.one; // 스케일 초기화 추가
    }

    private void OnDestroyPooledParticle(ParticleSystem particle)
    {
        if (particle != null)
            GameObject.Destroy(particle.gameObject);
    }
}