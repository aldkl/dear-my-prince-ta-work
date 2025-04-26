// 인풋 인터페이스 정의

using LogSystem;
using UnityEngine;

// New Input System 사용 예제 (나중에 변경할 경우)
public class NewInputSystem : IInputSystem
{
    // 여기에 나중에 새로운 인풋 시스템 구현 (예: Unity's new Input System)
    // 지금은 예시만 제공

    public bool GetKeyDown(InputKey inputKey)
    {
        // 새 인풋 시스템 구현
        DevLog.Log($"New Input System: GetKeyDown - {inputKey}");
        return false;
    }

    public bool GetKey(InputKey inputKey)
    {
        // 새 인풋 시스템 구현
        return false;
    }

    public bool GetKeyUp(InputKey inputKey)
    {
        // 새 인풋 시스템 구현
        return false;
    }

    public Vector2 GetMovementInput()
    {
        // 새 인풋 시스템 구현
        DevLog.Log("New Input System: GetMovementInput");
        return Vector2.zero;
    }

    public Vector2 GetMousePosition()
    {
        // 새 인풋 시스템 구현
        return Vector2.zero;
    }

    public Vector2 GetMouseDelta()
    {
        // 새 인풋 시스템 구현
        return Vector2.zero;
    }

    public bool GetMouseButtonDown(int button)
    {
        // 새 인풋 시스템 구현
        return false;
    }

    public bool GetMouseButton(int button)
    {
        // 새 인풋 시스템 구현
        return false;
    }

    public bool GetMouseButtonUp(int button)
    {
        // 새 인풋 시스템 구현
        return false;
    }

    public void Update()
    {
        // 새 인풋 시스템 업데이트 로직
    }
}
