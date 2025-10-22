using System.Collections.Generic;
using System.IO;
using System.Linq;
using LogSystem;
using UnityEngine;

/// <summary>
///     런타임에서 사용되는 애니메이션 컨트롤러
///     애니메이션 재생 시 모션 데이터와 파티클을 자동으로 적용
///     블렌드 트리 지원
/// </summary>
public class RuntimeAnimationController : IAnimationControlSystem
{
    private const string MotionDataAssetsFolder = "SO/Animation/MotionDataAssets/";
    private readonly Dictionary<GameObject, RuntimeAnimationState> _animationStates = new();
    private readonly Dictionary<string, MotionDataAsset> _cachedMotionAssets = new();
    private readonly Dictionary<string, ParticleEffectAsset> _cachedParticleAssets = new();

    private bool _isRunning;

    public string[] GetAnimationClips(GameObject target)
    {
        if (target == null) return new string[0];

        var animation = target.GetComponentInChildren<Animation>();
        if (animation != null)
        {
            var clips = new List<string>();
            foreach (AnimationState state in animation) clips.Add(state.name);
            return clips.ToArray();
        }

        var animator = target.GetComponentInChildren<Animator>();
        if (animator != null && animator.runtimeAnimatorController != null)
            return animator.runtimeAnimatorController.animationClips
                .Select(clip => clip.name)
                .ToArray();

        return new string[0];
    }

    public void PlayAnimation(GameObject target, string clipName)
    {
        Debug.LogWarning(
            "[RuntimeAnimationController] PlayAnimation is deprecated. Use RegisterTarget and control via Animator parameters instead.");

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
        if (!state.IsInitialized) RegisterTarget(target);
    }

    public void StopAnimation(GameObject target)
    {
        UnregisterTarget(target);
    }

    // 나머지 인터페이스 메서드들
    public void PauseAnimation(GameObject target, bool isPaused)
    {
    }

    public void SetAnimationSpeed(GameObject target, float speed)
    {
    }

    public string GetCurrentAnimationName(GameObject target)
    {
        return _animationStates.ContainsKey(target) ? _animationStates[target].CurrentClipName : "";
    }

    public float GetNormalizedTime(GameObject target)
    {
        return _animationStates.ContainsKey(target) ? GetCurrentNormalizedTime(_animationStates[target]) : 0f;
    }

    public void SetAnimationTime(GameObject target, float normalizedTime)
    {
    }

    public void SetAnimationWrapMode(GameObject target, WrapMode wrapMode)
    {
    }

    public bool IsPaused(GameObject target)
    {
        return false;
    }

    public AnimationStateInfo GetAnimationState(GameObject target)
    {
        return null;
    }

    public RuntimeAnimationState GetRuntimeAnimationState(GameObject target)
    {
        var state = GetOrCreateAnimationState(target);
        if(!state.IsInitialized)
            RegisterTarget(target);
        return state;
    }

    public void AssignClip(GameObject target, string clipName)
    {
    }

    public List<AnimationStateInfo> GetActiveAnimations()
    {
        return new List<AnimationStateInfo>();
    }

    public string GetAssignedClipName(GameObject target)
    {
        return GetCurrentAnimationName(target);
    }

    /// <summary>
    ///     시스템 초기화 및 업데이트 시작
    /// </summary>
    public void Initialize()
    {
        if (_isRunning) return;

        _isRunning = true;

        // 업데이트 루프에 등록
        RuntimeAnimationUpdater.Instance.RegisterController(this);
    }

    /// <summary>
    ///     시스템 종료
    /// </summary>
    public void Shutdown()
    {
        if (!_isRunning) return;

        _isRunning = false;

        // 업데이트 루프에서 제거
        RuntimeAnimationUpdater.Instance.UnregisterController(this);

        // 모든 파티클 정리
        foreach (var state in _animationStates.Values) ClearActiveParticles(state);
        _animationStates.Clear();
        _cachedMotionAssets.Clear();
        _cachedParticleAssets.Clear();
    }

