using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "SetPlayer", story: "Set Player To [Value]", category: "Action", id: "1a421d336291cf514659fbdae35c062f")]
public partial class SetPlayerAction : Action
{
    [SerializeReference] public BlackboardVariable<Transform> Value;

    protected override Status OnStart()
    {
        var player = BattleController.Instance.Player;
        if (player)
        {
            Value.ObjectValue = player.transform;
            return Status.Running;
        }
        
        return Status.Failure;
    }
}
