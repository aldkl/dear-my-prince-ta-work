using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

[CreateAssetMenu(fileName = "MotionData", menuName = "Animation/Motion Data")]
public class MotionDataAsset : ScriptableObject
{
    public List<AnimationMotionData> motionData = new List<AnimationMotionData>();
    
    private static MotionDataAsset _tempAsset;
    
    // 특정 애니메이션의 모션 데이터 찾기
    public AnimationMotionData GetMotionData(string clipName)
    {
        return motionData.Find(x => x.animationClipName == clipName);
    }
    
    // 임시 에셋 가져오기 (없으면 생성)
    public static MotionDataAsset GetTempAsset()
    {
        if (_tempAsset == null)
        {
            _tempAsset = CreateInstance<MotionDataAsset>();
            _tempAsset.name = "TempMotionData";
        }
        return _tempAsset;
    }
    
    // 에셋 데이터 복사
    public void CopyFrom(MotionDataAsset source)
    {
        if (source == null) return;
        
        motionData.Clear();
        
        foreach (AnimationMotionData sourceData in source.motionData)
        {
            AnimationMotionData newData = new AnimationMotionData();
            newData.animationClipName = sourceData.animationClipName;
            
            foreach (MotionKeyframe sourceFrame in sourceData.keyframes)
            {
                MotionKeyframe newFrame = new MotionKeyframe();
                newFrame.normalizedTime = sourceFrame.normalizedTime;
                newFrame.position = sourceFrame.position;
                newFrame.rotation = sourceFrame.rotation;
                newFrame.interpolationType = sourceFrame.interpolationType;
                
                if (sourceFrame.customCurve != null)
                {
                    newFrame.customCurve = new AnimationCurve();
                    foreach (Keyframe key in sourceFrame.customCurve.keys)
                    {
                        newFrame.customCurve.AddKey(key);
                    }
                }
                
                newData.keyframes.Add(newFrame);
            }
            
            motionData.Add(newData);
        }
    }
    
    // 새 모션 데이터 생성 또는 기존 데이터 가져오기
    public AnimationMotionData GetOrCreateMotionData(string clipName)
    {
        AnimationMotionData data = GetMotionData(clipName);
        if (data == null)
        {
            data = new AnimationMotionData();
            data.animationClipName = clipName;
            motionData.Add(data);
        }
        return data;
    }
}