using System;

public static class ItemEffectCtxHelper
{
    // Effect를 실행하기 위한 헬퍼 메서드
    public static void ApplyEffect<TCtx, TEffect>(Action<TCtx> contextUpdater) 
        where TCtx : IEffectContext<TCtx>, new()
        where TEffect : IItemEffect<TCtx>, new()
    {
        // 1. Context 업데이트
        var context = ItemEffectCtxManager.Instance.UpdateContext<TCtx>(contextUpdater);
        
        // 2. Effect 가져오기
        var effect = ItemEffectManager.Instance.GetOrCreateEffect<TEffect>();
        
        // 3. Effect 적용
        effect.Apply(context);
    }
}