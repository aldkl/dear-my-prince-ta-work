using System.Collections;
using UnityEngine;
using DG.Tweening;

/// <summary>
/// 대미지 표시 객체 - IDamageDisplay 인터페이스 구현
/// </summary>
public class DamageDisplayObject : MonoBehaviour, IDamageDisplay
{
    [SerializeField] private float displayDuration = 1.0f;
    [SerializeField] private float floatSpeed = 1.0f;
    [SerializeField] private float fadeOutSpeed = 1.0f;
    
    private IDamageDisplayRenderer renderer;
    private bool isActive = false;
    private Tween moveTween;
    private Tween fadeTween;
    private Coroutine displayCoroutine;
    
    public bool IsActive => isActive;
    
    private void Awake()
    {
        // Awake에서 기본적인 초기화만 수행
    }
    
    /// <summary>
    /// 렌더러를 설정합니다.
    /// </summary>
    public void SetRenderer(IDamageDisplayRenderer renderer)
    {
        this.renderer = renderer;
        this.renderer.Initialize();
    }
    
    /// <summary>
    /// 대미지를 표시합니다.
    /// </summary>
    public void ShowDamage(int amount, Vector3 position, DamageType type)
    {
        if (renderer == null)
        {
            Debug.LogError("DamageDisplayObject: Renderer is not set!");
            return;
        }
        
        // 이전 애니메이션이 있다면 중지
        StopAllCoroutines();
        if (moveTween != null) moveTween.Kill();
        if (fadeTween != null) fadeTween.Kill();
        
        // 활성화 상태로 설정
        isActive = true;
        
        // 위치 설정 및 객체 활성화
        transform.position = position;
        gameObject.SetActive(true);
        
        // 렌더러에 대미지 값 설정
        renderer.RenderDamage(amount, type);
        
        // 애니메이션 코루틴 시작
        displayCoroutine = StartCoroutine(DisplayDamageCoroutine());
    }
    
    /// <summary>
    /// 대미지 표시를 숨깁니다.
    /// </summary>
    public void Hide()
    {
        // 활성화 상태 해제
        isActive = false;
        
        // 애니메이션 중지
        StopAllCoroutines();
        if (moveTween != null) moveTween.Kill();
        if (fadeTween != null) fadeTween.Kill();
        
        // 렌더러 리셋
        if (renderer != null)
        {
            renderer.Reset();
        }
        
        // 게임 오브젝트 비활성화
        gameObject.SetActive(false);
    }
    
    /// <summary>
    /// 대미지 표시 애니메이션 코루틴
    /// </summary>
    private IEnumerator DisplayDamageCoroutine()
    {
        // 대미지 오브젝트가 위로 떠오르는 애니메이션
        Vector3 targetPosition = transform.position + Vector3.up * floatSpeed;
        moveTween = transform.DOMove(targetPosition, displayDuration).SetEase(Ease.OutCubic);
        
        // 애니메이션 재생 중 잠시 대기
        yield return new WaitForSeconds(displayDuration * 0.7f);
        
        // 페이드 아웃 애니메이션
        fadeTween = DOTween.To(() => 1f, x => ApplyFade(x), 0f, displayDuration * 0.3f).SetEase(Ease.InQuad);
        
        // 애니메이션 종료까지 대기
        yield return new WaitForSeconds(displayDuration * 0.3f);
        
        // 풀로 반환
        DamageDisplayPool.Instance.Return(this);
    }
    
    /// <summary>
    /// 페이드 효과 적용 - 렌더러를 통해 알파값 조정
    /// </summary>
    private void ApplyFade(float alpha)
    {
        if (renderer != null)
        {
            renderer.SetAlpha(alpha);
        }
    }
}