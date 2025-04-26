using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "SetSurpriseSate", story: "Set [Self] to [targetState]", category: "Action", id: "be6e07b95117d25407ae5666d3ed5a03")]
public partial class SetSurpriseSateAction : Action
{
    [SerializeReference] public BlackboardVariable<MonsterBase> Self;
    [SerializeReference] public BlackboardVariable<SurprisingState> TargetState;

    protected override Status OnStart()
    {
        Self.Value.SurprisingState = TargetState.Value;
        return Status.Running;
    }
}

