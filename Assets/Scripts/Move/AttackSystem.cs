using UnityEngine;
using System.Collections;
using System;
using System.Collections.Generic;
using AnimationEventSystem;
using Cysharp.Threading.Tasks;

public class AttackSystem : MonoBehaviour
{
    List<int> normalAttackDmg = new List<int>(); // 공격 데미지
    List<int> normalAttackStunDmg = new List<int>(); // 공격 스턴 데미지

    [SerializeField] private int maxComboCount = 3; // 최대 콤보 횟수

    [Header("Jump Attack Settings")] [SerializeField]
    private int jumpAttackDamage = 15; // 점프 공격 데미지

    [SerializeField] private float jumpAttackCooldown = 1.0f; // 점프 공격 쿨다운

    [Header("Dash Attack Settings")] [SerializeField]
    private int dashAttackDamage = 12; // 대시 공격 데미지

    [SerializeField] private float dashAttackCooldown = 1.2f; // 대시 공격 쿨다운
    [SerializeField] private float dashAttackForce = 10f; // 대시 공격 속도
    [SerializeField] private float dashAttackDuration = 0.5f; // 대시 공격 지속 시간

    // 공격 상태 변수
    private bool isAttacking = false;
    private bool canAttack = true;
    private Vector3 attackDirection;
    private float lastAttackTime;
    public int currentComboCount = 0;
    private bool isComboRequested = false;
    private bool isCanCombo = false;

    // 점프 공격 변수
    private bool isJumpAttacking = false;
    private bool canJumpAttack = true;
    private float lastJumpAttackTime = 0f;
    private int lastJumpAttackType = 0; // 마지막으로 사용한 점프 공격 유형 (애니메이션 선택용)

    // 대시 공격 변수
    private bool isDashAttacking = false;
    private bool canDashAttack = true;
    private float lastDashAttackTime = 0f;

    // 참조
    private Rigidbody rb;
    private MovementInputHandler inputHandler;
    private Animator animator;
    private GroundDetector groundDetector;
    private JumpSystem jumpSystem;
    private DashSystem dashSystem;
    private AttackSystemArea attackManager;
    private MovementPhysics movementPhysics;

    // 이벤트
    public event Action OnAttackStart;
    public event Action OnAttackEnd;
    public event Action OnJumpAttackStart;
    public event Action OnJumpAttackEnd;
    public event Action OnDashAttackStart;
    public event Action OnDashAttackEnd;

    // 프로퍼티
    private Func<int> GetHp { get; set; }
    public bool IsAttacking => isAttacking || isJumpAttacking;
    public bool CanAttack => canAttack && !isJumpAttacking && !isDashAttacking;
    public bool CanJumpAttack => canJumpAttack && !isAttacking && !isDashAttacking;
    public bool CanDashAttack => canDashAttack && !isAttacking && !isJumpAttacking;
    public Vector3 AttackDirection => attackDirection;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        animator = GetComponentInChildren<Animator>(); // 자식에서 첫 번째 Animator 컴포넌트 가져오기
        inputHandler = GetComponent<MovementInputHandler>();
        groundDetector = GetComponent<GroundDetector>();
        jumpSystem = GetComponent<JumpSystem>();
        dashSystem = GetComponent<DashSystem>();
        movementPhysics = GetComponent<MovementPhysics>();

        // 애니메이터가 있는 자식 오브젝트에서 PlayerAttackManager 찾기
        if (animator != null)
        {
            attackManager = animator.gameObject.GetComponent<AttackSystemArea>();
            if (attackManager == null)
            {
                Debug.LogWarning("Animator 오브젝트에 PlayerAttackManager가 없습니다.");
            }
            else
            {
                // 몬스터 충돌 이벤트 연결
                attackManager.OnMonsterHit += OnMonsterHit;
            }
        }

