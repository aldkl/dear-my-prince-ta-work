using UnityEngine;
using System.Collections.Generic;
using System.IO;
using System.Linq;

/// <summary>
/// 런타임에서 사용되는 애니메이션 컨트롤러
/// 애니메이션 재생 시 모션 데이터와 파티클을 자동으로 적용
/// 블렌드 트리 지원
/// </summary>
public class RuntimeAnimationController : IAnimationControlSystem
{
    private readonly Dictionary<GameObject, RuntimeAnimationState> _animationStates = new Dictionary<GameObject, RuntimeAnimationState>();
    private readonly Dictionary<string, MotionDataAsset> _cachedMotionAssets = new Dictionary<string, MotionDataAsset>();
    private readonly Dictionary<string, ParticleEffectAsset> _cachedParticleAssets = new Dictionary<string, ParticleEffectAsset>();
    private const string MotionDataAssetsFolder = "SO/Animation/MotionDataAssets/";
    
    /// <summary>
    /// 런타임 애니메이션 상태 정보
    /// </summary>
    private class RuntimeAnimationState
    {
        public string CurrentClipName;
        public int CurrentStateHash;
        public Animator Animator;
        public Animation LegacyAnimation;
        public Rigidbody Rigidbody;
        public ModelController ModelController;
        public float LastUpdateTime;
        public float LastNormalizedTime;
        public List<ParticleEffectRuntime> ActiveParticles = new List<ParticleEffectRuntime>();
        public bool IsInitialized = false;
        public Vector3 AnimationStartPosition;
        public Quaternion AnimationStartRotation;
    }
    
    /// <summary>
    /// 런타임 파티클 정보
    /// </summary>
    private class ParticleEffectRuntime
    {
        public GameObject Instance;
        public float StartTime;
        public float Duration;
        public bool IsLooping;
        public string ClipName;
        public float CreationTime;
    }

    private bool _isRunning = false;

    /// <summary>
    /// 시스템 초기화 및 업데이트 시작
    /// </summary>
    public void Initialize()
    {
        if (_isRunning) return;
    
        _isRunning = true;
    
        // 업데이트 루프에 등록
        RuntimeAnimationUpdater.Instance.RegisterController(this);
    }

    /// <summary>
    /// 시스템 종료
    /// </summary>
    public void Shutdown()
    {
        if (!_isRunning) return;
        
        _isRunning = false;
        
        // 업데이트 루프에서 제거
        RuntimeAnimationUpdater.Instance.UnregisterController(this);
        
        // 모든 파티클 정리
        foreach (var state in _animationStates.Values)
        {
            ClearActiveParticles(state);
        }
        _animationStates.Clear();
        _cachedMotionAssets.Clear();
        _cachedParticleAssets.Clear();
        
    }

    /// <summary>
    /// 매 프레임 업데이트 (RuntimeAnimationUpdater에서 호출)
    /// </summary>
    public void OnUpdate()
    {
        // 모든 등록된 타겟의 애니메이션 업데이트
        var targets = _animationStates.Keys.ToList();
        foreach (var target in targets)
        {
            if (target != null)
            {
                UpdateAnimation(target);
            }
            else
            {
                // null 오브젝트 정리
                _animationStates.Remove(target);
            }
        }
    }

    /// <summary>
    /// 타겟을 애니메이션 시스템에 등록
    /// </summary>
    public void RegisterTarget(GameObject target)
    {
        if (target == null) return;
        
        // 시스템이 아직 초기화되지 않았다면 초기화
        if (!_isRunning)
        {
            Initialize();
        }
        
        var state = GetOrCreateAnimationState(target);
        if (!state.IsInitialized)
        {
            // 초기 상태 설정
            if (state.Animator != null)
            {
                state.CurrentStateHash = state.Animator.GetCurrentAnimatorStateInfo(0).nameHash;
                state.CurrentClipName = GetActiveClipName(state.Animator);
            }
            
            // 애니메이션 시작 기준점 초기 설정
            state.AnimationStartPosition = target.transform.position;
            state.AnimationStartRotation = target.transform.rotation;
            
            // 파티클 에셋 로드 (모델명 기반)
            LoadParticleAsset(target);
            
            state.IsInitialized = true;
            state.LastUpdateTime = Time.time;
            
        }
    }

