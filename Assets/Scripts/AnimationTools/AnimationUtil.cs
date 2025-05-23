using UnityEngine;

public static class AnimationUtil
{
    // === SET 메서드 (타입별로 명확히 구분) ===
    
    // Trigger 설정
    public static void SetTrigger(Animator animator, int parameterHash)
    {
        if (animator == null)
            return;
            
        animator.SetTrigger(parameterHash);
    }
    
    // Bool 파라미터 설정
    public static void SetBool(Animator animator, int parameterHash, bool value)
    {
        if (animator == null)
            return;
            
        animator.SetBool(parameterHash, value);
    }
    
    // Int 파라미터 설정
    public static void SetInt(Animator animator, int parameterHash, int value)
    {
        if (animator == null)
            return;
            
        animator.SetInteger(parameterHash, value);
    }
    
    // Float 파라미터 설정
    public static void SetFloat(Animator animator, int parameterHash, float value)
    {
        if (animator == null)
            return;
            
        animator.SetFloat(parameterHash, value);
    }
    
    // 상태 이름으로 직접 전환
    public static void PlayState(Animator animator, string stateName, int layerIndex = 0)
    {
        if (animator == null)
            return;
            
        animator.Play(stateName, layerIndex);
    }
    
    // 상태 해시로 직접 전환
    public static void PlayState(Animator animator, int stateHash, int layerIndex = 0)
    {
        if (animator == null)
            return;
            
        animator.Play(stateHash, layerIndex);
    }
    
    // === GET 메서드 ===
    
    // Bool 파라미터 값 가져오기
    public static bool GetBool(Animator animator, int parameterHash)
    {
        if (animator == null)
            return false;
            
        return animator.GetBool(parameterHash);
    }
    
    // Int 파라미터 값 가져오기
    public static int GetInt(Animator animator, int parameterHash)
    {
        if (animator == null)
            return 0;
            
        return animator.GetInteger(parameterHash);
    }
    
    // Float 파라미터 값 가져오기
    public static float GetFloat(Animator animator, int parameterHash)
    {
        if (animator == null)
            return 0f;
            
        return animator.GetFloat(parameterHash);
    }
    
    // 현재 상태 이름 가져오기
    public static string GetCurrentStateName(Animator animator, int layerIndex = 0)
    {
        if (animator == null)
            return string.Empty;
            
        return animator.GetCurrentAnimatorStateInfo(layerIndex).shortNameHash.ToString();
    }
    
    // 현재 상태의 정규화된 시간 가져오기 (0~1)
    public static float GetNormalizedTime(Animator animator, int layerIndex = 0)
    {
        if (animator == null)
            return 0f;
            
        return animator.GetCurrentAnimatorStateInfo(layerIndex).normalizedTime;
    }
    
    // === 유틸리티 메서드 ===
    
    // 트리거 리셋
    public static void ResetTrigger(Animator animator, int parameterHash)
    {
        if (animator == null)
            return;
            
        animator.ResetTrigger(parameterHash);
    }
    
    // 애니메이션 상태 확인 (이름)
    public static bool IsInState(Animator animator, string stateName, int layerIndex = 0)
    {
        if (animator == null)
            return false;
            
        return animator.GetCurrentAnimatorStateInfo(layerIndex).IsName(stateName);
    }
    
    // 애니메이션 상태 확인 (해시)
    public static bool IsInState(Animator animator, int stateHash, int layerIndex = 0)
    {
        if (animator == null)
            return false;
            
        return animator.GetCurrentAnimatorStateInfo(layerIndex).shortNameHash == stateHash;
    }
    
    // 애니메이션이 완료되었는지 확인
    public static bool IsStateComplete(Animator animator, int layerIndex = 0)
    {
        if (animator == null)
            return false;
            
        return animator.GetCurrentAnimatorStateInfo(layerIndex).normalizedTime >= 1.0f;
    }
}