using UnityEngine;

/// <summary>
/// 대미지 표시 인터페이스 - 대미지 표시 로직 정의
/// </summary>
public interface IDamageDisplay
{
    /// <summary>
    /// 대미지를 화면에 표시합니다.
    /// </summary>
    /// <param name="amount">대미지 양</param>
    /// <param name="position">표시할 월드 위치</param>
    /// <param name="type">대미지 유형 (일반, 크리티컬 등)</param>
    void ShowDamage(int amount, Vector3 position, DamageType type);
    
    /// <summary>
    /// 대미지 표시를 숨깁니다.
    /// </summary>
    void Hide();
    
    /// <summary>
    /// 대미지 표시 렌더러를 설정합니다.
    /// </summary>
    /// <param name="renderer">사용할 렌더러</param>
    void SetRenderer(IDamageDisplayRenderer renderer);
    
    /// <summary>
    /// 이 대미지 표시 객체가 현재 사용 중인지 여부
    /// </summary>
    bool IsActive { get; }
    
    /// <summary>
    /// 대미지 표시 객체의 GameObject
    /// </summary>
    GameObject gameObject { get; }
}