#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// 공유 인터페이스를 통해 애니메이션 상태 정보 정의
public class AnimationStateInfo
{
    public AnimationClip CachedClip;
    public string CurrentClip;
    public bool IsPaused;
    public bool IsPlaying;
    public float LastUpdateTime;
    public GameObject Model;
    public float NormalizedTime;
    public float Speed = 1.0f;
    public WrapMode WrapMode = WrapMode.Default;
}

public class EditorAnimationController : IAnimationControlSystem
{
    private readonly Dictionary<GameObject, AnimationStateInfo> _animationStates = new();
    private bool _isUpdating;

    // 애니메이션 상태 정보를 외부에서 가져갈 수 있도록 접근자 제공
    public List<AnimationStateInfo> GetActiveAnimations()
    {
        var result = new List<AnimationStateInfo>();
        foreach (var state in _animationStates.Values)
            if (state.Model != null && state.IsPlaying)
                result.Add(state);

        return result;
    }

    // EditorAnimationController에 추가
    public AnimationStateInfo GetAnimationState(GameObject target)
    {
        if (target == null) return null;

        EnsureAnimationState(target);
        return _animationStates[target];
    }

    public void AssignClip(GameObject target, string clipName)
    {
        if (target == null || string.IsNullOrEmpty(clipName)) return;

        EnsureAnimationState(target);
        var state = _animationStates[target];
        state.CurrentClip = clipName;

        // 클립 캐시 업데이트
        state.CachedClip = GetAnimationClip(target, clipName);
    }

    public string[] GetAnimationClips(GameObject target)
    {
        if (target == null) return new string[0];

        // 먼저 Animator 확인
        var animator = target.GetComponentInChildren<Animator>();
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            var clips = new List<string>();
            foreach (var clip in animator.runtimeAnimatorController.animationClips) clips.Add(clip.name);
            return clips.ToArray();
        }

