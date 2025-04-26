using UnityEngine;
using System;

public class MonsterHealth : MonoBehaviour
{
    [SerializeField] private float maxHealth = 100f;
    private float currentHealth;
    
    public event Action OnDeath;
    
    private void Awake()
    {
        currentHealth = maxHealth;
    }
    
    public bool IsAlive()
    {
        return currentHealth > 0;
    }
    
    public void TakeDamage(float damage)
    {
        if (!IsAlive()) return;
        
        currentHealth -= damage;
        
        if (currentHealth <= 0)
        {
            currentHealth = 0;
            OnDeath?.Invoke();
        }
    }
    
    public float GetHealthPercentage()
    {
        return currentHealth / maxHealth;
    }
}