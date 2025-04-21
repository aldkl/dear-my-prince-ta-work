using Unity.VisualScripting;
using UnityEngine;

public class SplineZoneCollider : MonoBehaviour
{
    public enum ZoneType
    {
        Front,
        Back
    }

    public ZoneType zoneType; // 프론트존인지 백존인지 구분하는 타입
    public SplineTestMove splineController; // 제어할 스플라인 컨트롤러 참조

    private bool playerInZone = false; // 플레이어가 존 안에 있는지 여부
    private MovementInputHandler playerMovementInput; // 플레이어의 입력 처리기 참조
    private GameObject playerObject; // 플레이어 오브젝트 참조
    private Collider zoneCollider; // 이 오브젝트의 콜라이더
    
    // 입력 처리 플래그 추가
    private bool inputProcessed = false;

    // 플레이어가 존 안에 있는지 여부를 반환하는 프로퍼티
    public bool PlayerInZone => playerInZone;

    private void Awake()
    {
        // 플레이어 찾기 (게임 시작 시 한 번만 수행)
        playerObject = BattleController.Instance.Player.gameObject;
        
        if (playerObject != null)
        {
            playerObject.TryGetComponent(out playerMovementInput);
            if (playerMovementInput == null)
            {
                Debug.LogWarning("플레이어 오브젝트에 MovementInputHandler 컴포넌트가 없습니다.");
            }
        }
        else
        {
            Debug.LogWarning("Player 태그를 가진 게임 오브젝트를 찾을 수 없습니다.");
        }
        
        // 이 오브젝트의 콜라이더 참조 가져오기
        zoneCollider = GetComponent<Collider>();
        if (zoneCollider == null)
        {
            Debug.LogWarning("SplineZoneCollider에 Collider 컴포넌트가 없습니다.");
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        // 플레이어 오브젝트인지 확인
        if (other.gameObject == playerObject)
        {
            playerInZone = true;
            // 존에 새로 들어오면 입력 처리 플래그 초기화
            inputProcessed = false;
            //Debug.Log($"플레이어가 {(zoneType == ZoneType.Front ? "전방" : "후방")} 존에 진입했습니다.");
        }
    }

    private void OnTriggerExit(Collider other)
    {
        // 플레이어 오브젝트인지 확인
        if (other.gameObject == playerObject)
        {
            playerInZone = false;
            //Debug.Log($"플레이어가 {(zoneType == ZoneType.Front ? "전방" : "후방")} 존에서 나갔습니다.");
        }
    }

    private void Update()
    {
        // 플레이어가 존 안에 있는 경우에만 입력 확인
        if (playerInZone && playerMovementInput != null && splineController != null)
        {
            if(!ZMovableItemEffect.gotItem)
                return;
            
            
            
            // 이동 입력 받기
            Vector2 moveInput = InputManager.Instance.GetMovementInput();
            
            // 프론트존에서는 W키(전진, +y), 백존에서는 S키(후진, -y) 확인
            bool validInput = (zoneType == ZoneType.Front && moveInput.y > 0) || 
                             (zoneType == ZoneType.Back && moveInput.y < 0);
            
            
            // 유효한 입력이 있고 아직 처리되지 않았을 때만 실행
            if (validInput && !inputProcessed)
            {
                if (playerObject.GetComponent<GroundDetector>().IsGrounded)
                {                // 콜라이더 비활성화
                    DisableCollider();
                
                    playerInZone = false;
                    // 스플라인 이동 시작
                    if (zoneType == ZoneType.Front)
                    {
                        splineController.StartSplineMovement(true); // 정방향 이동
                    }
                    else
                    {
                        splineController.StartSplineMovement(false); // 역방향 이동
                    }
                
                    // 입력이 처리되었음을 표시
                    inputProcessed = true;
                
                    //Debug.Log($"{(zoneType == ZoneType.Front ? "전방" : "후방")} 존에서 스플라인 이동 활성화");
                }

            }
            // 입력이 없으면 입력 처리 플래그 초기화
            else if (!validInput)
            {
                inputProcessed = false;
            }
        }
    }
    
    // 콜라이더 비활성화 메서드
    public void DisableCollider()
    {
        if (zoneCollider != null)
        {
            zoneCollider.enabled = false;
        }
    }
    
    // 콜라이더 활성화 메서드
    public void EnableCollider()
    {
        if (zoneCollider != null)
        {
            zoneCollider.enabled = true;
        }
    }
}