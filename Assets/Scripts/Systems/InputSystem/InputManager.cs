using LogSystem;
using UnityEngine;

public class InputManager : MonoBehaviourSingleton<InputManager>
{
    private IInputSystem _currentInputSystem;

    public IInputSystem CurrentInputSystem => _currentInputSystem;

    private void Awake()
    {
        // 기본 인풋 시스템 초기화
        _currentInputSystem = new LegacyInputSystem();
    }

    // 인풋 시스템 변경 메서드
    public void ChangeInputSystem(IInputSystem newInputSystem)
    {
        _currentInputSystem = newInputSystem;
        DevLog.Log($"인풋 시스템 변경됨: {newInputSystem.GetType().Name}");
    }

    private void Update()
    {
        _currentInputSystem.Update();
    }

    // 편의성 메서드들
    public bool GetKeyDown(InputKey inputKey)
    {
        bool result = _currentInputSystem.GetKeyDown(inputKey);
        if (result) Debug.Log($"Key Down: {inputKey}");
        return result;
    }

    public bool GetKey(InputKey inputKey)
    {
        return _currentInputSystem.GetKey(inputKey);
    }

    public bool GetKeyUp(InputKey inputKey)
    {
        bool result = _currentInputSystem.GetKeyUp(inputKey);
        if (result) Debug.Log($"Key Up: {inputKey}");
        return result;
    }

    public Vector2 GetMovementInput()
    {
        Vector2 movement = _currentInputSystem.GetMovementInput();
        if(movement.magnitude < 0.1f) 
            return Vector2.zero;
        return movement;
    }

    public Vector2 GetMousePosition()
    {
        return _currentInputSystem.GetMousePosition();
    }

    public Vector2 GetMouseDelta()
    {
        return _currentInputSystem.GetMouseDelta();
    }

    public bool GetMouseButtonDown(InputKey key)
    {
        var mouseIdx = 0;
        if (!TryGetMouseIdx(key, ref mouseIdx)) 
            return false;
        
        bool result = _currentInputSystem.GetMouseButtonDown(mouseIdx);
        if (result) Debug.Log($"Mouse Button Down: {key}");
        return result;
    }

    public bool GetMouseButton(InputKey key)
    {
        var mouseIdx = 0;
        if (!TryGetMouseIdx(key, ref mouseIdx)) 
            return false;
        
        return _currentInputSystem.GetMouseButton(mouseIdx);
    }

    public bool GetMouseButtonUp(InputKey key)
    {
        var mouseIdx = 0;
        if (!TryGetMouseIdx(key, ref mouseIdx)) 
            return false;
        
        bool result = _currentInputSystem.GetMouseButtonUp(mouseIdx);
        if (result) DevLog.Log($"Mouse Button Up: {key}");
        return result;
    }

    private static bool TryGetMouseIdx(InputKey key, ref int mouseIdx)
    {
        switch (key)
        {
            case InputKey.MouseLeft:
                mouseIdx = 0;
                break;
            case InputKey.MouseRight:
                mouseIdx = 1;
                break;
            default:
                DevLog.LogError($"Input Key: {key} Not Supported");
                return false;
        }

        return true;
    }
}