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
            // 현재 방향 상태 반전
            Self.Value.IsLookLeft = !Self.Value.IsLookLeft;
            
            // IsLookLeft 값에 따라 적절한 Y축 회전값 설정
            float yRotation = Self.Value.IsLookLeft ? -90f : 90f;
            
            // 오일러 각으로 회전 설정
            Vector3 newRotation = new Vector3(0f, yRotation, 0f);
            Self.Value.transform.eulerAngles = newRotation;

            Self.Value.AniLeftRightChange();
            return Status.Success;
        }
        
        return Status.Failure;
    }
}