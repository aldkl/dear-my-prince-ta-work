using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "AttackTarget", story: "[Self] Attack to [Target] type [Attacktype]", category: "Action",
    id: "8f84d6aab18454b47757ea989093fa96")]
public partial class AttackTargetAction : Action
{
    [SerializeReference] public BlackboardVariable<MonsterBase> Self;
    [SerializeReference] public BlackboardVariable<Transform> Target;
    [SerializeReference] public BlackboardVariable<int> Attacktype;

    protected override Status OnStart()
    {
        // 몬스터가 공격 타겟을 향해 회전 후 공격
        if (Self.Value != null && Target.Value != null)
        {
            Self.Value.Attack(Attacktype);
            return Status.Success;
        }

        return Status.Failure;
    }
}