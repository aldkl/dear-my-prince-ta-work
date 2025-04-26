using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

/// <summary>
/// 이미지 스프라이트를 사용한 대미지 렌더러 구현
/// </summary>
public class ImageDamageRenderer : MonoBehaviour, IDamageDisplayRenderer
{
    [Header("Image References")]
    [SerializeField] private Transform digitsContainer;
    [SerializeField] private GameObject digitPrefab;
    [SerializeField] private float digitSpacing = 10f;
    
    [Header("Sprite References")]
    [SerializeField] private List<Sprite> digitSprites = new List<Sprite>(); // 0-9 숫자 스프라이트
    [SerializeField] private Sprite plusSprite; // + 기호 (힐링용)
    
    [Header("Damage Type Settings")]
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color criticalColor = Color.red;
    [SerializeField] private Color weaknessColor = Color.yellow;
    [SerializeField] private Color resistedColor = Color.gray;
    [SerializeField] private Color healColor = Color.green;
    
    [Header("Critical Settings")]
    [SerializeField] private float criticalScale = 1.5f;
    
    // 숫자 이미지 오브젝트 풀
    private List<Image> digitImagePool = new List<Image>();
    private List<Image> activeDigitImages = new List<Image>();
    
    // 초기 알파값
    private float initialAlpha = 1f;
    
    /// <summary>
    /// 초기화 함수
    /// </summary>
    public void Initialize()
    {
        // 컨테이너가 없으면 생성
        if (digitsContainer == null)
        {
            GameObject container = new GameObject("DigitsContainer");
            container.transform.SetParent(transform);
            container.transform.localPosition = Vector3.zero;
            container.transform.localScale = Vector3.one;
            digitsContainer = container.transform;
        }
        
        // 모든 디지털 이미지 비활성화
        ResetDigits();
    }
    
    /// <summary>
    /// 대미지 렌더링 구현
    /// </summary>
    public void RenderDamage(int amount, DamageType type)
    {
        // 모든 디지털 이미지 비활성화
        ResetDigits();
        
        // 대미지 값을 문자열로 변환
        string damageStr = amount.ToString();
        
        // 넓이 계산을 위해 사용할 디지트 수 계산
        int digitCount = damageStr.Length;
        
        // 힐링 타입인 경우 + 기호 추가
        bool isHeal = type == DamageType.Heal;
        
        // 활성화할 이미지 총 개수
        int totalImages = isHeal ? digitCount + 1 : digitCount;
        
        // 필요한 이미지 풀 확장
        EnsureDigitPoolSize(totalImages);
        
        // 대미지 타입에 따른 색상 설정
        Color typeColor = GetColorByDamageType(type);
        
        // 특별 스케일 (크리티컬용)
        float scale = (type == DamageType.Critical) ? criticalScale : 1.0f;
        
        // 이미지 중앙 정렬을 위한 총 너비 계산
        float totalWidth = digitSpacing * (totalImages - 1);
        float startX = -totalWidth / 2f;
        
        // 현재 X 위치 (왼쪽에서 오른쪽으로)
        float currentX = startX;
        
        // 힐링인 경우 + 기호 먼저 추가
        int imageIndex = 0;
        if (isHeal)
        {
            Image plusImage = digitImagePool[imageIndex];
            SetupDigitImage(plusImage, plusSprite, typeColor, scale, new Vector3(currentX, 0, 0));
            activeDigitImages.Add(plusImage);
            currentX += digitSpacing;
            imageIndex++;
        }
        
        // 각 숫자에 대해 이미지 설정
        for (int i = 0; i < damageStr.Length; i++)
        {
            if (!char.IsDigit(damageStr[i])) continue;
            
            int digit = damageStr[i] - '0';
            if (digit >= 0 && digit < digitSprites.Count)
            {
                Image digitImage = digitImagePool[imageIndex];
                SetupDigitImage(digitImage, digitSprites[digit], typeColor, scale, new Vector3(currentX, 0, 0));
                activeDigitImages.Add(digitImage);
                currentX += digitSpacing;
                imageIndex++;
            }
        }
    }
    
    /// <summary>
    /// 개별 숫자 이미지 설정
    /// </summary>
    private void SetupDigitImage(Image image, Sprite sprite, Color color, float scale, Vector3 localPosition)
    {
        image.gameObject.SetActive(true);
        image.sprite = sprite;
        image.color = color;
        image.transform.localPosition = localPosition;
        image.transform.localScale = new Vector3(scale, scale, 1);
    }
    
    /// <summary>
    /// 이미지 풀 크기 확보
    /// </summary>
    private void EnsureDigitPoolSize(int requiredSize)
    {
        while (digitImagePool.Count < requiredSize)
        {
            GameObject newDigit = Instantiate(digitPrefab, digitsContainer);
            newDigit.SetActive(false);
            Image digitImage = newDigit.GetComponent<Image>();
            if (digitImage == null)
            {
                digitImage = newDigit.AddComponent<Image>();
            }
            digitImagePool.Add(digitImage);
        }
    }
    
    /// <summary>
    /// 알파값 설정
    /// </summary>
    public void SetAlpha(float alpha)
    {
        foreach (Image image in activeDigitImages)
        {
            Color currentColor = image.color;
            image.color = new Color(currentColor.r, currentColor.g, currentColor.b, alpha);
        }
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
    /// 모든 숫자 이미지 비활성화
    /// </summary>
    private void ResetDigits()
    {
        foreach (Image image in digitImagePool)
        {
            image.gameObject.SetActive(false);
        }
        activeDigitImages.Clear();
    }
    
    /// <summary>
    /// 리셋 구현
    /// </summary>
    public void Reset()
    {
        ResetDigits();
    }
}