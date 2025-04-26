using System;
using Unity.Behavior;
using UnityEngine;

[Serializable, Unity.Properties.GeneratePropertyBag]
[Condition(name: "RandomSurccess", story: "Random [percent] % Surccess", category: "Conditions", id: "89e87dc16c24237b3171e887f1bd5c7b")]
public partial class RandomSurccessCondition : Condition
{
    [SerializeReference] public BlackboardVariable<float> Percent;

    public override bool IsTrue()
    {
        // Percent 값 가져오기 (예: 10은 10%의 확률을 의미)
        float percentValue = Percent.Value;
    
        // 0부터 100 사이의 랜덤 값 생성
        float randomValue = UnityEngine.Random.Range(0f, 100f);
    
        return randomValue <= percentValue;
    }
}