        // 필수 컴포넌트 확인
        ValidateComponents();
    }

    [AnimationBoolEvent("PlayerController_IsAttacking")]
    public void OnAttack()
    {
        switch (currentComboCount)
        {
            case 0:
                
                break;
            case 1:
                
                break;
            case 2:
                
                break;
            case 3:
                
                break;

            
        }
        
    }
    public void SetData(CharacterData data, Func<int> callback)
    {
        normalAttackDmg.Add(data.Char_Atk1);
        normalAttackDmg.Add(data.Char_Atk2);
        normalAttackDmg.Add(data.Char_Atk3);
        normalAttackDmg.Add(data.Char_Atk4);
        normalAttackStunDmg.Add(data.Char_StunAtk1);
        normalAttackStunDmg.Add(data.Char_StunAtk2);
        normalAttackStunDmg.Add(data.Char_StunAtk3);
        normalAttackStunDmg.Add(data.Char_StunAtk4);
        GetHp = callback;
    }


    private void ValidateComponents()
    {
        if (rb == null) Debug.LogWarning("Rigidbody 컴포넌트가 없습니다.");
        if (animator == null) Debug.LogWarning("Animator 컴포넌트가 없습니다.");
        if (inputHandler == null) Debug.LogWarning("MovementInputHandler 컴포넌트가 없습니다.");
        if (groundDetector == null) Debug.LogWarning("GroundDetector 컴포넌트가 없습니다.");
        if (jumpSystem == null) Debug.LogWarning("JumpSystem 컴포넌트가 없습니다.");
        if (dashSystem == null) Debug.LogWarning("DashSystem 컴포넌트가 없습니다.");
        if (attackManager == null) Debug.LogWarning("PlayerAttackManager를 찾을 수 없습니다.");
        if (movementPhysics == null) Debug.LogWarning("movementPhysics 찾을 수 없습니다.");
    }

    private void Update()
    {
        // 일반 공격 입력 처리
        if (inputHandler.AttackRequested)
        {
            if (dashSystem.IsDashing || movementPhysics.IsSpline)
            {
                return;
            }
            // 현재 공격 중이고 콤보 가능 시간 내에 있다면
            if (isAttacking && isCanCombo && currentComboCount < maxComboCount)
            {
                isComboRequested = true;
                isCanCombo = false;
            }
            // 새로운 공격 시작 조건
            else if (canAttack && !isAttacking && groundDetector.IsGrounded)
            {
                StartAttack();
            }
            // 공중에서 공격 요청 시 점프 공격 수행
            else if (canJumpAttack && !groundDetector.IsGrounded && jumpSystem.CurrentJumpCount > 0 && !isJumpAttacking)
            {
                //StartJumpAttack(); Todo: 나중에 다시 점프공격 애니,사운드, 이펙트 수정해야함
            }
        }

        // 쿨다운 확인
        CheckCooldowns();
    }

    private void OnDestroy()
    {
        // 이벤트 구독 해제 (메모리 누수 방지)
        if (attackManager != null)
        {
            attackManager.OnMonsterHit -= OnMonsterHit;
        }
    }

    private void CheckCooldowns()
    {
        float currentTime = Time.time;

        // 점프 공격 쿨다운 확인
        if (!canJumpAttack && currentTime - lastJumpAttackTime >= jumpAttackCooldown)
        {
            canJumpAttack = true;
        }

        // 대시 공격 쿨다운 확인
        if (!canDashAttack && currentTime - lastDashAttackTime >= dashAttackCooldown)
        {
            canDashAttack = true;
        }
    }

    private void OnMonsterHit(Collider monsterCollider)
    {
        if (monsterCollider == null) return;

        // 충돌한 몬스터의 컴포넌트 가져오기 (MonsterHealth 대신 MonsterBase 사용)
        MonsterBase targetMonster = monsterCollider.GetComponent<MonsterBase>();

        if (targetMonster == null)
        {
            return;
        }

        if (targetMonster.IsDieing)
        {
            return;
        }
        int damage = 0;
        int stunDamage = 0;

        damage = CalcDmg(damage);
        stunDamage = CalcStunDmg(damage);
        // 대상에게 데미지 적용 (MonsterBase의 TakeDamage 사용)
        //targetMonster.TakeDamage(damage);
        targetMonster.LastAttackType = LastAttackType.PlayerNormalAttack;
        var remainedHP = targetMonster.GetHealthPercentage();
        var buff1 = DecoManager.Instance.GetDeco(GeneralExecutionDecoItem.StaticItemId).Deco_BuffValue1;
        if (GeneralExecutionDecoItem.IsTriggered && remainedHP < buff1)
            damage = 999999;
        targetMonster.Hit(damage, stunDamage, transform.position);
        
        //TODO: 이거 플레이어에서 HitLag하는거로 바꿨음
        if (currentComboCount == 3)
        {
            GameConfig.Inst.TriggerHitLag(0.005f, 0.15f).Forget();
        }
        // ParticleManager.Instance.PlayParticleAsync("attack",
        //         Vector3.Lerp(transform.position + Vector3.up * 2, monsterCollider.transform.position + Vector3.back,
        //             0.8f))
        //     .Forget();
    }

    private int CalcDmg(int damage)
    {
        // 공격 유형에 따른 데미지 계산
        var safeCount = Mathf.Clamp(currentComboCount-1, 0, normalAttackDmg.Count - 1);
        if(currentComboCount <= normalAttackDmg.Count)
            damage = normalAttackDmg[safeCount];
        //Debug.LogWarning("카운트 !!! " + (currentComboCount - 1) + "데미지 !  " + damage + "시트 대미지   " + normalAttackDmg[currentComboCount - 1] + "카운트  " + normalAttackDmg.Count);
        if (isJumpAttacking)
        {
            damage = jumpAttackDamage;
        }
        else if (isDashAttacking)
        {
            damage = dashAttackDamage;
        }

        if (ImFineDecoItem.IsTriggered && GetHp.Invoke() == 100)
        {
            var value = DecoManager.Instance.GetDeco(ImFineDecoItem.StaticItemId).Deco_BuffValue1;
            damage += value;
        }
        
        return damage;
    }
    
    private int CalcStunDmg(int damage)
    {
        // 공격 유형에 따른 데미지 계산
        if(currentComboCount < normalAttackDmg.Count)
            damage = normalAttackStunDmg[currentComboCount - 1];

        // TODO:여기 다 수정하기
        if (isJumpAttacking)
        {
            damage = jumpAttackDamage;
        }
        else if (isDashAttacking)
        {
            damage = dashAttackDamage;
        }

        return damage;
    }

    // 일반 어택 시작
    private void StartAttack()
    {
        // 이동 방향 설정
        if (MouseLeftisTrue())
        {
            transform.LookAt(transform.position + Vector3.left);
            movementPhysics.IsRight = false;
            AnimationUtil.SetFloat(animator, ParamHash.BLeftTrue, 1.0f);
        }
        else
        {
            transform.LookAt(transform.position + Vector3.right);
            movementPhysics.IsRight = true;
            AnimationUtil.SetFloat(animator, ParamHash.BLeftTrue, 0.0f);
        }


        // 콤보 카운트 및 애니메이션 파라미터 설정
        currentComboCount = (currentComboCount % maxComboCount + 1);
        AnimationUtil.SetInt(animator, ParamHash.ComboCount, currentComboCount);
        
        // 콤보 카운트에 따른 공격 로그

        // 어택 상태 활성화
        isAttacking = true;
        canAttack = false;
        rb.linearVelocity = Vector3.zero;

        // 어택 상태 설정 (애니메이션 등에 사용)
        AnimationUtil.SetBool(animator, ParamHash.BIsAttack, true);

        // 이벤트 발생
        OnAttackStart?.Invoke();
    }

    // 점프 공격 시작
    private void StartJumpAttack()
    {

        // 공격 방향 설정
        if (inputHandler.MovementDirection.magnitude < 0.1f)
        {
            attackDirection = transform.forward;
        }
        else
        {
            attackDirection = inputHandler.MovementDirection.normalized;
        }

        // 점프 공격 상태 활성화
        isJumpAttacking = true;
        canJumpAttack = false;
        lastJumpAttackTime = Time.time;

        // 랜덤 점프 공격 애니메이션 선택 (1 또는 2)
        lastJumpAttackType = (lastJumpAttackType == 1) ? 2 : 1; // 번갈아가며 사용하는 방식

        // 애니메이션 파라미터 설정
        AnimationUtil.SetBool(animator, ParamHash.BIsJumpAttack, true);
        AnimationUtil.SetInt(animator, ParamHash.JumpAttackType, lastJumpAttackType);
        
        // 수직/수평 속도를 0으로 설정
        rb.linearVelocity = Vector3.zero;


        // 이벤트 발생
        OnJumpAttackStart?.Invoke();
    }

    // 대시 공격 시작
    private void StartDashAttack()
    {

        // 대시 중단 요청 (대시 공격 가능 상태로 전환)
        dashSystem.CancelDash();

        // 대시 공격 실행 알림
        dashSystem.OnDashAttackExecuted();

        // 공격 방향 설정 (대시 방향으로)
        attackDirection = dashSystem.DashDirection;

        // 대시 공격 상태 활성화
        isDashAttacking = true;
        canDashAttack = false;
        lastDashAttackTime = Time.time;

        // 애니메이션 파라미터 설정
        AnimationUtil.SetBool(animator, ParamHash.BIsDashAttack, true);

        // 대시 공격 코루틴 시작
        StartCoroutine(DashAttackRoutine());

        // 이벤트 발생
        OnDashAttackStart?.Invoke();
    }

    private bool MouseLeftisTrue()
    {
        Vector3 mousePosition = Input.mousePosition;
        float screenCenterX = Camera.main.WorldToScreenPoint(transform.position).x; //Screen.width / 2f;
        //Camera.main.WorldToScreenPoint(transform.position).x / 2f;
        // 마우스 위치가 화면 중앙보다 왼쪽인지 오른쪽인지 확인
        if (mousePosition.x < screenCenterX)
        {
            return true;
        }

        return false;
    }

    // 대시 공격 코루틴
    private IEnumerator DashAttackRoutine()
    {
        // 대시 공격 속도 적용
        rb.linearVelocity = attackDirection * dashAttackForce;

        // 대시 공격 지속
        yield return new WaitForSeconds(dashAttackDuration);

        // 속도 감소
        rb.linearVelocity = rb.linearVelocity * 0.5f;
    }

    // 점프 공격 종료
    private void EndJumpAttack()
    {
        if (isJumpAttacking)
        {
            isJumpAttacking = false;
            AnimationUtil.SetBool(animator, ParamHash.BIsJumpAttack, false);

            // 이벤트 발생
            OnJumpAttackEnd?.Invoke();
        }
    }

    // 대시 공격 종료
    private void EndDashAttack()
    {
        if (isDashAttacking)
        {
            isDashAttacking = false;
            AnimationUtil.SetBool(animator, ParamHash.BIsDashAttack, false);

            // 이벤트 발생
            OnDashAttackEnd?.Invoke();
        }
    }

    public void EndAttack()
    {
        DoEndAttack();
        // 공격 중 이동 처리 (필요 시 구현)
    }

    // 애니메이션 이벤트 처리 함수들 - PlayerAttackManager에서 호출
    public void AniEventJumpAttackEnd()
    {
        EndJumpAttack();
    }

    public void AniEventDashAttackEnd()
    {
        EndDashAttack();
    }

    public void AniEventAttackComboStart()
    {
        isCanCombo = true;
    }

    public void AniEventAttackComboEnd()
    {
        isCanCombo = false;
    }

    public void AniEventAttackComboNext()
    {
        // 콤보 요청이 있으면 즉시 다음 공격 시작
        if (isComboRequested && currentComboCount <= maxComboCount)
        {
            StartAttack();
            isComboRequested = false;
        }
    }

    public void DoEndAttack()
    {
        AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);

        // 공격 애니메이션 상태의 이름으로 체크
        if (stateInfo.normalizedTime >= 0.95f)
        {
            CancelAttack();
        }
    }

    // 어택 강제 취소
    public void CancelAttack()
    {
        // 일반 공격 취소
        if (isAttacking)
        {
            isAttacking = false;
            AnimationUtil.SetBool(animator, ParamHash.BIsAttack, false);
            AnimationUtil.SetInt(animator, ParamHash.ComboCount, 0);
            canAttack = true;
            currentComboCount = 0;
            isComboRequested = false;
            OnAttackEnd?.Invoke();
        }

        // 점프 공격 취소
        if (isJumpAttacking)
        {
            EndJumpAttack();
        }

        // 대시 공격 취소
        if (isDashAttacking)
        {
            EndDashAttack();
        }

        // 공격 영역 비활성화
        if (attackManager != null)
        {
            attackManager.DisableAllAttackAreas();
        }

        // 모든 코루틴 중지
        StopAllCoroutines();
    }
}