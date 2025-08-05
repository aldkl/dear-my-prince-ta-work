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
    public MovementPhysics movementPhysics;
    private Animator animator;
    private JumpSystem jumpSystem;
    private Rigidbody rb;
    private float lastWallJumpTime = -999f;
    public bool IsAgainstWall { get; private set; }
    public Vector3 WallNormal { get; private set; }
    public bool IsWallLanding { get; set; }

    public delegate void WallStateChangedHandler(bool isAgainstWall, Vector3 wallNormal);
    public event WallStateChangedHandler OnWallStateChanged;

    private void Awake()
    {
        groundDetector = GetComponent<GroundDetector>();
        inputHandler = GetComponent<MovementInputHandler>();
        animator = GetComponentInChildren<Animator>();
        jumpSystem = GetComponentInChildren<JumpSystem>();
        movementPhysics = GetComponent<MovementPhysics>();
        rb = GetComponent<Rigidbody>();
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
        if (!IsAgainstWall || groundDetector == null || inputHandler == null)
            return;

        if (groundDetector.IsGrounded)
            return;
        
        float verticalVelocity = rb.linearVelocity.y;

        if (verticalVelocity > 0.1f)
        { 
            return;
        }

        Vector3 inputDir = inputHandler.MovementDirection;
        float inputX = inputDir.x;

        // 캐릭터가 보고 있는 방향 기준으로 벽 방향 계산
        // IsRight == true → 벽은 왼쪽, 기대 입력은 inputX < 0
        // IsRight == false → 벽은 오른쪽, 기대 입력은 inputX > 0

        bool pressingTowardWall = (!movementPhysics.IsRight && inputX < -0.1f) || (movementPhysics.IsRight && inputX > 0.1f);
        bool pressingSameAsFacing = (movementPhysics.IsRight && inputX > 0.1f) || (!movementPhysics.IsRight && inputX < -0.1f);

        if (pressingTowardWall)
        {
            if (!IsWallLanding)
            {
                IsWallLanding = true;
                jumpSystem.IsJumping = false;

                AnimationUtil.SetBool(animator, ParamHash.BIsWallCling, true);
                AnimationUtil.SetBool(animator, ParamHash.BIsWallJump, false);
                AnimationUtil.SetBool(animator, ParamHash.BJumpLanding, false);
                AnimationUtil.SetBool(animator, ParamHash.BJumpUp, false);
                AnimationUtil.SetBool(animator, ParamHash.BJumpDown, false);
                AnimationUtil.SetBool(animator, ParamHash.BIsRun, false);
            }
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
