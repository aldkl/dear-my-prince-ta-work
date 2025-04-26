using UnityEngine;
using System.Linq;

/// <summary>
/// 런타임 환경에서 싱글톤 스크립터블 오브젝트를 찾는 구현체
/// </summary>
public class RuntimeSingletonSOLocator : ISingletonSOLocator
{
    // Resources/SingletonSO 경로에서 에셋을 로드
    private const string RESOURCES_PATH = "SingletonSO";
    
    public T LocateSingletonAsset<T>() where T : ScriptableObject
    {
        // Resources 폴더에서 타입에 맞는 모든 에셋 로드
        T[] assets = Resources.LoadAll<T>(RESOURCES_PATH);
        
        if (assets == null || assets.Length == 0)
        {
            Debug.LogError($"No {typeof(T).Name} found in Resources/{RESOURCES_PATH}. Make sure you have added it.");
            return null;
        }
        
        if (assets.Length > 1)
        {
            Debug.LogWarning($"Multiple instances of {typeof(T).Name} found in Resources/{RESOURCES_PATH}. Using the first one.");
        }
        
        return assets[0];
    }
}