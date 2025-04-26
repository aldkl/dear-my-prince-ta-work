using UnityEngine;

/// <summary>
/// 대미지 표시 시스템 사용 예제
/// </summary>
public class DamageDisplayUsageExample : MonoBehaviour
{
    [Header("Test Settings")]
    [SerializeField] private int testDamageAmount = 42;
    [SerializeField] private DamageType testDamageType = DamageType.Normal;
    [SerializeField] private KeyCode testDamageKey = KeyCode.Space;
    
    [Header("Random Damage Settings")]
    [SerializeField] private bool useRandomDamage = false;
    [SerializeField] private int minDamage = 10;
    [SerializeField] private int maxDamage = 100;
    [SerializeField] private bool useRandomDamageType = false;
    
    [Header("Positioning")]
    [SerializeField] private bool useMousePosition = true;
    [SerializeField] private Transform targetTransform;
    [SerializeField] private Vector3 offsetFromTarget = new Vector3(0, 1, 0);
    
    private Camera mainCamera;
    
    private void Start()
    {
        mainCamera = Camera.main;
    }
    
    private void Update()
    {
        // 테스트 키 입력 처리
        if (Input.GetKeyDown(testDamageKey))
        {
            ShowTestDamage();
        }
    }
    
    /// <summary>
    /// 테스트 대미지 표시
    /// </summary>
    private void ShowTestDamage()
    {
        // 대미지 양 결정
        int damageAmount = useRandomDamage ? 
            Random.Range(minDamage, maxDamage + 1) : 
            testDamageAmount;
        
        // 대미지 타입 결정
        DamageType damageType = useRandomDamageType ? 
            GetRandomDamageType() : 
            testDamageType;
        
        // 표시 위치 결정
        Vector3 position = GetDamagePosition();
        
        // 이벤트 발생시키기
        DamageEvents.RaiseDamageDealt(damageAmount, position, damageType);
    }
    
    /// <summary>
    /// 대미지를 표시할 위치 결정
    /// </summary>
    private Vector3 GetDamagePosition()
    {
        if (useMousePosition && mainCamera != null)
        {
            // 마우스 위치로부터 월드 포지션 계산
            Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;
            if (Physics.Raycast(ray, out hit))
            {
                return hit.point + new Vector3(0, 0.5f, 0); // 약간 위로 offset
            }
            else
            {
                // 특정 거리에 평면을 놓고 그 위치 사용
                Plane plane = new Plane(Vector3.up, Vector3.zero);
                float distance;
                if (plane.Raycast(ray, out distance))
                {
                    return ray.GetPoint(distance) + new Vector3(0, 0.5f, 0);
                }
            }
        }
        
        // 타겟 트랜스폼 기반 위치 계산
        if (targetTransform != null)
        {
            return targetTransform.position + offsetFromTarget;
        }
        
        // 기본 위치 (자기 자신)
        return transform.position + offsetFromTarget;
    }
    
    /// <summary>
    /// 랜덤 대미지 타입 반환
    /// </summary>
    private DamageType GetRandomDamageType()
    {
        int typeCount = System.Enum.GetValues(typeof(DamageType)).Length;
        int randomType = Random.Range(0, typeCount);
        return (DamageType)randomType;
    }
}