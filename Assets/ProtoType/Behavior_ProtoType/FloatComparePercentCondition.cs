using System;
using Unity.Behavior;
using UnityEngine;

[Serializable, Unity.Properties.GeneratePropertyBag]
[Condition(name: "FloatComparePercent", story: "[TargetFloat] 가 [MaxFloat] 대한 [Checkfloat] %가 [Compare] 한가?", category: "Conditions", id: "b102b39122a83705ddffc6f16cb38619")]
public partial class FloatComparePercentCondition : Condition
{
    [SerializeReference] public BlackboardVariable<float> TargetFloat;
    [SerializeReference] public BlackboardVariable<float> MaxFloat;
    [SerializeReference] public BlackboardVariable<float> Checkfloat;
    [Comparison(comparisonType: ComparisonType.All)]
    [SerializeReference] public BlackboardVariable<ConditionOperator> Compare;

    
    public override bool IsTrue()
    {
        // MaxFloat가 0이면 나눗셈 오류 방지
        if (MaxFloat.Value == 0)
            return false;
    
        // TargetFloat의 MaxFloat에 대한 비율을 백분율로 계산
        float currentPercent = (TargetFloat.Value / MaxFloat.Value) * 100f;
        
        return ConditionUtils.Evaluate(currentPercent, Compare, Checkfloat.Value);
    }
}
