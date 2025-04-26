using System.Collections.Generic;

public class ItemEffectManager : Singleton<ItemEffectManager>
{
    private Dictionary<string, IBaseItemEffect> effects = new Dictionary<string, IBaseItemEffect>();

    // 타입을 기반으로 효과 등록
    public void RegisterEffect<T>(T effect) where T : IBaseItemEffect
    {
        string effectId = typeof(T).FullName;
        effect.GetEffectId = effectId;
        effects[effectId] = effect;
    }
    
    // 타입을 기반으로 효과 가져오기
    public T GetEffect<T>() where T : IBaseItemEffect
    {
        string effectId = typeof(T).FullName;
        if (effects.TryGetValue(effectId, out var effect) && effect is T typedEffect)
        {
            return typedEffect;
        }
        
        return default;
    }
    
    // 타입을 기반으로 없으면 생성
    public T GetOrCreateEffect<T>() where T : IBaseItemEffect, new()
    {
        string effectId = typeof(T).FullName;
        if (effects.TryGetValue(effectId, out var effect) && effect is T typedEffect)
        {
            return typedEffect;
        }
        
        var newEffect = new T();
        newEffect.GetEffectId = effectId;
        effects[effectId] = newEffect;
        return newEffect;
    }
}