using System;
using System.Collections.Generic;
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
    public Action<Collision> OnTrigger { get; set; }
    public Action<Collider> OnExit { get; set; }

    public HashSet<Collider> currentHitColliders = new HashSet<Collider>();
    private CatchableMonster monster;
    
    public bool IsAgainstWall() => isAgainstWall;
    public Vector3 GetWallNormal() => wallNormal;
    public LayerMask GetIgnoredLayer() => param.IgnoreLayer;
    
    /// <summary>
    /// ScriptableObject 매개변수 설정
    /// </summary>
    public void SetSO(CatchMonsterSO newParameters)
    {
        param = newParameters;
    }
    
    public CatchMonsterSO GetParam() => param;

    /// <summary>
    /// 몬스터와 콜백 초기화
    /// </summary>
    public void Initialize(CatchableMonster monster)
    {
        this.monster = monster;
        OnTrigger = OnCollisionEnter;
        OnExit = OnExitHit;
    }

    private void OnExitHit(Collider collider)
    {
        // do nothing
    }

    /// <summary>
    /// 벽 충돌 시작 처리
    /// </summary>
    private void OnCollisionEnter(Collision collision)
    {
        if (ShouldIgnoreCollision(collision)) return;
        
        ProcessWallCollision(collision);
        
        var collider = collision.collider;
        if (!currentHitColliders.Contains(collider))
        {
            currentHitColliders.Add(collider);
            OnTrigger?.Invoke(collision);
        }
        
        OnWallHit?.Invoke();
    }

    /// <summary>
    /// 벽과의 지속적인 접촉 처리
    /// </summary>
    private void OnCollisionStay(Collision collision)
    {
        if (ShouldIgnoreCollision(collision)) return;
        
        isAgainstWall = true;
        wallNormal = collision.contacts[0].normal;
        wallContactTime += Time.deltaTime;
        
        OnWallSlide?.Invoke();
    }

    /// <summary>
    /// 벽에서 분리 처리
    /// </summary>
    private void OnCollisionExit(Collision collision)
    {
        var collider = collision.collider;
        if (currentHitColliders.Contains(collider))
        {
            currentHitColliders.Remove(collider);
            OnExit?.Invoke(collider);
        }
        
        if (currentHitColliders.Count == 0)
        {
            isAgainstWall = false;
            wallContactTime = 0f;
        }
    }

    /// <summary>
    /// 충돌을 무시해야 하는지 확인
    /// </summary>
    private bool ShouldIgnoreCollision(Collision collision)
    {
        if (monster.GetCurrentState() == MonsterCatchState.None)
            return false;
        var collider = collision.collider;
        return collider.isTrigger || 
               collider.gameObject == gameObject ||
               (param.IgnoreLayer.value & (1 << collider.gameObject.layer)) != 0;
    }

    /// <summary>
    /// 벽 충돌 시 데미지와 효과 처리
    /// </summary>
    private void ProcessWallCollision(Collision collision)
    {
        isAgainstWall = true;
        wallNormal = collision.contacts[0].normal;
        
        var velocity = monster.GetRigidbody().linearVelocity;
        var intensity = param.GetCollisionIntensity(velocity.magnitude);
        
        if (velocity.magnitude > param.ShakeThreshold)
        {
            switch (monster.GetCurrentState())
            {
                case MonsterCatchState.Shaking:
                    monster.DamageHandler.HandleShakingOnWall(velocity, intensity);
                    break;
                case MonsterCatchState.Dragging:
                    monster.DamageHandler.HandleDraggingOnWall(velocity, intensity);
                    break;
                case MonsterCatchState.Throwing:
                    monster.ThrowHandler.applyThrowDamage?.Invoke((int)velocity.magnitude, intensity);
                    break;
            }
            
            var contactPoint = collision.contacts[0].point;
            collision.transform.GetComponent<BreakWall>()?.HitBreakWall(intensity);
            ParticleManager.Instance.ShakeWhenParticle(0.2f);
            
            var effectPosition = Vector3.Lerp(contactPoint, transform.position + Vector3.back * 2f, 0.3f);
            ParticleManager.Instance.PlayParticleAsync("crack", effectPosition, 
                Quaternion.LookRotation(-wallNormal), changeRotation: true).Forget();
            ParticleManager.Instance.PlayParticleAsync("smoke", effectPosition).Forget();
            
            
            FMODManager.Instance.PlayOneShot("event:/Master/SFX/Skill/SFX_PC_Catch", FMODPlus.AudioType.SFX,"Catch_Type", 4 , transform.position);
        }
    }

    /// <summary>
    /// 벽에서 멀어지는 방향으로 이동 중인지 확인
    /// </summary>
    public bool IsMovingAwayFromWall(Vector3 moveDirection)
    {
        if (!isAgainstWall) return false;
        
        float dotProduct = Vector3.Dot(moveDirection, wallNormal);
        return dotProduct > param.WallEscapeAngleThreshold;
    }
    
    /// <summary>
    /// 드래그 해제 조건 확인
    /// </summary>
    public bool CheckDragReleaseCondition(Vector3 moveDirection)
    {
        if (!isAgainstWall) return false;
        
        float angle = Vector3.Angle(moveDirection, wallNormal);
        if (angle < 45f)
        {
            float oppositeMagnitude = Vector3.Dot(moveDirection, wallNormal) * moveDirection.magnitude;
            return oppositeMagnitude > param.DragThreshold;
        }
        return false;
    }
    
    /// <summary>
    /// 상태 초기화
    /// </summary>
    public void Reset()
    {
        isAgainstWall = false;
        wallContactTime = 0f;
        currentHitColliders.Clear();
    }
}