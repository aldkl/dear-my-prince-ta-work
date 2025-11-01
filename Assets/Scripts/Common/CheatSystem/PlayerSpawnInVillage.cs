#if UNITY_EDITOR || DEVELOPMENT_BUILD

using CheatSystem;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class PlayerSpawnInVillage : CheatModule
{
    public override string ModuleName => "Player Spawn";
    public override int Priority => 10; // 높은 우선순위로 상단에 표시

    [CheatMethod("Spawn at Entrance", Category = "Teleport", Description = "입구에 플레이어를 스폰합니다")]
    public void SpawnAtEntrance()
    {
        SpawnPlayerAsync(new Vector3(-114.637535f,31.655386f,61.6115913f)).Forget();
    }

    [CheatMethod("Spawn In Cave", Category = "Teleport", Description = "동굴 밖에 플레이어를 스폰합니다")]
    public void SpawnOutsideCave()
    {
        SpawnPlayerAsync(new Vector3(93.8795547f,31.0839462f,61.0688248f)).Forget();
    }

    [CheatMethod("Spawn at Drag Gimmick", Category = "Teleport", Description = "드래그 기믹 위치에 플레이어를 스폰합니다")]
    public void SpawnAtDragGimmick()
    {
        SpawnPlayerAsync(new Vector3(514.463623f,31.3691807f,60.646019f)).Forget();
    }

    [CheatMethod("Road", Category = "Teleport", Description = "몬스터 위치에 플레이어를 스폰합니다")]
    public void SpawnAtMonsterArea()
    {
        SpawnPlayerAsync(new Vector3(1490.31665f,32.1707726f,61.0092506f)).Forget();
    }

    [CheatMethod("Spawn at Village Entrance", Category = "Teleport", Description = "마을 입구에 플레이어를 스폰합니다")]
    public void SpawnAtVillageEntrance()
    {
        SpawnPlayerAsync(new Vector3(531.35f, 35f, 65.5f)).Forget();
    }


    [CheatMethod("Custom Spawn", Category = "Teleport", Description = "원하는 좌표에 플레이어를 스폰합니다")]
    public void SpawnPlayerAt(
        [CheatParameter("X 좌표", DefaultValue = 300)] float x,
        [CheatParameter("Y 좌표", DefaultValue = 10)] float y,
        [CheatParameter("Z 좌표", DefaultValue = 43)] float z)
    {
        SpawnPlayerAtAsync(new Vector3(x, y, z)).Forget();
    }
    
    private async UniTask SpawnPlayerAsync(Vector3 position)
    {
        await SpawnPlayerAtAsync(position);
    }
   
    private async UniTask SpawnPlayerAtAsync(Vector3 position)
    {
        var player = await BattleController.Instance.GetPlayer();
        if (player != null)
        {
            RuntimeAnimationUpdater.isForceStop = true;
            var rb = player.GetComponent<Rigidbody>();
            rb.isKinematic = true;
            player.transform.position = position;
            await UniTask.WaitForSeconds(1f);
            player.transform.position = position;
            player.CameraSet();
            RuntimeAnimationUpdater.isForceStop = false;
            rb.isKinematic = false;
            CameraManager.Instance.SetConfinerBox(null);
            FogLightManager.Instance.RebindAfterTeleport(player.transform);

            Debug.Log($"플레이어를 {position} 위치로 이동했습니다.");
        }
        else
        {
            Debug.LogError("플레이어를 찾을 수 없습니다.");
        }
    }
}
#endif