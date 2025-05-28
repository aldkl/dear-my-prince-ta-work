using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// 스위치형 레버 메커니즘 구현 클래스
/// </summary>
public class LeverMechanism : MonoBehaviour, IGimmickInteractable
{
    /// <summary>
    /// 레버 회전축 트랜스폼
    /// </summary>
    [SerializeField] private Transform leverPivot;
    
    /// <summary>
    /// 레버 손잡이 트랜스폼
    /// </summary>
    [SerializeField] private Transform leverHandle;
    
    /// <summary>
    /// 왼쪽 위치 각도 (도)
    /// </summary>
    [SerializeField] private float leftAngle = -45f;
    
    /// <summary>
    /// 오른쪽 위치 각도 (도)
    /// </summary>
    [SerializeField] private float rightAngle = 45f;
    
    /// <summary>
    /// 스냅 애니메이션 속도
    /// </summary>
    [SerializeField] private float snapSpeed = 10f;
    
    /// <summary>
    /// 레버 회전 축 (로컬 기준)
    /// </summary>
    [SerializeField] private Vector3 rotationAxis = Vector3.forward;
    
    /// <summary>
    /// 상호작용 가능한 레이어 마스크
    /// </summary>
    [SerializeField] private LayerMask interactableLayer;
    
    /// <summary>
    /// 스냅 후 상호작용 해제 지연 시간
    /// </summary>
    [SerializeField] private float interactionReleaseDelay = 0.1f;
    
    /// <summary>
    /// 최대 스냅 가능 횟수 (0 = 무제한)
    /// </summary>
    [SerializeField] private int maxSnapCount = 0;
    
    /// <summary>
    /// 디버그 기즈모 표시 여부
    /// </summary>
    [SerializeField] private bool showDebugGizmos = true;
    
    /// <summary>
    /// 상호작용 가능 여부
    /// </summary>
    public bool CanInteract { get; private set; } = true;
    
    /// <summary>
    /// 레버 상태 변경 시 호출될 액션 (true: 오른쪽, false: 왼쪽)
    /// </summary>
    public Action<bool> OnLeverSwitched;
    
    /// <summary>
    /// 레버 스냅 완료 시 호출될 액션
    /// </summary>
    public Action OnLeverSnapped;
    
    /// <summary>
    /// 레버 위치 변경 시 호출될 액션 (현재 각도 전달)
    /// </summary>
    public Action<float> OnLeverAngleChanged;
    
    /// <summary>
    /// 스냅 횟수 소진 시 호출될 액션
    /// </summary>
    public Action OnSnapCountExhausted;
    
    public enum LeverState
    {
        Left,
        Right,
        Snapping
    }
    
    private bool _isInteracting;
    private float _currentAngle;
    private LeverState _currentState;
    private LeverState _targetState;
    private Camera _mainCamera;
    private Vector3 _normalizedRotationAxis;
    private Coroutine _snapCoroutine;
    private int _currentSnapCount;
    private Vector3 _interactionStartMouseWorldPos;
    private float _interactionStartAngle;
    private Plane _interactionPlane;
    
    /// <summary>
    /// 현재 레버 상태
    /// </summary>
    public LeverState CurrentState => _currentState;
    
    /// <summary>
    /// 현재 레버가 오른쪽 위치에 있는지 여부
    /// </summary>
    public bool IsRightPosition => _currentState == LeverState.Right;
    
    /// <summary>
    /// 현재 스냅 횟수
    /// </summary>
    public int CurrentSnapCount => _currentSnapCount;
    
    /// <summary>
    /// 남은 스냅 횟수 (무제한인 경우 -1 반환)
    /// </summary>
    public int RemainingSnapCount => maxSnapCount == 0 ? -1 : maxSnapCount - _currentSnapCount;
    
    /// <summary>
    /// 스냅 가능 여부
    /// </summary>
    public bool CanSnap => maxSnapCount == 0 || _currentSnapCount < maxSnapCount;
    
    private void Start()
    {
        _mainCamera = Camera.main;
        _normalizedRotationAxis = rotationAxis.normalized;
        
        _currentState = LeverState.Right;
        _targetState = LeverState.Right;
        _currentAngle = rightAngle;
        
        ApplyRotation(_currentAngle);
    }
    
