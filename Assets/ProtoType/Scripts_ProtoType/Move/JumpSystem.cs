using Cysharp.Threading.Tasks;
using UnityEngine;
using LogSystem;

// 점프 시스템 전용 클래스
public class JumpSystem : MonoBehaviour
{
    [Header("Jump Settings")]
    [SerializeField] private float jumpForce = 5f;
    [SerializeField] private int maxJumpCount = 2;
    [SerializeField] private float jumpCooldown = 0.3f;
    
    // 참조
    private Rigidbody rb;
    private GroundDetector groundDetector;
    private Animator animator;
    private CapsuleCollider capsuleCollider;
    private MovementPhysics movementPhysics;
    private DashSystem dashSystem;
    
    // 상태
    internal int currentJumpCount = 0;
    private float lastJumpTime = -1f;
    bool IsJumping = false;
    
    // 이벤트 - 외부에서 점프 애니메이션 트리거 등을 위해 사용 가능
    public delegate void JumpEventHandler(int jumpCount);
    public event JumpEventHandler OnJump;
    public event JumpEventHandler OnLand;
    
    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        animator = GetComponentInChildren<Animator>(); // 자식에서 첫 번째 Animator 컴포넌트 가져오기
        groundDetector = GetComponent<GroundDetector>();
        capsuleCollider = GetComponent<CapsuleCollider>();
        movementPhysics = GetComponent<MovementPhysics>();
        dashSystem = GetComponent<DashSystem>();
    }
    
    
    private void Update()
    {
        UpdateJumpAnimationState();
    }
    
    private void UpdateJumpAnimationState()
    {
        if (rb != null)
        {
            float verticalVelocity = rb.linearVelocity.y;
        
            // 점프 중이거나 공중에 있을 때 상태 업데이트
            if (IsJumping || !groundDetector.IsGrounded)
            {
                if (!movementPhysics.IsSpline)
                {
                    if (verticalVelocity > 0.1f)
                    {
                        SetJumpState(JumpState.Up);
                    }
                    else if (verticalVelocity < -0.1f)
                    {
                        SetJumpState(JumpState.Down);
                    }
                }
            }
            else
            {
                AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
                if (stateInfo.IsName("JumpReady") && stateInfo.normalizedTime >= 0.9f)
                {   //TODO: Jump를 뛰기 전에도. 즉 JumpReady상태여도 점프를 했다고 판단하게 해야할듯
                    PerformJump();
                    IsJumping = true;
                }
            }

            if (!groundDetector.IsGrounded && animator.GetBool("bJumpLanding"))//점프 한 상태라고 잘못 되어있음.
            {
                Debug.Log("JumpLanding");
                animator.SetBool("bJumpLanding", false);
                animator.SetBool("bIsGrounded", true);
                IsJumping = false;
            }
        }
    }
    
    private enum JumpState
    {
        Ready,
        Up,
        Down,
        Landing
    }
    private void SetJumpState(JumpState state)
    {
        animator.SetBool("bJumpUp", state == JumpState.Up);
        animator.SetBool("bJumpDown", state == JumpState.Down);
        animator.SetBool("bJumpLanding", state == JumpState.Landing);
    }

    
    private void OnEnable()
    {
        if (groundDetector != null)
        {
            groundDetector.OnGroundStateChanged += HandleGroundStateChanged;
        }
    }
    
    private void OnDisable()
    {
        if (groundDetector != null)
        {
            groundDetector.OnGroundStateChanged -= HandleGroundStateChanged;
        }
    }
    
    // 지면 상태 변경 이벤트 핸들러
    private void HandleGroundStateChanged(bool isGrounded)
    {
        if (isGrounded)
        {
            // 착지 시 점프 카운트 초기화
            int previousJumpCount = currentJumpCount;
            ResetJumpCount();
            
            SetJumpState(JumpState.Landing);
            animator.SetBool("bIsGrounded", true);
            //StateTriggerList.Instance.SetUsedAllJumpCount(false);
            IsJumping = false;
            // 착지 이벤트 발생 (이전 점프 카운트 정보 전달)
            OnLand?.Invoke(previousJumpCount);
        }
        else
        {
            animator.SetBool("bIsGrounded", false);
            if (!IsJumping)
            {
                currentJumpCount++;//점프 없이 내려갈때 2중 점프 방지 코드
            }
        }
    }
    
    // 점프 요청 처리
    public bool TryJump()
    {
        var cooldownPassed = IsCoolDownPassed();
        bool canFirstJump = groundDetector.IsGrounded && currentJumpCount < maxJumpCount && cooldownPassed;
        bool canDoubleJump = !groundDetector.IsGrounded && currentJumpCount < maxJumpCount && cooldownPassed;
    
        if (canFirstJump || canDoubleJump)
        {
            // 첫 번째 점프 또는 두 번째 점프 모두 처리
            lastJumpTime = Time.time;
            currentJumpCount++;
        
            // 이벤트 발생
            OnJump?.Invoke(currentJumpCount);
        
            string jumpType = currentJumpCount == 1 ? "첫 번째" : "두 번째";
            DevLog.Log($"플레이어 {jumpType} 점프!");
        
            // 즉시 점프 상태로 설정 (두 번째 점프의 경우)
            if (canDoubleJump)
            {
                animator.SetTrigger("tSJump");
                PerformJump(); // 두 번째 점프는 준비 애니메이션 없이 즉시 실행
            }
            else
            {
                
                animator.SetTrigger("tFJump");
            }

            return true;
        }
    
        return false;
    }

    public bool TryUnderJump()
    {      
        
        Vector3 raycasterPos = transform.position + Vector3.up * 0.1f;
        RaycastHit hit;
        if (Physics.Raycast(raycasterPos, Vector3.down, out hit, 0.3f, groundDetector.PlatformLayer))
        {
            // OneWayPlatform 컴포넌트 찾기
            OneWayPlatform platform = hit.collider.GetComponent<OneWayPlatform>();
            if (platform != null)
            {
                // 플랫폼 무시 설정
                platform.IgnorePlatformCollision(capsuleCollider);
                
                //// 아래로 살짝 힘을 가해 플랫폼을 통과하게 함
                rb.AddForce(Vector3.down * 1.5f, ForceMode.Impulse);
                //
                //// 애니메이션 설정
                //animator.SetBool("bIsGrounded", false);
                return true;
            }
        }
        return false;
    }
    

    public bool IsCoolDownPassed()
    {
        bool cooldownPassed = Time.time - lastJumpTime >= jumpCooldown;
        return cooldownPassed;
    }

    // 실제 점프 물리 처리
    private void PerformJump()
    {
        if (currentJumpCount > 0)
        {
            // 이단 점프 시 상승 속도 초기화
            Vector3 velocity = rb.linearVelocity;
            velocity.y = 0;
            rb.linearVelocity = velocity;
        }
        
        // 점프 힘 적용
        rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
    }
    
    // 점프 카운트 초기화
    public void ResetJumpCount()
    {
        if (currentJumpCount > 0)
        {
            currentJumpCount = 0;
            DevLog.Log("점프 카운트 초기화");
        }
    }
    
    // 현재 점프 상태 확인용 프로퍼티들
    public int CurrentJumpCount => currentJumpCount;
    public bool CanJump => groundDetector.IsGrounded || currentJumpCount < maxJumpCount;
    public float LastJumpTime => lastJumpTime;
}