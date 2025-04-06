using System.Collections.Generic;
using UnityEngine;
using System;  // 이벤트를 위한 네임스페이스 추가

public class PlayerAttackArea : MonoBehaviour
{
    // MonsterHit 이벤트 정의
    public event Action<Collider> MonsterHit;
    
    // 콜라이더가 트리거 영역에 진입할 때 호출됩니다
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Monster"))
        {
            // Monster 태그를 가진 오브젝트가 감지되면 이벤트 발생
            MonsterHit?.Invoke(other);
        }
    }
}