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
    Collider[] hitColliders = new Collider[20];
    public Action OnWallHit;
    public Action OnWallSlide;

    public HashSet<Collider> currentHitColliders = new HashSet<Collider>();
    private CatchableMonster monster;
    private CapsuleCollider _capsuleCollider;
    private CapsuleCollider capsuleCollider => _capsuleCollider ??= GetComponent<CapsuleCollider>();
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
        var intensity = param.GetCollisionIntensity(velocity.magnitude);
        if (velocity.magnitude > param.ShakeThreshold)
        {
            switch (monster.GetCurrentState())
            {
                case MonsterCatchState.Shaking:
                    monster.DamageHandler.HandleShaking(velocity,intensity);
                    break;
                case MonsterCatchState.Dragging:
                    monster.DamageHandler.HandleDragging(velocity, intensity);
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
        if (capsuleCollider == null)
        {
            DevLog.LogError("No CAPSULE!!!!!!IMPORTANT!!!CAPSULE!!! collider");
            return;
        }

        Vector3 center = capsuleCollider.bounds.center;
        float height = capsuleCollider.height;
        float radius = capsuleCollider.radius;

        // 캡슐의 시작점과 끝점 계산
        Vector3 point0 = center + Vector3.up * (height / 2 + radius);
        Vector3 point1 = center - Vector3.up * (height / 2 - radius);

        // 캡슐 콜라이더의 범위를 고려한 OverlapCapsule 사용
        for (var i = 0; i < hitColliders.Length; i++)
        {
            hitColliders[i] = null;
        }
        int numHits = Physics.OverlapCapsuleNonAlloc(point0, point1, radius + param.WallDetectionDistance, hitColliders, param.CollisionLayer);
        var exitColliders = new List<Collider>(currentHitColliders);
        exitColliders.RemoveAll(collider => hitColliders.Contains(collider));

        foreach (var exitCollider in exitColliders)
        {
            currentHitColliders.Remove(exitCollider);
            OnExit?.Invoke(exitCollider);
        }

        for (int i = 0; i < numHits; i++)
        {
            var hitCollider = hitColliders[i];
            if (hitCollider == null || hitCollider.isTrigger || hitCollider.gameObject == gameObject) 
                continue;
            
            var closestPoint = hitCollider.ClosestPoint(center);
            Vector3 direction = (closestPoint - center).normalized;
            RaycastHit hit;
            if (Physics.Raycast(point1 + Vector3.up * 0.1f, direction, out hit, radius + param.WallDetectionDistance, param.CollisionLayer))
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