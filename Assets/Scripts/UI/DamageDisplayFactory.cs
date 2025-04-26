using UnityEngine;

/// <summary>
/// 대미지 표시 시스템의 초기화와 설정을 담당하는 팩토리 클래스
/// </summary>
public class DamageDisplayFactory : MonoBehaviour
{
    [Header("Prefab Settings")]
    [SerializeField] private GameObject damageDisplayPrefab;
    [SerializeField] private int initialPoolSize = 20;
    
    [Header("Renderer Settings")]
    [SerializeField] private bool useTextRenderer = true;
    
    /// <summary>
    /// 시스템 초기화
    /// </summary>
    private void Awake()
    {
        InitializeDamageDisplaySystem();
    }
    
    /// <summary>
    /// 대미지 표시 시스템 초기화
    /// </summary>
    private void InitializeDamageDisplaySystem()
    {
        // 프리팹 검증
        if (damageDisplayPrefab == null)
        {
            Debug.LogError("DamageDisplayFactory: Damage display prefab is not set!");
            return;
        }
        
        // 사용할 렌더러 타입 결정
        System.Type rendererType = useTextRenderer ? 
            typeof(TextDamageRenderer) : 
            typeof(ImageDamageRenderer);
        
        // 풀 초기화
        DamageDisplayPool.Instance.Initialize(damageDisplayPrefab, initialPoolSize, rendererType);
        
        // 이벤트 리스너 등록
        RegisterEventListeners();
    }
    
    /// <summary>
    /// 이벤트 리스너 등록
    /// </summary>
    private void RegisterEventListeners()
    {
        DamageEvents.OnDamageDealt += HandleDamageDealt;
    }
    
    /// <summary>
    /// 대미지 발생 이벤트 처리
    /// </summary>
    private void HandleDamageDealt(int amount, Vector3 position, DamageType type)
    {
        DamageDisplayPool.Instance.ShowDamage(amount, position, type);
    }
    
    /// <summary>
    /// 이벤트 리스너 해제
    /// </summary>
    private void OnDestroy()
    {
        DamageEvents.OnDamageDealt -= HandleDamageDealt;
    }
}