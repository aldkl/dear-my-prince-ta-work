using System;
using UnityEngine;

public class ExplosionTrigger : MonoBehaviour
{
    public void OnTriggerEnter(Collider other)
    {
        var isMonster = other.TryGetComponent(out MonsterBase monster);
        var isPlayer = other.TryGetComponent<Player>(out Player player);
        if (isMonster || isPlayer)
        {
            if (isMonster)
            {
                monster.Hit(30, 30, transform.position);
            }

            if (isPlayer)
            {
                player.TakeDamage(30, transform.position);
            }
        }
    }
}
