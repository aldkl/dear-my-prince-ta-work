using UnityEditor;
using UnityEngine;

public static class ParticleUpdater
{
    public static void UpdateParticlesAtTime(GameObject model, string clipName, float normalizedTime)
    {
        var particleEffects = ParticleEffectSystem.Instance.GetParticleEffects(model, clipName);
        
        foreach (var effect in particleEffects)
        {
            // 파티클 시작 지점 이전으로 돌아가면 파티클 상태 리셋
            if (normalizedTime < effect.NormalizedTime)
            {
                if (effect.ParticleInstance != null)
                {
                    GameObject.DestroyImmediate(effect.ParticleInstance);
                    effect.ParticleInstance = null;
                }
                effect.hasPlayed = false;
                effect.lastTimeSeen = normalizedTime;
                continue;
            }
            
            // 타임라인 진행 방향 확인
            bool movingForward = effect.lastTimeSeen < 0 || normalizedTime >= effect.lastTimeSeen;
            effect.lastTimeSeen = normalizedTime;
            
            // 파티클 설정 정보 가져오기
            bool isLooping = false;
            float maxDurationInChildren = 0f;
            
            if (effect.ParticleInstance != null)
            {
                var ps = effect.ParticleInstance.GetComponent<ParticleSystem>();
                if (ps != null)
                {
                    var main = ps.main;
                    isLooping = effect.Loop;
                    maxDurationInChildren = GetMaxDuration(ps);
                }
            }
            else if (!string.IsNullOrEmpty(effect.PrefabPath))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(effect.PrefabPath);
                if (prefab != null)
                {
                    var ps = prefab.GetComponent<ParticleSystem>();
                    if (ps != null)
                    {
                        var main = ps.main;
                        isLooping = effect.Loop;
                        // Get all particle systems (including children)
                        maxDurationInChildren = GetMaxDuration(ps);
                    }
                }
            }
            
            // 종료 시간 계산
            var animationLength = AnimationUtils.GetAnimationClipLength(model, clipName);
            float endTime = effect.NormalizedTime + (maxDurationInChildren / animationLength);
            
            // 시작과 종료 사이에 있는 경우
            if (normalizedTime >= effect.NormalizedTime && normalizedTime <= endTime)
            {
                if (!isLooping && effect.hasPlayed && movingForward)
                {
                    continue;
                }
                
                if (effect.ParticleInstance == null)
                {
                    PlayParticleInstance(model, effect, clipName);
                }
                
                if (effect.ParticleInstance != null)
                {
                    UpdateParticleProgress(effect, normalizedTime, movingForward, animationLength);
                }
            }
            // 종료 이후 시간
            else if (normalizedTime > endTime)
            {
                if (effect.ParticleInstance != null)
                {
                    if (isLooping)
                    {
                        UpdateParticleProgress(effect, normalizedTime, movingForward, animationLength);
                    }
                    else
                    {
                        effect.ParticleInstance.SetActive(false);
                    }
                }
                
                if (!isLooping)
                {
                    effect.hasPlayed = true;
                }
            }
        }
    }

    private static float GetMaxDuration(ParticleSystem ps)
    {
        float duration;
        ParticleSystem[] allParticleSystems = ps.GetComponentsInChildren<ParticleSystem>();
        var maxDuration = 0f;
        // Find maximum duration across all particle systems
        foreach (var particleSystem in allParticleSystems)
        {
            if (particleSystem == ps) continue; // 자기 자신 제외
        
            var childMain = particleSystem.main;
            float startTime = childMain.startDelay.constant;
            float childDuration = childMain.startLifetime.constant;
        
            // 시작 시간 + 수명 계산
            float endTime = startTime + childDuration;
        
            if (endTime > maxDuration)
                maxDuration = endTime;
        }
    
        // Set the final duration
        duration = maxDuration;
        return duration;
    }

    private static void PlayParticleInstance(GameObject model, ParticleEffectInfo effect, string clipName)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(effect.PrefabPath);
        if (prefab == null) return;

        if (effect.ParticleInstance != null)
        {
            GameObject.DestroyImmediate(effect.ParticleInstance);
            effect.ParticleInstance = null;
        }

        Transform parent = effect.IsWorldSpace ? null : effect.Parent;
        if (!effect.IsWorldSpace && parent == null) parent = model.transform;

        GameObject instance = parent != null ? 
            Object.Instantiate(prefab, parent) : 
            Object.Instantiate(prefab);

        if (parent != null)
        {
            instance.transform.localPosition = effect.LocalPosition;
            instance.transform.localRotation = effect.LocalRotation;
            instance.transform.localScale = effect.LocalScale;
        }
        else
        {
            instance.transform.localPosition = effect.LocalPosition;
            instance.transform.localRotation = effect.LocalRotation;
            instance.transform.localScale = effect.LocalScale;
        }

        effect.ParticleInstance = instance;

        ParticleSystem ps = instance.GetComponent<ParticleSystem>();
        if (ps != null)
        {
            var main = ps.main;
            main.startDelay = effect.Delay;
            main.loop = effect.Loop;
            
            if (!main.loop && !effect.hasPlayed)
            {
                ps.Stop(true);
                ps.Play(true);
            }
            else
            {
                float relativeTime = 0f;
                
                AnimationClip clip = AnimationUtils.GetAnimationClip(model, clipName);
                if (clip != null)
                {
                    ps.Stop(true);
                    ps.Simulate(relativeTime, true, true);
                    ps.gameObject.SetActive(true);
                }
                else
                {
                    ps.Stop(true);
                    ps.Play(true);
                }
            }
        }

        var editor = instance.AddComponent<ParticleEffectEditor>();
        editor.SetParticleInfo(effect);
    }
    
    private static void UpdateParticleProgress(ParticleEffectInfo effect, float normalizedTime, bool movingForward,
        float animationLength)
    {
        if (effect.ParticleInstance == null) return;

        ParticleSystem ps = effect.ParticleInstance.GetComponent<ParticleSystem>();
        if (ps == null) return;

        float relativeTime = normalizedTime - effect.NormalizedTime;
        if (relativeTime < 0) return;
        float realTime = relativeTime * animationLength;

        var main = ps.main;
        float duration = main.duration;

        if (!main.loop && effect.hasPlayed)
        {
            if (realTime > duration)
            {
                ps.gameObject.SetActive(false);
            }
            return;
        }

        if (realTime <= duration)
        {
            if (!effect.hasPlayed)
            {
                ps.Stop(true);
                ps.Simulate(realTime, true, true);
                ps.gameObject.SetActive(true);
            }
            else if (!movingForward)
            {
                ps.Simulate(realTime, true, true);
            }
        }
        else if (!main.loop)
        {
            ps.Stop(true);
            ps.gameObject.SetActive(false);
        }
    }
}
