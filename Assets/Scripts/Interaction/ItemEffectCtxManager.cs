using System;
using System.Collections.Generic;

public class ItemEffectCtxManager : Singleton<ItemEffectCtxManager>
{
    private Dictionary<Type, object> contexts = new Dictionary<Type, object>();

    // Context 가져오기 (없으면 생성)
    public TCtx GetContext<TCtx>() where TCtx : IEffectContext<TCtx>, new()
    {
        Type contextType = typeof(TCtx);
        
        if (contexts.TryGetValue(contextType, out var existingContext) && existingContext is TCtx typedContext)
        {
            return typedContext;
        }
        
        var newContext = new TCtx();
        contexts[contextType] = newContext;
        return newContext;
    }
    
    // Context 업데이트 (없으면 생성 후 업데이트)
    public TCtx UpdateContext<TCtx>(Action<TCtx> updateAction) where TCtx : IEffectContext<TCtx>, new()
    {
        var context = GetContext<TCtx>();
        updateAction?.Invoke(context);
        return context;
    }
    
    // Context 제거
    public void RemoveContext<TCtx>() where TCtx : IEffectContext<TCtx>
    {
        contexts.Remove(typeof(TCtx));
    }
    
    // 모든 Context 제거
    public void ClearAllContexts()
    {
        contexts.Clear();
    }
}