using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using LogSystem;
using UnityEngine;

public class MonsterWallDetector : MonoBehaviour
{
    private CatchMonsterSO param;
    
    private Vector3 wallNormal;
    private bool isAgainstWall;
    private float wallContactTime;
    
    public Action OnWallHit;
    public Action OnWallSlide;

    public HashSet<Collider> currentHitColliders = new HashSet<Collider>();
    private CatchableMonster monster;
    public bool IsAgainstWall() => isAgainstWall;
    
    public Vector3 GetWallNormal() => wallNormal;
    
    public LayerMask GetIgnoredLayer() => param.IgnoreLayer;
    
    public void SetSO(CatchMonsterSO newParameters)
    {
        param = newParameters;
    }
    
    public CatchMonsterSO GetParam() => param;

    public void Initialize(CatchableMonster monster)
    {
        this.monster = monster;
        OnTrigger = OnTriggerHit;
        OnExit = OnExitHit;
    }

    private void OnExitHit(Collider collider)
    {
        //do nothing;
    }

    private void OnTriggerHit(RaycastHit hit)
    {
        var velocity = CatchSystem.Instance.CalculateThrowVelocity(transform.position);
        if (velocity.magnitude > param.ShakeThreshold)
        {
            switch (monster.GetCurrentState())
            {
                case MonsterCatchState.Shaking:
                    monster.DamageHandler.HandleShaking(velocity);
                    break;
                case MonsterCatchState.Throwing:
                    monster.ThrowHandler.applyThrowDamage?.Invoke((int)velocity.magnitude);
                    break;
            }
            
            hit.transform.GetComponent<BreakWall>()?.HitBreakWall();
            
            ParticleManager.Instance.ShakeWhenParticle(0.2f);
            ParticleManager.Instance.PlayParticleAsync("crack",
                Vector3.Lerp(hit.point, transform.position + Vector3.back * 2f, 0.3f), Quaternion.LookRotation(-hit.normal),changeRotation:true).Forget();
            ParticleManager.Instance.PlayParticleAsync("smoke",
                Vector3.Lerp(hit.point, transform.position + Vector3.back * 2f, 0.3f)).Forget();
        }
    }

    public void DetectWalls()
    {
        isAgainstWall = false;
        Collider collider = GetComponent<Collider>();
        if (collider == null) return;
        
        Vector3 center = collider.bounds.center;
        float radius = collider.bounds.extents.magnitude * 0.5f;
        
        Collider[] hitColliders = Physics.OverlapSphere(center, radius + param.WallDetectionDistance, param.CollisionLayer);
        var exitColliders = new List<Collider>(currentHitColliders);
        exitColliders.RemoveAll(collider => hitColliders.Contains(collider));

        foreach (var exitCollider in exitColliders)
        {
            currentHitColliders.Remove(exitCollider);
            OnExit?.Invoke(exitCollider);
        }

        foreach (var hitCollider in hitColliders)
        {
            if (hitCollider.isTrigger) continue;
            if (hitCollider.gameObject == gameObject) continue;
            
            Vector3 direction = (hitCollider.ClosestPoint(center) - center).normalized;
            float distance = Vector3.Distance(center, hitCollider.ClosestPoint(center)) - radius;
            
            if (distance < param.WallDetectionDistance)
            {
                RaycastHit hit;
                if (Physics.Raycast(center, direction, out hit, radius + param.WallDetectionDistance, param.CollisionLayer))
                {
                    isAgainstWall = true;
                    wallNormal = hit.normal;
                    if (!currentHitColliders.Contains(hitCollider))
                    {
                        OnTrigger?.Invoke(hit);
                    }
                    currentHitColliders.Add(hitCollider);

                    OnWallHit?.Invoke();
                    
                    Debug.DrawRay(hit.point, hit.normal * param.WallDetectionDistance, Color.red);
                    return;
                }
            }
        }
        
        if (!isAgainstWall)
        {
            wallContactTime = 0f;
        }
    }

    public Action<RaycastHit> OnTrigger { get; set; }

    public Action<Collider> OnExit { get; set; }

    public bool IsMovingAwayFromWall(Vector3 moveDirection)
    {
        if (!isAgainstWall) return false;
        
        float dotProduct = Vector3.Dot(moveDirection, wallNormal);
        return dotProduct > param.WallEscapeAngleThreshold;
    }
    
    public bool CheckDragReleaseCondition(Vector3 moveDirection)
    {
        if (!isAgainstWall) return false;
        
        float angle = Vector3.Angle(moveDirection, wallNormal);
        if (angle < 45f)
        {
            // 마우스 이동량이 임계값을 넘으면 드래그 해제
            float oppositeMagnitude = Vector3.Dot(moveDirection, wallNormal) * moveDirection.magnitude;
            return oppositeMagnitude > param.DragThreshold;;
        }
        return false;
    }
    
    public void Reset()
    {
        isAgainstWall = false;
        wallContactTime = 0f;
    }
}