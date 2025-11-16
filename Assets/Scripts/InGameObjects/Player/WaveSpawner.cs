using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using LogSystem;
using Unity.Behavior;
using DG.Tweening;

/// <summary>
/// 웨이브 기반 몬스터 스폰 시스템 (저장/로딩 통합)
/// </summary>
[RequireComponent(typeof(SphereCollider))]
public class WaveSpawner : MonoBehaviour
{
    [Header("Wave Trigger Settings")] [Tooltip("플레이어가 이 반경에 들어오면 웨이브가 시작됩니다.")] [SerializeField]
    private float triggerRadius = 15f;

    [Tooltip("플레이어로 인식할 레이어를 설정합니다.")] [SerializeField]
    private LayerMask playerLayer;

    [Tooltip("에디터 상에서 트리거 범위를 표시할 기즈모의 색상입니다.")] [SerializeField]
    private Color gizmoColor = new Color(0f, 1f, 0f, 0.3f);

    [Tooltip("기즈모 표시 여부를 설정합니다.")] [SerializeField]
    private bool isGizmoOn = true;

    [Header("Wave Configuration")] [Tooltip("실행할 웨이브 그룹들의 목록입니다.")] [SerializeField]
    private List<WaveGroup> waveGroups = new List<WaveGroup>();

    [Tooltip("플레이어가 트리거에 들어왔을 때 자동으로 웨이브를 시작할지 여부입니다.")] [SerializeField]
    private bool autoStartOnTrigger = true;

    [Tooltip("첫 웨이브 시작 전의 대기 시간입니다.")] [SerializeField]
    private float initialDelay = 1f;

    [Tooltip("각 웨이브 사이의 대기 시간입니다.")] [SerializeField]
    private float waveInterval = 2f;

    // ======== 여기부터 새로 추가된 부분 ========

    [Serializable]
    private class ColliderWallInfo
    {
        [Tooltip("애니메이션으로 올렸다 내릴 콜라이더 벽 Transform 입니다.")]
        public Transform wallTransform;

        [Tooltip("웨이브 시작 시 현재 위치에서 이 값만큼 이동합니다 (추가 이동 좌표).")]
        public Vector3 upOffset = new Vector3(0f, 3f, 0f);
    }

    [Tooltip("웨이브 시작/종료 시 애니메이션으로 이동할 콜라이더 벽들입니다. (2개 넣어서 사용 권장)")] [SerializeField]
    private ColliderWallInfo[] colliderWalls;