    /// <summary>
    ///     매 프레임 업데이트 (RuntimeAnimationUpdater에서 호출)
    /// </summary>
    public void OnUpdate()
    {
        // 모든 등록된 타겟의 애니메이션 업데이트
        var targets = _animationStates.Keys.ToList();
        foreach (var target in targets)
            if (target != null)
                UpdateAnimation(target);
            else
                // null 오브젝트 정리
                _animationStates.Remove(target);
    }

    /// <summary>
    ///     타겟을 애니메이션 시스템에 등록
    /// </summary>
    public void RegisterTarget(GameObject target)
    {
        if (target == null) return;

        // 시스템이 아직 초기화되지 않았다면 초기화
        if (!_isRunning) Initialize();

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

    public void UnregisterTarget(GameObject target)
    {
        if (target == null || !_animationStates.ContainsKey(target)) return;

        var state = _animationStates[target];

        // Rigidbody 복원
        //RestoreRigidbodyIfNeeded(state);

        // 파티클 정리
        ClearActiveParticles(state);

        // 상태 제거
        _animationStates.Remove(target);
    }

    /// <summary>
    ///     애니메이션 업데이트 (매 프레임 호출)
    /// </summary>
    public void UpdateAnimation(GameObject target)
    {
        if (target == null || !_animationStates.ContainsKey(target)) return;

        var state = _animationStates[target];
        if (!state.IsInitialized) return;

        // 상태 변화 감지
        var stateChanged = CheckForStateChange(state);

        if (stateChanged) OnStateChanged(target, state);

        // 현재 애니메이션 정규화 시간 가져오기
        var normalizedTime = GetCurrentNormalizedTime(state);

        // 모션 데이터 적용
        ApplyMotionData(target, state, normalizedTime);

        // 파티클 업데이트
        UpdateParticles(target, state, normalizedTime);

        // 마지막 업데이트 정보 저장
        state.LastUpdateTime = Time.time;
        state.LastNormalizedTime = normalizedTime;
    }

    /// <summary>
    ///     상태 변화 감지
    /// </summary>
    private bool CheckForStateChange(RuntimeAnimationState state)
    {
        if (state.Animator == null) return false;

        var currentStateInfo = state.Animator.GetCurrentAnimatorStateInfo(0);
        var currentClipName = GetActiveClipName(state.Animator);

        // 상태 해시나 클립 이름이 변경되었는지 확인
        var stateHashChanged = state.CurrentStateHash != currentStateInfo.nameHash;
        var clipNameChanged = state.CurrentClipName != currentClipName;

        return stateHashChanged || clipNameChanged;
    }

    /// <summary>
    ///     개선된 상태 변화 처리 (자연스러운 파티클 정리)
    /// </summary>
    private void OnStateChanged(GameObject target, RuntimeAnimationState state)
    {
        if (state.Animator == null) return;

        var currentStateInfo = state.Animator.GetCurrentAnimatorStateInfo(0);
        var previousClipName = state.CurrentClipName;
        var newClipName = GetActiveClipName(state.Animator);

        // 상태 정보 업데이트
        state.CurrentStateHash = currentStateInfo.nameHash;
        state.CurrentClipName = newClipName;

        // 새 클립의 모션 데이터 로드
        if (!string.IsNullOrEmpty(newClipName)) LoadMotionDataAsset(target, newClipName);

        // 모션 데이터 기반으로 기준점 재설정 여부 결정
        var shouldResetStartPosition = ShouldResetBasedOnMotionData(newClipName);

        if (shouldResetStartPosition)
        {
            // // Rigidbody 속도 저장 및 일시 비활성화
            // if (state.Rigidbody != null && state.Rigidbody.isKinematic == false)
            // {
            //     state.StoredVelocity = state.Rigidbody.linearVelocity;
            //     state.StoredAngularVelocity = state.Rigidbody.angularVelocity;
            //     state.Rigidbody.linearVelocity = Vector3.zero;
            //     state.Rigidbody.angularVelocity = Vector3.zero;
            //     state.Rigidbody.isKinematic = true;
            //     state.IsRigidbodyTemporarilyDisabled = true;
            // }
            state.CachedPosition = Vector3.zero;
            state.LastLocalMotion = Vector3.zero;
            state.AnimationStartPosition = target.transform.position;
            state.AnimationStartRotation = target.transform.rotation;
            state.IsAppliedMotionData = false;
            
        }

        // 기존 파티클을 자연스럽게 정리 (루프만 즉시 정리, 일회성은 자연 소멸)
        HandleParticleTransition(state, previousClipName);

        // 파티클 생성 추적 정보 초기화 (새 클립이므로)
        state.CreatedParticleEffects.Clear();

        // 초기 업데이트 실행
        state.LastNormalizedTime = 0f;
    }

    /// <summary>
    ///     파티클 전환 처리 - 루프는 즉시 정리, 일회성은 자연 소멸
    /// </summary>
    private void HandleParticleTransition(RuntimeAnimationState state, string previousClipName)
    {
        for (var i = state.ActiveParticles.Count - 1; i >= 0; i--)
        {
            var particle = state.ActiveParticles[i];

            if (particle.Instance == null)
            {
                state.ActiveParticles.RemoveAt(i);
                continue;
            }

            // 루프 파티클은 즉시 정리 (무한반복이므로 자연스럽지 않음)
            if (particle.IsLooping)
            {
                Object.Destroy(particle.Instance);
                state.ActiveParticles.RemoveAt(i);
            }
            else
            {
                // 일회성 파티클은 자연 소멸하도록 설정
                var ps = particle.Instance.GetComponent<ParticleSystem>();
                if (ps != null)
                {
                    var main = ps.main;
                    main.stopAction = ParticleSystemStopAction.Destroy;
                }

                // 더 이상 추적하지 않음 (파티클 시스템이 알아서 정리할 것이므로)
                state.ActiveParticles.RemoveAt(i);
            }
        }
    }

    /// <summary>
    ///     모션 데이터의 플래그들 기반으로 기준점 재설정 여부 결정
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
        if (_cachedMotionAssets.TryGetValue(clipName, out var asset))
        {
            var motionData = asset.GetMotionData(clipName);
            if (motionData != null)
            {
                // ignoreMotionData가 true면 기준점 설정도 무시
                if (motionData.ignoreMotionData) return false; // 모션 데이터를 무시하므로 기준점도 건드리지 않음

                return motionData.resetStartPosition;
            }

            Debug.LogWarning(
                $"[RuntimeAnimationController] MotionDataAsset found but no motion data for clip '{clipName}', using default resetStartPosition = true");
        }
        else
        {
            Debug.LogWarning(
                $"[RuntimeAnimationController] No MotionDataAsset found for clip '{clipName}', using default resetStartPosition = true");
        }

        // 모션 데이터가 없으면 기본값 true (기존 동작 유지)
        return true;
    }

