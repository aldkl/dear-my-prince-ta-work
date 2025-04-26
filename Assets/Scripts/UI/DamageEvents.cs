using System;
using UnityEngine;

/// <summary>
/// 대미지 관련 이벤트 시스템
/// </summary>
public static class DamageEvents
{
    /// <summary>
    /// 대미지가 발생했을 때 호출되는 이벤트
    /// </summary>
    public static event Action<int, Vector3, DamageType> OnDamageDealt;
    
    /// <summary>
    /// 힐링이 발생했을 때 호출되는 이벤트
    /// </summary>
    public static event Action<int, Vector3> OnHealingReceived;
    
    /// <summary>
    /// 대미지 발생 이벤트 발생시키기
    /// </summary>
    public static void RaiseDamageDealt(int amount, Vector3 position, DamageType type = DamageType.Normal)
    {
        OnDamageDealt?.Invoke(amount, position, type);
    }
    
    /// <summary>
    /// 힐링 발생 이벤트 발생시키기
    /// </summary>
    public static void RaiseHealingReceived(int amount, Vector3 position)
    {
        OnHealingReceived?.Invoke(amount, position);
        
        // 힐링도 대미지 타입으로 처리해서 같은 시스템 사용
        OnDamageDealt?.Invoke(amount, position, DamageType.Heal);
    }
}