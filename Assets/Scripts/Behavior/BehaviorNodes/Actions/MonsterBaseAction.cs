using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "MonsterBaseAction", story: "[mymonsterbase] start function [name]", category: "Action", id: "ea85ef0bcfe946a0cf9760e2edfa7729")]
public partial class MonsterBaseAction : Action
{
    [SerializeReference] public BlackboardVariable<MonsterBase> Mymonsterbase;
    [SerializeReference] public BlackboardVariable<string> Name;

    protected override Status OnStart()
    {
        return Status.Running;
    }
}

