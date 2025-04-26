using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(SphereCollider))]
public class SpawnTriggerZone : MonoBehaviour
{
    [SerializeField] private float triggerRadius = 10f;
    [SerializeField] private string spawnDataId;
    [SerializeField] private LayerMask playerLayer;
    [SerializeField] private Color gizmoColor = new Color(1f, 0.5f, 0f, 0.3f);
    
    [Header("Spawn Settings")]
    [SerializeField] private float initialSpawnDelay = 2f;
    [SerializeField] private float spawnInterval = 5f;
    [SerializeField] private int maxSpawnCount = 5;
    
    private SphereCollider sphereCollider;
    private MonsterSpawner _spawner;
    private MonsterSpawner spawner => _spawner ??= GetComponent<MonsterSpawner>();
    private float nextSpawnTime;
    private int currentSpawnCount;
    private bool playerInTrigger;
    private List<GameObject> spawnedMonsters = new List<GameObject>();
    [SerializeField] private bool isGizmoOn = false;

    private void Awake()
    {
        sphereCollider = GetComponent<SphereCollider>();
        sphereCollider.radius = triggerRadius;
        sphereCollider.isTrigger = true;
        ResetTrigger();
    }
    
    private void Update()
    {
        if (playerInTrigger && Time.time >= nextSpawnTime && currentSpawnCount < maxSpawnCount)
        {
            SpawnMonster();
            nextSpawnTime = Time.time + spawnInterval;
            currentSpawnCount++;
        }
    }
    
    private void SpawnMonster()
    {
       MonsterSpawnManager.Instance.SpawnMonster(spawner.GetSpawnerId(), spawnDataId);
    }
    
    private void OnValidate()
    {
        if (sphereCollider == null)
            sphereCollider = GetComponent<SphereCollider>();
            
        sphereCollider.radius = triggerRadius;
    }
    
    private void OnTriggerEnter(Collider other)
    {
        if (((1 << other.gameObject.layer) & playerLayer) != 0)
        {
            playerInTrigger = true;
            
            if (nextSpawnTime <= 0)
            {
                nextSpawnTime = Time.time + initialSpawnDelay;
            }
        }
    }
    
    private void OnTriggerExit(Collider other)
    {
        if (((1 << other.gameObject.layer) & playerLayer) != 0)
        {
            playerInTrigger = false;
        }
    }
    
    private void OnDrawGizmos()
    {
        if (isGizmoOn)
        {
            Gizmos.color = gizmoColor;
            Gizmos.DrawSphere(transform.position, triggerRadius);
        }
    }
    
    public void ResetTrigger()
    {
        playerInTrigger = false;
        currentSpawnCount = 0;
        nextSpawnTime = 0;
        
        foreach (var monster in spawnedMonsters)
        {
            if (monster != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(monster);
                }
                else
                {
                    DestroyImmediate(monster);
                }
            }
        }
        
        spawnedMonsters.Clear();
    }
    
    public bool CanSpawnMore()
    {
        return currentSpawnCount < maxSpawnCount;
    }
    
    public void RegisterSpawnedMonster(GameObject monster)
    {
        if (monster != null && !spawnedMonsters.Contains(monster))
        {
            spawnedMonsters.Add(monster);
        }
    }
    
    public void RemoveMonsterFromCount(GameObject monster)
    {
        if (spawnedMonsters.Remove(monster))
        {
            currentSpawnCount = Mathf.Max(0, currentSpawnCount - 1);
        }
    }
}