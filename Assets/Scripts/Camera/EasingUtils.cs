using UnityEngine;

public enum EasingType
{
    Linear,
    EaseIn,
    EaseOut,
    EaseInOut,
    Bounce,
    Elastic
}

public static class EasingUtils
{
    public static float Evaluate(float t, EasingType type)
    {
        switch (type)
        {
            case EasingType.Linear:
                return Linear(t);
                
            case EasingType.EaseIn:
                return EaseIn(t);
                
            case EasingType.EaseOut:
                return EaseOut(t);
                
            case EasingType.EaseInOut:
                return EaseInOut(t);
                
            case EasingType.Bounce:
                return Bounce(t);
                
            case EasingType.Elastic:
                return Elastic(t);
                
            default:
                return t;
        }
    }
    
    // 선형 보간
    public static float Linear(float t)
    {
        return t;
    }
    
    // Ease-In 보간
    public static float EaseIn(float t)
    {
        return t * t;
    }
    
    // Ease-Out 보간
    public static float EaseOut(float t)
    {
        return 1 - (1 - t) * (1 - t);
    }
    
    // Ease-In-Out 보간
    public static float EaseInOut(float t)
    {
        return t < 0.5f
            ? 2 * t * t
            : 1 - Mathf.Pow(-2 * t + 2, 2) / 2;
    }
    
    // 튕김 효과 (Bounce)
    public static float Bounce(float t)
    {
        if (t < 1 / 2.75f)
        {
            return 7.5625f * t * t;
        }
        else if (t < 2 / 2.75f)
        {
            t -= 1.5f / 2.75f;
            return 7.5625f * t * t + 0.75f;
        }
        else if (t < 2.5f / 2.75f)
        {
            t -= 2.25f / 2.75f;
            return 7.5625f * t * t + 0.9375f;
        }
        else
        {
            t -= 2.625f / 2.75f;
            return 7.5625f * t * t + 0.984375f;
        }
    }
    
    // 탄성 효과 (Elastic)
    public static float Elastic(float t)
    {
        float c4 = (2 * Mathf.PI) / 3;
        
        return t == 0
          ? 0
          : t == 1
          ? 1
          : -Mathf.Pow(2, 10 * t - 10) * Mathf.Sin((t * 10 - 10.75f) * c4);
    }
}