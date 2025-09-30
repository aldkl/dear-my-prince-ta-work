using Cysharp.Threading.Tasks;
using LogSystem;
using UnityEngine;

/// <summary>
/// 방향을 감지하고 충돌 시 해당 방향의 스폰 포인트로 이동시키는 시스템
/// </summary>
public class Trap : MonoBehaviour
{
    /// <summary>
    /// 방향 정의 열거형
    /// </summary>
    public enum Direction
    {
        None,
        Left,
        Right
    }
    
    [SerializeField] private BoxCollider centerBoxCollider;
    [SerializeField] private Transform leftSpawnPoint;
    [SerializeField] private Transform rightSpawnPoint;
    [SerializeField] private int hitDamage;
    [SerializeField] private string playerTag = "Player";
    
    private Direction lastDetectedDirection = Direction.None;
    private bool isProcessingHit;
    
    public void SetLastDetectedDirection(Direction direction)
    {
        lastDetectedDirection = direction;
    }

    private void OnTriggerEnter(Collider collision)
    {
        if ((!collision.gameObject.CompareTag(playerTag)&& !collision.gameObject.CompareTag("Monster") )|| isProcessingHit) 
            return;

        if (collision.gameObject.CompareTag("Monster"))
        {
            var monster = collision.gameObject.GetComponent<MonsterBase>();
            if (monster != null) {
                monster.LastAttackType = LastAttackType.PlayerNormalAttack;
               monster.Die();
            }
        }
        else {
            isProcessingHit = true; 
            ProcessHitAsync(collision.gameObject).Forget();
        }
    }

    private async UniTask ProcessHitAsync(GameObject playerObj)
    {
        var player = playerObj.GetComponent<Player>();
        if (player == null)
        {
            DevLog.LogError("Player component not found");
            isProcessingHit = false;
            return;
        }

        var targetSpawnPoint = GetTargetSpawnPoint();
        if (targetSpawnPoint == null)
        {
            isProcessingHit = false;
            return;
        }

        // 데미지 적용 및 효과 처리
        bool isDead = ApplyHit(player);
        ApplyHitEffect();
        
        // 짧은 딜레이 후 상태 확인 (데미지 처리 완료 대기)
        await UniTask.WaitForSeconds(0.1f);

        if (isDead)
        {
            // 죽은 경우: 팝업 처리 후 스포너로 이동 (별도 시스템에서 처리)
            isProcessingHit = false;
            return;
        }
        
        // 살아있는 경우: 주변 스폰 포인트로 이동
        await UniTask.WaitForSeconds(0.5f); // 남은 딜레이
        if(!isDead)
           player.transform.position = targetSpawnPoint.position;
        isProcessingHit = false;
    }

    private Transform GetTargetSpawnPoint()
    {
        return lastDetectedDirection switch
        {
            Direction.Left => leftSpawnPoint,
            Direction.Right => rightSpawnPoint,
            Direction.None => null,
            _ => null
        };
    }

    private bool ApplyHit(Player player)
    {
        bool dead = player.TakeDamage(hitDamage, transform.position);
        return dead;
    }

    private void ApplyHitEffect()
    {
        GameConfig.Inst.TriggerHitLag().Forget();
        CameraShakeEffect.Instance.StartShake(1f, 1f);
    }

    private void OnDrawGizmos()
    {
        if (centerBoxCollider)
        {
            Gizmos.color = Color.red;
            DrawBoxGizmo(centerBoxCollider);
        }
        
        if (leftSpawnPoint)
        {
            Gizmos.color = Color.blue;
            Gizmos.DrawSphere(leftSpawnPoint.position, 0.2f);
        }
        
        if (rightSpawnPoint)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawSphere(rightSpawnPoint.position, 0.2f);
        }
    }

    private void DrawBoxGizmo(BoxCollider boxCollider)
    {
        var oldMatrix = Gizmos.matrix;
        var rotationMatrix = Matrix4x4.TRS(
            boxCollider.transform.position + boxCollider.center, 
            boxCollider.transform.rotation, 
            boxCollider.transform.lossyScale
        );
        
        Gizmos.matrix = rotationMatrix;
        Gizmos.DrawWireCube(Vector3.zero, boxCollider.size);
        Gizmos.matrix = oldMatrix;
    }
}