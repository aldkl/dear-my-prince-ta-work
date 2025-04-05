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
        if (Self.Value != null && Point.Value != null)
        {
            // 시작 지점으로 향하는 방향 계산
            Vector3 returnDirection = Point.Value.position - Self.Value.transform.position;
            returnDirection.z = 0; // 횡스크롤 3D이므로 Z축은 무시
            
            if (returnDirection.magnitude > 0.1f)
            {
                // 방향으로 회전
                Self.Value.RotateTo(returnDirection);
                
                Self.Value.ReturnToOriginalPosition();
                return Status.Running;
            }
            else
            {
                // 도착함
                return Status.Success;
            }
        }
        
        return Status.Failure;
    }
}