using System;
using Cysharp.Threading.Tasks;
using LogSystem;
using UnityEngine;

public class PlayerSpawner : MonoBehaviour, IBaseSpawner
{
    [SerializeField] private bool useUniqueSpawnId;
    [SerializeField] private string uniqueSpawnId;
    [SerializeField] private Transform spawnPosition;
    
    public SpawnType SpawnType { get; set; } = SpawnType.Player;
    
    public IDataRepository<SpawnData> SpawnDataRepository => DataManager.Instance.GetRepository<SpawnData>();
    public IDataRepository<CharacterData> SpawnTargetRepository => DataManager.Instance.GetRepository<CharacterData>();

    private void Start()
    {
        PreloadMyPools().Forget();
    }

    /// <summary>
    /// 플레이어 풀을 1개씩 미리 생성합니다.
    /// </summary>
    private async UniTask PreloadMyPools()
    {
        try
        {
            await WaitForDependencies();
            
            var allSpawnData = SpawnDataRepository.GetAll();
            int preloadCount = MonsterPoolManager.Instance.GetDefaultPreloadCount(SpawnType);
            
            foreach (var spawnData in allSpawnData)
            {
                if (!string.IsNullOrEmpty(spawnData.GetPath()))
                {
                    await MonsterPoolManager.Instance.PreloadPool(spawnData.GetPath(), preloadCount);
                }
            }
        }
        catch (Exception ex)
        {
            DevLog.LogWarning($"Failed to preload player pools in {gameObject.name}: {ex.Message}");
        }
    }

    /// <summary>
    /// 필요한 의존성들이 준비될 때까지 대기합니다.
    /// </summary>
    private async UniTask WaitForDependencies()
    {
        const int maxAttempts = 100;
        const int checkIntervalMs = 100;
        int attempts = 0;
        
        while (attempts < maxAttempts)
        {
            if (AreDependenciesReady())
            {
                return;
            }
            
            attempts++;
            await DelayUtils.DelayMilliseconds(checkIntervalMs, null);
        }
        
        throw new TimeoutException("Player spawner dependencies not ready within timeout period");
    }

    /// <summary>
    /// 모든 의존성이 준비되었는지 확인합니다.
    /// </summary>
    private bool AreDependenciesReady()
    {
        return DataManager.Instance != null && 
               MonsterPoolManager.Instance != null &&
               SpawnDataRepository != null &&
               SpawnTargetRepository != null &&
               SpawnDataRepository.GetAll() != null;
    }

    public async UniTask<GameObject> Spawn(string spawnId)
    {
        if (BattleController.Instance.IsPlayerExist)
        {
            DevLog.LogError("player is exist");
            var player = await BattleController.Instance.GetPlayer();
            player.transform.position = spawnPosition.position;
            player.CameraSet();//TODO 구조 수정 필요
            return player.gameObject;
        }
        
        var spawnData = SpawnDataRepository.Find(data => data.Id == spawnId);
        var spawnTarget = SpawnTargetRepository.Find(data => data.Char_Code == int.Parse(spawnData.MonsterData_Id));
        
        var goInst = await MonsterPoolManager.Instance.GetPooledMonster(spawnData.GetPath(), transform);
        goInst.transform.position = spawnPosition.position;
        
        return goInst;
    }

    public string GetSpawnerId()
    {
        return useUniqueSpawnId ? uniqueSpawnId : gameObject.name;
    }

    public Transform GetTransform() => transform;
    public Transform GetReturnPosition() => spawnPosition;
}