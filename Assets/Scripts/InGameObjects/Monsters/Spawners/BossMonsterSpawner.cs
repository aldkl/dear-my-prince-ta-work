using System;
using Cysharp.Threading.Tasks;
using LogSystem;
using UnityEngine;

public class BossSpawner : MonoBehaviour, IBaseSpawner
{
    [SerializeField] private string spawnerId;
    
    public SpawnType SpawnType { get; set; } = SpawnType.Boss;

    public IDataRepository<BossSpawnData> SpawnDataRepository => DataManager.Instance.GetRepository<BossSpawnData>();
    public IDataRepository<MonsterData> SpawnTargetRepository => DataManager.Instance.GetRepository<MonsterData>();

    private void Start()
    {
        PreloadMyPools().Forget();
    }

    /// <summary>
    /// 보스 풀을 1개씩 미리 생성합니다.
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
            DevLog.LogWarning($"Failed to preload boss pools in {gameObject.name}: {ex.Message}");
        }
    }

    public async UniTask<GameObject> Spawn(string spawnId)
    {
        var spawnData = SpawnDataRepository.Find(data => data.Id == spawnId);
        var spawnTarget = SpawnTargetRepository.Find(data => data.Mob_Code == spawnData.Id);
        
        var goInst = await MonsterPoolManager.Instance.GetPooledMonster(spawnData.GetPath(), transform);
        
        if (goInst.TryGetComponent<MonsterBase>(out var monsterBase))
        {
            monsterBase.MaxHealth = spawnTarget.Mob_Hp;
            monsterBase.MoveSpeed = spawnTarget.Mob_MoveSpeed;
            monsterBase.AttackSpeed = spawnTarget.Mob_AttackSpeed;
            monsterBase.AttackDelayTime = spawnTarget.Mob_AttackDelayTime;
            monsterBase.MaxStun = spawnTarget.Mob_StunPoint;

            await monsterBase.Init();
        }
        
        return goInst;
    }

    public string GetSpawnerId()
    {
        return string.IsNullOrEmpty(spawnerId) ? gameObject.name : spawnerId;
    }

    public Transform GetTransform() => transform;
    public Transform GetReturnPosition() => transform;
}
public class BossSpawnData: ILoadableResource
{
    public string GetPath()
    {
        throw new NotImplementedException();
    }

    public string Id { get; set; }
}