using System;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class BossSpawner : MonoBehaviour, ISpawner<BossSpawnData,MonsterData>
{
    [SerializeField] string spawnerId;
    public SpawnType SpawnType { get; set; }

    public IDataRepository<BossSpawnData> SpawnDataRepository { get; }
    public IDataRepository<MonsterData> SpawnTargetRepository { get; }

    public async UniTask<GameObject> Spawn(string spawnId)
    {
        var spawnData = SpawnDataRepository.Find(data => data.Id == spawnId);
        var spawnTarget = SpawnTargetRepository.Find(data => data.Mob_Code == spawnData.Id);
        var go = await DataManager.Instance.GetLoader().LoadAsync<GameObject>(spawnData.GetPath());
        var goInst = Instantiate(go);
        if (goInst.TryGetComponent<MonsterBase>(out var monsterBase))
        {
            monsterBase.MaxHealth = spawnTarget.Mob_Hp;
            monsterBase.MoveSpeed = spawnTarget.Mob_MoveSpeed;
            monsterBase.AttackSpeed = spawnTarget.Mob_AttackSpeed;
            monsterBase.AttackDelayTime = spawnTarget.Mob_AttackDelayTime;
            monsterBase.MaxStun = spawnTarget.Mob_StunPoint;

            //,..
            await monsterBase.Init();
        }
        return goInst;
    }

    public string GetSpawnerId()
    {
        return string.IsNullOrEmpty(spawnerId) ? gameObject.name : spawnerId;
    }
}

public class BossSpawnData: ILoadableResource
{
    public string GetPath()
    {
        throw new NotImplementedException();
    }

    public string Id { get; set; }
}