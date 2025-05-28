using System;
using Cysharp.Threading.Tasks;
using LogSystem;
using Unity.Behavior;
using UnityEngine;

public enum SpawnType
{
    Normal,
    Boss,
    Player,
}
// 공통 인터페이스
public interface IBaseSpawner
{
    SpawnType SpawnType { get; }
    UniTask<GameObject> Spawn(string spawnId);
    string GetSpawnerId();
}

// 기존 인터페이스는 이를 확장
public interface ISpawner<TSpawnData, TSpawnTarget> : IBaseSpawner
    where TSpawnData : class, new() 
    where TSpawnTarget : class, new()
{
    IDataRepository<TSpawnData> SpawnDataRepository { get; }
    IDataRepository<TSpawnTarget> SpawnTargetRepository { get; }
}

public class SpawnData : ILoadableResource, IDependentData
{
    public string Id { get; set; }
    public string Path { get; set; }
    public string MonsterData_Id { get; set; }
    public string GetPath() => Path;
    public void RegisterDependencies(DataManager dataManager)
    {
        dataManager.RegisterDependency<SpawnData, MonsterData>();
    }

    public bool ResolveDependencies(DataManager dataManager)
    {
        return true;
    }
}

/// <summary>
/// 풀링을 사용하는 MonsterSpawner
/// </summary>
public class MonsterSpawner : MonoBehaviour, IBaseSpawner
{
    [SerializeField] private string spawnerId;
    [SerializeField] private Transform returnPosition;
    
    public SpawnType SpawnType { get; set; } = SpawnType.Normal;
    
    public IDataRepository<SpawnData> SpawnDataRepository => DataManager.Instance.GetRepository<SpawnData>();
    public IDataRepository<MonsterData> SpawnTargetRepository => DataManager.Instance.GetRepository<MonsterData>();

    private void Start()
    {
        PreloadMyPools().Forget();
    }

    /// <summary>
    /// 이 스포너가 사용할 풀들을 미리 생성합니다.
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
            DevLog.LogWarning($"Failed to preload pools in {gameObject.name}: {ex.Message}");
        }
    }

    public async UniTask<GameObject> Spawn(string spawnId)
    {
        var spawnData = SpawnDataRepository.Find(data => data.Id == spawnId);
        var spawnTarget = SpawnTargetRepository.Find(data => data.Mob_Code == spawnData.MonsterData_Id);
        
        var goInst = await MonsterPoolManager.Instance.GetPooledMonster(spawnData.GetPath(), transform);
        
        if (goInst.TryGetComponent<MonsterBase>(out var monsterBase))
        {
            monsterBase.MaxHealth = spawnTarget.Mob_Hp;
            monsterBase.MaxStun = spawnTarget.Mob_StunPoint;
            monsterBase.MoveSpeed = spawnTarget.Mob_MoveSpeed;
            monsterBase.AttackSpeed = spawnTarget.Mob_AttackSpeed / 100f;
            monsterBase.AttackDelayTime = spawnTarget.Mob_AttackDelayTime;
            monsterBase.AttackRange = 1.2f;
            monsterBase.OriginalPosition = returnPosition.position;

            await monsterBase.Init();
        }
        
        return goInst;
    }

    public string GetSpawnerId()
    {
        return string.IsNullOrEmpty(spawnerId) ? gameObject.name : spawnerId;
    }

    public Transform GetTransform() => transform;
    public Transform GetReturnPosition() => returnPosition;
}

[Serializable]
public class MonsterData
{
    public int Mob_Type { get; set; }
    public int Mob_Variation { get; set; }
    public string Mob_Code { get; set; }
    public string Mob_Name { get; set; }
    public int Mob_Rank { get; set; }
    public int Mob_Hp { get; set; }
    public int Mob_TargetRange { get; set; }
    public int Mob_StunPoint { get; set; }
    public float Mob_StunTime { get; set; }
    public float Mob_CatchTime { get; set; }
    public float Mob_AttackSpeed { get; set; }
    public float Mob_AttackDelayTime { get; set; }
    public float Mob_MoveSpeed { get; set; }
    public int Mob_ObjectBaseDmg { get; set; }
    public int Mob_ObjectBaseDmg2 { get; set; }
    public string Mob_Pattern1 { get; set; }
    public string Mob_Pattern2 { get; set; }
    public string Mob_Pattern3 { get; set; }
}


