using UnityEngine;

public static class AnimationUtils
{
    public static AnimationClip GetAnimationClip(GameObject target, string clipName)
    {
        if (target == null || string.IsNullOrEmpty(clipName)) return null;

        var animation = target.GetComponentInChildren<Animation>();
        if (animation != null) return animation.GetClip(clipName);

        var animator = target.GetComponentInChildren<Animator>();
        if (animator != null && animator.runtimeAnimatorController != null)
            foreach (var clip in animator.runtimeAnimatorController.animationClips)
                if (clip.name == clipName)
                    return clip;

        return null;
    }
    
    public static float GetAnimationClipLength(GameObject model, string clipName)
    {
        AnimationClip clip = GetAnimationClip(model, clipName);
        return clip != null ? clip.length : 1.0f;
    }
}