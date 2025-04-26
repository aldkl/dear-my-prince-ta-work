using System;
using Unity.Behavior;
using UnityEngine;

public enum SpawnType
{
    Normal,
    Boss,
}
public interface ISpawner<SpawnData, SpawnTarget> 
    where SpawnData : class, new() where SpawnTarget : class, new()
{
    public SpawnType SpawnType { get; set;}
    public IDataRepository<SpawnData> SpawnDataRepository { get; }
    public IDataRepository<SpawnTarget> SpawnTargetRepository { get; }
    public void Spawn(string spawnId);
    public string GetSpawnerId();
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
public class MonsterSpawner : MonoBehaviour, ISpawner<SpawnData, MonsterData>
{
    private string spawnId;
    [SerializeField] private bool useUniqueSpawnId;
    [SerializeField] string uniqueSpawnId;
    private string SpawnId => spawnId ?? gameObject.GetInstanceID().ToString();
    public SpawnType SpawnType { get; set; } = SpawnType.Normal;
    public IDataRepository<SpawnData> SpawnDataRepository => DataManager.Instance.GetRepository<SpawnData>();
    public IDataRepository<MonsterData> SpawnTargetRepository => DataManager.Instance.GetRepository<MonsterData>();

    public async void Spawn(string spawnId)
    {
        var spawnData = SpawnDataRepository.Find(data => data.Id == spawnId);
        var spawnTarget = SpawnTargetRepository.Find(data => data.Mob_Code == spawnData.MonsterData_Id);
        var go = await DataManager.Instance.GetLoader().LoadAsync<GameObject>(spawnData.GetPath());
        var goInst = Instantiate(go, transform);
        if (goInst.TryGetComponent<MonsterBase>(out var monsterBase))
        {
            monsterBase.MaxHealth = spawnTarget.Mob_Hp;
            monsterBase.MaxStun = spawnTarget.Mob_StunPoint;
            monsterBase.MoveSpeed = spawnTarget.Mob_MoveSpeed;
            monsterBase.AttackSpeed = spawnTarget.Mob_AttackSpeed / 100f;
            monsterBase.AttackRange = 1.2f;
            //,..

            monsterBase.Init();
        }
        
    }

    public string GetSpawnerId()
    {
        return useUniqueSpawnId ? uniqueSpawnId : gameObject.name;
    }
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
    public float Mob_MoveSpeed { get; set; }
    public int Mob_ObjectBaseDmg { get; set; }
    public int Mob_ObjectBaseDmg2 { get; set; }
    public string Mob_Pattern1 { get; set; }
    public string Mob_Pattern2 { get; set; }
    public string Mob_Pattern3 { get; set; }
}


