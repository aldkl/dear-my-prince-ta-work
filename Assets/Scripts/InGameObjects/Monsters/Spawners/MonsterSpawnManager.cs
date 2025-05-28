using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using LogSystem;
using UnityEngine;

/// <summary>
/// 몬스터 스폰 매니저 - 기존 구조 그대로 유지 (풀링과 무관)
/// </summary>
public class MonsterSpawnManager : MonoBehaviourSingleton<MonsterSpawnManager>
{
    private Dictionary<string, IBaseSpawner> normalSpawners = new Dictionary<string, IBaseSpawner>();
    private Dictionary<string, IBaseSpawner> bossSpawners = new Dictionary<string, IBaseSpawner>();
    private Dictionary<string, IBaseSpawner> playerSpawners = new Dictionary<string, IBaseSpawner>();
    
    protected override void Awake()
    {
        base.Awake();
        FindAllSpawnersInScene();
    }
    
    /// <summary>
    /// 씬의 모든 스포너를 찾아 등록합니다.
    /// </summary>
    private void FindAllSpawnersInScene()
    {
        normalSpawners.Clear();
        bossSpawners.Clear();
        playerSpawners.Clear();

        MonsterSpawner[] foundNormalSpawners = FindObjectsByType<MonsterSpawner>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (var spawner in foundNormalSpawners)
        {
            string spawnerId = spawner.GetSpawnerId();
            normalSpawners[spawnerId] = spawner;
        }
        
        BossSpawner[] foundBossSpawners = FindObjectsByType<BossSpawner>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (var spawner in foundBossSpawners)
        {
            string spawnerId = spawner.GetSpawnerId();
            bossSpawners[spawnerId] = spawner;
        }
        
        PlayerSpawner[] foundPlayerSpawners = FindObjectsByType<PlayerSpawner>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (var spawner in foundPlayerSpawners)
        {
            string spawnerId = spawner.GetSpawnerId();
            playerSpawners[spawnerId] = spawner;
        }
    }
    
    /// <summary>
    /// 스포너들을 다시 찾습니다.
    /// </summary>
    public void RefreshSpawners()
    {
        FindAllSpawnersInScene();
    }
    
    /// <summary>
    /// 특정 스포너ID로 몬스터를 스폰합니다.
    /// 각 스포너의 Spawn 메서드를 그대로 호출 (풀링은 스포너에서 처리)
    /// </summary>
    /// <param name="spawnerId">스포너 ID</param>
    /// <param name="spawnDataId">스폰 데이터 ID</param>
    /// <returns>스폰된 몬스터</returns>
    public UniTask<GameObject> SpawnMonster(string spawnerId, string spawnDataId)
    {
        if (normalSpawners.TryGetValue(spawnerId, out var normalSpawner))
        {
            var spawnedMonster = normalSpawner.Spawn(spawnDataId);
            return spawnedMonster;
        }
        
        if (bossSpawners.TryGetValue(spawnerId, out var bossSpawner))
        {
            var boss = bossSpawner.Spawn(spawnDataId);
            return boss;
        }
        
        if (playerSpawners.TryGetValue(spawnerId, out var playerSpawner))
        {
            var player = playerSpawner.Spawn(spawnDataId);
            return player;
        }
        
        DevLog.LogError($"No spawner found with ID: {spawnerId}");
        return default;
    }
    
    /// <summary>
    /// 스폰 타입별로 첫 번째 스포너에서 몬스터를 스폰합니다.
    /// </summary>
    /// <param name="spawnType">스폰 타입</param>
    /// <param name="spawnDataId">스폰 데이터 ID</param>
    public void SpawnMonsterByType(SpawnType spawnType, string spawnDataId)
    {
        switch (spawnType)
        {
            case SpawnType.Boss:
                if (bossSpawners.Count > 0)
                {
                    foreach (var kvp in bossSpawners)
                    {
                        kvp.Value.Spawn(spawnDataId);
                        return;
                    }
                }
                break;
                
            case SpawnType.Player:
                if (playerSpawners.Count > 0)
                {
                    foreach (var kvp in playerSpawners)
                    {
                        kvp.Value.Spawn(spawnDataId);
                        return;
                    }
                }
                break;
                
            default: // Normal 및 기타 타입
                if (normalSpawners.Count > 0)
                {
                    foreach (var kvp in normalSpawners)
                    {
                        if (kvp.Value.SpawnType == spawnType)
                        {
                            kvp.Value.Spawn(spawnDataId);
                            return;
                        }
                    }
                }
                break;
        }
        
        DevLog.LogError($"No spawner found with type: {spawnType}");
    }
    
