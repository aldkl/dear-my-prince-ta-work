using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using Cysharp.Threading.Tasks;
using System.Threading;
using LogSystem;
using Debug = UnityEngine.Debug;

public class MovementInputHandler : MonoBehaviour
{
    // 디버그 모드 활성화 여부
    [SerializeField] private bool isDebugMode = false;

    // References
    private InputManager inputManager;
    // 필드로 추가
    private Stopwatch movementLockStopwatch = new Stopwatch();
    // 각 입력 유형별 잠금 정보 추적
    [Serializable]
    private class LockInfo
    {
        public string stackTrace;
        public float timestamp;
    }
    // 입력 잠금 상태 확인을 위한 읽기 전용 프로퍼티
    /// <summary>
    /// 이동 입력이 잠겨 있는지 여부를 반환합니다.
    /// </summary>
    public bool IsMovementLocked => movementLockCount > 0;
    public bool IsJumpLocked => jumpLockCount > 0;
    public bool IsDashLocked => dashLockCount > 0;
    public bool IsAttackLocked => attackLockCount > 0;
    public bool IsMovementLockedByTimer => isMovementLockedByTimer;
    public bool IsJumpLockedByTimer => isJumpLockedByTimer;
    public bool IsDashLockedByTimer => isDashLockedByTimer;
    public bool IsAttackLockedByTimer => isAttackLockedByTimer;
    public bool IsAllInputsLockedByTimer => isAllInputsLockedByTimer;
    public bool IsAnyInputLocked => IsMovementLocked || IsJumpLocked || IsDashLocked || IsAttackLocked;

#if UNITY_EDITOR
    [SerializeField, ReadOnly] private int movementLockCount = 0;
    [SerializeField, ReadOnly] private int jumpLockCount = 0;
    [SerializeField, ReadOnly] private int dashLockCount = 0;
    [SerializeField, ReadOnly] private int attackLockCount = 0;
#else
    [SerializeField] private int movementLockCount = 0;
    [SerializeField] private int jumpLockCount = 0;
    [SerializeField] private int dashLockCount = 0;
    [SerializeField] private int attackLockCount = 0;
#endif
    private List<LockInfo> movementLocks = new List<LockInfo>();
    private List<LockInfo> jumpLocks = new List<LockInfo>();
    private List<LockInfo> dashLocks = new List<LockInfo>();
    private List<LockInfo> attackLocks = new List<LockInfo>();
    
    // 타이머에 의한 잠금 상태 추적을 위한 필드 추가
    private bool isMovementLockedByTimer = false;
    private bool isJumpLockedByTimer = false;
    private bool isDashLockedByTimer = false;
    private bool isAttackLockedByTimer = false;
    private bool isAllInputsLockedByTimer = false;
    
    // DelayUtils 키 상수 정의
    private const string MOVEMENT_LOCK_KEY = "movement_lock";
    private const string JUMP_LOCK_KEY = "jump_lock";
    private const string DASH_LOCK_KEY = "dash_lock";
    private const string ATTACK_LOCK_KEY = "attack_lock";
    private const string ALL_INPUTS_LOCK_KEY = "all_inputs_lock";

    // Output
    private Vector3 movementDirection;
    private float fYInput;
    private bool jumpRequested;
    private bool dashRequested;
    private bool attackRequested;

    public Vector3 MovementDirection => movementDirection;
    public float FloatInputY => fYInput;
    public bool JumpRequested => jumpRequested;
    public bool DashRequested => dashRequested;
    public bool AttackRequested => attackRequested;
    
    private void Awake() => inputManager = InputManager.Instance;

    private void Update()
    {
        ProcessMovementInput();
        ProcessJumpInput();
        ProcessDashInput();
        ProcessAttackInput();
    }
    
    // 이동 입력 처리 메서드
    public void StopGettingMovementInput()
    {
        movementLockCount++;
    
        // 입력 값 초기화
        movementDirection = Vector3.zero;
        fYInput = 0f;
    
        // 첫 번째 잠금인 경우 Stopwatch 시작
        if (movementLockCount == 1)
        {
            movementLockStopwatch.Reset();
            movementLockStopwatch.Start();
            
            if (isDebugMode)
                DevLog.Log("[Input] 이동 잠금 시간 측정 시작");
        }
    
#if UNITY_EDITOR
        var lockInfo = new LockInfo { 
            stackTrace = Environment.StackTrace, 
            timestamp = Time.realtimeSinceStartup 
        };
        movementLocks.Add(lockInfo);
#endif
    
        if (isDebugMode)
            DevLog.Log($"[Input] 이동 잠금 (카운트: {movementLockCount})");
    }

