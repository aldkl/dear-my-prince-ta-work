#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.IO;

/// <summary>
/// 에디터 환경에서 싱글톤 스크립터블 오브젝트를 찾는 구현체
/// </summary>
public class EditorSingletonSOLocator : ISingletonSOLocator
{
    private const string SINGLETON_FOLDER_PATH = "Assets/Resources/SingletonSO";
    
    public T LocateSingletonAsset<T>() where T : ScriptableObject
    {
        // 폴더가 없으면 생성
        EnsureSingletonFolderExists();
        
        // 특정 타입의 에셋을 SINGLETON_FOLDER_PATH 경로에서 찾기
        string[] guids = AssetDatabase.FindAssets($"t:{typeof(T).Name}", new[] { SINGLETON_FOLDER_PATH });
        
        if (guids.Length == 0)
        {
            Debug.LogWarning($"No {typeof(T).Name} found in {SINGLETON_FOLDER_PATH}. Creating a default instance.");
            return CreateDefaultInstance<T>();
        }
        
        if (guids.Length > 1)
        {
            Debug.LogWarning($"Multiple instances of {typeof(T).Name} found in {SINGLETON_FOLDER_PATH}. Using the first one.");
        }
        
        string path = AssetDatabase.GUIDToAssetPath(guids[0]);
        return AssetDatabase.LoadAssetAtPath<T>(path);
    }
    
    private void EnsureSingletonFolderExists()
    {
        if (!AssetDatabase.IsValidFolder(SINGLETON_FOLDER_PATH))
        {
            string parentFolder = Path.GetDirectoryName(SINGLETON_FOLDER_PATH);
            string folderName = Path.GetFileName(SINGLETON_FOLDER_PATH);
            AssetDatabase.CreateFolder(parentFolder, folderName);
            AssetDatabase.Refresh();
        }
    }
    
    private T CreateDefaultInstance<T>() where T : ScriptableObject
    {
        T instance = ScriptableObject.CreateInstance<T>();
        string assetPath = $"{SINGLETON_FOLDER_PATH}/{typeof(T).Name}.asset";
        
        AssetDatabase.CreateAsset(instance, assetPath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        
        Debug.Log($"Created default instance of {typeof(T).Name} at {assetPath}");
        
        return instance;
    }
}
#endif