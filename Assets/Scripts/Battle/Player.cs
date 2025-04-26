using System;
using LogSystem;
using UnityEngine;

public class PlayerConsumerCtx: IEffectContext<PlayerConsumerCtx>
{
    public PlayerConsumerCtx Ctx { get; }
} 

public class Player : MonoBehaviour, IConsumer<PlayerConsumerCtx>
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
    public void Init(HPBar bar)
    {
        data = Repo.FindById(e => e.Char_Code, 11);
        if (TryGetComponent<AttackSystem>(out var attackSystem))
            attackSystem.SetData(data);

        maxHp = data.Char_HP;
        currentHP = data.Char_HP;
        hpBar = bar;
        if (hpBar)
            hpBar.SetHP(currentHP);
    }

    public void TakeDamage(int damage)
    {
        currentHP -= damage;
        if (currentHP <= 0)
        {
            currentHP = 0;
            Die();
            return;
        }
        SetHP(currentHP);
    }
    public void SetHP(int hp)
    {
        if(!hpBar || Mathf.Approximately(maxHp, 0))
            return;
        
        var hpPercent = hp / (float)maxHp; 
        hpBar.SetHP(hpPercent);
    }
    public void Die()
    {
        currentHP = 100;
        //중간시연에서는 다시 체력을 리젠 
        SetHP(currentHP);
    }

    public void Consume(IItemEffect<PlayerConsumerCtx> itemEffect, PlayerConsumerCtx context)
    {
        itemEffect.Apply(context);
    }
}
