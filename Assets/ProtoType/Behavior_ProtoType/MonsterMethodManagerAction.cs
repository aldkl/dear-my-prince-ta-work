using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Monster Method Manager", 
    story: "Call methods on [Monster] [Comment]", 
    category: "MonsterBehaviour", 
    id: "b6c7d8e9f0a1b2c3d4e5f6g7h8i9j0")]
public partial class MonsterMethodManagerAction : Action
{
    [SerializeReference] public BlackboardVariable<MonsterBase> Monster;
    [SerializeReference] public BlackboardVariable<string> Comment;
    
    // 메서드 호출 활성화 플래그들을 BlackboardVariable로 변경
    [SerializeReference] public BlackboardVariable<bool> CallHit;
    [SerializeReference] public BlackboardVariable<int> HitDamage;
    [SerializeReference] public BlackboardVariable<int> HitStunDamage;
    
    [SerializeReference] public BlackboardVariable<bool> CallDie;
    
    [SerializeReference] public BlackboardVariable<bool> CallMove;
    
    [SerializeReference] public BlackboardVariable<bool> CallAttack;
    [SerializeReference] public BlackboardVariable<int> AttackType;
    
    [SerializeReference] public BlackboardVariable<bool> CallStun;
    [SerializeReference] public BlackboardVariable<float> StunDuration;
    
    [SerializeReference] public BlackboardVariable<bool> CallRotateTo;
    [SerializeReference] public BlackboardVariable<Vector3> RotateToDirection;
    
    [SerializeReference] public BlackboardVariable<bool> CallSetAniTrigger;
    [SerializeReference] public BlackboardVariable<string> AniTrigger;
    
    [SerializeReference] public BlackboardVariable<bool> CallSetStateIdle;
    
    [SerializeReference] public BlackboardVariable<bool> CallAniEventDieDissove;
    
    [SerializeReference] public BlackboardVariable<bool> CallPatrol;
    
    [SerializeReference] public BlackboardVariable<bool> CallCheckPlayerInDetectionRange;
    [SerializeReference] public BlackboardVariable<bool> PlayerInDetectionRangeResult;
    
    [SerializeReference] public BlackboardVariable<bool> CallCheckPlayerInAttackRange;
    [SerializeReference] public BlackboardVariable<bool> PlayerInAttackRangeResult;
    
    [SerializeReference] public BlackboardVariable<bool> CallCheckInSpawnPosition;
    [SerializeReference] public BlackboardVariable<bool> IsAroundSpawnPositionResult;

    [SerializeReference] public BlackboardVariable<bool> CallReturnToOriginalPosition;
    [SerializeReference] public BlackboardVariable<bool> ReturnToOriginalPositionResult;
    
    
    protected override Status OnUpdate()
    {
        if (Monster == null || Monster.Value == null)
        {
            Debug.LogWarning("Monster is null");
            return Status.Failure;
        }

        // 메서드 호출
        if (CallHit != null && CallHit.Value && HitDamage != null && HitStunDamage != null)
        {
            Monster.Value.Hit(HitDamage.Value, HitStunDamage.Value);
        }
        
        if (CallDie != null && CallDie.Value)
        {
            Monster.Value.Die();
        }
        
        if (CallMove != null && CallMove.Value)
        {
            Monster.Value.Move();
        }
        
        if (CallAttack != null && CallAttack.Value && AttackType != null)
        {
            Monster.Value.Attack(AttackType.Value);
        }
        
        if (CallStun != null && CallStun.Value && StunDuration != null)
        {
            Monster.Value.Stun(StunDuration.Value);
        }
        
        if (CallRotateTo != null && CallRotateTo.Value && RotateToDirection != null)
        {
            Monster.Value.RotateTo(RotateToDirection.Value);
        }
        
        if (CallSetAniTrigger != null && CallSetAniTrigger.Value && AniTrigger != null)
        {
            Monster.Value.SetAniTrigger(AniTrigger.Value);
        }
        
        if (CallSetStateIdle != null && CallSetStateIdle.Value)
        {
            Monster.Value.SetStateIdle();
        }
        
        if (CallAniEventDieDissove != null && CallAniEventDieDissove.Value)
        {
            Monster.Value.AniEventDieDissove();
        }
        
        
        if (CallPatrol != null && CallPatrol.Value)
        {
            Monster.Value.Patrol();
        }
        
        if (CallCheckPlayerInDetectionRange != null && CallCheckPlayerInDetectionRange.Value)
        {
            var result = Monster.Value.CheckPlayerInDetectionRange();
            if (PlayerInDetectionRangeResult != null)
            {
                PlayerInDetectionRangeResult.Value = result;
            }
        }
        
        if (CallCheckPlayerInAttackRange != null && CallCheckPlayerInAttackRange.Value)
        {
            var result = Monster.Value.CheckPlayerInAttackRange();
            if (PlayerInAttackRangeResult != null)
            {
                PlayerInAttackRangeResult.Value = result;
            }
        }
        
        if (CallCheckInSpawnPosition != null && CallCheckInSpawnPosition.Value)
        {
            var result = Monster.Value.CheckIsInSpawnPosition();
            if (IsAroundSpawnPositionResult != null)
            {
                IsAroundSpawnPositionResult.Value = result;
            }
        }
        
        if (CallReturnToOriginalPosition != null && CallReturnToOriginalPosition.Value)
        {
            bool result = Monster.Value.ReturnToOriginalPosition();
            if (ReturnToOriginalPositionResult != null)
            {
                ReturnToOriginalPositionResult.Value = result;
            }
        }
        
        
        return Status.Success;
    }
}