        return new string[0];
    }

    public void PlayAnimation(GameObject target, string clipName)
    {
        if (target == null || string.IsNullOrEmpty(clipName)) return;

        EnsureAnimationState(target);
        var state = _animationStates[target];
        state.CurrentClip = clipName;
        state.IsPlaying = true;
        state.IsPaused = false;
        state.LastUpdateTime = (float)EditorApplication.timeSinceStartup;

        // 클립 캐시 업데이트
        state.CachedClip = GetAnimationClip(target, clipName);

        if (!AnimationMode.InAnimationMode())
            AnimationMode.StartAnimationMode();

        if (!_isUpdating)
        {
            EditorApplication.update -= OnEditorUpdate;
            EditorApplication.update += OnEditorUpdate;
            _isUpdating = true;
        }

        // 첫 프레임 애니메이션 적용
        ApplyAnimationToTarget(target);

        // 애니메이터 비활성화 (에디터 모드에서 제어하기 위함)
        var animator = target.GetComponentInChildren<Animator>();
        if (animator != null) animator.enabled = false;
    }

    public void StopAnimation(GameObject target)
    {
        if (target == null || !_animationStates.ContainsKey(target)) return;

        var state = _animationStates[target];
        state.IsPlaying = false;
        state.IsPaused = false;
        state.NormalizedTime = 0f;

        // 애니메이션 모드가 활성화된 경우에만 첫 프레임 적용
        if (AnimationMode.InAnimationMode())
        {
            // 첫 프레임 애니메이션 적용 (정지 상태)
            ApplyAnimationToTarget(target);
        }

        // 다른 활성 애니메이션이 있는지 확인
        CheckAndUpdateAnimationMode();
    }

    public void PauseAnimation(GameObject target, bool isPaused)
    {
        if (target == null || !_animationStates.ContainsKey(target)) return;

        var state = _animationStates[target];
        state.IsPaused = isPaused;

        if (!isPaused) state.LastUpdateTime = (float)EditorApplication.timeSinceStartup;
    }

    public void SetAnimationSpeed(GameObject target, float speed)
    {
        if (target == null) return;

        EnsureAnimationState(target);
        _animationStates[target].Speed = speed;
    }

    public string GetCurrentAnimationName(GameObject target)
    {
        if (target == null || !_animationStates.ContainsKey(target) ||
            !_animationStates[target].IsPlaying)
            return string.Empty;

        return _animationStates[target].CurrentClip;
    }

    public string GetAssignedClipName(GameObject target)
    {
        if (target == null || !_animationStates.ContainsKey(target))
            return string.Empty;

        return _animationStates[target].CurrentClip;
    }

    public float GetNormalizedTime(GameObject target)
    {
        if (target == null || !_animationStates.ContainsKey(target)) return 0f;

        return _animationStates[target].NormalizedTime;
    }

    public bool IsPaused(GameObject target)
    {
        if (target == null || !_animationStates.ContainsKey(target)) return false;
        return _animationStates[target].IsPaused;
    }

    public void SetAnimationTime(GameObject target, float normalizedTime)
    {
        if (target == null) return;

        EnsureAnimationState(target);
        _animationStates[target].NormalizedTime = Mathf.Clamp01(normalizedTime);
        if (!AnimationMode.InAnimationMode())
            AnimationMode.StartAnimationMode();
        // 각 모델별로 독립적인 애니메이션 모드 처리
        AnimationMode.BeginSampling();
        ApplyAnimationToTarget(target);
        AnimationMode.EndSampling();
        SceneView.RepaintAll();
    }

    public void SetAnimationWrapMode(GameObject target, WrapMode wrapMode)
    {
        if (target == null) return;

        EnsureAnimationState(target);
        _animationStates[target].WrapMode = wrapMode;
    }

    private void OnEditorUpdate()
    {
        var currentTime = (float)EditorApplication.timeSinceStartup;
        var needsRepaint = false;
        var anyPlaying = false;
        var nullTargets = new List<GameObject>();

        if (!AnimationMode.InAnimationMode())
            AnimationMode.StartAnimationMode();

        AnimationMode.BeginSampling();

        foreach (var kvp in _animationStates)
        {
            var target = kvp.Key;
            var state = kvp.Value;

            if (target == null)
            {
                nullTargets.Add(target);
                continue;
            }

            if (state.IsPlaying)
            {
                anyPlaying = true;

                if (!state.IsPaused)
                {
                    var deltaTime = currentTime - state.LastUpdateTime;
                    state.LastUpdateTime = currentTime;

                    var clip = state.CachedClip ?? GetAnimationClip(target, state.CurrentClip);

                    if (clip != null)
                    {
                        if (state.CachedClip == null)
                            state.CachedClip = clip;

                        var normalizedDelta = deltaTime * state.Speed / clip.length;
                        state.NormalizedTime += normalizedDelta;

                        if (state.WrapMode == WrapMode.Loop || clip.isLooping)
                        {
                            state.NormalizedTime = state.NormalizedTime % 1.0f;
                            if (state.NormalizedTime < 0f)
                                state.NormalizedTime += 1.0f;
                        }
                        else if (state.NormalizedTime >= 1.0f)
                        {
                            if (state.WrapMode == WrapMode.PingPong)
                            {
                                state.NormalizedTime = 2.0f - state.NormalizedTime;
                                if (state.NormalizedTime < 0f)
                                    state.NormalizedTime = -state.NormalizedTime;
                            }
                            else if (state.WrapMode == WrapMode.ClampForever)
                            {
                                state.NormalizedTime = 1.0f;
                            }
                            else
                            {
                                state.NormalizedTime = 1.0f;
                                state.IsPlaying = false;
                            }
                        }

                        AnimationMode.SampleAnimationClip(target.GetComponentInChildren<Animator>().gameObject, clip,
                            state.NormalizedTime * clip.length);
                        needsRepaint = true;
                    }
                }
            }
        }

        foreach (var target in nullTargets) _animationStates.Remove(target);

        AnimationMode.EndSampling();

        if (!anyPlaying && AnimationMode.InAnimationMode())
        {
            EditorApplication.update -= OnEditorUpdate;
            AnimationMode.StopAnimationMode();
            _isUpdating = false;
        }

        if (needsRepaint) SceneView.RepaintAll();
    }

    private void ApplyAnimationToTarget(GameObject target)
    {
        if (target == null || !_animationStates.ContainsKey(target)) return;

        var state = _animationStates[target];

        var animator = target.GetComponentInChildren<Animator>();
        if (animator != null)
        {
            var clip = state.CachedClip ?? GetAnimationClip(target, state.CurrentClip);
            if (clip != null)
            {
                // 애니메이션 모드가 활성화되어 있는지 확인
                if (!AnimationMode.InAnimationMode())
                    AnimationMode.StartAnimationMode();

                // 새로운 샘플링 세션 시작
                AnimationMode.BeginSampling();

                // 특정 모델에 대해 애니메이션 샘플 적용
                AnimationMode.SampleAnimationClip(animator.gameObject, clip, state.NormalizedTime * clip.length);

                // 샘플링 세션 종료
                AnimationMode.EndSampling();
            }
        }
    }

    private AnimationClip GetAnimationClip(GameObject target, string clipName)
    {
        if (string.IsNullOrEmpty(clipName)) return null;

        // Animator 확인
        var animator = target.GetComponentInChildren<Animator>();
        if (animator != null && animator.runtimeAnimatorController != null)
            foreach (var clip in animator.runtimeAnimatorController.animationClips)
                if (clip.name == clipName)
                    return clip;

        return null;
    }

    private void EnsureAnimationState(GameObject target)
    {
        if (!_animationStates.ContainsKey(target))
        {
            _animationStates[target] = new AnimationStateInfo
            {
                Model = target,
                CurrentClip = "",
                Speed = 1.0f,
                NormalizedTime = 0f,
                IsPlaying = false,
                IsPaused = false,
                WrapMode = WrapMode.Default,
                LastUpdateTime = (float)EditorApplication.timeSinceStartup,
                CachedClip = null
            };

            var availableClips = GetAnimationClips(target);
            if (availableClips != null && availableClips.Length > 0)
                _animationStates[target].CurrentClip = availableClips[0];
        }
    }

    private void CheckAndUpdateAnimationMode()
    {
        var anyPlaying = false;
        foreach (var kvp in _animationStates)
            if (kvp.Value.IsPlaying)
            {
                anyPlaying = true;
                break;
            }

        if (!anyPlaying && AnimationMode.InAnimationMode())
        {
            EditorApplication.update -= OnEditorUpdate;
            AnimationMode.StopAnimationMode();
            _isUpdating = false;
        }
        else if (anyPlaying && !_isUpdating)
        {
            EditorApplication.update -= OnEditorUpdate;
            EditorApplication.update += OnEditorUpdate;
            _isUpdating = true;
        }
    }
}
#endif