    /// <summary>
    /// 스폰 타입에 해당하는 랜덤 스포너에서 몬스터를 스폰합니다.
    /// </summary>
    /// <param name="spawnDataId">스폰 데이터 ID</param>
    /// <param name="spawnType">스폰 타입</param>
    public void SpawnMonsterAtRandom(string spawnDataId, SpawnType spawnType)
    {
        List<string> validSpawnerIds = new List<string>();
        
        switch (spawnType)
        {
            case SpawnType.Boss:
                foreach (var kvp in bossSpawners)
                {
                    validSpawnerIds.Add(kvp.Key);
                }
                break;
                
            case SpawnType.Player:
                foreach (var kvp in playerSpawners)
                {
                    validSpawnerIds.Add(kvp.Key);
                }
                break;
                
            default: // Normal 및 기타 타입
                foreach (var kvp in normalSpawners)
                {
                    if (kvp.Value.SpawnType == spawnType)
                    {
                        validSpawnerIds.Add(kvp.Key);
                    }
                }
                break;
        }
        
        if (validSpawnerIds.Count > 0)
        {
            int randomIndex = UnityEngine.Random.Range(0, validSpawnerIds.Count);
            SpawnMonster(validSpawnerIds[randomIndex], spawnDataId);
        }
        else
        {
            DevLog.LogError($"No spawners found with type: {spawnType}");
        }
    }
    
    /// <summary>
    /// 스폰 타입에 해당하는 모든 스포너에서 몬스터를 스폰합니다.
    /// </summary>
    /// <param name="spawnDataId">스폰 데이터 ID</param>
    /// <param name="spawnType">스폰 타입</param>
    public void SpawnAllOfType(string spawnDataId, SpawnType spawnType)
    {
        switch (spawnType)
        {
            case SpawnType.Boss:
                foreach (var kvp in bossSpawners)
                {
                    kvp.Value.Spawn(spawnDataId);
                }
                break;
                
            case SpawnType.Player:
                foreach (var kvp in playerSpawners)
                {
                    kvp.Value.Spawn(spawnDataId);
                }
                break;
                
            default: // Normal 및 기타 타입
                foreach (var kvp in normalSpawners)
                {
                    if (kvp.Value.SpawnType == spawnType)
                    {
                        kvp.Value.Spawn(spawnDataId);
                    }
                }
                break;
        }
    }
    
    /// <summary>
    /// 등록된 스포너 개수를 반환합니다.
    /// </summary>
    /// <param name="spawnType">확인할 스폰 타입</param>
    /// <returns>스포너 개수</returns>
    public int GetSpawnerCount(SpawnType spawnType)
    {
        return spawnType switch
        {
            SpawnType.Boss => bossSpawners.Count,
            SpawnType.Player => playerSpawners.Count,
            _ => normalSpawners.Count
        };
    }
    
    /// <summary>
    /// 특정 스포너가 등록되어 있는지 확인합니다.
    /// </summary>
    /// <param name="spawnerId">확인할 스포너 ID</param>
    /// <returns>등록 여부</returns>
    public bool HasSpawner(string spawnerId)
    {
        return normalSpawners.ContainsKey(spawnerId) || 
               bossSpawners.ContainsKey(spawnerId) || 
               playerSpawners.ContainsKey(spawnerId);
    }
    
    /// <summary>
    /// 모든 등록된 스포너 ID를 반환합니다.
    /// </summary>
    /// <returns>스포너 ID 목록</returns>
    public List<string> GetAllSpawnerIds()
    {
        var allIds = new List<string>();
        allIds.AddRange(normalSpawners.Keys);
        allIds.AddRange(bossSpawners.Keys);
        allIds.AddRange(playerSpawners.Keys);
        return allIds;
    }
}