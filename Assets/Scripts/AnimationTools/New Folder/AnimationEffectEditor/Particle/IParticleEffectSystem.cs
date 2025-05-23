using System.Collections.Generic;
using UnityEngine;

public interface IParticleEffectSystem
{
    int AttachParticle(GameObject target, string animationClip, string particlePrefabPath, 
        float normalizedTime, Vector3 localPosition, Quaternion localRotation, float delay = 0f,
        Transform parent = null, bool isWorldSpace = false);
        
    void RemoveParticle(GameObject target, string animationClip, int particleIndex);
    
    List<ParticleEffectInfo> GetParticleEffects(GameObject target, string animationClip);
    
    void PlayParticleAtTime(GameObject target, string animationClip, float normalizedTime);
    
    GameObject CreateEditableInstance(GameObject target, string animationClip, int index = -1);
    
    void SetParticleParent(GameObject target, string animationClip, ParticleEffectInfo effect, 
        Transform parent, bool worldSpace);
        
    int DuplicateParticle(GameObject target, string animationClip, int index);
    
    // 프리셋 관련 메서드 추가
    void SavePreset(ParticleEffectPreset preset);
    List<ParticleEffectPreset> GetPresets();
    void DeletePreset(string presetName);

    void UpdateParticleTime(GameObject model, string clipName, int index, float normalizedTime);
    
    void UpdateParticleTransform(GameObject model, string clipName, ParticleEffectInfo effect);

}