    public void StartGettingMovementInput()
    {
        if (movementLockCount > 0)
        {
            movementLockCount--;
        
            // 모든 잠금이 해제된 경우 Stopwatch 중지 및 결과 출력
            if (movementLockCount == 0 && movementLockStopwatch.IsRunning)
            {
                movementLockStopwatch.Stop();
                double elapsedSeconds = movementLockStopwatch.Elapsed.TotalSeconds;
                
                if (isDebugMode)
                    DevLog.Log($"[Input] 이동 잠금 지속 시간: {elapsedSeconds:F3}초");
            }
        
#if UNITY_EDITOR
            if (movementLocks.Count > 0)
                movementLocks.RemoveAt(movementLocks.Count - 1);
#endif
        
            if (isDebugMode)
                DevLog.Log($"[Input] 이동 잠금 해제 (카운트: {movementLockCount})");
        }
        else
        {
            if (isDebugMode)
                DevLog.LogWarning("[Input] 이동 입력이 이미 활성화되어 있습니다.");
        }
    }

    // 점프 입력 처리 메서드
    public void StopGettingJumpInput()
    {
        jumpLockCount++;
    
        // 입력 값 초기화
        jumpRequested = false;
    
#if UNITY_EDITOR
        var lockInfo = new LockInfo { 
            stackTrace = Environment.StackTrace, 
            timestamp = Time.realtimeSinceStartup 
        };
        jumpLocks.Add(lockInfo);
#endif
    
        if (isDebugMode)
            DevLog.Log($"[Input] 점프 잠금 (카운트: {jumpLockCount})");
    }

    public void StartGettingJumpInput()
    {
        if (jumpLockCount > 0)
        {
            jumpLockCount--;
            
            #if UNITY_EDITOR
            if (jumpLocks.Count > 0)
                jumpLocks.RemoveAt(jumpLocks.Count - 1);
            #endif
            
            if (isDebugMode)
                DevLog.Log($"[Input] 점프 잠금 해제 (카운트: {jumpLockCount})");
        }
        else
        {
            if (isDebugMode)
                DevLog.LogWarning("[Input] 점프 입력이 이미 활성화되어 있습니다.");
        }
    }

    // 대시 입력 처리 메서드
    public void StopGettingDashInput()
    {
        dashLockCount++;
    
        // 입력 값 초기화
        dashRequested = false;
    
#if UNITY_EDITOR
        var lockInfo = new LockInfo { 
            stackTrace = Environment.StackTrace, 
            timestamp = Time.realtimeSinceStartup 
        };
        dashLocks.Add(lockInfo);
#endif
    
        if (isDebugMode)
            DevLog.Log($"[Input] 대시 잠금 (카운트: {dashLockCount})");
    }

    public void StartGettingDashInput()
    {
        if (dashLockCount > 0)
        {
            dashLockCount--;
            
            #if UNITY_EDITOR
            if (dashLocks.Count > 0)
                dashLocks.RemoveAt(dashLocks.Count - 1);
            #endif
            
            if (isDebugMode)
                DevLog.Log($"[Input] 대시 잠금 해제 (카운트: {dashLockCount})");
        }
        else
        {
            if (isDebugMode)
                DevLog.LogWarning("[Input] 대시 입력이 이미 활성화되어 있습니다.");
        }
    }

    // 공격 입력 처리 메서드
    public void StopGettingAttackInput()
    {
        attackLockCount++;
    
        // 입력 값 초기화
        attackRequested = false;
    
#if UNITY_EDITOR
        var lockInfo = new LockInfo { 
            stackTrace = Environment.StackTrace, 
            timestamp = Time.realtimeSinceStartup 
        };
        attackLocks.Add(lockInfo);
#endif
    
        if (isDebugMode)
            DevLog.Log($"[Input] 공격 잠금 (카운트: {attackLockCount})");
    }

    public void StartGettingAttackInput()
    {
        if (attackLockCount > 0)
        {
            attackLockCount--;
            
            #if UNITY_EDITOR
            if (attackLocks.Count > 0)
                attackLocks.RemoveAt(attackLocks.Count - 1);
            #endif
            
            if (isDebugMode)
                DevLog.Log($"[Input] 공격 잠금 해제 (카운트: {attackLockCount})");
        }
        else
        {
            if (isDebugMode)
                DevLog.LogWarning("[Input] 공격 입력이 이미 활성화되어 있습니다.");
        }
    }

