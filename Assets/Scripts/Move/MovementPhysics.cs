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
        //HandleRotation();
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
        HandleRotationAndAnimation();
    }

    private void LateUpdate()
    {
        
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
    
        if (groundDetector.IsGrounded && !dashSystem.IsDashing)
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

    
    private void HandleRotationAndAnimation()
    {
        // 1. 애니메이션 업데이트를 생략해야 하는 최우선 조건들을 먼저 체크합니다.
        if (animator == null || IsSpline || wallDetector.IsWallLanding)
        {
            return;
        }

        // 2. 여러 번 사용될 입력 값을 한 번만 가져와 변수에 저장합니다. (효율성)
        Vector3 moveDirection = inputHandler.MovementDirection;

        // 3. 캐릭터가 바라봐야 할 최종 방향(directionToFace)을 결정합니다.
        Vector3 directionToFace;
        if (dashSystem != null && dashSystem.IsDashing)
        {
            // 대시 중일 때는 대시 방향을 최우선으로 바라봅니다.
            directionToFace = dashSystem.GetEffectiveDirection();
        }
        else
        {
            // 그 외에는 플레이어의 입력 방향을 따릅니다.
            directionToFace = moveDirection;
        }

        // 4. 회전 처리: 공격 중이 아니고, 이동 입력이 있을 때만 회전합니다.
        if (!(attackSystem != null && attackSystem.IsAttacking) && directionToFace.magnitude > 0.1f)
        {
             transform.rotation = Quaternion.LookRotation(directionToFace);
        }
      
        // 5. 애니메이션 파라미터 업데이트
        bool isMoving = moveDirection.magnitude > 0.1f;
        AnimationUtil.SetBool(animator, ParamHash.BIsRun, isMoving);

        // 6. 좌우 방향 상태(IsRight) 및 관련 애니메이션 업데이트: 공격 중이 아닐 때만 처리합니다.
        if (!(attackSystem != null && attackSystem.IsAttacking))
        {
            if (IsRight && moveDirection.x < 0) // 오른쪽 보다가 왼쪽 입력
            {
                IsRight = false;
            }
            else if (!IsRight && moveDirection.x > 0) // 왼쪽 보다가 오른쪽 입력
            {
                IsRight = true;
            }
        
            // 최종적으로 결정된 IsRight 상태에 따라 애니메이터 파라미터를 한 번만 설정합니다.
            AnimationUtil.SetFloat(animator, ParamHash.BLeftTrue, IsRight ? 0 : 1);
        }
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