    [Header("Collider Wall Animation")] [Tooltip("0~1 구간에서 벽 이동에 사용할 애니메이션 커브입니다.")] [SerializeField]
    private AnimationCurve wallMoveCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f);

    [Tooltip("웨이브 시작 시 벽이 올라가는 데 걸리는 시간입니다.")] [SerializeField]
    private float wallUpDuration = 0.5f;

    [Tooltip("모든 웨이브 완료 시 벽이 내려가는 데 걸리는 시간입니다.")] [SerializeField]
    private float wallDownDuration = 0.5f;

    // 벽의 원래 위치를 저장해둘 배열
    private Vector3[] colliderWallOriginalPositions;

    // ======== 새로 추가된 부분 끝 ========

    [Header("Monster Settings")] [Tooltip("스폰되는 몬스터의 플레이어 탐지 거리입니다. 이 값이 높으면 몬스터가 플레이어를 항상 추적합니다.")] [SerializeField]
    private float monsterDetectionRange = 1000f;

    [Header("Save/Load Settings")] [Tooltip("이미 클리어한 웨이브를 건너뛸지 여부입니다.")] [SerializeField]
    private bool skipClearedWaves = true;

    [Tooltip("클리어한 웨이브에 진입했을 때 메시지를 표시할지 여부입니다.")] [SerializeField]
    private bool showClearedWaveMessage = true;

    private SphereCollider sphereCollider; // 트리거 역할을 하는 콜라이더
    private int currentWaveIndex = 0; // 현재 진행 중인 웨이브 인덱스
    private bool isWaveActive = false; // 웨이브 시퀀스가 활성화되었는지 여부
    private bool hasTriggered = false; // 플레이어에 의해 트리거가 발동되었는지 여부

    // 웨이브 이벤트
    public event System.Action<int> OnWaveStarted; // 웨이브 그룹 시작 시 호출
    public event System.Action<int> OnWaveCompleted; // 웨이브 그룹 완료 시 호출
    public event System.Action OnAllWavesCompleted; // 모든 웨이브 완료 시 호출
    public event System.Action<string> OnClearedWaveDetected; // 이미 클리어한 웨이브 감지 시 호출

    private void Awake()
    {
        SetupTriggerCollider();
        SetupWaveGroups();
        InitColliderWalls();
    }

    /// <summary>
    /// 씬 시작 시 클리어된 웨이브 확인 및 대체 스포너 활성화
    /// </summary>
    private void Start()
    {
    }

    /// <summary>
    /// 트리거 콜라이더를 설정합니다.
    /// </summary>
    private void SetupTriggerCollider()
    {
        sphereCollider = GetComponent<SphereCollider>();
        sphereCollider.radius = triggerRadius;
        sphereCollider.isTrigger = true;
    }

    /// <summary>
    /// 웨이브 그룹들의 이벤트를 구독합니다.
    /// </summary>
    private void SetupWaveGroups()
    {
        foreach (var group in waveGroups)
        {
            group.OnGroupCompleted += OnGroupCompleted;
        }
    }

    /// <summary>
    /// 콜라이더 벽 초기화 (원래 위치 저장 + 비활성화)
    /// </summary>
    private void InitColliderWalls()
    {
        if (colliderWalls == null || colliderWalls.Length == 0)
            return;

        colliderWallOriginalPositions = new Vector3[colliderWalls.Length];

        for (int i = 0; i < colliderWalls.Length; i++)
        {
            var info = colliderWalls[i];
            if (info == null || info.wallTransform == null)
                continue;

            colliderWallOriginalPositions[i] = info.wallTransform.position;

            // 시작 시에는 내려가 있는(비활성) 상태로 두기
            //info.wallTransform.gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// 에디터에서 값이 변경될 때 호출됩니다.
    /// </summary>
    private void OnValidate()
    {
        if (sphereCollider == null)
            sphereCollider = GetComponent<SphereCollider>();

        sphereCollider.radius = triggerRadius;
    }

    /// <summary>
    /// 플레이어가 트리거에 진입했을 때 호출됩니다.
    /// </summary>
    private void OnTriggerEnter(Collider other)
    {
        if (!autoStartOnTrigger || hasTriggered)
            return;

        if (((1 << other.gameObject.layer) & playerLayer) != 0)
        {
            hasTriggered = true;
            StartWaveSequence().Forget();
        }
    }

    /// <summary>
    /// 웨이브 시퀀스를 외부에서 시작할 수 있는 메서드
    /// </summary>
    public void StartWaves()
    {
        if (hasTriggered)
            return;

        hasTriggered = true;
        StartWaveSequence().Forget();
    }

    /// <summary>
    /// 웨이브 시스템을 리셋합니다
    /// </summary>
    public void ResetWaves()
    {
        StopAllWaves();
        currentWaveIndex = 0;
        hasTriggered = false;
        isWaveActive = false;

        foreach (var group in waveGroups)
        {
            group.ResetGroup();
        }

        ResetColliderWallsImmediate();
    }

    /// <summary>
    /// 현재 진행 중인 모든 웨이브를 중단합니다
    /// </summary>
    public void StopAllWaves()
    {
        isWaveActive = false;
        ResetColliderWallsImmediate();
    }

    /// <summary>
    /// 웨이브 고유 ID 생성
    /// </summary>
    private string GetWaveId(string groupId)
    {
        return WaveProgressManager.GenerateWaveId(gameObject.name, groupId);
    }

    /// <summary>
    /// 웨이브가 이미 클리어되었는지 확인
    /// </summary>
    public bool IsWaveCleared(string groupId)
    {
        string waveId = GetWaveId(groupId);
        return WaveProgressManager.IsWaveCleared(waveId);
    }
    
    /// <summary>
    /// 웨이브를 클리어 상태로 마킹
    /// </summary>
    private void MarkWaveCleared(string groupId)
    {
        string waveId = GetWaveId(groupId);
        WaveProgressManager.MarkWaveCleared(waveId);
        
        DevLog.Log($"Wave cleared and saved: {waveId}");
    }
    
    /// <summary>
    /// 웨이브 시퀀스를 시작합니다.
    /// </summary>
    private async UniTaskVoid StartWaveSequence()
    {
        if (isWaveActive)
            return;
        
        isWaveActive = true;
        
        try
        {
            // 첫 딜레이
            await UniTask.Delay(TimeSpan.FromSeconds(initialDelay));

            // 웨이브 시작 사운드
            FMODManager.Instance.PlayOneShot("event:/Master/SFX/System/SFX_System_MonWave", FMODPlus.AudioType.SFX,
                transform.position);

            // 웨이브 시작 시 벽 올리기
            await MoveColliderWallsAsync(true);

            while (currentWaveIndex < waveGroups.Count && isWaveActive)
            {
                await StartWaveGroup(currentWaveIndex);
                currentWaveIndex++;

                if (currentWaveIndex < waveGroups.Count && isWaveActive)
                {
                    await UniTask.Delay(TimeSpan.FromSeconds(waveInterval));
                    FMODManager.Instance.PlayOneShot("event:/Master/SFX/System/SFX_System_MonWave",
                        FMODPlus.AudioType.SFX, transform.position);
                }
            }
            
            if (isWaveActive)
            {
                DevLog.Log("All waves completed!");

                // 모든 웨이브 완료 시 벽 내리기
                await MoveColliderWallsAsync(false);

                OnAllWavesCompleted?.Invoke();
            }
        }
        catch (Exception ex)
        {
            DevLog.LogError($"Wave sequence error: {ex.Message}");
        }
        finally
        {
            isWaveActive = false;
        }
    }
    
    /// <summary>
    /// 특정 웨이브 그룹을 시작합니다.
    /// </summary>
    private async UniTask StartWaveGroup(int waveIndex)
    {
        if (waveIndex >= waveGroups.Count)
            return;
        
        var waveGroup = waveGroups[waveIndex];
        string waveId = GetWaveId(waveGroup.GroupId);
        
        // 이미 클리어한 웨이브 체크
        if (IsWaveCleared(waveGroup.GroupId))
        {
            DevLog.Log($"Wave {waveGroup.GroupId} already cleared! WaveId: {waveId}");
            
            if (showClearedWaveMessage)
            {
                OnClearedWaveDetected?.Invoke($"웨이브 '{waveGroup.GroupId}'는 이미 클리어했습니다!");
            }
            
            // 클리어된 웨이브는 스킵 (대체 스포너는 씬 로드 시에만 활성화)
            if (skipClearedWaves)
            {
                DevLog.Log($"Skipping already cleared wave: {waveGroup.GroupId}");
                return;
            }
        }

        DevLog.Log($"Starting wave group {waveIndex}: {waveGroup.GroupId}");

        OnWaveStarted?.Invoke(waveIndex);

        var spawnTasks = CreateSpawnTasks(waveGroup);
        await UniTask.WhenAll(spawnTasks);

        if (waveGroup.WaitForAllKilled)
        {
            await UniTask.WaitUntil(() => waveGroup.IsCompleted);
        }

        // 웨이브 완료 시 저장 (대체 스포너는 활성화하지 않음)
        MarkWaveCleared(waveGroup.GroupId);

        DevLog.Log($"Wave group {waveIndex} completed: {waveGroup.GroupId}");
        OnWaveCompleted?.Invoke(waveIndex);
    }

    /// <summary>
    /// 웨이브 그룹에 대한 스폰 태스크를 생성합니다.
    /// </summary>
    private List<UniTask> CreateSpawnTasks(WaveGroup waveGroup)
    {
        var spawnTasks = new List<UniTask>();

        foreach (var batch in waveGroup.MonsterBatches)
        {
            foreach (var spawnTransform in batch.SpawnPositions)
            {
                if (spawnTransform != null)
                {
                    spawnTasks.Add(
                        SpawnMonster(batch.SpawnDataId, spawnTransform.position, waveGroup, batch.SpawnDelay));
                }
            }
        }

        return spawnTasks;
    }

    private async UniTask SpawnMonster(string spawnDataId, Vector3 spawnPosition, WaveGroup waveGroup, float delay)
    {
        try
        {
            if (delay > 0)
            {
                await UniTask.Delay(TimeSpan.FromSeconds(delay));
            }

            var spawnData = DataManager.Instance.GetRepository<SpawnData>().Find(data => data.Id == spawnDataId);
            if (spawnData == null)
            {
                DevLog.LogError($"SpawnData not found for ID: {spawnDataId}");
                return;
            }

            var spawnTarget = DataManager.Instance.GetRepository<MonsterData>()
                .Find(data => data.Mob_Code == spawnData.MonsterData_Id);
            if (spawnTarget == null)
            {
                DevLog.LogError($"MonsterData not found for ID: {spawnData.MonsterData_Id}");
                return;
            }

            ParticleManager.Instance.PlayParticleAsync("monsterspawnopen", spawnPosition + Vector3.up).Forget();
            await DelayUtils.DelaySeconds(0.9f,
                () => ParticleManager.Instance.PlayParticleAsync("monsterspawnclose", spawnPosition + Vector3.up)
                    .Forget());

            GameObject spawnedMonster =
                await MonsterPoolManager.Instance.GetPooledMonster(spawnData.GetPath(), transform);
            spawnedMonster.transform.position = spawnPosition;
            if (spawnedMonster != null)
            {
                if (waveGroup != null)
                {
                    waveGroup.RegisterMonster(spawnedMonster);
                    DevLog.Log($"Spawned monster {spawnDataId} at {spawnPosition} for wave group {waveGroup.GroupId}");
                }

                if (spawnedMonster.TryGetComponent<MonsterBase>(out var monsterBase))
                {
                    monsterBase.MonsterType = spawnTarget.Mob_Type;
                    monsterBase.MaxHealth = spawnTarget.Mob_Hp;
                    monsterBase.MaxStun = spawnTarget.Mob_StunPoint;
                    monsterBase.MoveSpeed = spawnTarget.Mob_MoveSpeed / 100f;
                    monsterBase.AttackSpeed = spawnTarget.Mob_AttackSpeed / 100f;
                    monsterBase.AttackRange = spawnTarget.Mob_AttackRange / 100f;
                    monsterBase.DetectionRange = monsterDetectionRange;
                    monsterBase.OriginalPosition = spawnPosition;
                    monsterBase.StunTime = spawnTarget.Mob_StunTime;
                    monsterBase.CatchTime = spawnTarget.Mob_CatchTime;

                    await monsterBase.Init();
                }
            }
            else
            {
                DevLog.LogWarning($"Failed to spawn monster {spawnDataId}");
            }
        }
        catch (Exception ex)
        {
            DevLog.LogError($"Error spawning monster: {ex.Message}");
        }
    }

    /// <summary>
    /// 웨이브 그룹이 완료되었을 때 호출되는 콜백입니다.
    /// 개별 그룹 완료 시에는 벽을 내리지 않습니다. (전체 시퀀스 완료 시에만 내림)
    /// </summary>
    private void OnGroupCompleted(WaveGroup completedGroup)
    {
        DevLog.Log($"Wave group completed (OnGroupCompleted): {completedGroup.GroupId}");
        // 여기서는 colliderWalls 관련 처리를 하지 않음.
    }

    /// <summary>
    /// 에디터에서 기즈모를 그립니다.
    /// </summary>
    private void OnDrawGizmos()
    {
        if (!isGizmoOn)
            return;

        Gizmos.color = gizmoColor;
        Gizmos.DrawSphere(transform.position, triggerRadius);

        if (Application.isPlaying && hasTriggered)
        {
            Gizmos.color = isWaveActive ? Color.red : Color.blue;
            Gizmos.DrawWireSphere(transform.position, triggerRadius * 0.8f);
        }

        // Draw gizmos for spawn positions
        if (waveGroups != null)
        {
            Gizmos.color = Color.red;
            foreach (var group in waveGroups)
            {
                if (group.MonsterBatches != null)
                {
                    foreach (var batch in group.MonsterBatches)
                    {
                        if (batch.SpawnPositions != null)
                        {
                            foreach (var spawnTransform in batch.SpawnPositions)
                            {
                                if (spawnTransform != null)
                                {
                                    Gizmos.DrawSphere(spawnTransform.position, 0.5f);
                                }
                            }
                        }
                    }
                }
            }
        }
    }

    // Public properties
    public bool IsWaveActive => isWaveActive;
    public int CurrentWaveIndex => currentWaveIndex;
    public int TotalWaves => waveGroups.Count;
    public bool HasTriggered => hasTriggered;

    /// <summary>
    /// 현재 웨이브 그룹의 정보를 반환합니다
    /// </summary>
    public WaveGroup GetCurrentWaveGroup()
    {
        if (currentWaveIndex < waveGroups.Count)
            return waveGroups[currentWaveIndex];
        return null;
    }

    /// <summary>
    /// 특정 인덱스의 웨이브 그룹 정보를 반환합니다
    /// </summary>
    public WaveGroup GetWaveGroup(int index)
    {
        if (index >= 0 && index < waveGroups.Count)
            return waveGroups[index];
        return null;
    }

    /// <summary>
    /// 현재 스폰너의 모든 웨이브 클리어 상태 확인
    /// </summary>
    public Dictionary<string, bool> GetAllWaveClearStatus()
    {
        var status = new Dictionary<string, bool>();
        foreach (var group in waveGroups)
        {
            status[group.GroupId] = IsWaveCleared(group.GroupId);
        }

        return status;
    }

    // ======== 콜라이더 벽 애니메이션 관련 유틸 함수들 ========

    /// <summary>
    /// 벽을 즉시 원래 위치로 리셋하고 비활성화합니다.
    /// </summary>
    private void ResetColliderWallsImmediate()
    {
        if (colliderWalls == null || colliderWalls.Length == 0 || colliderWallOriginalPositions == null)
            return;

        for (int i = 0; i < colliderWalls.Length; i++)
        {
            var info = colliderWalls[i];
            if (info == null || info.wallTransform == null)
                continue;

            // 돌고 있는 트윈 있으면 정리
            info.wallTransform.DOKill();

            // 원래 위치로 즉시 복귀 + 끄기
            info.wallTransform.position = colliderWallOriginalPositions[i];
            //info.wallTransform.gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// 벽을 올리거나(Up) 내리는(Down) 애니메이션을 수행합니다.
    /// toUp == true : 원래 위치 -> 원래 위치 + upOffset
    /// toUp == false : 원래 위치 + upOffset -> 원래 위치
    /// </summary>
    private async UniTask MoveColliderWallsAsync(bool toUp)
    {
        if (colliderWalls == null || colliderWalls.Length == 0 || colliderWallOriginalPositions == null)
            return;

        float duration = toUp ? wallUpDuration : wallDownDuration;

        // 듀레이션이 0 이하이면 그냥 즉시 위치만 스냅
        if (duration <= 0f)
        {
            for (int i = 0; i < colliderWalls.Length; i++)
            {
                var info = colliderWalls[i];
                if (info == null || info.wallTransform == null)
                    continue;

                info.wallTransform.DOKill();

                Vector3 basePos = colliderWallOriginalPositions[i];
                Vector3 upPos   = basePos + info.upOffset;

                info.wallTransform.position = toUp ? upPos : basePos;
                info.wallTransform.gameObject.SetActive(toUp);
            }

            return;
        }

        // 올릴 때는 먼저 켜주고, 내릴 때는 나중에 꺼줌
        if (toUp)
        {
            for (int i = 0; i < colliderWalls.Length; i++)
            {
                var info = colliderWalls[i];
                if (info == null || info.wallTransform == null)
                    continue;

                info.wallTransform.gameObject.SetActive(true);
                info.wallTransform.position = colliderWallOriginalPositions[i];
            }
        }

        // 하나의 시퀀스에 벽 두 개를 같이 넣어서 동시에 움직이게
        Sequence seq = DOTween.Sequence();

        for (int i = 0; i < colliderWalls.Length; i++)
        {
            var info = colliderWalls[i];
            if (info == null || info.wallTransform == null)
                continue;

            info.wallTransform.DOKill(); // 기존 트윈 정리

            Vector3 basePos = colliderWallOriginalPositions[i];
            Vector3 upPos   = basePos + info.upOffset;

            Vector3 from = toUp ? basePos : upPos;
            Vector3 to   = toUp ? upPos   : basePos;

            info.wallTransform.position = from;

            // DOTween으로 이동 트윈 생성
            var tween = info.wallTransform
                .DOMove(to, duration);

            // AnimationCurve가 있으면 그걸로 Ease, 없으면 Linear
            if (wallMoveCurve != null && wallMoveCurve.keys.Length > 0)
                tween.SetEase(wallMoveCurve);
            else
                tween.SetEase(Ease.Linear);

            seq.Join(tween);
        }

        seq.Play();

        // 트윈이 끝날 때까지 UniTask로 대기
        while (seq.IsActive() && seq.IsPlaying())
        {
            await UniTask.Yield();
        }

        // 시퀀스 정리
        seq.Kill();

        // 최종 위치 스냅 + 내려가는 경우 비활성화
        for (int i = 0; i < colliderWalls.Length; i++)
        {
            var info = colliderWalls[i];
            if (info == null || info.wallTransform == null)
                continue;

            Vector3 basePos = colliderWallOriginalPositions[i];
            Vector3 upPos   = basePos + info.upOffset;

            info.wallTransform.position = toUp ? upPos : basePos;

        }
    }
}