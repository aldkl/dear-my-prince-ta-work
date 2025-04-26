using LogSystem;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 유니티의 RuntimeInitializeOnLoadMethod 어트리뷰트를 활용하여 
/// 게임 시작 시 모듈들을 초기화하는 클래스
/// </summary>
public static class RuntimeInitializer
{
    /// <summary>
    /// BeforeSceneLoad에서 호출되어 기본 시스템 초기화
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void InitializeBeforeSceneLoad()
    {
        Application.targetFrameRate = 60;
        var dataManager = DataLoaderInitializer.Instance;
        var sceneController = SceneController.Instance;
        var inputManager = InputManager.Instance;
        var battleController = BattleController.Instance;
        var uiDataManager = UIDataManager.Instance;
        battleController.Init();
        ZMovableItemEffect.gotItem = false;
    }

    // [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    // public static void InitializeAfterSceneLoad()
    // {
    //     
    // } 
}