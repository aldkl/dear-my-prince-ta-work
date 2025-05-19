using UnityEngine;
using System;

public class MonsterAttackArea : MonoBehaviour
{
    // PlayerHit 이벤트 정의
    public event Action<Collider> PlayerHit;
    
    // 콜라이더가 트리거 영역에 진입할 때 호출됩니다
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            // Player 태그를 가진 오브젝트가 감지되면 이벤트 발생
            Debug.Log("Player Hit");
            PlayerHit?.Invoke(other);
        }
    }

}