    /// <summary>
    /// 지정된 시간(초) 동안 이동 입력을 잠근 후 자동으로 해제합니다.
    /// 이미 잠금이 적용된 상태에서 호출하면 기존 타이머를 취소하고 새로운 시간으로 재설정합니다.
    /// </summary>
    /// <param name="duration">잠금 지속 시간(초)</param>
    public UniTask LockMovementForDurationAsync(float duration)
    {
        if (isDebugMode)
            DevLog.Log($"[Input] 이동 입력 {duration}초 동안 잠금");
        
        Stopwatch taskStopwatch = Stopwatch.StartNew();
        StopGettingMovementInput();
        isMovementLockedByTimer = true;
        
        return DelayUtils.DelaySecondsWithKey(MOVEMENT_LOCK_KEY, duration, () => {
            taskStopwatch.Stop();
            StartGettingMovementInput();
            isMovementLockedByTimer = false;
            
            if (isDebugMode)
                DevLog.Log($"[Input] 요청된 이동 잠금 시간: {duration}초, 실제 소요 시간: {taskStopwatch.Elapsed.TotalSeconds:F3}초");
        });
    }

    /// <summary>
    /// 지정된 시간(초) 동안 점프 입력을 잠근 후 자동으로 해제합니다.
    /// 이미 잠금이 적용된 상태에서 호출하면 기존 타이머를 취소하고 새로운 시간으로 재설정합니다.
    /// </summary>
    /// <param name="duration">잠금 지속 시간(초)</param>
    public UniTask LockJumpForDurationAsync(float duration)
    {
        if (isDebugMode)
            DevLog.Log($"[Input] 점프 입력 {duration}초 동안 잠금");
        
        StopGettingJumpInput();
        isJumpLockedByTimer = true;
        
        return DelayUtils.DelaySecondsWithKey(JUMP_LOCK_KEY, duration, () => {
            StartGettingJumpInput();
            isJumpLockedByTimer = false;
            
            if (isDebugMode)
                DevLog.Log($"[Input] 점프 입력 잠금 해제 (자동)");
        });
    }

    /// <summary>
    /// 지정된 시간(초) 동안 대시 입력을 잠근 후 자동으로 해제합니다.
    /// 이미 잠금이 적용된 상태에서 호출하면 기존 타이머를 취소하고 새로운 시간으로 재설정합니다.
    /// </summary>
    /// <param name="duration">잠금 지속 시간(초)</param>
    public UniTask LockDashForDurationAsync(float duration)
    {
        if (isDebugMode)
            DevLog.Log($"[Input] 대시 입력 {duration}초 동안 잠금");
        
        StopGettingDashInput();
        isDashLockedByTimer = true;
        
        return DelayUtils.DelaySecondsWithKey(DASH_LOCK_KEY, duration, () => {
            StartGettingDashInput();
            isDashLockedByTimer = false;
            
            if (isDebugMode)
                DevLog.Log($"[Input] 대시 입력 잠금 해제 (자동)");
        });
    }

    /// <summary>
    /// 지정된 시간(초) 동안 공격 입력을 잠근 후 자동으로 해제합니다.
    /// 이미 잠금이 적용된 상태에서 호출하면 기존 타이머를 취소하고 새로운 시간으로 재설정합니다.
    /// </summary>
    /// <param name="duration">잠금 지속 시간(초)</param>
    public UniTask LockAttackForDurationAsync(float duration)
    {
        if (isDebugMode)
            DevLog.Log($"[Input] 공격 입력 {duration}초 동안 잠금");
        
        StopGettingAttackInput();
        isAttackLockedByTimer = true;
        
        return DelayUtils.DelaySecondsWithKey(ATTACK_LOCK_KEY, duration, () => {
            StartGettingAttackInput();
            isAttackLockedByTimer = false;
            
            if (isDebugMode)
                DevLog.Log($"[Input] 공격 입력 잠금 해제 (자동)");
        });
    }

    /// <summary>
    /// 지정된 시간(초) 동안 모든 입력을 잠근 후 자동으로 해제합니다.
    /// 이미 잠금이 적용된 상태에서 호출하면 기존 타이머를 취소하고 새로운 시간으로 재설정합니다.
    /// </summary>
    /// <param name="duration">잠금 지속 시간(초)</param>
    /// <param name="unknown"></param>
    public async UniTask LockAllInputsForDurationAsync(float duration, Action callback = null)
    {
        CancelAllTimers();
        
        if (isDebugMode)
            DevLog.Log($"[Input] 모든 입력 {duration}초 동안 잠금");
        
        StopGettingAllInputs();
        isAllInputsLockedByTimer = true;
        isMovementLockedByTimer = true;
        isJumpLockedByTimer = true;
        isDashLockedByTimer = true;
        isAttackLockedByTimer = true;
        
        await DelayUtils.DelaySecondsWithKey(ALL_INPUTS_LOCK_KEY, duration, () => {
            callback?.Invoke();
            StartGettingAllInputs();
            isAllInputsLockedByTimer = false;
            isMovementLockedByTimer = false;
            isJumpLockedByTimer = false;
            isDashLockedByTimer = false;
            isAttackLockedByTimer = false;
            
            if (isDebugMode)
                DevLog.Log($"[Input] 모든 입력 잠금 해제 (자동)");
        });
    }

