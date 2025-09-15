using System;
using UnityEngine;

public class MovementPhysics : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 5f;

    private bool isSpline;

    public bool IsSpline
    {
        get
        {
            return isSpline;
        }
        
        set
        {
            if (value == true)
            {
                groundDetector.enabled = false;
            }
            else
            {
                groundDetector.enabled = true;
            }
            
            isSpline = value;
        }
    }

    public bool IsRight = true;
    // 참조
    private Rigidbody rb;
    private Animator animator;
    private MovementInputHandler inputHandler;
    private GroundDetector groundDetector;
    private AirMovementController airMovementController;
    private JumpSystem jumpSystem;
    private DashSystem dashSystem;  // 대시 시스템 참조 추가
    private AttackSystem attackSystem;  // 어택 시스템 참조 추가
    private WallDetector wallDetector; // 벽 감지기 참조 추가
    private RuntimeAnimationController m_Controller;


    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        animator = GetComponentInChildren<Animator>(); // 자식에서 첫 번째 Animator 컴포넌트 가져오기
        inputHandler = GetComponent<MovementInputHandler>();
        groundDetector = GetComponent<GroundDetector>();
        jumpSystem = GetComponent<JumpSystem>();
        airMovementController = GetComponent<AirMovementController>();
        dashSystem = GetComponent<DashSystem>();  // 대시 시스템 컴포넌트 가져오기
        attackSystem = GetComponent<AttackSystem>();  // 어택 시스템 컴포넌트 가져오기
        wallDetector = GetComponent<WallDetector>();
           
        // 컴포넌트가 없다면 경고 로그 출력
        if (inputHandler == null) Debug.LogWarning("MovementInputHandler 컴포넌트가 없습니다.");
        if (rb == null) Debug.LogWarning("Rigidbody 컴포넌트가 없습니다.");
        if (groundDetector == null) Debug.LogWarning("GroundDetector 컴포넌트가 없습니다.");
        if (jumpSystem == null) Debug.LogWarning("JumpSystem 컴포넌트가 없습니다.");
        if (airMovementController == null) Debug.LogWarning("AirMovementController 컴포넌트가 없습니다.");
        if (dashSystem == null) Debug.LogWarning("DashSystem 컴포넌트가 없습니다.");
        if (attackSystem == null) Debug.LogWarning("AttackSystem 컴포넌트가 없습니다.");
        if (wallDetector == null) Debug.LogWarning("WallDetector 컴포넌트가 없습니다.");
        
    }

    public void SetData(CharacterData data)
    {
        moveSpeed = data.Char_MoveSpeed;
    }
    public void ResetMovement()
    {
        rb.linearVelocity = new Vector3(0, rb.linearVelocity.y, 0);
    }

    private void OnEnable()
    {
        // 이벤트 구독
        if (jumpSystem != null)
        {
            jumpSystem.OnJump += HandleJumpEvent;
            jumpSystem.OnLand += HandleLandEvent;
        }
        
        if (groundDetector != null)
        {
            groundDetector.OnGroundStateChanged += HandleGroundStateChanged;
        }
        if (wallDetector != null)
        {
            wallDetector.OnWallStateChanged += HandleWallStateChanged;
        }
    }
    
    private async void OnDisable()
    {
        // 이벤트 구독 해제
        if (jumpSystem != null)
        {
            jumpSystem.OnJump -= HandleJumpEvent;
            jumpSystem.OnLand -= HandleLandEvent;
        }
        
        if (groundDetector != null)
        {
            groundDetector.OnGroundStateChanged -= HandleGroundStateChanged;
        }
        if (wallDetector != null)
        {
            wallDetector.OnWallStateChanged -= HandleWallStateChanged;
        }
    }
    
    private void FixedUpdate()
    {
        if(attackSystem != null && (attackSystem.IsAttacking))
        {
            attackSystem.EndAttack();
        }
        else if(IsSpline)
        {
            
        }
        else
        {
            if (AnimationControlSystem.Instance != null)
                m_Controller = (RuntimeAnimationController)AnimationControlSystem.Instance;
            if (m_Controller.GetRuntimeAnimationState(gameObject).IsAppliedMotionData)
                return;
            // 일반 이동 처리
            HandleMovement();
        }

        // 회전 처리
        HandleRotation();
    }
    
    private void Update()
    {
        // 점프 입력 처리
        //StateTriggerList.Instance.SetUsedAllJumpCount(jumpSystem.currentJumpCount >= 2);



        if (inputHandler.JumpRequested && groundDetector.IsPlatform && inputHandler.FloatInputY < 0 && !IsSpline)
        {//아래 점프
            jumpSystem.TryUnderJump();
        }
        else if (inputHandler.JumpRequested && !IsSpline)
        {
            if (jumpSystem.TryWallJump()) return;  // 벽 점프 성공 시 리턴
            jumpSystem.TryJump();
        }
        // 대시 입력은 DashSystem에서 처리
        
        
        
        // 애니메이터 파라미터 업데이트
        UpdatePlayerPhysicsState();
    }
    
    private void HandleMovement()
    {
        // 입력 방향 가져오기
        Vector3 inputDirection = inputHandler.MovementDirection;
    
        // 벽에 부딪혔을 때 해당 방향으로의 이동 제한
        if (wallDetector != null && wallDetector.IsAgainstWall)
        {
            // 벽의 법선 방향과 이동 방향의 내적 계산
            float dotProduct = Vector3.Dot(inputDirection, -wallDetector.WallNormal);
        
            if (dotProduct > 0)
            {
                // 벽을 향해 이동하려고 하는 경우, 벽과 평행한 방향으로만 이동 허용
                Vector3 wallParallel = inputDirection - Vector3.Project(inputDirection, -wallDetector.WallNormal);
                inputDirection = wallParallel.normalized * inputDirection.magnitude;
            }
        }
    
        if (groundDetector.IsGrounded)
        {
            // 지상에서는 즉시 원하는 속도로 이동
            Vector3 newVelocity = inputDirection * moveSpeed;
            newVelocity.y = rb.linearVelocity.y; // Y축 속도 유지
            rb.linearVelocity = newVelocity;
        }
        else
        {
            // 공중에서는 특수 이동 컨트롤러 사용
            airMovementController.ProcessAirMovement(inputDirection, moveSpeed);
        }
    }
    
    private void HandleRotation()
    {
        
        // 공격 중에는 방향 회전을 허용하지 않음
        if (attackSystem != null && attackSystem.IsAttacking)
        {
            // 공격 중에는 회전하지 않고 리턴
            return;
        }
        
        // 이동 방향 가져오기
        Vector3 direction;
        
        if (dashSystem != null && (dashSystem.IsDashing))
        {
            // 대시 중이면 대시 시스템에서 방향 가져오기
            direction = dashSystem.GetEffectiveDirection();
        }
        else
        {
            direction = inputHandler.MovementDirection;
            /*if (airMovementController !=null && airMovementController.isWallJumping)
            {
                // 캐릭터가 보고 있는 방향 기준으로 반대로
                direction = IsRight ? Vector3.left : Vector3.right;
            }*/
        }
        
        if (direction.magnitude > 0.1f)
        {
            transform.rotation = Quaternion.LookRotation(direction);
            // if (groundDetector.IsGrounded) //공중에서도 바로 움직이게 수정함. 기존코드 주석처리
            // {
            //     // 지상에서는 즉시 회전
            //     transform.rotation = Quaternion.LookRotation(direction);
            // }
            // else
            // {
            //     // 공중에서는 부드러운 회전
            //     airMovementController.ProcessAirRotation(direction, transform);
            // }
        }
    }
    
    // 애니메이터 파라미터 업데이트
    private void UpdatePlayerPhysicsState()
    {
        if (animator == null || IsSpline || wallDetector.IsWallLanding)
        {
            Debug.LogWarning("ASCAASc");
            return;
        }
        
        // 기본 상태 업데이트
        
        // 이동 상태 업데이트
        bool isMoving = inputHandler.MovementDirection.magnitude > 0.1f;
        bool isDashingOrDecelerating = (dashSystem != null) && (dashSystem.IsDashing);

        if (!attackSystem.IsAttacking)
        {
            if (IsRight && inputHandler.MovementDirection.x < 0)
            {
                IsRight = false;
                AnimationUtil.SetFloat(animator, ParamHash.BLeftTrue, IsRight ? 0 : 1);
            }
            else if (!IsRight && inputHandler.MovementDirection.x > 0)
            {
                IsRight = true;
                AnimationUtil.SetFloat(animator, ParamHash.BLeftTrue, IsRight ? 0 : 1);
            }
        }

        
        AnimationUtil.SetBool(animator, ParamHash.BIsRun, isMoving);
        
        // 달리기와 대시 상태 업데이트
        //StateTriggerList.Instance.SetRunning(isMoving && groundDetector.IsGrounded && !isDashingOrDecelerating);
        // 대시 상태는 DashSystem에서 관리
    }
    
    // 점프 이벤트 처리
    private void HandleJumpEvent(int jumpCount)
    {
        // 대시 중 점프 시 대시 취소 (선택 사항)
        if (dashSystem != null)
        {
            dashSystem.CancelDash();
        }
        // 어택 중 점프 시 어택 취소
        if (attackSystem != null)
        {
            attackSystem.CancelAttack();
        }
        // 공중에서 점프 시 수평 속도 보존
        if (jumpCount > 1)
        {
            airMovementController.PreserveHorizontalVelocityForJump();
        }
    }
    
    // 착지 이벤트 처리
    private void HandleLandEvent(int previousJumpCount)
    {
        airMovementController.ResetAirMovementState();
        //StateTriggerList.Instance.SetJumping(false);
    }
    
    // 지면 상태 변경 이벤트 처리
    private void HandleGroundStateChanged(bool isGrounded)
    {
        if (isGrounded && !dashSystem.CanAirDash)
        {
            dashSystem.AirDashOn();
        }

        if (IsSpline && isGrounded)
        {
            IsSpline = false;
        }
        // 지면 상태 변경 시 추가 처리 (필요시)
    }
    private void HandleWallStateChanged(bool isAgainstWall, Vector3 wallNormal)
    {
        // 필요시 벽에 부딪혔을 때 추가 처리
        if (isAgainstWall)
        {
            // 벽과 충돌 시 반대 방향으로 살짝 밀어내기
            rb.AddForce(wallNormal * 0.5f, ForceMode.Impulse);
        }
    }
}