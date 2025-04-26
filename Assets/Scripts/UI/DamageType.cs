/// <summary>
/// 대미지 유형을 정의하는 열거형
/// </summary>
public enum DamageType
{
    /// <summary>
    /// 일반 대미지
    /// </summary>
    Normal,
    
    /// <summary>
    /// 크리티컬 대미지
    /// </summary>
    Critical,
    
    /// <summary>
    /// 약점 공격 대미지
    /// </summary>
    Weakness,
    
    /// <summary>
    /// 저항 유형에 대한 대미지
    /// </summary>
    Resisted,
    
    /// <summary>
    /// 회복/힐링
    /// </summary>
    Heal
}