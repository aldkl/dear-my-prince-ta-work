using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using LogSystem;
using UnityEngine;
using UnityEngine.Pool;

/// <summary>
/// 통합 몬스터 풀 매니저 - 모든 스포너가 공유
/// </summary>
public class MonsterPoolManager : MonoBehaviourSingleton<MonsterPoolManager>
{
    [Header("Pool Settings")]
    [SerializeField] private int normalMonsterPreloadCount = 3;
    [SerializeField] private int bossPreloadCount = 1;
    [SerializeField] private int playerPreloadCount = 1;
    [SerializeField] private int defaultPoolCapacity = 10;
    [SerializeField] private int maxPoolCapacity = 50;
    
    private Dictionary<string, ObjectPool<GameObject>> monsterPools = new Dictionary<string, ObjectPool<GameObject>>();
    private Dictionary<string, GameObject> prefabCache = new Dictionary<string, GameObject>();
    private Dictionary<GameObject, string> instanceToPath = new Dictionary<GameObject, string>();
    
    private Transform poolContainer;

    public override void Init()
    {
        CreatePoolContainer();  
    }

    
    /// <summary>
    /// 풀 컨테이너를 생성합니다.
    /// </summary>
    private void CreatePoolContainer()
    {
        var containerGO = new GameObject("Monster Pool Container");
        containerGO.transform.SetParent(transform);
        poolContainer = containerGO.transform;
    }
    
    /// <summary>
    /// 특정 경로의 풀을 생성하거나 가져옵니다.
    /// </summary>
    /// <param name="prefabPath">프리팹 경로</param>
    /// <returns>ObjectPool</returns>
    private async UniTask<ObjectPool<GameObject>> CreateOrGetPool(string prefabPath)
    {
        if (monsterPools.TryGetValue(prefabPath, out var existingPool))
        {
            return existingPool;
        }

        if (!prefabCache.ContainsKey(prefabPath))
        {
            var prefab = await DataManager.Instance.GetLoader().LoadAsync<GameObject>(prefabPath);
            prefabCache[prefabPath] = prefab;
        }

        var pool = new ObjectPool<GameObject>(
            createFunc: () => CreateMonsterInstance(prefabPath),
            actionOnGet: OnGetFromPool,
            actionOnRelease: OnReturnToPool,
            actionOnDestroy: OnDestroyPooledObject,
            collectionCheck: true,
            defaultCapacity: defaultPoolCapacity,
            maxSize: maxPoolCapacity
        );

        monsterPools[prefabPath] = pool;
        return pool;
    }
    
    /// <summary>
    /// 새로운 몬스터 인스턴스를 생성합니다.
    /// </summary>
    /// <param name="prefabPath">프리팹 경로</param>
    /// <returns>생성된 GameObject</returns>
    private GameObject CreateMonsterInstance(string prefabPath)
    {
        var prefab = prefabCache[prefabPath];
        var instance = Instantiate(prefab, poolContainer);
        instance.SetActive(false);
        instanceToPath[instance] = prefabPath;
        return instance;
    }
    
    /// <summary>
    /// 풀에서 객체를 가져올 때 호출됩니다.
    /// </summary>
    /// <param name="obj">가져온 객체</param>
    private void OnGetFromPool(GameObject obj)
    {
        obj.SetActive(true);
    }
    
    /// <summary>
    /// 풀에 객체를 반환할 때 호출됩니다.
    /// </summary>
    /// <param name="obj">반환된 객체</param>
    private void OnReturnToPool(GameObject obj)
    {
        obj.SetActive(false);
        obj.transform.SetParent(poolContainer);
        obj.transform.localPosition = Vector3.zero;
        obj.transform.localRotation = Quaternion.identity;
        obj.transform.localScale = Vector3.one;
        
        if (obj.TryGetComponent<MonsterBase>(out var monsterBase))
        {
            monsterBase.ResetForPool();
        }
    }
    
    /// <summary>
    /// 풀링된 객체가 파괴될 때 호출됩니다.
    /// </summary>
    /// <param name="obj">파괴될 객체</param>
    private void OnDestroyPooledObject(GameObject obj)
    {
        if (obj != null)
        {
            instanceToPath.Remove(obj);
            Destroy(obj);
        }
    }
    
    /// <summary>
    /// 풀에서 몬스터를 가져옵니다.
    /// </summary>
    /// <param name="prefabPath">프리팹 경로</param>
    /// <param name="parent">부모 Transform</param>
    /// <returns>풀링된 몬스터</returns>
    public async UniTask<GameObject> GetPooledMonster(string prefabPath, Transform parent = null)
    {
        var pool = await CreateOrGetPool(prefabPath);
        var monster = pool.Get();
        
        if (parent != null)
        {
            monster.transform.SetParent(parent);
        }
        
        return monster;
    }
    
    /// <summary>
    /// 특정 경로의 풀을 미리 생성합니다.
    /// </summary>
    /// <param name="prefabPath">프리팹 경로</param>
    /// <param name="count">미리 생성할 개수</param>
    public async UniTask PreloadPool(string prefabPath, int count)
    {
        var pool = await CreateOrGetPool(prefabPath);
        
        var tempObjects = new GameObject[count];
        for (int i = 0; i < count; i++)
        {
            tempObjects[i] = pool.Get();
        }
        
        for (int i = 0; i < count; i++)
        {
            pool.Release(tempObjects[i]);
        }
        
        DevLog.Log($"Preloaded {count} instances for {prefabPath}");
    }
    
    /// <summary>
    /// 몬스터를 풀로 반환합니다.
    /// </summary>
    /// <param name="monster">반환할 몬스터</param>
    public void ReturnToPool(GameObject monster)
    {
        if (!instanceToPath.TryGetValue(monster, out string prefabPath))
        {
            DevLog.LogWarning($"Monster {monster.name} is not from pool, destroying normally");
            Destroy(monster);
            return;
        }
        
        if (monsterPools.TryGetValue(prefabPath, out var pool))
        {
            pool.Release(monster);
        }
        else
        {
            DevLog.LogError($"Pool not found for path: {prefabPath}");
            Destroy(monster);
        }
    }
    
    /// <summary>
    /// 스포너 타입에 따른 기본 프리로드 개수를 반환합니다.
    /// </summary>
    /// <param name="spawnerType">스포너 타입</param>
    /// <returns>프리로드 개수</returns>
    public int GetDefaultPreloadCount(SpawnType spawnerType)
    {
        return spawnerType switch
        {
            SpawnType.Boss => bossPreloadCount,
            SpawnType.Player => playerPreloadCount,
            _ => normalMonsterPreloadCount
        };
    }
    
    /// <summary>
    /// 모든 풀을 정리합니다.
    /// </summary>
    public void ClearAllPools()
    {
        foreach (var pool in monsterPools.Values)
        {
            pool.Clear();
        }
        monsterPools.Clear();
        prefabCache.Clear();
        instanceToPath.Clear();
    }
    
    /// <summary>
    /// 특정 경로의 풀을 정리합니다.
    /// </summary>
    /// <param name="prefabPath">정리할 프리팹 경로</param>
    public void ClearPool(string prefabPath)
    {
        if (monsterPools.TryGetValue(prefabPath, out var pool))
        {
            pool.Clear();
            monsterPools.Remove(prefabPath);
        }
        prefabCache.Remove(prefabPath);
    }
}
