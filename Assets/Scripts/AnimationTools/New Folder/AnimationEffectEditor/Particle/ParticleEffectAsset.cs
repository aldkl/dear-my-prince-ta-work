// ParticleEffectAsset.cs - 저장 경로 및 참조 방식 변경

using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "ParticleEffects", menuName = "Animation Tools/Particle Effect Asset")]
public class ParticleEffectAsset : ScriptableObject
{
    [System.Serializable]
    public class AnimationParticleData
    {
        public string ClipName;
        public List<SerializableParticleInfo> ParticleEffects = new List<SerializableParticleInfo>();
    }
    
    [System.Serializable]
    public class SerializableParticleInfo
    {
        public string PrefabPath;
        public float NormalizedTime;
        public Vector3 LocalPosition;
        public Vector3 LocalRotation; // Euler angles
        public Vector3 LocalScale = Vector3.one; // 스케일 추가
        public float Delay;
        public bool IsWorldSpace;
        public string ParentName;
        public bool Loop = true; // 루프 설정 추가 (기본값: true)
    }

    // 모델 이름 (식별용)
    public string ModelName;
    
    // 애니메이션 클립별 파티클 데이터
    public List<AnimationParticleData> AnimationData = new List<AnimationParticleData>();
    
    // 특정 클립의 데이터 가져오기
    public AnimationParticleData GetAnimationData(string clipName)
    {
        foreach (var data in AnimationData)
        {
            if (data.ClipName == clipName)
                return data;
        }
        
        // 없으면 새로 생성
        var newData = new AnimationParticleData { ClipName = clipName };
        AnimationData.Add(newData);
        return newData;
    }
    
    // 파티클 효과 추가
    public void AddParticleEffect(string clipName, SerializableParticleInfo info)
    {
        var data = GetAnimationData(clipName);
        data.ParticleEffects.Add(info);
        
        // 변경 사항 저장
        #if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
        #endif
    }
    
    // 파티클 효과 제거
    public void RemoveParticleEffect(string clipName, int index)
    {
        var data = GetAnimationData(clipName);
        if (index >= 0 && index < data.ParticleEffects.Count)
        {
            data.ParticleEffects.RemoveAt(index);
            
            // 변경 사항 저장
            #if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
            #endif
        }
    }
    
    // 파티클 효과 업데이트
    public void UpdateParticleEffect(string clipName, int index, SerializableParticleInfo info)
    {
        var data = GetAnimationData(clipName);
        if (index >= 0 && index < data.ParticleEffects.Count)
        {
            data.ParticleEffects[index] = info;
            
            // 변경 사항 저장
            #if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
            #endif
        }
    }
}