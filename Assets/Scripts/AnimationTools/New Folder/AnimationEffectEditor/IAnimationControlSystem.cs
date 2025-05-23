using UnityEngine;
using System.Collections.Generic;

// 애니메이션 제어 시스템 기본 인터페이스 - 런타임과 에디터 모두에서 사용
public interface IAnimationControlSystem
{
    // 모델의 사용 가능한 애니메이션 클립 목록 반환
    string[] GetAnimationClips(GameObject target);

    // 특정 애니메이션 클립 재생
    void PlayAnimation(GameObject target, string clipName);

    // 애니메이션 재생 정지
    void StopAnimation(GameObject target);

    // 애니메이션 일시 정지/해제
    void PauseAnimation(GameObject target, bool isPause);

    // 애니메이션 재생 속도 설정
    void SetAnimationSpeed(GameObject target, float speed);

    // 현재 재생 중인 애니메이션 이름 반환
    string GetCurrentAnimationName(GameObject target);

    // 현재 재생 중인 애니메이션의 정규화된 시간(0~1) 반환
    float GetNormalizedTime(GameObject target);

    // 애니메이션 시간 설정 (스크러버)
    void SetAnimationTime(GameObject target, float normalizedTime);

    // 애니메이션 래핑 모드 설정
    void SetAnimationWrapMode(GameObject target, WrapMode wrapMode);
    
    // 애니메이션 일시정지 상태 확인
    bool IsPaused(GameObject target);
    
    // 애니메이션 상태 정보 반환
    AnimationStateInfo GetAnimationState(GameObject target);
    
    // 애니메이션 클립 할당
    void AssignClip(GameObject target, string clipName);
    
    // 현재 활성화된 애니메이션 목록 반환
    List<AnimationStateInfo> GetActiveAnimations();
    
    // 모델에 할당된 클립 이름 반환 (재생 상태와 관계없이)
    string GetAssignedClipName(GameObject target);
}