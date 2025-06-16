using Cysharp.Threading.Tasks;
using LogSystem;
using Unity.Cinemachine;
using UnityEngine;

public class BattleController : Singleton<BattleController>
{
    // 게임 상태 정보
    public bool IsBattleActive { get; private set; } = false;

    private Player player;
    private const string PLAYER_ID = "11";
    public bool IsPlayerExist => player;
    // 이벤트 및 콜백
    public System.Action OnBattleStarted;
    public System.Action OnBattleEnded;
    private BattleUI battleUI;
    public bool IsBattleUIExist => battleUI;
    private BattleUI BattleUI => battleUI;
    public bool TryGetBattleUI(out BattleUI battleUI)
    {
        if (IsBattleUIExist)
        {
            battleUI = this.battleUI;
            return true;
        } 
        DevLog.LogError("BattleUI not found");
        battleUI = null;
        return false;
    }

    public override void Init()
    {
        base.Init();
        SceneController.Instance.AfterSceneLoad -= OnSceneLoad;
        SceneController.Instance.AfterSceneLoad += OnSceneLoad;
        var sceneData = Object.FindAnyObjectByType<SceneData>();
        if (GameSaveManager.Instance.CurrentSave == null && sceneData.sceneType == SceneType.Battle)
            GameSaveManager.Instance.ContinueGame();
        
        if (sceneData && sceneData.sceneType == SceneType.Battle)
        {
            LoadBattleUI().Forget();
        }
    }

    public async UniTask<Player> GetPlayer()
    {
        var sceneData = Object.FindAnyObjectByType<SceneData>();
        if (!sceneData || sceneData.sceneType != SceneType.Battle)
            return null;
        
        await UniTask.WaitUntil(() => GameSaveManager.Instance.CurrentSave != null);
        if (!player)
        {
            await SetPlayer();
        }
        return player;
    }

    private async UniTask SetPlayer()
    {
        var scenePlayers = Object.FindObjectsByType<Player>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        player = await SpawnPlayer();
        if(player)
            DeleteUnnecessaryPlayers(scenePlayers, player);
        
        if(!player)
            player = Object.FindAnyObjectByType<Player>();
        
        if(!player)
            DevLog.LogError("Player is Failed to Load");

        if(!battleUI)
          await LoadBattleUI();
        
        player.Init(battleUI.GetHpBar(), battleUI.GetSkillWidget());
        /*var virtualCamera = Object.FindAnyObjectByType<CinemachineCamera>();//TODO: 카메라메니저로 수정함. 혹시 몰라 투두 남김
        //virtualCamera.Follow = player.transform;
        virtualCamera.Follow = CameraManager.Instance.tar;*/
        
    }

    private async UniTask OnSceneLoad(SceneData sceneData)
    {
        sceneData = Object.FindAnyObjectByType<SceneData>();
        if (sceneData && sceneData.sceneType == SceneType.Battle)
        {
			StartBattle();
			LoadBattleUI().Forget();
        }
    }

    private async UniTask LoadBattleUI()
    {
		var worldUIContainer = await WidgetManager.Instance.GetWidgetAsync<WorldUIContainer>("WorldUIContainer");
		worldUIContainer.Open();

        battleUI = await WidgetManager.Instance.GetWidgetAsync<BattleUI>("BattleUI");
        battleUI.Open();
    }

    private HPBar GetPlayerHPBar()
    {
        if (battleUI)
          return battleUI.GetHpBar();
        return null;
    }

    // public async UniTask SetPlayer()
    // {
    //     if (!player)
    //     {
    //         DeleteUnnecessaryPlayers();
    //         player = await SpawnPlayer();
    //     }
    //     var bar = GetPlayerHPBar();
    //     if (player) 
    //         player.Init(bar);
    // }

    private static void DeleteUnnecessaryPlayers(Player[] scenePlayers, Player player)
    {
        if (scenePlayers.Length > 0)
        {
            for (int idx = 0; idx < scenePlayers.Length; idx++)
            {
                if(scenePlayers[idx] && player && scenePlayers[idx] != player)
                    Object.Destroy(scenePlayers[idx].gameObject);
            }
        }
    }

    private async UniTask<Player> SpawnPlayer()
    {
        var spawnerId = GameSaveManager.Instance.CurrentSave.World.LastSpawnerId;
        var monster = await MonsterSpawnManager.Instance.SpawnMonster(spawnerId, PLAYER_ID);
        return monster.GetComponent<Player>();
    }
    /// <summary>
    /// 전투를 시작합니다.
    /// </summary>
    public void StartBattle()
    {
        IsBattleActive = true;
        OnBattleStarted?.Invoke();
        var catchGaugeManager = CatchGaugeManager.Instance;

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

    public string GetSceneName()
    {
        throw new System.NotImplementedException();
    }

	public void DiePlayer()
	{
		if (BattleUI)
			BattleUI.ShowDiePopup();
	}
}