    /// <summary>
    ///     모션 데이터 에셋 로드 시 추가 정보 로깅
    /// </summary>
    private void LoadMotionDataAsset(GameObject target, string clipName)
    {
        if (string.IsNullOrEmpty(clipName)) return;

        // 이미 로드된 경우 스킵
        if (_cachedMotionAssets.ContainsKey(clipName)) return;

        var animator = target.GetComponentInChildren<Animator>();
        if (animator == null || animator.runtimeAnimatorController == null) return;

        var playerController = animator.runtimeAnimatorController.name;

        // Resources 폴더에서 모션 데이터 에셋 로드
        var assetPath = $"{MotionDataAssetsFolder}{playerController}_{clipName}";
        var asset = Resources.Load<MotionDataAsset>(assetPath);

        if (asset != null)
            _cachedMotionAssets[clipName] = asset;
        else
            Debug.LogWarning($"[RuntimeAnimationController] Motion data not found: {assetPath}");
    }

    /// <summary>
    ///     블렌드 트리에서 현재 활성 클립 이름 가져오기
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
            var rawNormalizedTime = stateInfo.normalizedTime;

            // 루프 애니메이션이 아니면 1.0에서 클램프
            if (!IsLoopingAnimation(state)) return Mathf.Min(rawNormalizedTime, 1.0f);

