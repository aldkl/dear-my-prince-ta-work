using UnityEngine;

public abstract class MonoConsumableItem<TCtx, TEffect> : MonoBehaviour, IConsumableItem<TCtx>
    where TCtx : IEffectContext<TCtx>, new()
    where TEffect : IItemEffect<TCtx>, new()
{
    protected IPickable pickableComponent;
    private void Awake()
    {
        pickableComponent = GetComponent<IPickable>();
    }

    public virtual bool TryConsume(IConsumer<TCtx> consumer)
    {
        if (!CanConsume())
            return false;
    
        var context = ItemEffectCtxManager.Instance.GetContext<TCtx>();
        var itemEffect = GetItemEffect();
        consumer.Consume(itemEffect, context);
        return true;
    }

    public virtual IItemEffect<TCtx> GetItemEffect()
    {
        return ItemEffectManager.Instance.GetOrCreateEffect<TEffect>();
    }

    public virtual bool CanConsume()
    {
        return true;
    }

    public virtual ItemData GetItemData(string key)
    {
        return ItemDataManager.Instance.FindItemDataById(key);
    }

    public virtual void OnTriggerEnter(Collider other)
    {
        pickableComponent?.Picked();
    }
}