using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;
using UnityEngine.Serialization;

public enum BehaviourManagerMode
{
    Get,
    Set,
    Both,
}
[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Monster Property Manager", 
    story: "Manage [Monster] with mode [Mode] [Comment]", 
    category: "MonsterBehaviour", 
    id: "a7b8c9d0e1f2g3h4i5j6k7l8m9")]
public partial class MonsterPropertyManagerAction : Action
{
    [SerializeReference] public BlackboardVariable<MonsterBase> Monster;
    [SerializeReference] public BlackboardVariable<string> Comment;
    
    // 작업 모드 설정 (Get, Set, Both)
    [SerializeReference] public BlackboardVariable<BehaviourManagerMode> Mode;
    
    // Get 모드에서 사용할 결과값 변수들
    [SerializeReference] public BlackboardVariable<bool> IsAliveResult;
    [SerializeReference] public BlackboardVariable<bool> IsStunResult;
    [SerializeReference] public BlackboardVariable<float> HealthPercentageResult;
    [SerializeReference] public BlackboardVariable<float> StunPointPercentageResult;
    
    // Set 모드에서 사용할 활성화 플래그들
    [SerializeReference] public BlackboardVariable<bool> SetIsCatching;
    [SerializeReference] public BlackboardVariable<bool> IsCatching;
    
    [SerializeReference] public BlackboardVariable<bool> SetIsChasing;
    [SerializeReference] public BlackboardVariable<bool> IsChasing;
    
    [FormerlySerializedAs("SetIsReturing")] [SerializeReference] public BlackboardVariable<bool> SetIsReturning;
    [SerializeReference] public BlackboardVariable<bool> IsReturning;

    [SerializeReference] public BlackboardVariable<bool> SetIsDieing;
    [SerializeReference] public BlackboardVariable<bool> IsDieing;
    
    [SerializeReference] public BlackboardVariable<bool> SetIsWaiting;
    [SerializeReference] public BlackboardVariable<bool> IsWaiting;
    
    [SerializeReference] public BlackboardVariable<bool> SetIsLookLeft;
    [SerializeReference] public BlackboardVariable<bool> IsLookLeft;
    
    [SerializeReference] public BlackboardVariable<bool> SetMoveSpeed;
    [SerializeReference] public BlackboardVariable<float> MoveSpeed;
    
    [SerializeReference] public BlackboardVariable<bool> SetCurrentHealth;
    [SerializeReference] public BlackboardVariable<int> CurrentHealth;
    
    [SerializeReference] public BlackboardVariable<bool> SetCurrentStunPoint;
    [SerializeReference] public BlackboardVariable<int> CurrentStunPoint;
    
    
    [SerializeReference] public BlackboardVariable<bool> SetLastAttackType;
    [SerializeReference] public BlackboardVariable<LastAttackType> LastAttackTypeValue;
    
    protected override Status OnUpdate()
    {
        if (Monster == null || Monster.Value == null)
        {
            Debug.LogWarning("Monster is null");
            return Status.Failure;
        }

        BehaviourManagerMode mode = Mode?.Value ?? BehaviourManagerMode.Both;
        
        // 값 가져오기 (Get 모드 또는 Both 모드)
        if (mode == BehaviourManagerMode.Get || mode == BehaviourManagerMode.Both)
        {
            GetMonsterProperties();
        }
        
        // 값 설정하기 (Set 모드 또는 Both 모드)
        if (mode == BehaviourManagerMode.Set || mode == BehaviourManagerMode.Both)
        {
            SetMonsterProperties();
        }
        
        return Status.Success;
    }
    
    private void GetMonsterProperties()
    {
        // 기본 결과값 가져오기
        if (IsAliveResult != null)
            IsAliveResult.Value = Monster.Value.IsAlive();
            
        if (IsStunResult != null)
            IsStunResult.Value = Monster.Value.IsStun;
            
        if (HealthPercentageResult != null)
            HealthPercentageResult.Value = Monster.Value.GetHealthPercentage();
            
        if (StunPointPercentageResult != null)
            StunPointPercentageResult.Value = Monster.Value.GetStunPointPercentage();
            
        // Set에 있는 프로퍼티들도 Get으로 가져오기
        if (IsCatching != null)
            IsCatching.Value = Monster.Value.IsCatching;
            
        if (IsChasing != null)
            IsChasing.Value = Monster.Value.IsChasing;
            
        if (IsDieing != null)
            IsDieing.Value = Monster.Value.IsDieing;
            
        if (IsLookLeft != null)
            IsLookLeft.Value = Monster.Value.IsLookLeft;
            
        if (MoveSpeed != null)
            MoveSpeed.Value = Monster.Value.MoveSpeed;
            
        if (CurrentHealth != null)
            CurrentHealth.Value = Monster.Value.CurrentHealth;
            
        if (CurrentStunPoint != null)
            CurrentStunPoint.Value = Monster.Value.CurrentStunPoint;
            
        if (LastAttackTypeValue != null)
            LastAttackTypeValue.Value = Monster.Value.LastAttackType;
        
        if (IsWaiting != null)
            IsWaiting.Value = Monster.Value.IsWaiting;
    }
    
    private void SetMonsterProperties()
    {
        // 활성화 플래그가 true인 경우에만 해당 프로퍼티 설정
        if (SetIsCatching != null && SetIsCatching.Value && IsCatching != null)
            Monster.Value.IsCatching = IsCatching.Value;
            
        if (SetIsChasing != null && SetIsChasing.Value && IsChasing != null)
            Monster.Value.IsChasing = IsChasing.Value;
        
        if (SetIsReturning != null && SetIsReturning.Value && IsReturning != null)
            Monster.Value.IsReturning = IsReturning.Value;
            
        if (SetIsDieing != null && SetIsDieing.Value && IsDieing != null)
            Monster.Value.IsDieing = IsDieing.Value;
            
        if (SetIsLookLeft != null && SetIsLookLeft.Value && IsLookLeft != null)
            Monster.Value.IsLookLeft = IsLookLeft.Value;
            
        if (SetMoveSpeed != null && SetMoveSpeed.Value && MoveSpeed != null)
            Monster.Value.MoveSpeed = MoveSpeed.Value;
            
        if (SetCurrentHealth != null && SetCurrentHealth.Value && CurrentHealth != null)
            Monster.Value.CurrentHealth = CurrentHealth.Value;
            
        if (SetCurrentStunPoint != null && SetCurrentStunPoint.Value && CurrentStunPoint != null)
            Monster.Value.CurrentStunPoint = CurrentStunPoint.Value;
            
        if (SetLastAttackType != null && SetLastAttackType.Value && LastAttackTypeValue != null)
            Monster.Value.LastAttackType = LastAttackTypeValue.Value;  
        
        if (SetIsWaiting != null && SetIsWaiting.Value && IsWaiting != null)
            Monster.Value.IsWaiting = IsWaiting.Value;
    }
}