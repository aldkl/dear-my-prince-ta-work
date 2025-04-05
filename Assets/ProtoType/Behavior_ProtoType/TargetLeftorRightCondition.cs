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
    
        // 위치 정보 가져오기
        Vector3 selfPosition = Self.Value.transform.position;
        Vector3 targetPosition = Target.Value.position;
    
        // X 좌표를 비교하여 Target이 왼쪽에 있는지 확인
        bool isTargetOnLeft = targetPosition.x < selfPosition.x;
    
        // Self의 Y축 회전값 가져오기
        float selfRotationY = Self.Value.transform.eulerAngles.y;
    
        // Self가 올바른 방향을 바라보고 있는지 확인
        // Target이 왼쪽에 있다면, Self는 왼쪽을 봐야 함 (약 270도 또는 -90도)
        // Target이 오른쪽에 있다면, Self는 오른쪽을 봐야 함 (약 90도)
        bool isLookingCorrectly = false;
    
        if (isTargetOnLeft)
        {
            isLookingCorrectly = (selfRotationY == 180);
        }
        else
        {
            isLookingCorrectly = (selfRotationY == 0);
        }
        return isLookingCorrectly;
    }
}
