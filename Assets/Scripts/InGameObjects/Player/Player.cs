using System;
using System.Collections.Generic;
using Combat.Effects;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using LogSystem;
using UnityEngine;

public class PlayerConsumerCtx : IEffectContext
{
}

public class Player : MonoBehaviour
{
    [Header("Health Settings")]
    [SerializeField] private HPBar hpBar;
    [SerializeField] private StunBar spBar;
    
    [Header("Invincibility Settings")]
    [SerializeField] private float invincibilityDuration = 1f;
    [SerializeField] private int blinkCount = 3;
    [SerializeField] private float fresnelStartValue = 0f;
    [SerializeField] private float fresnelEndValue = 1f;
    
    // Health properties
    private int maxHp;
    private int maxSp;
    private int currentHP;
    private int currentSP;
    private string fresnelPropertyName = "_FresnelValue";
    public bool IsDead => currentHP <= 0;
    
    // Invincibility system
    private bool isInvincible;
    
    // Dependencies
    private IDataRepository<CharacterData> repo;
    private IDataRepository<CharacterData> Repo => repo ??= DataManager.Instance.GetRepository<CharacterData>();
    private CharacterData data;
    private Animator animator;
    private Rigidbody rb;
    private Renderer[] allRenderers;
    
    // Constants
    private const int PLAYER_CHARACTER_ID = 11;
    private const float KNOCKBACK_FORCE = 1.3f;
    private const float KNOCKBACK_DURATION = 3f;
    private const float INPUT_LOCK_DURATION = 0.85f;
    private const float ANIMATION_RESET_DELAY = 0.67f;

    private void Awake()
    {
        CacheComponents();
    }

    private void CacheComponents()
    {
        rb = GetComponent<Rigidbody>();
        animator = GetComponentInChildren<Animator>();
        allRenderers = GetComponentsInChildren<Renderer>();
    }

    public void Init(HPBar bar, SkillWidget skillWidget)
    {
        InitializeData();
        InitializeComponents(bar, skillWidget);
    }

    private void InitializeData()
    {
        data = Repo.FindById(e => e.Char_Code, PLAYER_CHARACTER_ID);
        maxHp = data.Char_HP;
        currentHP = maxHp;
    }

    private void InitializeComponents(HPBar bar, SkillWidget skillWidget)
    {
        if (TryGetComponent<AttackSystem>(out var attackSystem))
            attackSystem.SetData(data);

        skillWidget.SetMP(0);
        hpBar = bar;
        SetHP(GetHPPercentage());
    }

    public bool TakeDamage(int damage, Vector3 attackFrom)
    {
        if (isInvincible || IsDead)
            return false;

        ApplyDamageEffects(attackFrom);
        ApplyDamage(damage);
        FMODManager.Instance.PlayOneShot("event:/Master/SFX/SFX_PC/SFX_PC_Hit", FMODPlus.AudioType.SFX, transform.position);
        if (IsDead)
        {
            Die();
            return true;
        }
        Debug.LogError("PlayerHit");
        StartInvincibility().Forget();
        UpdateHealthUI();
        return false;
    }

    private void ApplyDamageEffects(Vector3 attackFrom)
    {
        var handler = GetComponent<MovementInputHandler>();
        if (handler == null) return;

        ApplyKnockback(attackFrom);
        LockPlayerInput(handler);
        PlayHitAnimation();
    }

    private void ApplyKnockback(Vector3 attackFrom)
    {
        Vector3 knockbackDirection = transform.position - attackFrom;
        KnockBackEffectUtils.ApplyKnockbackEffect(transform, rb, knockbackDirection, KNOCKBACK_FORCE, KNOCKBACK_DURATION);
    }

    private void LockPlayerInput(MovementInputHandler handler)
    {
        handler.LockAllInputsForDurationAsync(INPUT_LOCK_DURATION).Forget();
    }

    private void PlayHitAnimation()
    {
        AnimationUtil.SetBool(animator, ParamHash.THit, true);
        AnimationUtil.SetBool(animator, ParamHash.BHit, true);
        
        DelayUtils.DelaySecondsWithKey(ParamHash.BHit.ToString(), ANIMATION_RESET_DELAY,
            () => AnimationUtil.SetBool(animator, ParamHash.BHit, false)).Forget();
    }

    private void ApplyDamage(int damage)
    {
        currentHP = Mathf.Max(0, currentHP - damage);
    }

    private async UniTaskVoid StartInvincibility()
    {
        isInvincible = true;
        PlayInvincibilityEffect();
        Debug.LogError("Invincible ON");
        await UniTask.Delay(TimeSpan.FromSeconds(invincibilityDuration));
        EndInvincibility();
    }

    private void EndInvincibility()
    {
        isInvincible = false;
        Debug.LogError("Invincible Off");
        StopInvincibilityEffect();
    }

    private void PlayInvincibilityEffect()
    {
        DOTween.Kill(this, GetBlinkTweenId());
        
        float blinkDuration = invincibilityDuration / (blinkCount * 2);
        
        var sequence = DOTween.Sequence();
        sequence.SetId(GetBlinkTweenId());
        
        for (int i = 0; i < blinkCount; i++)
        {
            // Fade in Fresnel effect
            sequence.Append(
                DOTween.To(() => fresnelStartValue, 
                          value => SetMaterialPropertyForAll(fresnelPropertyName, value), 
                          fresnelEndValue, blinkDuration)
                .SetEase(Ease.OutQuad)
            );
            
            // Fade out Fresnel effect
            sequence.Append(
                DOTween.To(() => fresnelEndValue, 
                          value => SetMaterialPropertyForAll(fresnelPropertyName, value), 
                          fresnelStartValue, blinkDuration)
                .SetEase(Ease.InQuad)
            );
        }
        
        sequence.OnComplete(() => SetMaterialPropertyForAll(fresnelPropertyName, fresnelStartValue));
    }

    private void StopInvincibilityEffect()
    {
        DOTween.Kill(this, GetBlinkTweenId());
        SetMaterialPropertyForAll(fresnelPropertyName, fresnelStartValue);
    }

    private string GetBlinkTweenId()
    {
        return $"InvincibilityBlink_{GetInstanceID()}";
    }

    private void SetMaterialPropertyForAll(string propertyName, float value)
    {
        if (allRenderers == null) return;
        
        foreach (var renderer in allRenderers)
        {
            if (renderer == null) continue;
            
            foreach (var material in renderer.materials)
            {
                if (material != null && material.HasProperty(propertyName))
                    material.SetFloat(propertyName, value);
            }
        }
    }

    public void SetHP(float percentage)
    {
        percentage = Mathf.Clamp(percentage, 0f, 100f);
        currentHP = Mathf.RoundToInt((percentage / 100f) * maxHp);
        UpdateHealthUI();
    }

    private void UpdateHealthUI()
    {
        if (hpBar != null)
            hpBar.SetHP(GetHPPercentage());
    }

    public void Die()
    {
        BattleController.Instance.DiePlayer();
    }

    public float GetHPPercentage()
    {
        return maxHp > 0 ? (currentHP / (float)maxHp) * 100f : 0f;
    }

    public float GetHPPercentage(int targetRecoveryAmount)
    {
        return maxHp > 0 ? (targetRecoveryAmount / (float)maxHp) * 100f : 0f;
    }

    private void OnDestroy()
    {
        DOTween.Kill(this);
    }
}