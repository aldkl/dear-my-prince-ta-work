using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Chase", story: "[Self] Chase to [Target]", category: "Action", id: "9dc876c3cba100890cc314fe4e326965")]
public partial class ChaseAction : Action
{
    [SerializeReference] public BlackboardVariable<MonsterBase> Self;
    [SerializeReference] public BlackboardVariable<GameObject> Target;

    protected override Status OnStart()
    {
        if (Self.Value != null && Target.Value != null)
        {
            // 타겟 방향으로 회전
            Vector3 targetDirection = Target.Value.transform.position - Self.Value.transform.position;
            targetDirection.y = 0; // 횡스크롤 3D이므로 Y축은 무시
            
            if (targetDirection != Vector3.zero)
            {
                // 타겟 방향으로 회전
                Self.Value.RotateTo(targetDirection);
                
                // 여기서는 길찾기 없이 직접 타겟 방향으로 이동
                // MonsterBase에 Move 함수가 없으므로 아래에 MoveToTarget 함수를 추가해야 함
                MoveToTarget(Self.Value, Target.Value.transform.position);
                
                return Status.Running; // 계속 실행 중
            }
        }
        
        return Status.Failure;
    }
    
    private void MoveToTarget(MonsterBase monster, Vector3 targetPosition)
    {
        // 횡스크롤 3D이므로 Y축은 현재 높이로 유지
        Vector3 direction = targetPosition - monster.transform.position;
        direction.y = 0;
        
        if (direction.magnitude > 0.1f)
        {
            // 타겟 방향으로 단순 이동 (길찾기 없이)
            Vector3 moveDirection = direction.normalized;
            monster.transform.position += moveDirection * Time.deltaTime * monster.moveSpeed;
        }
    }
}