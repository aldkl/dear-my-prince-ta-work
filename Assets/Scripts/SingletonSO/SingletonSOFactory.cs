using UnityEngine;

/// <summary>
/// 싱글톤 스크립터블 오브젝트 로케이터를 제공하는 팩토리
/// </summary>
public static class SingletonSOFactory
{
    private static ISingletonSOLocator _locator;
    
    // 싱글톤 로케이터 인스턴스 제공
    public static ISingletonSOLocator Locator
    {
        get
        {
            if (_locator == null)
            {
#if UNITY_EDITOR
                _locator = new EditorSingletonSOLocator();
#else
                _locator = new RuntimeSingletonSOLocator();
#endif
            }
            
            return _locator;
        }
    }
}