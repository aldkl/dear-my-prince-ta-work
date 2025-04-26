using UnityEngine;
using TMPro;
using UnityEngine.UI;

/// <summary>
/// TextMeshPro를 사용한 대미지 렌더러 구현
/// </summary>
public class TextDamageRenderer : MonoBehaviour, IDamageDisplayRenderer
{
    [SerializeField] private TextMeshProUGUI damageText;
    [SerializeField] private Image bg;
    
    // 대미지 타입별 색상 설정
    [Header("Damage Type Colors")]
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color criticalColor = Color.red;
    [SerializeField] private Color weaknessColor = Color.yellow;
    [SerializeField] private Color resistedColor = Color.gray;
    [SerializeField] private Color healColor = Color.green;
    
    // 크리티컬 대미지에 대한 별도의 텍스트 형식 지정
    [Header("Text Format Settings")]
    [SerializeField] private string criticalFormat = "{0}!";
    [SerializeField] private bool useBoldForCritical = true;
    
    // 초기 알파값 저장
    private float initialAlpha;
    
    // RectTransform 참조
    private RectTransform canvasRectTransform;
    private RectTransform textRectTransform;
    
    /// <summary>
    /// 초기화 함수
    /// </summary>
    public void Initialize()
    {
        // Text 컴포넌트 찾기
        if (damageText == null)
        {
            damageText = GetComponentInChildren<TextMeshProUGUI>();
            if (damageText == null)
            {
                Debug.LogError("TextDamageRenderer: TextMeshProUGUI component not found!");
                return;
            }
        }
        
        // RectTransform 참조 설정
        textRectTransform = damageText.GetComponent<RectTransform>();
        
        // 캔버스 RectTransform 참조
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas != null)
        {
            canvasRectTransform = canvas.GetComponent<RectTransform>();
        }
        else
        {
            Debug.LogWarning("TextDamageRenderer: Canvas component not found in parents!");
        }
        
        // bg 컴포넌트 확인 및 초기화
        if (bg == null)
        {
            bg = transform.parent.GetComponentInChildren<Image>();
            if (bg == null)
            {
                Debug.LogWarning("TextDamageRenderer: Background Image component not found!");
            }
        }
        
        // 초기 알파값 저장
        initialAlpha = damageText.color.a;
        
        // 초기화 시 텍스트 비우기
        damageText.text = string.Empty;
    }
    
    /// <summary>
    /// 대미지 렌더링 구현
    /// </summary>
    public void RenderDamage(int amount, DamageType type)
    {
        if (damageText == null) 
        {
            Debug.LogError("TextDamageRenderer: TextMeshProUGUI component is null!");
            return;
        }
        
        // 대미지 유형에 따라 색상 설정
        Color typeColor = GetColorByDamageType(type);
        damageText.color = typeColor;
        
        // 대미지 텍스트 설정 (크리티컬인 경우 특별한 형식 적용)
        string displayText = amount.ToString();
        
        if (type == DamageType.Critical)
        {
            displayText = string.Format(criticalFormat, displayText);
            
            // 볼드체 적용 옵션
            if (useBoldForCritical)
            {
                displayText = $"<b>{displayText}</b>";
            }
        }
        else if (type == DamageType.Heal)
        {
            // 힐링일 경우 "+" 기호 추가
            displayText = "+" + displayText;
        }
        
        damageText.text = displayText;
        
        // 알파값 초기화
        SetAlpha(initialAlpha);
       
    }
    
    /// <summary>
    /// 대미지 타입에 따른 색상 반환
    /// </summary>
    private Color GetColorByDamageType(DamageType type)
    {
        switch (type)
        {
            case DamageType.Normal:
                return normalColor;
            case DamageType.Critical:
                return criticalColor;
            case DamageType.Weakness:
                return weaknessColor;
            case DamageType.Resisted:
                return resistedColor;
            case DamageType.Heal:
                return healColor;
            default:
                return normalColor;
        }
    }
    
    /// <summary>
    /// 텍스트 알파값 설정
    /// </summary>
    public void SetAlpha(float alpha)
    {
        if (damageText == null) return;
        if (!bg) return;
        Color currentColor = damageText.color;
        damageText.color = new Color(currentColor.r, currentColor.g, currentColor.b, alpha);
        bg.color = new Color(bg.color.r, bg.color.g, bg.color.b, alpha);
    }
    
    /// <summary>
    /// 리셋 구현
    /// </summary>
    public void Reset()
    {
        if (damageText != null)
        {
            damageText.text = string.Empty;
            SetAlpha(initialAlpha);
        }
    }
}