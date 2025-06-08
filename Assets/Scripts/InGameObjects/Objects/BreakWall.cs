using System;
using AnimationEventSystem;
using UnityEngine;

public class BreakWall : MonoBehaviour
{
    [SerializeField] private float BreakHP = 50;

    Animator animator;
    Collider collider;

    
    private void Awake()
    {
        animator = GetComponent<Animator>();
        collider = GetComponent<Collider>();
    }

    public void HitBreakWall(CollisionIntensity intensity)
    {
        BreakHP -= FDamage(intensity);
    
        if (BreakHP <= 0)
        {
            //단계별 수정 해야함
            animator.SetBool("IsBreak", true);
            collider.enabled = false;
            
        }
    }
    [AnimationBoolEvent("ObjectController_IsEndBreakWall")]
    public void EndDestroy()
    {
        Destroy(gameObject);
    }
    
    public float FDamage(CollisionIntensity intensity)
    {
        
        switch (intensity)
        {
            case CollisionIntensity.Light: return 10;
            case CollisionIntensity.Medium: return 20;
            case CollisionIntensity.Heavy: return 35;
            default: return 0f;
        }
    }
    
    
}