using System;
using System.Collections;
using System.Collections.Generic;
using LogSystem;
using UnityEngine;

public class MonsterSpawnManager : MonoBehaviourSingleton<MonsterSpawnManager>
{
    private Dictionary<string, ISpawner<SpawnData, MonsterData>> normalSpawners = new Dictionary<string, ISpawner<SpawnData, MonsterData>>();
    private Dictionary<string, ISpawner<BossSpawnData, MonsterData>> bossSpawners = new Dictionary<string, ISpawner<BossSpawnData, MonsterData>>();
    
    private void Awake()
    {
        FindAllSpawnersInScene();
    }
    
    private void FindAllSpawnersInScene()
    {
        normalSpawners.Clear();
        bossSpawners.Clear();

        MonsterSpawner[] foundNormalSpawners = FindObjectsByType<MonsterSpawner>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (var spawner in foundNormalSpawners)
        {
            string spawnerId = spawner.gameObject.name;
            normalSpawners[spawnerId] = spawner;
        }
        
        BossSpawner[] foundBossSpawners = FindObjectsByType<BossSpawner>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (var spawner in foundBossSpawners)
        {
            string spawnerId = spawner.GetSpawnerId();
            bossSpawners[spawnerId] = spawner;
        }
    }
    
    public void RefreshSpawners()
    {
        FindAllSpawnersInScene();
    }
    
    public void SpawnMonster(string spawnerId, string spawnDataId)
    {
        if (normalSpawners.TryGetValue(spawnerId, out var normalSpawner))
        {
            normalSpawner.Spawn(spawnDataId);
            return;
        }
        
        if (bossSpawners.TryGetValue(spawnerId, out var bossSpawner))
        {
            bossSpawner.Spawn(spawnDataId);
            return;
        }
        
        DevLog.LogError($"No spawner found with ID: {spawnerId}");
    }
    
    public void SpawnMonsterByType(SpawnType spawnType, string spawnDataId)
    {
        if (spawnType == SpawnType.Boss)
        {
            if (bossSpawners.Count > 0)
            {
                foreach (var kvp in bossSpawners)
                {
                    kvp.Value.Spawn(spawnDataId);
                    return;
                }
            }
        }
        else
        {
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
        }
        
        DevLog.LogError($"No spawner found with type: {spawnType}");
    }
    
    public void SpawnMonsterAtRandom(string spawnDataId, SpawnType spawnType)
    {
        List<string> validSpawnerIds = new List<string>();
        
        if (spawnType == SpawnType.Boss)
        {
            foreach (var kvp in bossSpawners)
            {
                validSpawnerIds.Add(kvp.Key);
            }
        }
        else
        {
            foreach (var kvp in normalSpawners)
            {
                if (kvp.Value.SpawnType == spawnType)
                {
                    validSpawnerIds.Add(kvp.Key);
                }
            }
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
    
    public void SpawnAllOfType(string spawnDataId, SpawnType spawnType)
    {
        if (spawnType == SpawnType.Boss)
        {
            foreach (var kvp in bossSpawners)
            {
                kvp.Value.Spawn(spawnDataId);
            }
        }
        else
        {
            foreach (var kvp in normalSpawners)
            {
                if (kvp.Value.SpawnType == spawnType)
                {
                    kvp.Value.Spawn(spawnDataId);
                }
            }
        }
    }
}