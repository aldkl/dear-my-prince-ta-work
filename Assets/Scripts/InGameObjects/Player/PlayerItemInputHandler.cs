using System;
using LogSystem;
using UnityEngine;

public class PlayerItemInputHandler : MonoBehaviour
{
    private Player player;
    private BattleUI _battleUI;
    private const string BattleUIWidgetId = "BattleUI";
        
    private BattleUI battleUI     
    {
        get
        {
            if (_battleUI == null)
            {
                if (WidgetManager.Instance.TryGetWidget(BattleUIWidgetId, out Widget widget))
                {
                    _battleUI = widget as BattleUI;
                }
            }
            return _battleUI;
        }
    }

    private void Awake()
    {
        player = GetComponent<Player>();
    }

    void Update()
    {
        if (InputManager.Instance.GetKeyDown(InputKey.Item1))
        {
            if (!InventoryManager.Instance.UseConsumableItem("HpPotion", typeof(HpPotionCtx), () =>
                {
                    return player.GetHPPercentage() < 100;
                })) ; 
            DevLog.LogWarning($"no item Found : HpPotion");
                        
            if (battleUI)
            {
                battleUI.UpdatePotionWidget();
            }
        }

        if (InputManager.Instance.GetKeyDown(InputKey.Item2))
        {
            InventoryManager.Instance.AddItem(HpPotion.ItemId, 1);
                       
            if (battleUI)
            {
                battleUI.UpdatePotionWidget();
            }
        }
    }
}