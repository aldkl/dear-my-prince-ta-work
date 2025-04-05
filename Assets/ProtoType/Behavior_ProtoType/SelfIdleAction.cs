using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Self Idle", story: "[Self] change to Idle", category: "Action",
    id: "5ec38ab2e3704681c4448c717f3765e1")]
public partial class SelfIdleAction : Action
{
    [SerializeReference] public BlackboardVariable<MonsterBase> Self;

    protected override Status OnStart()
    {
        if (Self.Value != null)
        {
            Self.Value.SetAniTrigger("Idle");
            return Status.Success;
        }

        return Status.Failure;
    }
}