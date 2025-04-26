using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "SelfStun", story: "[Self] Stun To [StunTime]", category: "Action", id: "bc012d5b01086022bec1c78e911f8a87")]
public partial class SelfStunAction : Action
{
    [SerializeReference] public BlackboardVariable<MonsterBase> Self;
    [SerializeReference] public float StunTime;

    protected override Status OnStart()
    {
        if (Self.Value != null)
        {
            Self.Value.Stun(StunTime);
            return Status.Success;
        }

        return Status.Running;
    }
}