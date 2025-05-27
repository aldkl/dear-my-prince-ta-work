using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// RuntimeAnimationController들의 업데이트를 관리하는 싱글톤 매니저
/// MonoBehaviour를 상속받아 Unity의 Update 루프에 연결
/// </summary>
public class RuntimeAnimationUpdater : MonoBehaviourSingleton<RuntimeAnimationUpdater>
{
    private readonly List<RuntimeAnimationController> _controllers = new List<RuntimeAnimationController>();

    void Update()
    {
        // 등록된 모든 컨트롤러 업데이트
        for (int i = _controllers.Count - 1; i >= 0; i--)
        {
            if (_controllers[i] != null)
            {
                _controllers[i].OnUpdate();
            }
            else
            {
                // null 컨트롤러 제거
                _controllers.RemoveAt(i);
            }
        }
    }

    /// <summary>
    /// 컨트롤러를 업데이트 루프에 등록
    /// </summary>
    public void RegisterController(RuntimeAnimationController controller)
    {
        if (controller != null && !_controllers.Contains(controller))
        {
            _controllers.Add(controller);
        }
    }

    /// <summary>
    /// 컨트롤러를 업데이트 루프에서 제거
    /// </summary>
    public void UnregisterController(RuntimeAnimationController controller)
    {
        if (controller != null && _controllers.Contains(controller))
        {
            _controllers.Remove(controller);
            Debug.Log($"[RuntimeAnimationUpdater] Unregistered controller. Total: {_controllers.Count}");
        }
    }
}