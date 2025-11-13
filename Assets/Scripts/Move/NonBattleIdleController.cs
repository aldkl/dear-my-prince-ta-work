using UnityEngine;
using LogSystem;

public class NonBattleIdleController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private MovementInputHandler inputHandler;
    [SerializeField] private Animator animator;

    [Header("NB Idle Settings")]
    [Tooltip("입력이 전혀 없을 때, 이 시간(초) 이상 지나면 BIsNB를 켭니다.")]
    [SerializeField] private float idleDelay = 10f;

    [Tooltip("한 번 NB 애니가 나왔다가 꺼진 뒤, 다시 나올 수 있게 되기까지 최소 대기 시간(초)")]
    [SerializeField] private float reTriggerDelay = 5f;

    [SerializeField] private bool isDebugMode = false;

    private float inactivityTimer;   // 마지막 입력 이후 경과 시간
    private float reTriggerTimer;    // NB가 꺼진 이후 경과 시간
    private bool isNBPlaying;        // 현재 BIsNB 상태 캐시

    private void Reset()
    {
        inputHandler = GetComponent<MovementInputHandler>();
        animator = GetComponentInChildren<Animator>();
    }

    private void Awake()
    {
        if (inputHandler == null)
            inputHandler = GetComponent<MovementInputHandler>();

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        // 처음부터 쿨타임 때문에 막히지 않도록,
        // 시작 시에는 reTriggerDelay를 바로 채워둔다.
        reTriggerTimer = reTriggerDelay;
    }

    private void Update()
    {
        if (inputHandler == null || animator == null)
            return;

        // 컷신/잠금 상태 등에서는 NB 체크 안 함
        if (inputHandler.IsAnyInputLocked)
        {
            ResetStateOnLock();
            return;
        }

        bool hasInput = HasAnyPlayerInput();

        if (hasInput)
        {
            // 입력이 들어오면 타이머 초기화 + NB 꺼주기
            inactivityTimer = 0f;

            if (isNBPlaying)
            {
                SetNB(false);
                reTriggerTimer = 0f; // 이때부터 다시 "다음에 또 나올 수 있는 시간" 계산 시작
            }
        }
        else
        {
            // 입력이 전혀 없을 때만 비활성 타이머 증가
            inactivityTimer += Time.deltaTime;
        }

        // NB가 꺼져있는 동안 쿨타임 진행
        if (!isNBPlaying && reTriggerTimer < reTriggerDelay)
        {
            reTriggerTimer += Time.deltaTime;
        }

        // 조건:
        // 1) 지금 NB가 안 켜져 있고
        // 2) 충분히 오래 아무 입력도 없었고
        // 3) 이전에 NB가 나갔다면, 그 이후 쿨타임도 지났을 때
        if (!isNBPlaying &&
            inactivityTimer >= idleDelay &&
            reTriggerTimer >= reTriggerDelay)
        {
            SetNB(true);
        }
    }

    /// <summary>
    /// MovementInputHandler에서 정리된 입력값들을 기반으로
    /// "플레이어가 뭔가 조작 중인지" 판정
    /// </summary>
    private bool HasAnyPlayerInput()
    {
        // 이동축
        if (inputHandler.MovementDirection.sqrMagnitude > 0.0001f)
            return true;

        if (Mathf.Abs(inputHandler.FloatInputY) > 0.0001f)
            return true;

        // 점프/대시/어택 입력
        if (inputHandler.JumpRequested || inputHandler.IsJumpHeld)
            return true;

        if (inputHandler.DashRequested)
            return true;

        if (inputHandler.AttackRequested)
            return true;

        return false;
    }

    private void SetNB(bool value)
    {
        if (isNBPlaying == value)
            return;

        isNBPlaying = value;
        AnimationUtil.SetBool(animator, ParamHash.BIsNB, value);

        if (isDebugMode)
        {
            DevLog.Log($"[NonBattleIdle] Set BIsNB = {value}, " +
                       $"inactivity={inactivityTimer:F2}, reTrigger={reTriggerTimer:F2}");
        }

        if (!value)
        {
            // 꺼질 때 비활성 타이머는 리셋
            inactivityTimer = 0f;
        }
    }

    private void ResetStateOnLock()
    {
        // 입력 잠금 상태에 들어가면 NB는 꺼두고 타이머도 초기화
        inactivityTimer = 0f;
        reTriggerTimer = reTriggerDelay; // 잠금 끝나면 곧바로 다시 사용 가능하게 유지

        if (isNBPlaying)
        {
            SetNB(false);
        }
    }

    private void OnDisable()
    {
        // 끌 때도 애니 상태 정리
        if (animator != null && isNBPlaying)
        {
            AnimationUtil.SetBool(animator, ParamHash.BIsNB, false);
        }

        isNBPlaying = false;
    }
}