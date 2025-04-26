/// <summary>
/// 대미지 렌더링 방식을 정의하는 인터페이스
/// </summary>
public interface IDamageDisplayRenderer
{
    /// <summary>
    /// 대미지 값을 렌더링합니다.
    /// </summary>
    /// <param name="amount">표시할 대미지 값</param>
    /// <param name="type">대미지 유형</param>
    void RenderDamage(int amount, DamageType type);
    
    /// <summary>
    /// 렌더러를 초기화합니다.
    /// </summary>
    void Initialize();
    
    /// <summary>
    /// 렌더러를 리셋합니다.
    /// </summary>
    void Reset();
    
    /// <summary>
    /// 알파값을 설정합니다. (페이드 효과 구현용)
    /// </summary>
    /// <param name="alpha">알파값 (0.0f ~ 1.0f)</param>
    void SetAlpha(float alpha);
}