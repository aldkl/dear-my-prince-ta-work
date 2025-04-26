using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class BattleUI : Widget
{
    [SerializeField] private HPBar playerHpBar;
    [SerializeField] private CatchInfoBar catchCost;
    [SerializeField] private Slider monsterHpBar;
    [SerializeField] private Slider monsterStunBar;
    public HPBar GetHpBar() => playerHpBar;
}