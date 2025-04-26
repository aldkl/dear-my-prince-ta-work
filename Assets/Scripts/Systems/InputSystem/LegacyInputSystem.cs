using System.Collections.Generic;
using UnityEngine;

public class LegacyInputSystem : IInputSystem
{
    private Dictionary<InputKey, KeyCode> keyBindings;

    public LegacyInputSystem()
    {
        InitializeDefaultKeyBindings();
    }

    private void InitializeDefaultKeyBindings()
    {
        keyBindings = new Dictionary<InputKey, KeyCode>
        {
            { InputKey.MoveUp, KeyCode.W },
            { InputKey.MoveDown, KeyCode.S },
            { InputKey.MoveLeft, KeyCode.A },
            { InputKey.MoveRight, KeyCode.D },
            { InputKey.Space, KeyCode.Space },
            { InputKey.MouseLeft, KeyCode.Mouse0 },  // 마우스 왼쪽
            { InputKey.MouseRight, KeyCode.Mouse1 }, // 마우스 오른쪽
            { InputKey.QuickChange1, KeyCode.Alpha1 },
            { InputKey.QuickChange2, KeyCode.Alpha2 },
            { InputKey.Esc, KeyCode.Escape },
            { InputKey.Sprint, KeyCode.LeftShift },
            { InputKey.Attack, KeyCode.Mouse0 },
            { InputKey.Crouch, KeyCode.LeftControl },
            { InputKey.Inventory, KeyCode.I },
            { InputKey.Cancel, KeyCode.Q },
        };
    }

    public bool GetKeyDown(InputKey inputKey)
    {
        if (keyBindings.TryGetValue(inputKey, out KeyCode keyCode))
        {
            return Input.GetKeyDown(keyCode);
        }
        return false;
    }

    public bool GetKey(InputKey inputKey)
    {
        if (keyBindings.TryGetValue(inputKey, out KeyCode keyCode))
        {
            return Input.GetKey(keyCode);
        }
        return false;
    }

    public bool GetKeyUp(InputKey inputKey)
    {
        if (keyBindings.TryGetValue(inputKey, out KeyCode keyCode))
        {
            return Input.GetKeyUp(keyCode);
        }
        return false;
    }

    public Vector2 GetMovementInput()
    {
        float horizontal = 0;
        float vertical = 0;

        // WASD 움직임
        if (Input.GetKey(keyBindings[InputKey.MoveRight])) horizontal += 1;
        if (Input.GetKey(keyBindings[InputKey.MoveLeft])) horizontal -= 1;
        if (Input.GetKey(keyBindings[InputKey.MoveUp])) vertical += 1;
        if (Input.GetKey(keyBindings[InputKey.MoveDown])) vertical -= 1;

        // 방향키 움직임도 추가
        if (Input.GetKey(KeyCode.RightArrow)) horizontal += 1;
        if (Input.GetKey(KeyCode.LeftArrow)) horizontal -= 1;
        if (Input.GetKey(KeyCode.UpArrow)) vertical += 1;
        if (Input.GetKey(KeyCode.DownArrow)) vertical -= 1;

        return new Vector2(horizontal, vertical).normalized;
    }

    public Vector2 GetMousePosition()
    {
        return Input.mousePosition;
    }

    public Vector2 GetMouseDelta()
    {
        return new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
    }

    public bool GetMouseButtonDown(int button)
    {
        return Input.GetMouseButtonDown(button);
    }

    public bool GetMouseButton(int button)
    {
        return Input.GetMouseButton(button);
    }

    public bool GetMouseButtonUp(int button)
    {
        return Input.GetMouseButtonUp(button);
    }

    public void Update()
    {
        // 인풋 시스템의 추가 업데이트 로직이 필요하면 여기에 구현
    }

    // 키 바인딩 변경 메서드
    public void ChangeKeyBinding(InputKey action, KeyCode newKey)
    {
        if (keyBindings.ContainsKey(action))
        {
            keyBindings[action] = newKey;
            Debug.Log($"키 바인딩 변경: {action} -> {newKey}");
        }
    }

    // 현재 키 바인딩 가져오기
    public KeyCode GetCurrentBinding(InputKey action)
    {
        if (keyBindings.TryGetValue(action, out KeyCode keyCode))
        {
            return keyCode;
        }
        return KeyCode.None;
    }

    // 모든 키 바인딩 리셋
    public void ResetToDefaultBindings()
    {
        InitializeDefaultKeyBindings();
        Debug.Log("모든 키 바인딩이 기본값으로 재설정되었습니다.");
    }
}