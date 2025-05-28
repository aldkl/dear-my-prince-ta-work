using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 크랭크, 레버 등의 기믹 상호작용을 처리하는 입력 핸들러
/// </summary>
public class GimmickInputHandler : MonoBehaviourSingleton<GimmickInputHandler>
{
    /// <summary>
    /// 상호작용 감지를 위한 레이 거리
    /// </summary>
    [SerializeField] private float interactionRayDistance = 3f;
    
    /// <summary>
    /// 상호작용 가능한 레이어 마스크
    /// </summary>
    [SerializeField] private LayerMask interactableLayer;
    
    /// <summary>
    /// 상호작용 키
    /// </summary>
    [SerializeField] private KeyCode interactionKey = KeyCode.Mouse0;
    
    /// <summary>
    /// 상호작용 시 카메라 이동을 제한할지 여부
    /// </summary>
    [SerializeField] private bool lockCameraWhenInteracting = true;
    
    /// <summary>
    /// 디버그 레이 표시 여부
    /// </summary>
    [SerializeField] private bool showDebugRay = false;
    
    // 내부 변수
    private IGimmickInteractable _currentInteractable;
    private Camera _mainCamera;
    private bool _isInteracting;
    private bool _wasOverUI;
    
    // 참조할 다른 컴포넌트
    // private PlayerMovement _playerMovement;
    // private CameraController _cameraController;
    
    private void Awake()
    {
        _mainCamera = Camera.main;
        
        // 필요한 컴포넌트 참조 가져오기 (있는 경우)
        // _playerMovement = GetComponent<PlayerMovement>();
        // _cameraController = FindObjectOfType<CameraController>();
    }
    
    private void Update()
    {
        // UI 위에 마우스가 있는지 확인
        bool isOverUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        
        // UI 위에서 마우스 버튼을 눌렀다가 떼면 상호작용을 무시
        if (isOverUI && Input.GetKeyDown(interactionKey))
        {
            _wasOverUI = true;
            return;
        }
        
        // 상호작용 중이 아닐 때 가능한 상호작용 객체 감지
        if (!_isInteracting)
        {
            DetectInteractable();
        }
        
        // 상호작용 키가 눌렸을 때 상호작용 시작
        if (Input.GetKeyDown(interactionKey) && _currentInteractable != null && _currentInteractable.CanInteract && !_wasOverUI)
        {
            StartInteraction();
        }
        // 상호작용 중에 마우스 이동 업데이트
        else if (_isInteracting && _currentInteractable != null)
        {
            _currentInteractable.UpdateInteraction(Input.mousePosition);
        }
        // 상호작용 키를 뗐을 때 상호작용 종료
        if (Input.GetKeyUp(interactionKey))
        {
            EndInteraction();
            _wasOverUI = false;
        }
    }
    
    /// <summary>
    /// 상호작용 가능한 기믹 감지
    /// </summary>
    /// <summary>
    /// 상호작용 가능한 기믹 감지
    /// </summary>
    private void DetectInteractable()
    {
        // 마우스 위치 확인
        Vector3 mousePosition = Input.mousePosition;
    
        // 유효하지 않은 마우스 위치 검사 (무한대 또는 NaN)
        if (float.IsInfinity(mousePosition.x) || float.IsInfinity(mousePosition.y) || 
            float.IsNaN(mousePosition.x) || float.IsNaN(mousePosition.y))
        {
            // 유효하지 않은 마우스 위치일 경우 화면 중앙 좌표로 대체
            mousePosition = new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, 0f);
        }
        else
        {
            // 화면 경계 내부로 좌표 클램핑
            mousePosition.x = Mathf.Clamp(mousePosition.x, 0f, Screen.width);
            mousePosition.y = Mathf.Clamp(mousePosition.y, 0f, Screen.height);
        }
    
        Ray ray = _mainCamera.ScreenPointToRay(mousePosition);
        RaycastHit hit;
    
        if (showDebugRay)
        {
            Debug.DrawRay(ray.origin, ray.direction * interactionRayDistance, Color.yellow);
        }
    
        if (Physics.Raycast(ray, out hit, interactionRayDistance, interactableLayer))
        {
            // 상호작용 가능한 컴포넌트 찾기
            IGimmickInteractable interactable = hit.collider.GetComponent<IGimmickInteractable>();
        
            // 없으면 부모 오브젝트에서 찾기
            if (interactable == null)
            {
                interactable = hit.collider.GetComponentInParent<IGimmickInteractable>();
            }
        
            // 상호작용 가능한 객체 설정
            if (interactable != null && interactable.CanInteract)
            {
                _currentInteractable = interactable;
            }
            else
            {
                _currentInteractable = null;
            }
        }
        else
        {
            _currentInteractable = null;
        }
    }
    
    /// <summary>
    /// 상호작용 시작
    /// </summary>
    private void StartInteraction()
    {
        if (_currentInteractable == null || !_currentInteractable.CanInteract)
            return;
        
        _isInteracting = true;
        
        // 플레이어 움직임 잠금 (선택적)
        // if (_playerMovement != null)
        // {
        //     _playerMovement.enabled = false;
        // }
        
        // 카메라 움직임 잠금 (선택적)
        // if (lockCameraWhenInteracting && _cameraController != null)
        // {
        //     _cameraController.enabled = false;
        // }
        
        // 상호작용 시작
        _currentInteractable.BeginInteraction(Input.mousePosition);
    }
    
    /// <summary>
    /// 상호작용 종료
    /// </summary>
    private void EndInteraction()
    {
        if (!_isInteracting)
            return;
        
        _isInteracting = false;
        
        // 상호작용 객체가 있으면 종료 알림
        if (_currentInteractable != null)
        {
            _currentInteractable.EndInteraction();
        }
        
        // 플레이어 움직임 잠금 해제 (선택적)
        // if (_playerMovement != null)
        // {
        //     _playerMovement.enabled = true;
        // }
        
        // 카메라 움직임 잠금 해제 (선택적)
        // if (lockCameraWhenInteracting && _cameraController != null)
        // {
        //     _cameraController.enabled = true;
        // }
    }
    
    /// <summary>
    /// 상호작용 중인지 여부
    /// </summary>
    public bool IsInteracting()
    {
        return _isInteracting;
    }
    
    /// <summary>
    /// 현재 상호작용 중인 객체
    /// </summary>
    public IGimmickInteractable GetCurrentInteractable()
    {
        return _currentInteractable;
    }
    
    /// <summary>
    /// 이벤트 트리거 인터랙션 시작 (외부에서 호출 가능)
    /// </summary>
    /// <param name="interactable">상호작용할 객체</param>
    public void TriggerInteraction(IGimmickInteractable interactable)
    {
        if (interactable == null || !interactable.CanInteract || _isInteracting)
            return;
        
        _currentInteractable = interactable;
        StartInteraction();
    }
    
    /// <summary>
    /// 현재 상호작용 강제 종료
    /// </summary>
    public void ForceEndInteraction()
    {
        EndInteraction();
    }
}