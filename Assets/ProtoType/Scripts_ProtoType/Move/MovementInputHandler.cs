using System;
using UnityEngine;

public class MovementInputHandler : MonoBehaviour
{
    // References
    private InputManager inputManager;
    
    // Output
    private Vector3 movementDirection;
    private bool jumpRequested;
    private bool dashRequested;  // 대시 요청 상태
    private bool attackRequested;  // 어택 요청 상태
    
    public Vector3 MovementDirection => movementDirection;
    public bool JumpRequested => jumpRequested;
    public bool DashRequested => dashRequested;  // 대시 요청 프로퍼티
    public bool AttackRequested => attackRequested;  // 어택 요청 프로퍼티
    
    private void Awake()
    {
        inputManager = InputManager.Instance;
    }
    
    private void Update()
    {
        var summonState = SummonManager.Instance.GetCurrentShakableSummonState();
        
        if (summonState == SummonState.Idle ||
            summonState == SummonState.Resting)
        {
            ProcessMovementInput();
            ProcessJumpInput();
            ProcessDashInput();
            ProcessAttackInput();
        }
        else
        {
            movementDirection = Vector3.zero;
            //StateTriggerList.Instance.SetRunning(false);
            jumpRequested = false;
            dashRequested = false;
            attackRequested = false;
        }

    }
    
    private void ProcessMovementInput()
    {
        // 입력 받기
        Vector2 rawInput = inputManager.GetMovementInput();
        
        // 월드 좌표 기준으로 이동 방향 계산
        Vector3 worldRight = Vector3.right; // 월드 좌표의 +X 방향
        Vector3 worldForward = Vector3.forward; // 월드 좌표의 +Z 방향
        
        // 이동 벡터 계산 (왼쪽: +X, 위쪽: -Z, 오른쪽: -X, 아래쪽: +Z)
        movementDirection = (worldRight * rawInput.x + worldForward * rawInput.y).normalized;
        var isMoving = movementDirection.magnitude > Single.Epsilon;
        //StateTriggerList.Instance.SetRunning(isMoving);
    }
    
    private void ProcessJumpInput()
    {
        jumpRequested = inputManager.GetKeyDown(InputKey.Space);
    }
    
    private void ProcessDashInput()
    {
        // Sprint 키(Shift)가 눌렸는지 확인 - 대시는 KeyDown으로 감지
        dashRequested = inputManager.GetKeyDown(InputKey.Sprint);
    }
    private void ProcessAttackInput()
    {
        // Attack 키(Z)가 눌렸는지 확인 - 어택은 KeyDown으로 감지
        attackRequested = inputManager.GetKeyDown(InputKey.Attack);
    }
}