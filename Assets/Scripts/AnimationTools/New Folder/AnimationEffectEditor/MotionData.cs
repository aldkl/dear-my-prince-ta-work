using System;
using System.Collections.Generic;
using UnityEngine;

// 키프레임 간 보간 방식
public enum InterpolationType
{
    Linear,
    EaseIn,
    EaseOut,
    EaseInOut,
    CustomCurve,
    Bezier
}

// 단일 모션 키프레임 데이터
[Serializable]
public class MotionKeyframe
{
    public float normalizedTime; // 애니메이션의 정규화된 시간 (0~1)
    public Vector3 position; // 상대적 위치 변화
    public Vector3 rotation; // 회전 (오일러 각)
    public InterpolationType interpolationType; // 보간 타입
    public AnimationCurve customCurve; // 커스텀 보간 커브 (Bezier 사용 시)
}

// 애니메이션 클립별 모션 데이터
[Serializable]
public class AnimationMotionData
{
    public string animationClipName;
    public List<MotionKeyframe> keyframes = new List<MotionKeyframe>();
    
    // 키프레임 정렬 (normalizedTime 기준)
    public void SortKeyframes()
    {
        keyframes.Sort((a, b) => a.normalizedTime.CompareTo(b.normalizedTime));
    }
}