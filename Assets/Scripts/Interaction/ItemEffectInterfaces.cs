public interface IEffectContext<TCtx>
{
    TCtx Ctx { get; }
}

// 기본 아이템 효과 인터페이스
public interface IBaseItemEffect
{
    string GetEffectId { get; set; }
}

// 제네릭 아이템 효과 인터페이스
public interface IItemEffect<TCtx> : IBaseItemEffect where TCtx : IEffectContext<TCtx>
{
    void Apply(TCtx context);
}

// 소비자 인터페이스
public interface IConsumer<TCtx> where TCtx : IEffectContext<TCtx>
{
    public void Consume(IItemEffect<TCtx> itemEffect, TCtx context);

    // 구현 예시
    // public virtual void Consume(IItemEffect<TCtx> itemEffect, TCtx context)
    // {
    //     itemEffect.Apply(context);
    // }
}

// 소비 가능한 아이템 인터페이스
public interface IConsumableItem<TCtx> : IItemDataGetter where TCtx : IEffectContext<TCtx>
{
    bool TryConsume(IConsumer<TCtx> consumer);
    IItemEffect<TCtx> GetItemEffect();    
    bool CanConsume();    
}

// 주울 수 있는 아이템 인터페이스
public interface IPickable
{
    bool Picked();
}

// 아이템 데이터 게터 인터페이스
public interface IItemDataGetter
{
    ItemData GetItemData(string key);
}

// // 포션 컨텍스트
// public class PotionCtx : IEffectContext<PotionCtx>
// {
//     public Player player;
//     public float healAmount;
//     
//     public PotionCtx Ctx => this;
//     
//     public void UpdateWith(Player targetPlayer, float amount)
//     {
//         player = targetPlayer;
//         healAmount = amount;
//     }
// }
// // 텔레포트 효과 예시
// public class ItemEffectExample : IItemEffect<TeleportCtx>
// {
//     public string GetEffectId { get; set; }
//     
//     public void Apply(TeleportCtx context)
//     {
//         if (context?.player != null)
//         {
//             context.player.transform.position = context.PositionToTelport;
//         }
//         else
//         {
//             Debug.LogWarning("Teleport failed: Invalid context or player is null");
//         }
//     }
// }

// // 텔레포트 컨텍스트
// public class TeleportCtx : IEffectContext<TeleportCtx>
// {
//     public Player player;
//     public Vector3 PositionToTelport { get; set; }
//     
//     public TeleportCtx Ctx => this;
//     
//     public void UpdateWith(Player targetPlayer, Vector3 targetPosition)
//     {
//         player = targetPlayer;
//         PositionToTelport = targetPosition;
//     }
// }

//
// // 텔레포트 아이템 예시
// public class TeleportItem : MonoConsumableItem<TeleportCtx, ItemEffectExample>
// {
//     [SerializeField] private string itemDataKey = "teleport_item";
//     
//     public override bool CanConsume()
//     {
//         var data = GetItemData(itemDataKey);
//         return data != null;
//     }
//     
//     public void UseItem(Player player, Vector3 targetPosition)
//     {
//         // Context 업데이트
//         ContextManager.Instance.UpdateContext<TeleportCtx>(ctx => {
//             ctx.UpdateWith(player, targetPosition);
//         });
//
//         var consumer = BattleController.Instance.player;
//         // 아이템 소비 시도
//         TryConsume(consumer);
//     }
// }