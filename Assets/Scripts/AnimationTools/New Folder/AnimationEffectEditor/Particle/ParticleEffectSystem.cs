using System.Collections.Generic;
using UnityEngine;

public class ParticleEffectSystem
{
    private static IParticleEffectSystem _instance;

    public static IParticleEffectSystem Instance
    {
        get
        {
            if (_instance == null)
            {
#if UNITY_EDITOR
                if (!Application.isPlaying)
                {
                    _instance = new EditorParticleEffectSystem();
                }
                else
#endif
                {
                    _instance = new RuntimeParticleEffectSystem();
                }
            }
            return _instance;
        }
    }

    public static void ResetInstance()
    {
        _instance = null;
    }
    
}

public class RuntimeParticleEffectSystem : IParticleEffectSystem
{
    public int AttachParticle(GameObject target, string animationClip, string particlePrefabPath, float normalizedTime,
        Vector3 localPosition, Quaternion localRotation, float delay = 0, Transform parent = null,
        bool isWorldSpace = false)
    {
        throw new System.NotImplementedException();
    }

    public void RemoveParticle(GameObject target, string animationClip, int particleIndex)
    {
        throw new System.NotImplementedException();
    }

    public List<ParticleEffectInfo> GetParticleEffects(GameObject target, string animationClip)
    {
        throw new System.NotImplementedException();
    }

    public void PlayParticleAtTime(GameObject target, string animationClip, float normalizedTime)
    {
        throw new System.NotImplementedException();
    }

    public GameObject CreateEditableInstance(GameObject target, string animationClip, int index = -1)
    {
        throw new System.NotImplementedException();
    }

    public void SetParticleParent(GameObject target, string animationClip, ParticleEffectInfo effect, Transform parent,
        bool worldSpace)
    {
        throw new System.NotImplementedException();
    }

    public int DuplicateParticle(GameObject target, string animationClip, int index)
    {
        throw new System.NotImplementedException();
    }

    public void SavePreset(ParticleEffectPreset preset)
    {
        throw new System.NotImplementedException();
    }

    public List<ParticleEffectPreset> GetPresets()
    {
        throw new System.NotImplementedException();
    }

    public void DeletePreset(string presetName)
    {
        throw new System.NotImplementedException();
    }

    public void UpdateParticleTime(GameObject model, string clipName, int index, float normalizedTime)
    {
        throw new System.NotImplementedException();
    }

    public void UpdateParticleTransform(GameObject model, string clipName, ParticleEffectInfo effect)
    {
        throw new System.NotImplementedException();
    }
}