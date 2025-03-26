using UnityEngine;
using UnityEngine.InputSystem;
using Color = UnityEngine.Color;

public class CatchInteractionHandler : MonoBehaviour
{
    [SerializeField] private Camera mainCamera;
    [SerializeField] private float catchFollowSpeed = 10f;
    [SerializeField] private float wallCheckInterval = 0.1f;
    [SerializeField] private float mouseDragReleaseThreshold = 2.0f;
    
    private CatchInputHandler inputHandler;
    private CatchStateManager stateManager;
    private Vector3 lastMousePosition;
    private Vector3 lastMonsterPosition;
    private float lastWallCheckTime;
    
    private void Awake()
    {
        inputHandler = GetComponent<CatchInputHandler>();
        stateManager = GetComponent<CatchStateManager>();
        lastMousePosition = Input.mousePosition;
    }
    
    private void FixedUpdate()
    {
        if (stateManager.IsCatching && stateManager.CurrentCaughtMonster != null)
        {
            // 캐치된 몬스터를 마우스 위치로 부드럽게 이동
            MoveMonsterToMousePosition();
            
            // 캐치 상호작용 처리 (드래깅, 쉐이킹 등)
            ProcessInteractions();
            
            // 일정 간격으로 벽 충돌 체크
            CheckWallDragRelease();
        }
    }
    
    private void MoveMonsterToMousePosition()
    {
        Vector3 mousePos = inputHandler.GetMousePosition();
        Vector3 mouseWorldPos = mainCamera.ScreenToWorldPoint(new Vector3(
            mousePos.x, 
            mousePos.y, 
            mainCamera.WorldToScreenPoint(stateManager.CurrentCaughtMonster.transform.position).z
        ));
        
        // 리팩토링된 구조에 맞게 MonsterMovementHandler를 통해 이동 호출
        stateManager.CurrentCaughtMonster.MovementHandler.MoveTowards(mouseWorldPos, catchFollowSpeed);
    }
    
    private void ProcessInteractions()
    {
        Vector3 mouseVelocity = inputHandler.GetMouseVelocity();
        CatchableMonster monster = stateManager.CurrentCaughtMonster;
        
        if (IsInDraggingMode(monster))
        {
            // 리팩토링된 구조에 맞게 DamageHandler를 통해 드래깅 호출
            monster.DamageHandler.HandleDragging(mouseVelocity);
        }
        else if (IsInShakingMode(monster, mouseVelocity))
        {
            // 리팩토링된 구조에 맞게 DamageHandler를 통해 쉐이킹 호출
            monster.DamageHandler.HandleShaking(mouseVelocity);
        }
    }
    
    private void CheckWallDragRelease()
    {
        if (Time.time - lastWallCheckTime < wallCheckInterval) return;
    
        lastWallCheckTime = Time.time;
    
        Vector3 mousePos = inputHandler.GetMousePosition();
        Vector3 mouseDirection = (mousePos - lastMousePosition);
        lastMousePosition = mousePos;
    
        CatchableMonster monster = stateManager.CurrentCaughtMonster;
    
        // 마우스가 벽 반대 방향으로 일정 임계값 이상 움직였는지 확인
        // 리팩토링된 구조에 맞게 WallDetector를 통해 확인
        if (monster.WallDetector.CheckDragReleaseCondition(mouseDirection))
        {
            // 마우스 커서를 몬스터 위치로 이동시킴
            CursorUtility.WarpCursorToWorldPosition(monster.transform.position, mainCamera);
        
            // 쉐이킹 모드로 전환 또는 처리
            Vector3 shakeVelocity = mouseDirection * mouseDragReleaseThreshold;
            monster.DamageHandler.HandleShaking(shakeVelocity);
        }
    }
    
    public void ThrowMonster(CatchableMonster monster, Vector3 velocity)
    {
        if (monster != null)
        {
            Vector3 throwDirection = velocity.normalized;
            float throwForce = velocity.magnitude;
            
            // 리팩토링된 구조에 맞게 DamageHandler를 통해 던지기 호출
            monster.DamageHandler.HandleThrow(throwDirection, throwForce);
        }
    }
    
    // 드래깅 모드 조건 확인 - 필드 접근 방식 수정
    private bool IsInDraggingMode(CatchableMonster monster)
    {
        if (monster == null) return false;
        
        Vector3 mousePos = inputHandler.GetMousePosition();
        // MovementHandler에서 드래그 임계값 가져오기
        CatchMonsterSO param = monster.MovementHandler.GetParam(); 
        
        return mainCamera.ScreenToWorldPoint(new Vector3(
            mousePos.x,
            mousePos.y,
            mainCamera.WorldToScreenPoint(monster.transform.position).z
        )).y <= param.DragThreshold;
    }
    
    // 쉐이킹 모드 조건 확인 - 필드 접근 방식 수정
    private bool IsInShakingMode(CatchableMonster monster, Vector3 velocity)
    {
        if (monster == null) return false;
        // DamageHandler에서 쉐이크 임계값 가져오기
        float shakeThreshold = monster.DamageHandler.GetShakeThreshold();
        return velocity.magnitude >= shakeThreshold;
    }
    
    public void SetFollowSpeed(float speed)
    {
        catchFollowSpeed = speed;
    }
    
    [SerializeField] private Color mouseInputColor = Color.red;
    [SerializeField] private Color cursorPositionColor = Color.green;
    [SerializeField] private float circleRadius = 10f;
    
    private Texture2D mouseTexture;
    private Texture2D cursorTexture;
    
    private void Start()
    {
        // 마우스 입력용 텍스처 생성
        mouseTexture = new Texture2D(1, 1);
        mouseTexture.SetPixel(0, 0, mouseInputColor);
        mouseTexture.Apply();
        
        // 커서 위치용 텍스처 생성
        cursorTexture = new Texture2D(1, 1);
        cursorTexture.SetPixel(0, 0, cursorPositionColor);
        cursorTexture.Apply();
    }
    
    private void OnGUI()
    {
        // 마우스 입력 위치에 빨간색 원 그리기
        Vector3 mouseInputPos = Input.mousePosition;
        DrawCircle(mouseInputPos.x, Screen.height - mouseInputPos.y, circleRadius, mouseTexture);
        
        // 실제 커서 위치에 녹색 원 그리기
        if (Mouse.current != null)
        {
            Vector2 cursorPos = Mouse.current.position.ReadValue();
            DrawCircle(cursorPos.x, Screen.height - cursorPos.y, circleRadius, cursorTexture);
        }
    }
    
    private void DrawCircle(float x, float y, float radius, Texture2D texture)
    {
        GUI.DrawTexture(
            new Rect(x - radius, y - radius, radius * 2, radius * 2),
            texture,
            ScaleMode.StretchToFill,
            true,
            0f,
            Color.white,
            0f,
            radius);
    }
    
    private void OnDestroy()
    {
        if (mouseTexture != null)
            Destroy(mouseTexture);
            
        if (cursorTexture != null)
            Destroy(cursorTexture);
    }
}