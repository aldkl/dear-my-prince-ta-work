using UnityEngine;

public class WallDetector : MonoBehaviour
{
    #region 벽 감지 설정 (Inspector)
    [Header("Wall Detection Settings")]
    [Tooltip("벽을 감지할 최대 거리입니다.")]
    [SerializeField] internal float wallCheckDistance = 0.5f;
    
    [Tooltip("캐릭터 위치로부터 벽 감지 박스의 중심점까지의 오프셋입니다.")]
    [SerializeField] private Vector3 wallCheckOffset;
    
    [Tooltip("벽을 감지하는 데 사용할 박스(Box)의 크기입니다.")]
    [SerializeField] private Vector3 boxSize = new Vector3(0.5f, 1f, 0.1f);
    
    [Tooltip("벽으로 인식할 오브젝트의 레이어입니다.")]
    [SerializeField] private LayerMask wallLayer;
    
    [Tooltip("벽 점프 후, 다시 벽을 감지하기까지의 최소 시간(쿨다운)입니다. 연속적인 벽 점프를 방지합니다.")]
    [SerializeField] private float wallDetectionCooldown = 0.25f;
    #endregion

    private GroundDetector groundDetector;
    private MovementInputHandler inputHandler;
    public MovementPhysics movementPhysics;
    private Animator animator;
    private JumpSystem jumpSystem;
    private AirMovementController airMovementController;
    private Rigidbody rb;
    private float lastWallJumpTime = -999f;
    public Vector2 overrideInputDir;
    public bool IsAgainstWall { get; private set; }
    public Vector3 WallNormal { get; private set; }
    public bool IsWallLanding { get; set; }
    internal float iswallCheckReverse;
    
    public delegate void WallStateChangedHandler(bool isAgainstWall, Vector3 wallNormal);
    public event WallStateChangedHandler OnWallStateChanged;

    private void Awake()
    {
        groundDetector = GetComponent<GroundDetector>();
        inputHandler = GetComponent<MovementInputHandler>();
        animator = GetComponentInChildren<Animator>();
        jumpSystem = GetComponentInChildren<JumpSystem>();
        movementPhysics = GetComponent<MovementPhysics>();
        airMovementController = GetComponent<AirMovementController>();
        rb = GetComponent<Rigidbody>();
        overrideInputDir = new Vector2();
        iswallCheckReverse = 1;
    }
    private void Update()
    {
        CheckWall();
        CheckWallLanding();
    }

    private void CheckWall()
    {
        bool wasAgainstWall = IsAgainstWall;


        
        Vector3 boxCenter = transform.position + wallCheckOffset + transform.forward * (wallCheckDistance * 0.5f * iswallCheckReverse);
        Collider[] hits = Physics.OverlapBox(boxCenter, boxSize * 0.5f, transform.rotation, wallLayer);

        IsAgainstWall = false;
        WallNormal = Vector3.zero;

        foreach (var hit in hits)
        {
            if (hit.GetComponent<WallSurface>() != null)
            {
                   Debug.unityLogger.Log("벽 체크 완료");
                IsAgainstWall = true;

                if (Physics.Raycast(transform.position + wallCheckOffset, transform.forward, out RaycastHit rayHit, wallCheckDistance * iswallCheckReverse, wallLayer))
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
        
        
        
        if (rb.linearVelocity.y > 0.3f) return;
        

        Vector3 inputDir = inputHandler.MovementDirection;
        if (overrideInputDir != Vector2.zero)
        {
            inputDir = overrideInputDir;
        }
        float inputX = inputDir.x;
        iswallCheckReverse = 1;
        
        // 캐릭터가 보고 있는 방향 기준으로 벽 방향 계산
        // IsRight == true → 벽은 왼쪽, 기대 입력은 inputX < 0
        // IsRight == false → 벽은 오른쪽, 기대 입력은 inputX > 0

        bool pressingTowardWall = (!movementPhysics.IsRight && inputX < -0.1f) || (movementPhysics.IsRight && inputX > 0.1f);
        bool pressingSameAsFacing = (movementPhysics.IsRight && inputX > 0.1f) || (!movementPhysics.IsRight && inputX < -0.1f);

        if (pressingTowardWall || overrideInputDir != Vector2.zero)
        {
            if (!IsWallLanding)
            {
                IsWallLanding = true;
                jumpSystem.IsJumping = false;
                //
                // // 이동 방향 가져오기
                // Vector3 direction;
                // direction = !movementPhysics.IsRight ? Vector3.left : Vector3.right;
                
                overrideInputDir = Vector2.zero;
                airMovementController.ReSlidingReset();
                
                // AnimationUtil.SetFloat(animator, ParamHash.BLeftTrue, movementPhysics.IsRight ? 0 : 1);
                AnimationUtil.SetBool(animator, ParamHash.BIsWallCling, true);
                AnimationUtil.SetBool(animator, ParamHash.BIsWallJump, false);
                AnimationUtil.SetBool(animator, ParamHash.BJumpLanding, false);
                AnimationUtil.SetBool(animator, ParamHash.BJumpUp, false);
                AnimationUtil.SetBool(animator, ParamHash.BJumpDown, false);
                AnimationUtil.SetBool(animator, ParamHash.BIsRun, false);
            }
        }
    }
    public void SetTemporaryInput(Vector2 dir)
    {
        if (dir.x < 0)
        {
            iswallCheckReverse = -1;
        }
        else
        {
            iswallCheckReverse = -1;
        }
        overrideInputDir = dir;
    }
    

    public void RegisterWallJump()
    {
        lastWallJumpTime = Time.time;
    }
    private void OnDrawGizmosSelected()
    {
        Vector3 boxCenter = transform.position + wallCheckOffset + transform.forward * (wallCheckDistance * 0.5f * iswallCheckReverse);
        Gizmos.color = Color.magenta;
        Gizmos.matrix = Matrix4x4.TRS(boxCenter, transform.rotation, Vector3.one);
        Gizmos.DrawWireCube(Vector3.zero, boxSize);
        Gizmos.matrix = Matrix4x4.identity;
    }
}