    /// <summary>
    /// 모든 입력 잠금 타이머를 취소하고 타이머로 인한 잠금을 해제합니다.
    /// </summary>
    private void CancelAllTimers()
    {
        // 개별 입력 타이머 취소
        if (isMovementLockedByTimer)
        {
            DelayUtils.CancelDelayWithKey(MOVEMENT_LOCK_KEY);
            StartGettingMovementInput();
            isMovementLockedByTimer = false;
            
            if (isDebugMode)
                DevLog.Log("[Input] 타이머 취소로 이동 입력 잠금이 해제되었습니다.");
        }
        
        if (isJumpLockedByTimer)
        {
            DelayUtils.CancelDelayWithKey(JUMP_LOCK_KEY);
            StartGettingJumpInput();
            isJumpLockedByTimer = false;
            
            if (isDebugMode)
                DevLog.Log("[Input] 타이머 취소로 점프 입력 잠금이 해제되었습니다.");
        }
        
        if (isDashLockedByTimer)
        {
            DelayUtils.CancelDelayWithKey(DASH_LOCK_KEY);
            StartGettingDashInput();
            isDashLockedByTimer = false;
            
            if (isDebugMode)
                DevLog.Log("[Input] 타이머 취소로 대시 입력 잠금이 해제되었습니다.");
        }
        
        if (isAttackLockedByTimer)
        {
            DelayUtils.CancelDelayWithKey(ATTACK_LOCK_KEY);
            StartGettingAttackInput();
            isAttackLockedByTimer = false;
            
            if (isDebugMode)
                DevLog.Log("[Input] 타이머 취소로 공격 입력 잠금이 해제되었습니다.");
        }
        
        // 전체 입력 타이머 취소
        if (isAllInputsLockedByTimer)
        {
            DelayUtils.CancelDelayWithKey(ALL_INPUTS_LOCK_KEY);
            
            // 개별 입력 잠금 플래그 확인 (모든 입력 잠금이 활성화된 상태에서만)
            if (isMovementLockedByTimer) StartGettingMovementInput();
            if (isJumpLockedByTimer) StartGettingJumpInput();
            if (isDashLockedByTimer) StartGettingDashInput();
            if (isAttackLockedByTimer) StartGettingAttackInput();
            
            isMovementLockedByTimer = false;
            isJumpLockedByTimer = false;
            isDashLockedByTimer = false;
            isAttackLockedByTimer = false;
            isAllInputsLockedByTimer = false;
            
            if (isDebugMode)
                DevLog.Log("[Input] 타이머 취소로 모든 입력 잠금이 해제되었습니다.");
        }
    }

    /// <summary>
    /// 모든 입력(이동, 점프, 대시, 공격)을 한 번에 잠급니다.
    /// </summary>
    public void StopGettingAllInputs()
    {
        StopGettingMovementInput();
        StopGettingJumpInput();
        StopGettingDashInput();
        StopGettingAttackInput();
        
        if (isDebugMode)
            DevLog.Log("[Input] 모든 입력이 잠겼습니다.");
    }

    /// <summary>
    /// 모든 입력(이동, 점프, 대시, 공격)을 한 번에 해제합니다.
    /// </summary>
    public void StartGettingAllInputs()
    {
        // 각 입력 유형의 잠금 카운트만큼 해제 메서드 호출
        for (int i = 0; i < movementLockCount; i++)
            StartGettingMovementInput();
            
        for (int i = 0; i < jumpLockCount; i++)
            StartGettingJumpInput();
            
        for (int i = 0; i < dashLockCount; i++)
            StartGettingDashInput();
            
        for (int i = 0; i < attackLockCount; i++)
            StartGettingAttackInput();
            
        if (isDebugMode)
            DevLog.Log("[Input] 모든 입력이 해제되었습니다.");
    }

