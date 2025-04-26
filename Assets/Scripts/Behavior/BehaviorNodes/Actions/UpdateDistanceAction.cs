using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "UpdateDistanceAction", story: "Update [Self] and [Target] [CurrentDistance]", category: "Action", id: "bc3817362ba3e57bfe6888e5ae7c625b")]
public partial class UpdateDistanceAction : Action
{
    [SerializeReference] public BlackboardVariable<GameObject> Self;
    [SerializeReference] public BlackboardVariable<GameObject> Target;
    [SerializeReference] public BlackboardVariable<float> CurrentDistance;

    protected override Status OnUpdate()
    {
        CurrentDistance.Value = Vector3. Distance(Self.Value.transform.position, Target.Value.transform.position);
        
        return Status.Success;
    }

}