    /// <summary>
    /// 상호작용 시작 처리
    /// </summary>
    public void BeginInteraction(Vector3 screenPosition)
    {
        if (!CanInteract || _currentState == LeverState.Snapping) return;
        
        if (!CanSnap)
        {
            OnSnapCountExhausted?.Invoke();
            return;
        }
        
        if (!IsLeverHandleClicked(screenPosition)) return;
        
        _isInteracting = true;
        
        if (_snapCoroutine != null)
        {
            StopCoroutine(_snapCoroutine);
            _snapCoroutine = null;
        }
        
        Ray ray = _mainCamera.ScreenPointToRay(screenPosition);
        Vector3 worldAxis = leverPivot.TransformDirection(_normalizedRotationAxis);
        _interactionPlane = new Plane(worldAxis, leverPivot.position);
        
        float enter;
        if (_interactionPlane.Raycast(ray, out enter))
        {
            _interactionStartMouseWorldPos = ray.GetPoint(enter);
            _interactionStartAngle = _currentAngle;
        }
    }
    
    /// <summary>
    /// 상호작용 업데이트 처리
    /// </summary>
    public void UpdateInteraction(Vector3 screenPosition)
    {
        if (!_isInteracting || !CanInteract) return;
        
        Ray ray = _mainCamera.ScreenPointToRay(screenPosition);
        float enter;
        
        if (_interactionPlane.Raycast(ray, out enter))
        {
            Vector3 currentMouseWorldPos = ray.GetPoint(enter);
            
            Vector3 startDir = (_interactionStartMouseWorldPos - leverPivot.position).normalized;
            Vector3 currentDir = (currentMouseWorldPos - leverPivot.position).normalized;
            
            Vector3 worldAxis = leverPivot.TransformDirection(_normalizedRotationAxis);
            
            float angleDelta = Vector3.SignedAngle(startDir, currentDir, worldAxis);
            
            float targetAngle = _interactionStartAngle + angleDelta;
            targetAngle = Mathf.Clamp(targetAngle, leftAngle, rightAngle);
            
            _currentAngle = targetAngle;
            ApplyRotation(_currentAngle);
            
            OnLeverAngleChanged?.Invoke(_currentAngle);
            
            CheckForStateChange();
        }
    }
    
    /// <summary>
    /// 상태 변경 체크
    /// </summary>
    private void CheckForStateChange()
    {
        float centerAngle = (leftAngle + rightAngle) * 0.5f;
        float threshold = Mathf.Abs(rightAngle - leftAngle) * 0.4f;
        
        if (_currentState == LeverState.Left && _currentAngle > centerAngle + threshold)
        {
            _targetState = LeverState.Right;
            StartSnap();
        }
        else if (_currentState == LeverState.Right && _currentAngle < centerAngle - threshold)
        {
            _targetState = LeverState.Left;
            StartSnap();
        }
    }
    
    /// <summary>
    /// 상호작용 종료 처리
    /// </summary>
    public void EndInteraction()
    {
        if (!_isInteracting) return;
        
        _isInteracting = false;
        
        if (_currentState != LeverState.Snapping)
        {
            float centerAngle = (leftAngle + rightAngle) * 0.5f;
            _targetState = _currentAngle > centerAngle ? LeverState.Right : LeverState.Left;
            StartSnap();
        }
    }
    
    /// <summary>
    /// 레버를 특정 상태로 설정
    /// </summary>
    public void SetLeverState(LeverState state, bool animate = true)
    {
        if (state == LeverState.Snapping) return;
        
        _targetState = state;
        
        if (animate)
        {
            StartSnap();
        }
        else
        {
            _currentState = state;
            _currentAngle = state == LeverState.Left ? leftAngle : rightAngle;
            ApplyRotation(_currentAngle);
            OnLeverAngleChanged?.Invoke(_currentAngle);
        }
    }
    
    /// <summary>
    /// 레버 상태를 토글
    /// </summary>
    public void ToggleLever(bool animate = true)
    {
        LeverState newState = _currentState == LeverState.Left ? LeverState.Right : LeverState.Left;
        SetLeverState(newState, animate);
    }
    
    /// <summary>
    /// 스냅 애니메이션 시작
    /// </summary>
    private void StartSnap()
    {
        if (_snapCoroutine != null)
        {
            StopCoroutine(_snapCoroutine);
        }
        
        _snapCoroutine = StartCoroutine(SnapToPosition());
    }
    
