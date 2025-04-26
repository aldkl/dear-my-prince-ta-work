using System;
using Unity.Behavior;
using UnityEngine;

[Serializable, Unity.Properties.GeneratePropertyBag]
[Condition(name: "Self Is Catching", story: "[SelfBase] Checking Catch", category: "Conditions", id: "783170bcee7969c73c9feef4ccb12cad")]
public partial class SelfIsCatchingCondition : Condition
{
    [SerializeReference] public BlackboardVariable<MonsterBase> SelfBase;

    public override bool IsTrue()
    {
        bool istrue = SelfBase.Value.IsCatching;
        return !istrue;
    }
}
