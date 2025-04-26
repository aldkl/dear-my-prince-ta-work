using UnityEngine;

public class PebbleStoneCtx: IEffectContext<PebbleStoneCtx>
{
    public PebbleStoneCtx Ctx { get; }
}

public class PebbleStoneEffect : IItemEffect<PebbleStoneCtx>
{
    public void Apply(PebbleStoneCtx context)
    {
        Debug.Log("PebbleStoneEffect Applied");
    }

    public string GetEffectId { get; set; }
}
public class PebbleStone : MonoConsumableItem<PebbleStoneCtx, PebbleStoneEffect>, IConsumer<PebbleStoneCtx>
{
    public override void OnTriggerEnter(Collider other)
    {
        if (other.GetComponent<Player>())
        {
            pickableComponent?.Picked();
            TryConsume(this);
        }
    }

    public void Consume(IItemEffect<PebbleStoneCtx> itemEffect, PebbleStoneCtx context)
    {
        itemEffect?.Apply(context);
    }
}
