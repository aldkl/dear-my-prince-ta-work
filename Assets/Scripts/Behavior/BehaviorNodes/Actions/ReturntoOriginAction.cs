using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "ReturntoOrigin", story: "[Self] Return to [Point]", category: "Action", id: "b8717dd633cfba7fcc1bdaafff0fc183")]
public partial class ReturntoOriginAction : Action
{
    [SerializeReference] public BlackboardVariable<MonsterBase> Self;
    [SerializeReference] public BlackboardVariable<Transform> Point;
    protected override Status OnUpdate()
    {
        if (Self.Value != null)
        {
            // 방향으로 회전
            if(Self.Value.ReturnToOriginalPosition())
               return Status.Running;
            // 도착함
            return Status.Success;
        }
        
        return Status.Failure;
    }
}