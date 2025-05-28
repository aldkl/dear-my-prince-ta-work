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
            var allSpawnData = SpawnDataRepository.GetAll();
            int preloadCount = MonsterPoolManager.Instance.GetDefaultPreloadCount(SpawnType);
            
            foreach (var spawnData in allSpawnData)
            {
                await MonsterPoolManager.Instance.PreloadPool(spawnData.GetPath(), preloadCount);
            }
        }
        catch (Exception ex)
        {
            DevLog.LogWarning($"Failed to preload player pools in {gameObject.name}: {ex.Message}");
        }
    }

    public async UniTask<GameObject> Spawn(string spawnId)
    {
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
