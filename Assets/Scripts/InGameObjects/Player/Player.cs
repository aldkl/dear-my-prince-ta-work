using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using LogSystem;
using UnityEngine;

public class PlayerConsumerCtx: IEffectContext
{
} 

public class Player : MonoBehaviour
{
    HPBar hpBar;
    StunBar spBar;
    private int maxHp;
    private int maxSp;
    private int currentHP;
    private int currentSP;
    private IDataRepository<CharacterData> repo;
    private IDataRepository<CharacterData> Repo => repo ??= DataManager.Instance.GetRepository<CharacterData>();
    private CharacterData data;
    private Animator animator;
    
    public void Init(HPBar bar, SkillWidget skillWidget)
    {
        data = Repo.FindById(e => e.Char_Code, 11);
        if (TryGetComponent<AttackSystem>(out var attackSystem))
            attackSystem.SetData(data);

        animator = GetComponentInChildren<Animator>();
        maxHp = data.Char_HP;
        skillWidget.SetMP(0);
        hpBar = bar;
    }

    public void TakeDamage(int damage)
    {
        var handler = GetComponent<MovementInputHandler>();
        if (handler)
        {
            handler.LockAllInputsForDurationAsync(0.85f).Forget();
            AnimationUtil.SetBool(animator, ParamHash.BHit, true);
            
            DelayUtils.DelaySecondsWithKey(ParamHash.BHit.ToString(), 0.67f,
                () => AnimationUtil.SetBool(animator, ParamHash.BHit, false)).Forget();
        }

        currentHP -= damage;
        if (currentHP <= 0)
        {
            currentHP = 0;
            Die();
            return;
        }
        SetHP(GetHPPercentage());
    }

    public void SetHP(float percentage)
    {
        currentHP = (int)((percentage/100f) * maxHp);
        if(hpBar)
           hpBar.SetHP(percentage);
    }
    
    public void Die()
    {
        SetHP(100f);
    }
    
    public float GetHPPercentage()
    {
        return currentHP / (float)maxHp * 100;
    }

    public float GetHPPercentage(int targetRecoveryAmount)
    {
        return targetRecoveryAmount / (float)maxHp * 100;
    }
}