    /// <summary>
    /// 타겟을 애니메이션 시스템에서 제거
    /// </summary>
    public void UnregisterTarget(GameObject target)
    {
        if (target == null || !_animationStates.ContainsKey(target)) return;

        var state = _animationStates[target];
        
        // 파티클 정리
        ClearActiveParticles(state);
        
        // 상태 제거
        _animationStates.Remove(target);
        
    }

    public string[] GetAnimationClips(GameObject target)
    {
        if (target == null) return new string[0];

        var animation = target.GetComponentInChildren<Animation>();
        if (animation != null)
        {
            var clips = new List<string>();
            foreach (AnimationState state in animation)
            {
                clips.Add(state.name);
            }
            return clips.ToArray();
        }

        var animator = target.GetComponentInChildren<Animator>();
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            return animator.runtimeAnimatorController.animationClips
                .Select(clip => clip.name)
                .ToArray();
        }

        return new string[0];
    }

    public void PlayAnimation(GameObject target, string clipName)
    {
        Debug.LogWarning("[RuntimeAnimationController] PlayAnimation is deprecated. Use RegisterTarget and control via Animator parameters instead.");
        
        if (target == null || string.IsNullOrEmpty(clipName)) return;

        // 일단 기존 로직으로 동작하되, 경고 메시지 출력
        var state = GetOrCreateAnimationState(target);
        
        if (state.LegacyAnimation != null && state.LegacyAnimation.GetClip(clipName) != null)
        {
            state.LegacyAnimation.Play(clipName);
            state.CurrentClipName = clipName;
        }
        else if (state.Animator != null)
        {
            state.Animator.Play(clipName, 0, 0f);
            state.CurrentClipName = clipName;
        }
        
        // 등록되지 않은 타겟이면 자동 등록
        if (!state.IsInitialized)
        {
            RegisterTarget(target);
        }
    }

    public void StopAnimation(GameObject target)
    {
        UnregisterTarget(target);
    }

    /// <summary>
    /// 애니메이션 업데이트 (매 프레임 호출)
    /// </summary>
    public void UpdateAnimation(GameObject target)
    {
        if (target == null || !_animationStates.ContainsKey(target)) return;

        var state = _animationStates[target];
        if (!state.IsInitialized) return;

        // 상태 변화 감지
        bool stateChanged = CheckForStateChange(state);
        
        if (stateChanged)
        {
            OnStateChanged(target, state);
        }

        // 현재 애니메이션 정규화 시간 가져오기
        float normalizedTime = GetCurrentNormalizedTime(state);
        
        // 모션 데이터 적용
        ApplyMotionData(target, state, normalizedTime);
        
        // 파티클 업데이트
        UpdateParticles(target, state, normalizedTime);
        
        // 마지막 업데이트 정보 저장
        state.LastUpdateTime = Time.time;
        state.LastNormalizedTime = normalizedTime;
    }

    /// <summary>
    /// 상태 변화 감지
    /// </summary>
    private bool CheckForStateChange(RuntimeAnimationState state)
    {
        if (state.Animator == null) return false;

        var currentStateInfo = state.Animator.GetCurrentAnimatorStateInfo(0);
        string currentClipName = GetActiveClipName(state.Animator);
        
        // 상태 해시나 클립 이름이 변경되었는지 확인
        bool stateHashChanged = state.CurrentStateHash != currentStateInfo.nameHash;
        bool clipNameChanged = state.CurrentClipName != currentClipName;
        
        return stateHashChanged || clipNameChanged;
    }

    /// <summary>
    /// 개선된 상태 변화 처리 (ignoreMotionData 플래그 로깅 포함)
    /// </summary>
    private void OnStateChanged(GameObject target, RuntimeAnimationState state)
    {
        if (state.Animator == null) return;

        var currentStateInfo = state.Animator.GetCurrentAnimatorStateInfo(0);
        string previousClipName = state.CurrentClipName;
        string newClipName = GetActiveClipName(state.Animator);
        
        
        // 상태 정보 업데이트
        state.CurrentStateHash = currentStateInfo.nameHash;
        state.CurrentClipName = newClipName;
        
        // 새 클립의 모션 데이터 로드 (기준점 설정 전에 먼저 로드)
        if (!string.IsNullOrEmpty(newClipName))
        {
            LoadMotionDataAsset(target, newClipName);
        }
        
        // 모션 데이터 기반으로 기준점 재설정 여부 결정
        bool shouldResetStartPosition = ShouldResetBasedOnMotionData(newClipName);
        
        if (shouldResetStartPosition)
        {
            state.AnimationStartPosition = target.transform.position;
            state.AnimationStartRotation = target.transform.rotation;
        }
        else
        {
        }
        
        // 기존 파티클 정리
        ClearActiveParticles(state);
        
        // 초기 업데이트 실행
        state.LastNormalizedTime = 0f;
    }
    
    /// <summary>
    /// 모션 데이터의 플래그들 기반으로 기준점 재설정 여부 결정
    /// </summary>
    private bool ShouldResetBasedOnMotionData(string clipName)
    {
        // 클립 이름이 없으면 기본값 true (안전장치)
        if (string.IsNullOrEmpty(clipName))
        {
            Debug.LogWarning("[RuntimeAnimationController] Empty clip name, using default resetStartPosition = true");
            return true;
        }

        // 캐시된 모션 데이터에서 설정 확인
        if (_cachedMotionAssets.TryGetValue(clipName, out MotionDataAsset asset))
        {
            var motionData = asset.GetMotionData(clipName);
            if (motionData != null)
            {
                // ignoreMotionData가 true면 기준점 설정도 무시
                if (motionData.ignoreMotionData)
                {
                    return false; // 모션 데이터를 무시하므로 기준점도 건드리지 않음
                }
                
                return motionData.resetStartPosition;
            }
            else
            {
                Debug.LogWarning($"[RuntimeAnimationController] MotionDataAsset found but no motion data for clip '{clipName}', using default resetStartPosition = true");
            }
        }
        else
        {
            Debug.LogWarning($"[RuntimeAnimationController] No MotionDataAsset found for clip '{clipName}', using default resetStartPosition = true");
        }

        // 모션 데이터가 없으면 기본값 true (기존 동작 유지)
        return true;
    }

    /// <summary>
    /// 모션 데이터 에셋 로드 시 추가 정보 로깅
    /// </summary>
    private void LoadMotionDataAsset(GameObject target, string clipName)
    {
        if (string.IsNullOrEmpty(clipName)) return;

        // 이미 로드된 경우 스킵
        if (_cachedMotionAssets.ContainsKey(clipName)) 
        {
            return;
        }

        var animator = target.GetComponentInChildren<Animator>();
        if (animator == null || animator.runtimeAnimatorController == null) return;

        var playerController = animator.runtimeAnimatorController.name;
        
        // Resources 폴더에서 모션 데이터 에셋 로드
        string assetPath = $"{MotionDataAssetsFolder}{playerController}_{clipName}";
        var asset = Resources.Load<MotionDataAsset>(assetPath);
        
        if (asset != null)
        {
            _cachedMotionAssets[clipName] = asset;
        }
        else
        {
            Debug.LogWarning($"[RuntimeAnimationController] Motion data not found: {assetPath}");
        }
    }

    /// <summary>
    /// 블렌드 트리에서 현재 활성 클립 이름 가져오기
    /// </summary>
    private string GetActiveClipName(Animator animator)
    {
        if (animator == null) return "";

        var clipInfo = animator.GetCurrentAnimatorClipInfo(0);
        if (clipInfo.Length == 0) return "";

        // 가중치가 가장 높은 클립 선택 (L/R 중 하나는 1.0, 다른 하나는 0.0일 것임)
        var activeClip = clipInfo.OrderByDescending(c => c.weight).First();
        return activeClip.clip.name;
    }

    private RuntimeAnimationState GetOrCreateAnimationState(GameObject target)
    {
        if (!_animationStates.ContainsKey(target))
        {
            var state = new RuntimeAnimationState
            {
                Animator = target.GetComponentInChildren<Animator>(),
                LegacyAnimation = target.GetComponentInChildren<Animation>(),
                Rigidbody = target.GetComponent<Rigidbody>(),
                ModelController = target.GetComponent<ModelController>()
            };
            
            _animationStates[target] = state;
        }
        
        return _animationStates[target];
    }

    private float GetCurrentNormalizedTime(RuntimeAnimationState state)
    {
        if (state.Animator != null)
        {
            var stateInfo = state.Animator.GetCurrentAnimatorStateInfo(0);
            float rawNormalizedTime = stateInfo.normalizedTime;
        
            // 루프 애니메이션이 아니면 1.0에서 클램프
            if (!IsLoopingAnimation(state))
            {
                return Mathf.Min(rawNormalizedTime, 1.0f);
            }
        
            return rawNormalizedTime % 1.0f;
        }
    
        return 0f;
    }

    private void LoadParticleAsset(GameObject target)
    {
        string modelName = target.name;
        
        if(modelName.Contains("(Clone)"))
            modelName = modelName.Replace("(Clone)", "");
        // 이미 로드된 경우 스킵
        if (_cachedParticleAssets.ContainsKey(modelName)) return;

        // Resources 폴더에서 파티클 에셋 로드
        string assetPath = $"SO/Effect/ParticleEffectInfo/ParticleEffects_{modelName}";
        var asset = Resources.Load<ParticleEffectAsset>(assetPath);
        
        if (asset != null)
        {
            _cachedParticleAssets[modelName] = asset;
        }
        else
        {
            Debug.LogWarning($"[RuntimeAnimationController] Particle asset not found: {assetPath}");
        }
    }
    private bool IsLoopingAnimation(RuntimeAnimationState state)
    {
        // 애니메이션 클립의 루프 설정 확인
        if (state.Animator != null)
        {
            var clips = state.Animator.runtimeAnimatorController.animationClips;
            var clip = clips.FirstOrDefault(c => c.name == state.CurrentClipName);
            return clip != null && clip.isLooping;
        }
        return false;
    }
    /// <summary>
    /// ignoreMotionData 플래그를 고려한 모션 데이터 적용
    /// </summary>
    private void ApplyMotionData(GameObject target, RuntimeAnimationState state, float normalizedTime)
    {
        // 원샷 애니메이션이 완료되었는지 확인
        if (normalizedTime >= 1.0f && !IsLoopingAnimation(state))
        {
            return; // 애니메이션이 끝났으면 모션 데이터 적용 안 함
        }

        if (string.IsNullOrEmpty(state.CurrentClipName) || !_cachedMotionAssets.ContainsKey(state.CurrentClipName)) 
            return;
        
        var motionAsset = _cachedMotionAssets[state.CurrentClipName];
        var motionData = motionAsset.GetMotionData(state.CurrentClipName);
        
        if (motionData == null || motionData.keyframes.Count == 0) return;
        
        // ignoreMotionData 플래그 확인
        if (motionData.ignoreMotionData)
        {
            return; // 모션 데이터 적용하지 않음 (물리 엔진 사용)
        }
        
        // 기존 모션 데이터 적용 로직
        ApplyMotionDataInternal(target, state, normalizedTime, motionData);
    }

    /// <summary>
    /// 실제 모션 데이터 적용 로직 (분리됨)
    /// </summary>
    private void ApplyMotionDataInternal(GameObject target, RuntimeAnimationState state, float normalizedTime, AnimationMotionData motionData)
    {
        // 현재 시간에 해당하는 키프레임 찾기
        MotionKeyframe currentFrame = null;
        MotionKeyframe nextFrame = null;
        
        for (int i = 0; i < motionData.keyframes.Count; i++)
        {
            if (motionData.keyframes[i].normalizedTime <= normalizedTime)
            {
                currentFrame = motionData.keyframes[i];
                if (i + 1 < motionData.keyframes.Count)
                {
                    nextFrame = motionData.keyframes[i + 1];
                }
            }
            else
            {
                break;
            }
        }
        
        if (currentFrame == null) return;
        
        // 보간 계산
        Vector3 targetPosition;
        Quaternion targetRotation;
        
        if (nextFrame != null && normalizedTime < nextFrame.normalizedTime)
        {
            // 두 키프레임 사이 보간
            float t = (normalizedTime - currentFrame.normalizedTime) / 
                     (nextFrame.normalizedTime - currentFrame.normalizedTime);
            
            targetPosition = Vector3.Lerp(currentFrame.position, nextFrame.position, t);
            targetRotation = Quaternion.Lerp(
                Quaternion.Euler(currentFrame.rotation), 
                Quaternion.Euler(nextFrame.rotation), 
                t
            );
        }
        else
        {
            // 마지막 키프레임 사용
            targetPosition = currentFrame.position;
            targetRotation = Quaternion.Euler(currentFrame.rotation);
        }
        
        Vector3 localMotion = state.AnimationStartRotation * targetPosition;
        Vector3 worldPosition = state.AnimationStartPosition + localMotion;
        Quaternion worldRotation = state.AnimationStartRotation * targetRotation;
        
        if (state.Rigidbody != null)
        {
            // WallDetector가 있다면 활용
            var wallDetector = target.GetComponent<WallDetector>();
            if (wallDetector != null && wallDetector.IsAgainstWall)
            {
                Vector3 moveDirection = (worldPosition - target.transform.position).normalized;
                float dotProduct = Vector3.Dot(moveDirection, -wallDetector.WallNormal);
            
                if (dotProduct > 0) // 벽을 향해 이동하려고 하는 경우
                {
                    worldPosition = target.transform.position;
                }
            }
        
            state.Rigidbody.MovePosition(worldPosition);
            state.Rigidbody.MoveRotation(worldRotation);
        }
        else
        {
            // Rigidbody가 없으면 Transform 직접 이동
            target.transform.position = worldPosition;
            target.transform.rotation = worldRotation;
        }
    }


    private void UpdateParticles(GameObject target, RuntimeAnimationState state, float normalizedTime)
    {
        string modelName = target.name;
        if(modelName.Contains("(Clone)"))
            modelName = modelName.Replace("(Clone)", "");
        
        if (!_cachedParticleAssets.ContainsKey(modelName) || string.IsNullOrEmpty(state.CurrentClipName)) 
            return;
        
        var particleAsset = _cachedParticleAssets[modelName];
        var animData = particleAsset.GetAnimationData(state.CurrentClipName);
        
        if (animData == null) return;
        
        // 각 파티클 효과 처리
        foreach (var particleInfo in animData.ParticleEffects)
        {
            // 이미 생성된 파티클인지 확인 (같은 클립에서)
            bool alreadyCreated = state.ActiveParticles.Any(p => 
                p.Instance != null && 
                p.ClipName == state.CurrentClipName &&
                Mathf.Approximately(p.StartTime, particleInfo.NormalizedTime));
            
            // 파티클 시작 시간이 되었고 아직 생성되지 않았다면
            if (normalizedTime >= particleInfo.NormalizedTime && !alreadyCreated)
            {
                CreateParticleInstance(target, state, particleInfo);
            }
        }
        
        // 활성 파티클 업데이트
        for (int i = state.ActiveParticles.Count - 1; i >= 0; i--)
        {
            var particle = state.ActiveParticles[i];
            if (particle.Instance == null)
            {
                state.ActiveParticles.RemoveAt(i);
                continue;
            }
            
            // 다른 클립의 파티클이면 제거
            if (particle.ClipName != state.CurrentClipName)
            {
                Object.Destroy(particle.Instance);
                state.ActiveParticles.RemoveAt(i);
                continue;
            }
            
            // 루프가 아닌 파티클이 정해진 시간이 지났는지 확인
            if (!particle.IsLooping)
            {
                float elapsedTime = Time.time - particle.CreationTime;
                if (elapsedTime > particle.Duration)
                {
                    Object.Destroy(particle.Instance);
                    state.ActiveParticles.RemoveAt(i);
                }
            }
        }
    }

    private void CreateParticleInstance(GameObject target, RuntimeAnimationState state, 
        ParticleEffectAsset.SerializableParticleInfo particleInfo)
    {
        string path = particleInfo.PrefabPath;
        if (path.StartsWith("Assets/Resources/"))
        {
            path = path.Substring("Assets/Resources/".Length);
        }
        string resourcePath = Path.GetFileNameWithoutExtension(path) != path 
            ? path.Substring(0, path.LastIndexOf('.')) 
            : path;
        
        var prefab = Resources.Load<GameObject>(resourcePath);
        if (!prefab)
        {
            Debug.LogWarning($"[RuntimeAnimationController] Particle prefab not found: {resourcePath}");
            return;
        }
        
        // 부모 트랜스폼 찾기
        Transform parent = null;
        if (!particleInfo.IsWorldSpace && !string.IsNullOrEmpty(particleInfo.ParentName))
        {
            parent = FindTransformByName(target, particleInfo.ParentName);
        }
        
        // 파티클 인스턴스 생성
        GameObject instance = Object.Instantiate(prefab);
        
        // 위치 설정
        if (parent != null)
        {
            instance.transform.SetParent(parent);
            instance.transform.localPosition = particleInfo.LocalPosition;
            instance.transform.localRotation = Quaternion.Euler(particleInfo.LocalRotation);
            instance.transform.localScale = particleInfo.LocalScale;
        }
        else
        {
            // 월드 스페이스 파티클도 캐릭터의 회전을 고려해서 배치
            Vector3 worldOffset = target.transform.rotation * particleInfo.LocalPosition;
            instance.transform.position = target.transform.position + worldOffset;
            instance.transform.rotation = target.transform.rotation * Quaternion.Euler(particleInfo.LocalRotation);
            instance.transform.localScale = particleInfo.LocalScale;
        }
        
        // 파티클 시스템 설정
        var ps = instance.GetComponent<ParticleSystem>();
        if (ps != null)
        {
            var main = ps.main;
            main.startDelay = particleInfo.Delay;
            main.loop = particleInfo.Loop;
            
            // 파티클 재생
            ps.Play();
        }
        
        // 활성 파티클 목록에 추가
        state.ActiveParticles.Add(new ParticleEffectRuntime
        {
            Instance = instance,
            StartTime = particleInfo.NormalizedTime,
            Duration = GetParticleDuration(ps),
            IsLooping = particleInfo.Loop,
            ClipName = state.CurrentClipName,
            CreationTime = Time.time
        });
        
    }

    private Transform FindTransformByName(GameObject root, string name)
    {
        if (string.IsNullOrEmpty(name)) return root.transform;
        
        var allTransforms = root.GetComponentsInChildren<Transform>(true);
        foreach (var t in allTransforms)
        {
            if (t.name == name) return t;
        }
        
        return root.transform;
    }

    private float GetParticleDuration(ParticleSystem ps)
    {
        if (ps == null) return 2.0f;
    
        var main = ps.main;
        float duration = main.duration;
    
        // startLifetime 처리
        if (main.startLifetime.mode == ParticleSystemCurveMode.Constant)
            duration += main.startLifetime.constant;
        else if (main.startLifetime.mode == ParticleSystemCurveMode.TwoConstants)
            duration += main.startLifetime.constantMax;
    
        // startDelay 처리
        if (main.startDelay.mode == ParticleSystemCurveMode.Constant)
            duration += main.startDelay.constant;
        else if (main.startDelay.mode == ParticleSystemCurveMode.TwoConstants)
            duration += main.startDelay.constantMax;
    
        return Mathf.Max(duration, 0.1f);
    }

    private float GetClipLength(RuntimeAnimationState state)
    {
        if (state.LegacyAnimation != null && !string.IsNullOrEmpty(state.CurrentClipName))
        {
            var clip = state.LegacyAnimation.GetClip(state.CurrentClipName);
            if (clip != null) return clip.length;
        }
        else if (state.Animator != null)
        {
            var clips = state.Animator.runtimeAnimatorController.animationClips;
            var clip = clips.FirstOrDefault(c => c.name == state.CurrentClipName);
            if (clip != null) return clip.length;
        }
        
        return 1f;
    }

    private void ClearActiveParticles(RuntimeAnimationState state)
    {
        foreach (var particle in state.ActiveParticles)
        {
            if (particle.Instance != null)
            {
                Object.Destroy(particle.Instance);
            }
        }
        state.ActiveParticles.Clear();
    }

    void OnDestroy()
    {
        Shutdown();
    }

    // 나머지 인터페이스 메서드들
    public void PauseAnimation(GameObject target, bool isPaused) { }
    public void SetAnimationSpeed(GameObject target, float speed) { }
    public string GetCurrentAnimationName(GameObject target) => _animationStates.ContainsKey(target) ? _animationStates[target].CurrentClipName : "";
    public float GetNormalizedTime(GameObject target) => _animationStates.ContainsKey(target) ? GetCurrentNormalizedTime(_animationStates[target]) : 0f;
    public void SetAnimationTime(GameObject target, float normalizedTime) { }
    public void SetAnimationWrapMode(GameObject target, WrapMode wrapMode) { }
    public bool IsPaused(GameObject target) => false;
    public AnimationStateInfo GetAnimationState(GameObject target) => null;
    public void AssignClip(GameObject target, string clipName) { }
    public List<AnimationStateInfo> GetActiveAnimations() => new List<AnimationStateInfo>();
    public string GetAssignedClipName(GameObject target) => GetCurrentAnimationName(target);
}