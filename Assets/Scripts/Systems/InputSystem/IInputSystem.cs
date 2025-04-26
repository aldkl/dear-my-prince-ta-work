// 인풋 인터페이스 정의

using UnityEngine;

public interface IInputSystem
{
    bool GetKeyDown(InputKey inputKey);
    bool GetKey(InputKey inputKey);
    bool GetKeyUp(InputKey inputKey);
    Vector2 GetMovementInput();
    Vector2 GetMousePosition();
    Vector2 GetMouseDelta();
    bool GetMouseButtonDown(int button);
    bool GetMouseButton(int button);
    bool GetMouseButtonUp(int button);
    void Update();
}