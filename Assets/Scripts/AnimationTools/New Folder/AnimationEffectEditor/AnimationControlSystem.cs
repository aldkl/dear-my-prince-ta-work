using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif
// 애니메이션 제어 시스템의 팩토리 및 싱글톤 구현
public class AnimationControlSystem
{
    private static IAnimationControlSystem _instance;

    public static IAnimationControlSystem Instance
    {
        get
        {
            if (_instance == null)
            {
                // 환경에 따라 적절한 컨트롤러 생성
#if UNITY_EDITOR
                if (!Application.isPlaying)
                {
                    _instance = new EditorAnimationController();
                }
                else
#endif
                {
                    _instance = new RuntimeAnimationController();
                }
            }
            return _instance;
        }
    }

    // 인스턴스 재설정 (테스트 또는 플레이모드 전환 용)
    public static void ResetInstance()
    {
        _instance = null;
    }
}
#if UNITY_EDITOR
[InitializeOnLoad]
public class AnimationControlSystemEditor
{
    static AnimationControlSystemEditor()
    {
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
    }

    private static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredEditMode || state == PlayModeStateChange.EnteredPlayMode)
        {
            AnimationControlSystem.ResetInstance();
        }
    }
}
#endif