    /// <summary>
    /// 모든 입력 잠금을 진단하고 초기화합니다.
    /// </summary>
    public void ResetAllInputLocks()
    {
        // 모든 타이머 취소
        CancelAllTimers();
        
        // DelayUtils의 모든 키 기반 지연 취소 (혹시 남아있을 경우를 대비)
        DelayUtils.CancelAllKeyDelays();
        
        bool hasLocks = false;
        
        if (movementLockCount > 0)
        {
            hasLocks = true;
            ReportLockImbalance("Movement", movementLockCount, movementLocks);
        }
        
        if (jumpLockCount > 0)
        {
            hasLocks = true;
            ReportLockImbalance("Jump", jumpLockCount, jumpLocks);
        }
        
        if (dashLockCount > 0)
        {
            hasLocks = true;
            ReportLockImbalance("Dash", dashLockCount, dashLocks);
        }
        
        if (attackLockCount > 0)
        {
            hasLocks = true;
            ReportLockImbalance("Attack", attackLockCount, attackLocks);
        }
        
        if (hasLocks)
        {
            // 모든 카운터와 추적 목록 초기화
            movementLockCount = 0;
            jumpLockCount = 0;
            dashLockCount = 0;
            attackLockCount = 0;
            
            // 타이머 잠금 상태 초기화
            isMovementLockedByTimer = false;
            isJumpLockedByTimer = false;
            isDashLockedByTimer = false;
            isAttackLockedByTimer = false;
            isAllInputsLockedByTimer = false;
            
            #if UNITY_EDITOR
            movementLocks.Clear();
            jumpLocks.Clear();
            dashLocks.Clear();
            attackLocks.Clear();
            #endif
            
            if (isDebugMode)
                DevLog.LogWarning("[Input] 모든 입력 잠금이 초기화되었습니다.");
        }
        else
        {
            if (isDebugMode)
                DevLog.Log("[Input] 초기화할 입력 잠금이 없습니다.");
        }
    }
    
    /// <summary>
    /// 입력 잠금 불균형에 대한 상세 정보를 로그에 출력합니다.
    /// </summary>
    private void ReportLockImbalance(string inputType, int lockCount, List<LockInfo> locks)
    {
        DevLog.LogError($"[Input] {inputType} 입력에 {lockCount}개의 잠금 쌍 불일치가 발견되었습니다!");
        
        #if UNITY_EDITOR
        if (locks.Count > 0)
        {
            DevLog.LogError($"[Input] {inputType} 잠금 스택 트레이스:");
            
            foreach (var lockInfo in locks)
            {
                string timeInfo = $"{lockInfo.timestamp:F1}초";
                DevLog.LogError($"- {timeInfo}에 발생한 잠금:\n{lockInfo.stackTrace}");
            }
        }
        #endif
    }
    
    private void ProcessMovementInput()
    {
        if (movementLockCount > 0)
            return;
            
        // 입력 받기
        Vector2 rawInput = inputManager.GetMovementInput();

        // 월드 좌표 기준으로 이동 방향 계산
        Vector3 worldRight = Vector3.right; // 월드 좌표의 +X 방향
        fYInput = rawInput.y;
        // 이동 벡터 계산 (왼쪽: +X, 위쪽: -Z, 오른쪽: -X, 아래쪽: +Z)
        movementDirection = (worldRight * rawInput.x).normalized;
        var isMoving = movementDirection.magnitude > Single.Epsilon;
    }

    private void ProcessJumpInput()
    {
        if (jumpLockCount > 0)
            return;
            
        jumpRequested = inputManager.GetKeyDown(InputKey.Space);
    }

    private void ProcessDashInput()
    {
        if (dashLockCount > 0)
            return;
            
        // Sprint 키(Shift)가 눌렸는지 확인 - 대시는 KeyDown으로 감지
        dashRequested = inputManager.GetKeyDown(InputKey.Sprint);
    }

    private void ProcessAttackInput()
    {
        if (attackLockCount > 0)
            return;
            
        // Attack 키가 눌렸는지 확인 - 어택은 KeyDown으로 감지
        attackRequested = inputManager.GetKeyDown(InputKey.Attack);
    }
    
    private void OnDestroy()
    {
        // 컴포넌트가 파괴될 때 모든 타이머 취소 및 리소스 정리
        CancelAllTimers();
    }
}

#if UNITY_EDITOR
public class ReadOnlyAttribute : PropertyAttribute { }

[UnityEditor.CustomPropertyDrawer(typeof(ReadOnlyAttribute))]
public class ReadOnlyDrawer : UnityEditor.PropertyDrawer
{
    public override void OnGUI(Rect position, UnityEditor.SerializedProperty property, GUIContent label)
    {
        UnityEditor.EditorGUI.BeginDisabledGroup(true);
        UnityEditor.EditorGUI.PropertyField(position, property, label);
        UnityEditor.EditorGUI.EndDisabledGroup();
    }
}
#endif