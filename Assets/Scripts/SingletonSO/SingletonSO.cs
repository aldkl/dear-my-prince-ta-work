using UnityEngine;

/// <summary>
/// 모든 싱글톤 스크립터블 오브젝트의 기본 클래스
/// </summary>
public abstract class SingletonSO<T> : ScriptableObject where T : ScriptableObject
{
    private static T _instance;
    
    /// <summary>
    /// 싱글톤 인스턴스에 접근합니다. 인스턴스가 없으면 자동으로 찾거나 생성합니다.
    /// </summary>
    public static T Inst
    {
        get
        {
            if (_instance == null)
            {
                _instance = SingletonSOFactory.Locator.LocateSingletonAsset<T>();
                
                // 인스턴스를 못 찾은 경우 (런타임에서만 발생 가능, 에디터에서는 자동 생성됨)
                if (_instance == null)
                {
                    Debug.LogError($"Failed to locate singleton instance of {typeof(T).Name}. Make sure it exists in the correct location.");
                }
            }
            
            return _instance;
        }
    }
    
    protected virtual void OnEnable()
    {
        // ScriptableObject가 로드될 때 자신을 인스턴스로 설정
        if (_instance == null)
        {
            _instance = this as T;
        }
    }
}