            return rawNormalizedTime % 1.0f;
        }

        return 0f;
    }

    private void LoadParticleAsset(GameObject target)
    {
        var modelName = target.name;

        if (modelName.Contains("(Clone)"))
            modelName = modelName.Replace("(Clone)", "");
        // 이미 로드된 경우 스킵
        if (_cachedParticleAssets.ContainsKey(modelName)) return;

        // Resources 폴더에서 파티클 에셋 로드
        var assetPath = $"SO/Effect/ParticleEffectInfo/ParticleEffects_{modelName}";
        var asset = Resources.Load<ParticleEffectAsset>(assetPath);

        if (asset != null)
            _cachedParticleAssets[modelName] = asset;
        else
            Debug.LogWarning($"[RuntimeAnimationController] Particle asset not found: {assetPath}");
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
    ///     ignoreMotionData 플래그를 고려한 모션 데이터 적용
    /// </summary>
    private void ApplyMotionData(GameObject target, RuntimeAnimationState state, float normalizedTime)
    {
        // // 원샷 애니메이션이 완료되었는지 확인
        if (normalizedTime >= 1.0f && !IsLoopingAnimation(state))
        {
            // 애니메이션 완료 시 Rigidbody 복원
            //RestoreRigidbodyIfNeeded(state);
            return;
        }
        
        if (string.IsNullOrEmpty(state.CurrentClipName) || !_cachedMotionAssets.ContainsKey(state.CurrentClipName))
        {
            // 모션 데이터가 없을 때도 Rigidbody 복원
            //RestoreRigidbodyIfNeeded(state);
            return;
        }

        var motionAsset = _cachedMotionAssets[state.CurrentClipName];
        var motionData = motionAsset.GetMotionData(state.CurrentClipName);

        if (motionData == null || motionData.keyframes.Count == 0)
        {
            //RestoreRigidbodyIfNeeded(state);
            return;
        }
        
        // ignoreMotionData 플래그 확인
        if (motionData.ignoreMotionData)
        {
            // 물리 엔진 사용 시 Rigidbody 복원
            //RestoreRigidbodyIfNeeded(state);
            //DevLog.Log($"[RuntimeAnimationController] Motion data ignored: {state.CurrentClipName}");
            return;
        }

        // 기존 모션 데이터 적용 로직
        ApplyMotionDataInternal(target, state, normalizedTime, motionData);
        state.IsAppliedMotionData = true;
    }

    /// <summary>
    ///     일시적으로 비활성화된 Rigidbody를 복원
    /// </summary>
    // private void RestoreRigidbodyIfNeeded(RuntimeAnimationState state)
    // {
    //     if (state.IsRigidbodyTemporarilyDisabled && state.Rigidbody != null)
    //     {
    //         state.Rigidbody.isKinematic = false;
    //         state.Rigidbody.linearVelocity = state.StoredVelocity;
    //         state.Rigidbody.angularVelocity = state.StoredAngularVelocity;
    //         state.IsRigidbodyTemporarilyDisabled = false;
    //     }
    // }

    /// <summary>
    ///     실제 모션 데이터 적용 로직 (분리됨)
    /// </summary>
    private void ApplyMotionDataInternal(GameObject target, RuntimeAnimationState state, float normalizedTime,
        AnimationMotionData motionData)
    {
        // 현재 시간에 해당하는 키프레임 찾기
        MotionKeyframe currentFrame = null;
        MotionKeyframe nextFrame = null;

        for (var i = 0; i < motionData.keyframes.Count; i++)
            if (motionData.keyframes[i].normalizedTime <= normalizedTime)
            {
                currentFrame = motionData.keyframes[i];
                if (i + 1 < motionData.keyframes.Count) nextFrame = motionData.keyframes[i + 1];
            }
            else
            {
                break;
            }

        if (currentFrame == null) return;

        // 보간 계산
        Vector3 targetPosition;
        Quaternion targetRotation;

        if (nextFrame != null && normalizedTime < nextFrame.normalizedTime)
        {
            // 두 키프레임 사이 보간
            var t = (normalizedTime - currentFrame.normalizedTime) /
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

        var localMotion = state.AnimationStartRotation * targetPosition;
        var worldPosition = state.AnimationStartPosition + localMotion;
        var worldRotation = state.AnimationStartRotation * targetRotation;

        if (state.Rigidbody != null)
        {
        //     // // WallDetector가 있다면 활용
        //     // var wallDetector = target.GetComponent<WallDetector>();
        //     // if (wallDetector != null && wallDetector.IsAgainstWall)
        //     // {
        //     //     var moveDirection = (worldPosition - target.transform.position).normalized;
        //     //     var dotProduct = Vector3.Dot(moveDirection, -wallDetector.WallNormal);
        //     //
        //     //     if (dotProduct > 0) // 벽을 향해 이동하려고 하는 경우
        //     //         return;
        //     // }
        //
        //     
            // MovePosition to AddForce implementation
            // MovePosition exact replication with collision
            Vector3 desiredDelta = worldPosition - target.transform.position;
            // Method 1: Direct velocity override (most accurate)
            Vector3 requiredVelocity = desiredDelta / Time.deltaTime;
            state.Rigidbody.linearVelocity = requiredVelocity;
            state.Rigidbody.MoveRotation(worldRotation);
        }
        else
        {
            // target.transform.position = worldPosition;
            // target.transform.rotation = worldRotation;
        }
        state.CachedPosition = localMotion - state.LastLocalMotion;
        //Debug.Log("CachedPosition: " + state.CachedPosition);
        state.CachedRotation = worldRotation;
        state.LastLocalMotion = localMotion;
    }

    private void UpdateParticles(GameObject target, RuntimeAnimationState state, float normalizedTime)
    {
        var modelName = target.name;
        if (modelName.Contains("(Clone)"))
            modelName = modelName.Replace("(Clone)", "");

        if (!_cachedParticleAssets.ContainsKey(modelName) || string.IsNullOrEmpty(state.CurrentClipName))
            return;

        var particleAsset = _cachedParticleAssets[modelName];
        var animData = particleAsset.GetAnimationData(state.CurrentClipName);

        if (animData != null)
            // 현재 클립의 새 파티클 효과 생성
            foreach (var particleInfo in animData.ParticleEffects)
            {
                // 파티클 효과의 고유 키 생성 (클립명 + 정규화시간 + 프리팹경로)
                var particleKey = $"{state.CurrentClipName}_{particleInfo.NormalizedTime:F3}_{particleInfo.PrefabPath}";

                // 이미 생성된 파티클 효과인지 확인
                var alreadyCreated = state.CreatedParticleEffects.Contains(particleKey);

                // 파티클 시작 시간이 되었고 아직 생성되지 않았다면
                if (normalizedTime >= particleInfo.NormalizedTime && !alreadyCreated)
                {
                    CreateParticleInstance(target, state, particleInfo);

                    // 생성된 파티클 효과로 마킹
                    state.CreatedParticleEffects.Add(particleKey);
                }
            }

        // 활성 파티클 업데이트
        for (var i = state.ActiveParticles.Count - 1; i >= 0; i--)
        {
            var particle = state.ActiveParticles[i];
            if (particle.Instance == null)
            {
                state.ActiveParticles.RemoveAt(i);
                continue;
            }

            // 현재 클립과 다른 클립의 파티클이면 제거
            if (particle.ClipName != state.CurrentClipName)
            {
                Object.Destroy(particle.Instance);
                state.ActiveParticles.RemoveAt(i);
                continue;
            }

            // 루프가 아닌 파티클이 정해진 시간이 지났는지 확인
            if (!particle.IsLooping)
            {
                var elapsedTime = Time.time - particle.CreationTime;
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
        var path = particleInfo.PrefabPath;
        if (path.StartsWith("Assets/Resources/")) path = path.Substring("Assets/Resources/".Length);
        var resourcePath = Path.GetFileNameWithoutExtension(path) != path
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
            parent = FindTransformByName(target, particleInfo.ParentName);

        // 파티클 인스턴스 생성
        var instance = Object.Instantiate(prefab);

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
            var worldOffset = target.transform.rotation * particleInfo.LocalPosition;
            instance.transform.position = target.transform.position + worldOffset;
            instance.transform.rotation = target.transform.rotation * Quaternion.Euler(particleInfo.LocalRotation);
            instance.transform.localScale = particleInfo.LocalScale;
        }

        // 모든 파티클 시스템 설정 (루트 + 자식들)
        var allParticleSystems = instance.GetComponentsInChildren<ParticleSystem>(true);
        ParticleSystem rootPs = null;
        
        foreach (var ps in allParticleSystems)
        {
            var main = ps.main;
            main.loop = particleInfo.Loop;
            
            // 루트 파티클 시스템에만 startDelay 적용
            if (ps.transform == instance.transform)
            {
                rootPs = ps;
                main.startDelay = particleInfo.Delay;
            }
        }

        // 파티클 재생
        if (rootPs != null)
        {
            rootPs.Play();
        }

        // 활성 파티클 목록에 추가
        state.ActiveParticles.Add(new ParticleEffectRuntime
        {
            Instance = instance,
            StartTime = particleInfo.NormalizedTime,
            Duration = GetParticleDuration(rootPs),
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
            if (t.name == name)
                return t;

        return root.transform;
    }

    private float GetParticleDuration(ParticleSystem ps)
    {
        if (ps == null) return 2.0f;

        var main = ps.main;
        var duration = main.duration;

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
            if (particle.Instance != null)
                Object.Destroy(particle.Instance);

        state.ActiveParticles.Clear();
    }

    private void OnDestroy()
    {
        Shutdown();
    }

    /// <summary>
    ///     런타임 애니메이션 상태 정보
    /// </summary>
    public class RuntimeAnimationState
    {
        public readonly List<ParticleEffectRuntime> ActiveParticles = new();
        public Vector3 AnimationStartPosition;
        public Quaternion AnimationStartRotation;

        public Animator Animator;

        // 파티클 중복 생성 방지를 위한 추적 시스템
        public readonly HashSet<string> CreatedParticleEffects = new();
        public string CurrentClipName;
        public int CurrentStateHash;
        public bool IsInitialized;
        public bool IsRigidbodyTemporarilyDisabled;
        public float LastNormalizedTime;
        public float LastUpdateTime;
        public Animation LegacyAnimation;
        public ModelController ModelController;
        public Rigidbody Rigidbody;
        public Vector3 StoredAngularVelocity;
        public Vector3 StoredVelocity;
        
        public Vector3 CachedPosition;
        public Quaternion CachedRotation;
        public Vector3 LastLocalMotion;
        public bool IsAppliedMotionData { get; set; }
    }

    /// <summary>
    ///     런타임 파티클 정보
    /// </summary>
    public class ParticleEffectRuntime
    {
        public string ClipName;
        public float CreationTime;
        public float Duration;
        public GameObject Instance;
        public bool IsLooping;
        public float StartTime;
    }
}