using DG.Tweening;
using UnityEngine;
using UnityEngine.Serialization;

public enum KnockbackType
{
    Physics,    // 기존 리지드바디 방식
    Linear,     // 직선 이동
    Bounce,     // 튕기는 효과
    Curve       // 곡선 궤적
}

public enum CollisionIntensity
{
    None,   // 무시
    Light,  // 약
    Medium, // 중 
    Heavy   // 강
}

[CreateAssetMenu(fileName = "CatchMonsterSO", menuName = "ScriptableObjects/CatchMonsterSO")]
public class CatchMonsterSO : ScriptableObject
{
    [Header("KnockBack Settings")]
    [SerializeField] private KnockbackType knockBackType = KnockbackType.Physics;
    [SerializeField] private float knockBackDistance = 3f;
    [SerializeField] private float knockBackDuration = 0.5f;
    [SerializeField] private float bounceHeight = 1.5f; // 바운스 높이 (Bounce, Curve 타입용)
    [SerializeField] private Ease knockBackEase = Ease.OutQuad; // DOTween easing

    [Header("Throwing Settings")]
    [SerializeField] private float throwDuration = 1f;
    [SerializeField] private float throwDrag = 3f;

    [Header("Wall Detection")]
    [SerializeField] private float wallDetectionDistance = 0.5f;
    [SerializeField] private float wallContactReleaseTime = 0.5f;
    [SerializeField] private float wallReleaseAngleThreshold = 0.1f;
    [SerializeField] private float wallEscapeAngleThreshold = 0.2f;
    [SerializeField] private LayerMask collisionLayer;
    [SerializeField] private LayerMask ignoreLayer;


    [Header("Movement Settings")]
    [SerializeField] private float maxSpeed = 10f;
    [SerializeField] private float acceleration = 20f;
    [SerializeField] private float dragDamping = 0.8f;
    [SerializeField] private float shakingForce = 7f;
    [SerializeField] private float wallAvoidanceForce = 5f;
    [SerializeField] private float wallSlideDamping = 0.7f;
    [SerializeField] private float minDistanceThreshold = 0.01f;

    [Header("Collision Settings")]
    [SerializeField] private float collisionCooldown = 0.2f;
    [SerializeField] private float collisionDamage = 5f;
    [SerializeField] private float weakPushForce = 4f;
    [SerializeField] private float normalPushForce = 7f;
    [SerializeField] private float strongPushForce = 10f;

    [Header("Stun Settings")]
    [SerializeField] private float stunDuration = 5f;

    [Header("Damage Multipliers")]
    [SerializeField] private float dragDamageMultiplier = 1f;
    [SerializeField] private float shakeDamageMultiplier = 1.5f;
    [SerializeField] private float throwDamageMultiplier = 2f;
    [SerializeField] private float velocityDamageMultiplier = 0.1f;
    
    [Header("Thresholds")]
    [SerializeField] private float shakeThreshold = 5f;
    [SerializeField] private float dragThreshold = 0.5f;
    
    [Header("Knockback Settings")]
    [SerializeField] private float knockbackMultiplier = 1.5f;
    [SerializeField] private float knockbackImmunityDuration = 0.5f;

    [Header("Collision Intensity Thresholds")]
    [SerializeField] private float lightCollisionThreshold = 3f;
    [SerializeField] private float mediumCollisionThreshold = 7f;
    [SerializeField] private float heavyCollisionThreshold = 12f;

    [Header("Damage Multipliers by Intensity")]
    [SerializeField] private float lightDamageMultiplier = 0.5f;
    [SerializeField] private float mediumDamageMultiplier = 1.5f;
    [SerializeField] private float heavyDamageMultiplier = 3f;
    
    [Header("Knockback Force by Intensity")]
    [SerializeField] private float lightKnockbackForce = 0.5f;
    [SerializeField] private float mediumKnockbackForce = 1f;
    [SerializeField] private float heavyKnockbackForce = 2f;
    
    // 기존 프로퍼티
    public float WallDetectionDistance => wallDetectionDistance;
    public float StunDuration => stunDuration;
    public float ThrowDuration => throwDuration;
    public float DragDamageMultiplier => dragDamageMultiplier;
    public float ShakeDamageMultiplier => shakeDamageMultiplier;
    public float ThrowDamageMultiplier => throwDamageMultiplier;
    public float VelocityDamageMultiplier => velocityDamageMultiplier;
    public float ShakeThreshold => shakeThreshold;
    public float DragThreshold => dragThreshold;
    public LayerMask CollisionLayer => collisionLayer;
    public LayerMask IgnoreLayer => ignoreLayer;
    public KnockbackType KnockBackType => knockBackType;
    public float KnockbackMultiplier => knockbackMultiplier;
    public float KnockbackImmunityDuration => knockbackImmunityDuration;
    public float KnockBackDistance => knockBackDistance;
    public float KnockBackDuration => knockBackDuration;
    public float BounceHeight => bounceHeight;
    public Ease KnockBackEase => knockBackEase;
    public float ThrowDrag => throwDrag;
    public float WallContactReleaseTime => wallContactReleaseTime;
    public float WallReleaseAngleThreshold => wallReleaseAngleThreshold;
    public float WallEscapeAngleThreshold => wallEscapeAngleThreshold;
    public float MaxSpeed => maxSpeed;
    public float Acceleration => acceleration;
    public float DragDamping => dragDamping;
    public float ShakingForce => shakingForce;
    public float WallAvoidanceForce => wallAvoidanceForce;
    public float WallSlideDamping => wallSlideDamping;
    public float MinDistanceThreshold => minDistanceThreshold;
    public float CollisionCooldown => collisionCooldown;
    public float CollisionDamage => collisionDamage;
    public float WeakPushForce => weakPushForce;
    public float NormalPushForce => normalPushForce;
    public float StrongPushForce => strongPushForce;

    // 충돌 세기 결정 메서드
    public CollisionIntensity GetCollisionIntensity(float velocity)
    {
        if (velocity < lightCollisionThreshold) return CollisionIntensity.None;
        if (velocity < mediumCollisionThreshold) return CollisionIntensity.Light;
        if (velocity < heavyCollisionThreshold) return CollisionIntensity.Medium;
        return CollisionIntensity.Heavy;
    }
    
    // 세기별 데미지 배수 반환
    public float GetDamageMultiplierByIntensity(CollisionIntensity intensity)
    {
        switch (intensity)
        {
            case CollisionIntensity.Light: return lightDamageMultiplier;
            case CollisionIntensity.Medium: return mediumDamageMultiplier;
            case CollisionIntensity.Heavy: return heavyDamageMultiplier;
            default: return 0f;
        }
    }
    
    // 세기별 넉백 배수 반환
    public float GetKnockbackForceByIntensity(CollisionIntensity intensity)
    {
        switch (intensity)
        {
            case CollisionIntensity.Light: return lightKnockbackForce;
            case CollisionIntensity.Medium: return mediumKnockbackForce;
            case CollisionIntensity.Heavy: return heavyKnockbackForce;
            default: return 0f;
        }
    }
    
    public float GetDamageMultiplierByState(MonsterCatchState state)
    {
        switch (state)
        {
            case MonsterCatchState.Shaking: return ShakeDamageMultiplier;
            case MonsterCatchState.Dragging: return DragDamageMultiplier;
            case MonsterCatchState.Throwing: return ThrowDamageMultiplier;
            case MonsterCatchState.None:
            default: return 0f;
        }
    }
}