    /// <summary>
    /// 위치로 스냅하는 코루틴
    /// </summary>
    private IEnumerator SnapToPosition()
    {
        LeverState previousState = _currentState;
        _currentState = LeverState.Snapping;
        
        float targetAngle = _targetState == LeverState.Left ? leftAngle : rightAngle;
        float startAngle = _currentAngle;
        float elapsed = 0f;
        float duration = Mathf.Abs(targetAngle - startAngle) / (snapSpeed * 45f);
        
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            
            t = Mathf.SmoothStep(0f, 1f, t);
            
            _currentAngle = Mathf.Lerp(startAngle, targetAngle, t);
            ApplyRotation(_currentAngle);
            OnLeverAngleChanged?.Invoke(_currentAngle);
            
            yield return null;
        }
        
        _currentAngle = targetAngle;
        ApplyRotation(_currentAngle);
        OnLeverAngleChanged?.Invoke(_currentAngle);
        
        _currentState = _targetState;
        
        if (previousState != _targetState && previousState != LeverState.Snapping)
        {
            _currentSnapCount++;
            OnLeverSwitched?.Invoke(_currentState == LeverState.Right);
        }
        
        OnLeverSnapped?.Invoke();
        
        _snapCoroutine = null;
        
        if (_isInteracting)
        {
            yield return new WaitForSeconds(interactionReleaseDelay);
            _isInteracting = false;
        }
    }
    
    /// <summary>
    /// 레버 회전 각도 적용
    /// </summary>
    private void ApplyRotation(float angle)
    {
        Quaternion targetRotation = Quaternion.AngleAxis(angle, _normalizedRotationAxis);
        leverPivot.localRotation = targetRotation;
    }
    
    /// <summary>
    /// 레버 손잡이가 클릭되었는지 확인
    /// </summary>
    private bool IsLeverHandleClicked(Vector3 screenPosition)
    {
        Ray ray = _mainCamera.ScreenPointToRay(screenPosition);
        RaycastHit hit;
        
        if (Physics.Raycast(ray, out hit, Mathf.Infinity, interactableLayer))
        {
            return hit.transform == leverHandle || hit.transform.IsChildOf(leverHandle);
        }
        
        return false;
    }
    
    /// <summary>
    /// 스냅 횟수 리셋
    /// </summary>
    public void ResetSnapCount()
    {
        _currentSnapCount = 0;
    }
    
    /// <summary>
    /// 스냅 횟수 설정
    /// </summary>
    public void SetSnapCount(int count)
    {
        _currentSnapCount = Mathf.Max(0, count);
    }
    
    /// <summary>
    /// 디버그 기즈모 그리기
    /// </summary>
    private void OnDrawGizmos()
    {
        if (!showDebugGizmos || leverPivot == null) return;
        
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(leverPivot.position, 0.1f);
        
        Vector3 axisDirection = leverPivot.TransformDirection(rotationAxis.normalized);
        Gizmos.color = Color.blue;
        Gizmos.DrawRay(leverPivot.position, axisDirection * 0.5f);
        
        Vector3 leftDir = Quaternion.AngleAxis(leftAngle, axisDirection) * leverPivot.forward;
        Vector3 rightDir = Quaternion.AngleAxis(rightAngle, axisDirection) * leverPivot.forward;
        
        Gizmos.color = Color.red;
        Gizmos.DrawRay(leverPivot.position, leftDir * 0.3f);
        
        Gizmos.color = Color.green;
        Gizmos.DrawRay(leverPivot.position, rightDir * 0.3f);
        
        float centerAngle = (leftAngle + rightAngle) * 0.5f;
        Vector3 centerDir = Quaternion.AngleAxis(centerAngle, axisDirection) * leverPivot.forward;
        Gizmos.color = Color.white;
        Gizmos.DrawRay(leverPivot.position, centerDir * 0.25f);
        
        if (Application.isPlaying)
        {
            Gizmos.color = _currentState == LeverState.Left ? Color.red : 
                          _currentState == LeverState.Right ? Color.green : Color.yellow;
            Gizmos.DrawWireCube(leverPivot.position + Vector3.up * 0.5f, Vector3.one * 0.1f);
        }
    }
    
    /// <summary>
    /// 디버그 정보 표시
    /// </summary>
    private void OnDrawGizmosSelected()
    {
        if (!Application.isPlaying || leverPivot == null) return;
        
        Vector3 axisDirection = leverPivot.TransformDirection(rotationAxis.normalized);
        Vector3 currentDir = Quaternion.AngleAxis(_currentAngle, axisDirection) * leverPivot.forward;
        
        Gizmos.color = Color.cyan;
        Gizmos.DrawRay(leverPivot.position, currentDir * 0.4f);
    }
}