using UnityEngine;

public class WallDetector : MonoBehaviour
{
    [Header("Wall Detection Settings")]
    [SerializeField] private float wallCheckDistance = 0.5f;
    [SerializeField] private Vector3 wallCheckOffset;
    [SerializeField] private Vector3 boxSize = new Vector3(0.5f, 1f, 0.1f);
    [SerializeField] private LayerMask wallLayer;
    [SerializeField] private float wallDetectionCooldown = 0.25f;

    private GroundDetector groundDetector;
    private MovementInputHandler inputHandler;
    private Animator animator;
    private float lastWallJumpTime = -999f;
    public bool IsAgainstWall { get; private set; }
    public Vector3 WallNormal { get; private set; }
    public bool IsWallLanding { get; private set; }

    public delegate void WallStateChangedHandler(bool isAgainstWall, Vector3 wallNormal);
    public event WallStateChangedHandler OnWallStateChanged;

    private void Awake()
    {
        groundDetector = GetComponent<GroundDetector>();
        inputHandler = GetComponent<MovementInputHandler>();
        animator = GetComponentInChildren<Animator>();
    }
    private void Update()
    {
        CheckWall();
        CheckWallLanding();
    }

    private void CheckWall()
    {
        bool wasAgainstWall = IsAgainstWall;

        // 쿨타임 중에는 벽 감지 무시
        if (Time.time - lastWallJumpTime < wallDetectionCooldown)
        {
            IsAgainstWall = false;
            WallNormal = Vector3.zero;
            if (wasAgainstWall != IsAgainstWall)
            {
                OnWallStateChanged?.Invoke(IsAgainstWall, WallNormal);
            }
            return;
        }
        
        Vector3 boxCenter = transform.position + wallCheckOffset + transform.forward * (wallCheckDistance * 0.5f);
        Collider[] hits = Physics.OverlapBox(boxCenter, boxSize * 0.5f, transform.rotation, wallLayer);

        IsAgainstWall = false;
        WallNormal = Vector3.zero;

        foreach (var hit in hits)
        {
            if (hit.GetComponent<WallSurface>() != null)
            {
                IsAgainstWall = true;

                if (Physics.Raycast(transform.position + wallCheckOffset, transform.forward, out RaycastHit rayHit, wallCheckDistance, wallLayer))
                {
                    WallNormal = rayHit.normal;
                    Debug.DrawRay(rayHit.point, rayHit.normal * 0.5f, Color.green);
                }

                break;
            }
        }

        if (wasAgainstWall != IsAgainstWall)
        {
            OnWallStateChanged?.Invoke(IsAgainstWall, WallNormal);
        }
    }

    private void CheckWallLanding()
    {
        IsWallLanding = false;
        
        
        if (!IsAgainstWall || groundDetector == null || inputHandler == null)
        {
            return;
        }

        if (groundDetector.IsGrounded)
            return;

        Vector3 inputDir = inputHandler.MovementDirection;
        Vector3 horizontalInput = new Vector3(inputDir.x, 0f, inputDir.z);

        // 벽의 반대 방향을 입력 중인지 확인 (ex: 왼쪽 벽이면 왼쪽 입력)
        float dot = Vector3.Dot(horizontalInput.normalized, -WallNormal.normalized);
        
        //Debug.Log($"WallLanding 체크 - Dot: {dot:F2}, Input: {horizontalInput}, WallNormal: {WallNormal}");

        if (dot > 0.6f) // 0.6 이상이면 거의 정면
        {
            IsWallLanding = true;
            AnimationUtil.SetBool(animator, ParamHash.BIsWallCling, true);
            AnimationUtil.SetBool(animator, ParamHash.BIsWallJump, false);
            
        }
    }
    public void RegisterWallJump()
    {
        lastWallJumpTime = Time.time;
    }
    private void OnDrawGizmosSelected()
    {
        Vector3 boxCenter = transform.position + wallCheckOffset + transform.forward * (wallCheckDistance * 0.5f);
        Gizmos.color = Color.magenta;
        Gizmos.matrix = Matrix4x4.TRS(boxCenter, transform.rotation, Vector3.one);
        Gizmos.DrawWireCube(Vector3.zero, boxSize);
        Gizmos.matrix = Matrix4x4.identity;
    }
}
