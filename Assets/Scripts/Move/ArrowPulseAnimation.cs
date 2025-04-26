using UnityEngine;

public class ArrowAnimation : MonoBehaviour
{
    [Header("이동 설정")]
    [Tooltip("화살표가 움직일 방향")]
    public DirectionType direction = DirectionType.Up;
    
    [Tooltip("화살표가 움직일 거리")]
    public float moveDistance = 0.5f;
    
    [Tooltip("화살표 움직임 속도")]
    public float moveSpeed = 2f;
    
    [Header("애니메이션 모드")]
    [Tooltip("체크하면 순간이동으로 원래 위치로 돌아옵니다")]
    public bool useTeleportReturn = false;
    
    [Tooltip("순간이동 후 대기 시간 (초)")]
    public float teleportDelay = 0.2f;
    
    [Header("페이드 설정")]
    [Tooltip("이동 중 페이드 아웃 효과 사용")]
    public bool useFadeEffect = true;
    
    [Tooltip("최소 알파값 (0=완전 투명)")]
    [Range(0f, 1f)]
    public float minAlpha = 0.2f;

    // 8방향 타입 정의
    public enum DirectionType
    {
        Up,             // 북
        UpRight,        // 북동
        Right,          // 동
        DownRight,      // 남동
        Down,           // 남
        DownLeft,       // 남서
        Left,           // 서
        UpLeft          // 북서
    }

    private Vector3 startPosition;
    private Vector3 targetPosition;
    private bool movingForward = true;
    private float teleportTimer;
    
    // 렌더러 참조
    private Renderer arrowRenderer;
    private Color originalColor;
    private float currentAlpha = 1f;

    void Start()
    {
        startPosition = transform.position;
        teleportTimer = 0f;
        
        // 렌더러 컴포넌트 가져오기
        arrowRenderer = GetComponent<Renderer>();
        if (arrowRenderer != null)
        {
            originalColor = arrowRenderer.material.color;
            currentAlpha = originalColor.a;
        }
        
        // 선택된 방향에 따라 이동 벡터 계산
        Vector3 directionVector = GetDirectionVector();
        targetPosition = startPosition + directionVector * moveDistance;
    }

    void Update()
    {
        if (useTeleportReturn)
        {
            // 순간이동 모드
            if (movingForward)
            {
                // 앞으로 이동하면서 페이드 아웃
                transform.position = Vector3.MoveTowards(transform.position, targetPosition, moveSpeed * Time.deltaTime);
                
                if (useFadeEffect && arrowRenderer != null)
                {
                    // 거리에 따라 알파값 조절
                    float distanceRatio = Vector3.Distance(transform.position, startPosition) / moveDistance;
                    UpdateAlpha(Mathf.Lerp(1f, minAlpha, distanceRatio));
                }
                
                if (Vector3.Distance(transform.position, targetPosition) < 0.01f)
                {
                    movingForward = false;
                    teleportTimer = 0f;
                }
            }
            else
            {
                // 순간이동 대기 시간
                teleportTimer += Time.deltaTime;
                if (teleportTimer >= teleportDelay)
                {
                    // 원래 위치로 순간이동
                    transform.position = startPosition;
                    
                    // 알파값 리셋
                    if (useFadeEffect && arrowRenderer != null)
                    {
                        UpdateAlpha(1f);
                    }
                    
                    movingForward = true;
                }
            }
        }
        else
        {
            // 일반 모드 (부드러운 이동)
            if (movingForward)
            {
                // 앞으로 이동하면서 페이드 아웃
                transform.position = Vector3.MoveTowards(transform.position, targetPosition, moveSpeed * Time.deltaTime);
                
                if (useFadeEffect && arrowRenderer != null)
                {
                    // 거리에 따라 알파값 조절
                    float distanceRatio = Vector3.Distance(transform.position, startPosition) / moveDistance;
                    UpdateAlpha(Mathf.Lerp(1f, minAlpha, distanceRatio));
                }
                
                if (Vector3.Distance(transform.position, targetPosition) < 0.01f)
                {
                    movingForward = false;
                }
            }
            else
            {
                // 원래 위치로 이동하면서 페이드 인
                transform.position = Vector3.MoveTowards(transform.position, startPosition, moveSpeed * Time.deltaTime);
                
                if (useFadeEffect && arrowRenderer != null)
                {
                    // 거리에 따라 알파값 조절
                    float distanceRatio = Vector3.Distance(transform.position, targetPosition) / moveDistance;
                    UpdateAlpha(Mathf.Lerp(minAlpha, 1f, distanceRatio));
                }
                
                if (Vector3.Distance(transform.position, startPosition) < 0.01f)
                {
                    movingForward = true;
                }
            }
        }
    }

    // 알파값 업데이트 함수
    private void UpdateAlpha(float alpha)
    {
        currentAlpha = alpha;
        Color newColor = originalColor;
        newColor.a = currentAlpha;
        
        // 머티리얼 색상 업데이트
        arrowRenderer.material.color = newColor;
    }

    // 선택된 방향에 따른 방향 벡터 반환
    private Vector3 GetDirectionVector()
    {
        switch (direction)
        {
            case DirectionType.Up:
                return new Vector3(0, 0, 1);  // Z+ 방향 (북)
            case DirectionType.UpRight:
                return new Vector3(1, 0, 1).normalized;  // X+Z+ 방향 (북동)
            case DirectionType.Right:
                return new Vector3(1, 0, 0);  // X+ 방향 (동)
            case DirectionType.DownRight:
                return new Vector3(1, 0, -1).normalized;  // X+Z- 방향 (남동)
            case DirectionType.Down:
                return new Vector3(0, 0, -1);  // Z- 방향 (남)
            case DirectionType.DownLeft:
                return new Vector3(-1, 0, -1).normalized;  // X-Z- 방향 (남서)
            case DirectionType.Left:
                return new Vector3(-1, 0, 0);  // X- 방향 (서)
            case DirectionType.UpLeft:
                return new Vector3(-1, 0, 1).normalized;  // X-Z+ 방향 (북서)
            default:
                return new Vector3(0, 0, 1);  // 기본값: 북쪽
        }
    }

    // 에디터에서 방향 시각화
    private void OnDrawGizmosSelected()
    {
        if (Application.isPlaying) return;
        
        Vector3 directionVector = GetDirectionVector();
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(transform.position, transform.position + directionVector * moveDistance);
    }
}
