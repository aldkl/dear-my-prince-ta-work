using UnityEngine;
using System.Collections.Generic;

// ��Ÿ�� ���� �ִϸ��̼� ��Ʈ�ѷ� ����
public class RuntimeAnimationController : IAnimationControlSystem
{
    private Dictionary<GameObject, string> _currentAnimations = new Dictionary<GameObject, string>();

    public string[] GetAnimationClips(GameObject target)
    {
        if (target == null) return new string[0];

        Animation animation = target.GetComponentInChildren<Animation>();
        if (animation != null)
        {
            List<string> clips = new List<string>();
            foreach (AnimationState state in animation)
            {
                clips.Add(state.name);
            }
            return clips.ToArray();
        }

        Animator animator = target.GetComponentInChildren<Animator>();
        if (animator != null)
        {
            RuntimeAnimatorController controller = animator.runtimeAnimatorController;
            if (controller != null)
            {
                List<string> clips = new List<string>();
                foreach (AnimationClip clip in controller.animationClips)
                {
                    clips.Add(clip.name);
                }
                return clips.ToArray();
            }
        }

        return new string[0];
    }

    public void PlayAnimation(GameObject target, string clipName)
    {
        if (target == null || string.IsNullOrEmpty(clipName)) return;

        Animation animation = target.GetComponentInChildren<Animation>();
        if (animation != null && animation.GetClip(clipName) != null)
        {
            animation.Play(clipName);
            _currentAnimations[target] = clipName;
            return;
        }

        Animator animator = target.GetComponentInChildren<Animator>();
        if (animator != null)
        {
            animator.Play(clipName);
            _currentAnimations[target] = clipName;
        }
    }

    public void StopAnimation(GameObject target)
    {
        if (target == null) return;

        Animation animation = target.GetComponentInChildren<Animation>();
        if (animation != null)
        {
            animation.Stop();
            if (_currentAnimations.ContainsKey(target))
            {
                _currentAnimations.Remove(target);
            }
            return;
        }

        Animator animator = target.GetComponentInChildren<Animator>();
        if (animator != null)
        {
            animator.speed = 0;
            animator.Play("Idle", 0, 0); // ��κ��� ��� "Idle" ���·� �ʱ�ȭ
            if (_currentAnimations.ContainsKey(target))
            {
                _currentAnimations.Remove(target);
            }
        }
    }

    public void PauseAnimation(GameObject target, bool isPaused)
    {
        if (target == null) return;

        Animation animation = target.GetComponentInChildren<Animation>();
        if (animation != null)
        {
            string clipName = GetCurrentAnimationName(target);
            if (!string.IsNullOrEmpty(clipName))
            {
                AnimationState state = animation[clipName];
                if (isPaused)
                {
                    animation.enabled = false;
                }
                else
                {
                    animation.enabled = true;
                }
            }
            return;
        }

        Animator animator = target.GetComponentInChildren<Animator>();
        if (animator != null)
        {
            animator.speed = isPaused ? 0 : 1;
        }
    }

    public void SetAnimationSpeed(GameObject target, float speed)
    {
        if (target == null) return;

        Animation animation = target.GetComponentInChildren<Animation>();
        if (animation != null)
        {
            string clipName = GetCurrentAnimationName(target);
            if (!string.IsNullOrEmpty(clipName))
            {
                AnimationState state = animation[clipName];
                state.speed = speed;
            }
            return;
        }

        Animator animator = target.GetComponentInChildren<Animator>();
        if (animator != null)
        {
            animator.speed = speed;
        }
    }

    public string GetCurrentAnimationName(GameObject target)
    {
        if (target == null) return string.Empty;

        // ���� ��� ���� �ִϸ��̼� �̸��� ����ҿ��� Ȯ��
        if (_currentAnimations.ContainsKey(target))
        {
            return _currentAnimations[target];
        }

        // Legacy Animation�� ���� Ȯ��
        Animation animation = target.GetComponentInChildren<Animation>();
        if (animation != null && animation.isPlaying)
        {
            foreach (AnimationState state in animation)
            {
                if (animation.IsPlaying(state.name))
                {
                    _currentAnimations[target] = state.name;
                    return state.name;
                }
            }
        }

        return string.Empty;
    }

    public float GetNormalizedTime(GameObject target)
    {
        if (target == null) return 0f;

        string clipName = GetCurrentAnimationName(target);
        if (string.IsNullOrEmpty(clipName)) return 0f;

        Animation animation = target.GetComponentInChildren<Animation>();
        if (animation != null)
        {
            AnimationState state = animation[clipName];
            if (state != null)
            {
                return state.normalizedTime;
            }
        }

        Animator animator = target.GetComponentInChildren<Animator>();
        if (animator != null)
        {
            AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
            return stateInfo.normalizedTime % 1.0f;
        }

        return 0f;
    }

    public void SetAnimationTime(GameObject target, float normalizedTime)
    {
        if (target == null) return;

        string clipName = GetCurrentAnimationName(target);
        if (string.IsNullOrEmpty(clipName)) return;

        Animation animation = target.GetComponentInChildren<Animation>();
        if (animation != null)
        {
            AnimationState state = animation[clipName];
            if (state != null)
            {
                state.normalizedTime = Mathf.Clamp01(normalizedTime);
                animation.Sample();
                return;
            }
        }

        Animator animator = target.GetComponentInChildren<Animator>();
        if (animator != null)
        {
            // Animator������ ��ũ������ �� �� ������
            // ���� ���¸� �ٽ� ����ϵ� ������ �ð����� ����
            animator.Play(clipName, 0, Mathf.Clamp01(normalizedTime));
        }
    }

    public void SetAnimationWrapMode(GameObject target, WrapMode wrapMode)
    {
        if (target == null) return;

        Animation animation = target.GetComponentInChildren<Animation>();
        if (animation != null)
        {
            string clipName = GetCurrentAnimationName(target);
            if (!string.IsNullOrEmpty(clipName))
            {
                AnimationState state = animation[clipName];
                state.wrapMode = wrapMode;
            }

            // �⺻ �� ��嵵 ����
            animation.wrapMode = wrapMode;
            return;
        }

        // Animator�� Animator Controller���� �����ؾ� ��
        // ��Ÿ�ӿ��� ���� ������ ��������
    }

    public bool IsPaused(GameObject target)
    {
        throw new System.NotImplementedException();
    }

    public AnimationStateInfo GetAnimationState(GameObject target)
    {
        throw new System.NotImplementedException();
    }

    public void AssignClip(GameObject target, string clipName)
    {
        throw new System.NotImplementedException();
    }

    public List<AnimationStateInfo> GetActiveAnimations()
    {
        throw new System.NotImplementedException();
    }

    public string GetAssignedClipName(GameObject target)
    {
        throw new System.NotImplementedException();
    }
}