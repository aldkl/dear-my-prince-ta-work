using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Turn180", story: "[Self] Turn 180", category: "Action", id: "d23d0a92c8aec1c761057f413b5af169")]
public partial class Turn180Action : Action
{
    [SerializeReference] public BlackboardVariable<MonsterBase> Self;

    protected override Status OnStart()
    {
        if (Self.Value != null)
        {
            // 현재 바라보는 방향의 반대 방향으로 회전
            Vector3 currentForward = Self.Value.transform.forward;
            Vector3 oppositeDirection = -currentForward;
            
            // 몬스터가 180도 회전
            Self.Value.RotateTo(oppositeDirection);
            
            return Status.Success;
        }
        
        return Status.Failure;
    }
}