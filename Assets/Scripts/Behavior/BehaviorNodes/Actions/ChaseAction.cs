using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Chase", story: "Set [Self] [IsChsing] and Update [Target]", category: "Action",
    id: "9dc876c3cba100890cc314fe4e326965")]
public partial class ChaseAction : Action
{
    [SerializeReference] public BlackboardVariable<MonsterBase> Self;
    [SerializeReference] public BlackboardVariable<GameObject> Target;
    [SerializeReference] public BlackboardVariable<bool> IsChasing;

    protected override Status OnUpdate()
    {
        if (Self.Value != null && Target.Value != null)
        {
            // 직접 이동하는 대신 플래그만 설정
            Self.Value.IsChasing = IsChasing;
            Self.Value.SetTargetPosition(Target.Value.transform.position);
            
            return Status.Success; // 계속 실행 중
        }

        return Status.Failure;
    }
}