// ModelController.cs
using UnityEngine;

public class ModelController : MonoBehaviour
{
    private float _currentRotation = 0f;
    
    public float CurrentRotation => _currentRotation;

    private void Start()
    {
        // 시작 시 현재 회전값 초기화
        Vector3 rot = transform.rotation.eulerAngles;
        _currentRotation = rot.y;
    }

    public void RotateByDegrees(float degrees)
    {
        _currentRotation = (_currentRotation + degrees) % 360f;
        if (_currentRotation < 0) _currentRotation += 360f;
        
        transform.rotation = Quaternion.Euler(0, _currentRotation, 0);
    }

    public void SetRotation(float degrees)
    {
        _currentRotation = degrees % 360f;
        if (_currentRotation < 0) _currentRotation += 360f;
        
        transform.rotation = Quaternion.Euler(0, _currentRotation, 0);
    }

    public void ResetRotation()
    {
        _currentRotation = 0f;
        transform.rotation = Quaternion.identity;
    }

    public void Rotate90Clockwise()
    {
        RotateByDegrees(90f);
    }

    public void Rotate90CounterClockwise()
    {
        RotateByDegrees(-90f);
    }

    public void Rotate5Clockwise()
    {
        RotateByDegrees(5f);
    }

    public void Rotate5CounterClockwise()
    {
        RotateByDegrees(-5f);
    }

    private void OnDestroy()
    {
        #if UNITY_EDITOR
        // 모델이 삭제될 때 애니메이션 매니저에서 등록 해제
        AnimationEditorManager.Instance.UnregisterModel(gameObject);
        #endif
    }
}