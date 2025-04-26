using System;
using Unity.Behavior;
using UnityEngine;

[Serializable, Unity.Properties.GeneratePropertyBag]
[Condition(name: "TargetLeftorRight", story: "[Target] 을 [Self] 가 잘보고 있는가?", category: "Conditions", id: "121e2cacedbc72b66940c5707d0f5277")]
public partial class TargetLeftorRightCondition : Condition
{
    [SerializeReference] public BlackboardVariable<Transform> Target;
    [SerializeReference] public BlackboardVariable<GameObject> Self;
    
    public override bool IsTrue()
    {
        if (Target.Value == null || Self.Value == null)
            return false;
    
        // Self에서 MonsterBase 컴포넌트 가져오기
        MonsterBase monsterBase = Self.Value.GetComponent<MonsterBase>();
        if (monsterBase == null)
            return false;
            
        // 위치 정보 가져오기
        Vector3 selfPosition = Self.Value.transform.position;
        Vector3 targetPosition = Target.Value.position;
    
        // X 좌표를 비교하여 Target이 왼쪽에 있는지 확인
        bool isTargetOnLeft = targetPosition.x > selfPosition.x;
    
        // 몬스터가 현재 왼쪽을 보고 있는지와 타겟이 왼쪽에 있는지 비교
        bool isLookingCorrectly = (monsterBase.IsCatching) ? false : (monsterBase.IsLookLeft == isTargetOnLeft);
        
        
        return isLookingCorrectly;
    }
}