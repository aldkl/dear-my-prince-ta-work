using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class ValuableBoxContent : MonoBehaviour
{
    [SerializeField] InteractionObject interactionObject;
    [SerializeField] private string itemId;
    [SerializeField] private int numberOfItem = 1;
    [SerializeField] private Animator animator;
    
    private bool bIsOpen = false;
    
    public void Awake()
    {
        interactionObject.onClicked = GetItem;
    }

    private void GetItem()
    {
        if(bIsOpen)
            return;
        AnimationUtil.PlayState(animator, "open");
        if (InventoryManager.Instance.HasItem(itemId, 1))
        {
            SetAndOpenOneBtnMessage().Forget();
            return;
        }
        
        bIsOpen = true;
        interactionObject.gameObject.SetActive(false);
        HandleZMovableItem();
        SetAndOpenOneBtnMessageForItem().Forget();
        //여기에 획득 사운드 추가
        
    }

    private void HandleZMovableItem()
    {
        ZMovableItemEffect.gotItem = true;
        ZMovableItemEffect.Apply();
        if(!InventoryManager.Instance.HasItem(itemId))
            InventoryManager.Instance.AddItem(itemId, 1, ItemType.Deco);
    }

    private async UniTask SetAndOpenOneBtnMessageForItem()
    {
        var oneBtnMessageBoxForItem = await WidgetManager.Instance.GetWidgetAsync<MessageBoxWithOneButtonForItem>("MessageWithOneButtonForItem");
        var itemData = ItemDataManager.Instance.FindItemDataById(itemId, ItemType.Deco);
        var player = await BattleController.Instance.GetPlayer();
        var handler = player.gameObject.GetComponent<MovementInputHandler>();
        var ctx = new MessageBoxWithOneButtonForItemCtx()
        {
            titleKey = "ValuableItemGetTitle",
            messageWithOutKey = ItemBuilder.GetDescription(itemId, ItemType.Deco),
            buttonKey = "Confirm",
            buttonCallback = ()=>
            {
                oneBtnMessageBoxForItem.Close();
                handler.StartGettingAllInputs();
                GameConfig.Inst.StopContinuousHitLag();
            },
            itemData = itemData,
        };
        
        oneBtnMessageBoxForItem.Set(ctx);
        oneBtnMessageBoxForItem.Open();
        handler.StopGettingAllInputs();
        GameConfig.Inst.StartContinuousHitLag(0);
    }

    private async UniTask SetAndOpenOneBtnMessage()
    {
        var oneBtnMessageBox = await WidgetManager.Instance.GetWidgetAsync<MessageBoxWithOneButton>("MessageWithOneButton");
        var player = await BattleController.Instance.GetPlayer();
        var handler = player.gameObject.GetComponent<MovementInputHandler>();
        var ctx = new MessageBoxWithOneButtonCtx()
        {
            titleKey = "EmptyItemTitle",
            messageKey = "EmptyItemMessage",
            buttonKey = "Confirm",
            buttonCallback = ()=>
            {
                oneBtnMessageBox.Close();
                handler.StartGettingAllInputs();
                GameConfig.Inst.StopContinuousHitLag();
            },
        };
        
        oneBtnMessageBox.Set(ctx);
        oneBtnMessageBox.Open();
        handler.StopGettingAllInputs();
        GameConfig.Inst.StartContinuousHitLag(0);
    }
}
