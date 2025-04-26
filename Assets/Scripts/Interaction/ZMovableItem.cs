using UnityEngine;

public class ZMovableItemCtx: IEffectContext<ZMovableItemCtx>
{
    public ZMovableItemCtx Ctx { get; }
}

public class ZMovableItemEffect : MonoBehaviourSingleton<ZMovableItemEffect>, IItemEffect<ZMovableItemCtx>
{
    public static bool gotItem = false;
    public void Apply(ZMovableItemCtx context)
    {
        gotItem = true;
    }

    public string GetEffectId { get; set; }
}

public class ZMovableItem : MonoConsumableItem<ZMovableItemCtx, ZMovableItemEffect>, IConsumer<ZMovableItemCtx>
{
    
    public override void OnTriggerEnter(Collider other)
    {
        if (other.GetComponent<Player>())
        {
            pickableComponent?.Picked();
            TryConsume(this);
        }
    }

    public void Consume(IItemEffect<ZMovableItemCtx> itemEffect, ZMovableItemCtx context)
    {
        itemEffect?.Apply(context);
    }
}
