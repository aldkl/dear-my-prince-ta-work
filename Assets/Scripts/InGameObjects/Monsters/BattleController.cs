using UnityEngine;

public class BattleController : Singleton<BattleController>
{
    // 게임 상태 정보
    public bool IsBattleActive { get; private set; } = false;

    private Player player;
    public Player Player
    {
        get
        {
            if(player == null)
                SetPlayer();
            return player;
        }
        set
        {
            player = value;
        }
    }
    // 이벤트 및 콜백
    public System.Action OnBattleStarted;
    public System.Action OnBattleEnded;
    private BattleUI battleUI;

    public override void Init()
    {
        base.Init();
        SceneController.Instance.AfterSceneLoad -= OnSceneLoad;
        SceneController.Instance.AfterSceneLoad += OnSceneLoad;
        var sceneData = Object.FindAnyObjectByType<SceneData>();
        if (sceneData && sceneData.sceneType == SceneType.Battle)
        {
            LoadBattleUI();
        }
    }

    
    private void OnSceneLoad(string sceneName)
    {
        var sceneData = Object.FindAnyObjectByType<SceneData>();
        if (sceneData && sceneData.sceneType == SceneType.Battle)
        {
            LoadBattleUI();
        }
    }

    private async void LoadBattleUI()
    {
        battleUI = await WidgetManager.Instance.GetWidgetAsync<BattleUI>("BattleUI");
        battleUI.Open();
    }

    private HPBar GetPlayerHPBar()
    {
        if (battleUI)
          return battleUI.GetHpBar();
        return null;
    }

    public void SetPlayer()
    {
        this.player = Object.FindAnyObjectByType<Player>();
        var bar = GetPlayerHPBar();
        if (player) 
            player.Init(bar);
    }
    /// <summary>
    /// 전투를 시작합니다.
    /// </summary>
    public void StartBattle()
    {
        IsBattleActive = true;
        OnBattleStarted?.Invoke();
        
        Debug.Log("전투 시작!");
    }
    
    /// <summary>
    /// 전투를 종료합니다.
    /// </summary>
    public void EndBattle()
    {
        IsBattleActive = false;
        OnBattleEnded?.Invoke();
        
        Debug.Log("전투 종료!");
    }
}
