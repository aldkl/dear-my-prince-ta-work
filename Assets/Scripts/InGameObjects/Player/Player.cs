using System;
using System.Collections.Generic;
using Combat.Effects;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using FMOD.Studio;
using FMODUnity;
using LogSystem;
using UnityEngine;
using AudioType = FMODPlus.AudioType;

public class PlayerConsumerCtx : IEffectContext
{
}

public class Player : MonoBehaviour
{
    [Header("Health Settings")]
    [SerializeField] private HPBar hpBar;
    [SerializeField] private StunBar spBar;

    [Header("Invincibility Settings")]
    private float invincibilityDuration = 1f;
    [SerializeField] private int blinkCount = 3;
    [SerializeField] private float fresnelStartValue = 0f;
    [SerializeField] private float fresnelEndValue = 1f;

    [Header("Knockback Settings")]
    [SerializeField] private float KNOCKBACK_FORCE = 1.3f;
    
    private GameObject supporterGameObject;
    

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    public static bool CanHitMe = true;
#endif
    // Health properties
    private int maxHp;
    private int maxSp;
    private int currentHP;
    private int currentSP;
    private string fresnelPropertyName = "_FresnelValue";
    public bool IsDead => currentHP <= 0;

    // Invincibility system
    private int isInvincibleCount;

    // Dependencies
    private IDataRepository<CharacterData> repo;
    private IDataRepository<CharacterData> Repo => repo ??= DataManager.Instance.GetRepository<CharacterData>();
    private CharacterData data;
    private Animator animator;
    private Rigidbody rb;
    private Renderer[] allRenderers;

    // Constants
    private const int PLAYER_CHARACTER_ID = 11;
    private const float KNOCKBACK_DURATION = 3f;
    private const float INPUT_LOCK_DURATION = 0.85f;
    private const float ANIMATION_RESET_DELAY = 0.67f;

    private void Awake()
    {
        CacheComponents();
    }

    public void SetSupporterGameObject( GameObject supporter)
    {
        supporterGameObject = supporter;
    }
    public GameObject GetSupporterGameObject()
    {
        return supporterGameObject;
    }
    private void Update()
    {
        // TODO: 이거 써도 되는지??
        Shader.SetGlobalVector("_PlayerPos", new Vector4(transform.position.x, transform.position.y, transform.position.z, 1.0f));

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
        invincibilityDuration = data.Char_Invitime / 100f;
        maxHp = data.Char_HP;
        currentHP = maxHp;
    }

    private void InitializeComponents(HPBar bar, SkillWidget skillWidget)
    {
        if (TryGetComponent<AttackSystem>(out var attackSystem))
            attackSystem.SetData(data, () => Mathf.CeilToInt(GetHPPercentage()));
        if (TryGetComponent<DashSystem>(out var dashSystem))
            dashSystem.SetData(data);
        if (TryGetComponent<JumpSystem>(out var jumpSystem))
            jumpSystem.SetData(data);
        if (TryGetComponent<MovementPhysics>(out var physics))
            physics.SetData(data);

        skillWidget.SetMP(0);
        hpBar = bar;
        SetHP(GetHPPercentage());

        FMODManager.Instance.Stop(AudioType.BGM);
        FMODManager.Instance.CurrentBGM = 1;//TODO 이거 나중에 숲 말고 마을로 바뀔때 수정하는거로 수정해줘야함!!!
        CameraSet();
    }

    public void CameraSet()
    {
        CameraManager.Instance.RemoveAllTargets(0.0f);
        CameraManager.Instance.AddTarget(transform, 1, 1, 0);
        DevLog.Log("Camera set");
        FMODManager.Instance.Play(AudioType.BGM);
    }
    public bool TakeDamage(int damage, Vector3 attackFrom)
    {
        if (isInvincibleCount > 0 || IsDead)
            return false;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (!CanHitMe)
            return false;
#endif
        ApplyDamageEffects(attackFrom);
        if (FriendShieldDecoItem.IsTriggered)
        {
            var value = DecoManager.Instance.GetDeco(FriendShieldDecoItem.StaticItemId).Deco_BuffValue1;
            damage = (int)(damage * value * 0.01f);
            damage = Mathf.Clamp(damage, 0, maxHp);
        }

        if (CatchShieldDecoItem.IsShiledExist)
        {
            var deco = DecoManager.Instance.GetDeco(CatchShieldDecoItem.StaticItemId);
            var value = deco.Deco_BuffValue1;
            damage -= value;
            damage = Mathf.Clamp(damage, 0, maxHp);
        }

        ApplyDamage(damage);
        FMODManager.Instance.PlayOneShot("event:/Master/SFX/PC/SFX_PC_Hit", FMODPlus.AudioType.SFX, transform.position);
        if (IsDead)
        {
            Die();
            return true;
        }
        Debug.LogError("PlayerHit");
        StartHitInvincibility().Forget();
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

    private async UniTaskVoid StartHitInvincibility()
    {
        StartInvincibility();
        PlayInvincibilityEffect();
        Debug.LogError("Invincible ON");
        await UniTask.Delay(TimeSpan.FromSeconds(invincibilityDuration));
        EndHitInvincibility();
    }

    private void EndHitInvincibility()
    {
        EndInvincibility();
        Debug.LogError("Invincible Off");
        StopInvincibilityEffect();
    }
    public void StartInvincibility() {
        isInvincibleCount++;
    }

    public void EndInvincibility() {
        if (isInvincibleCount > 0) { 
            isInvincibleCount--;
        }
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

    public void AddHP(int value)
    {
        currentHP += value;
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