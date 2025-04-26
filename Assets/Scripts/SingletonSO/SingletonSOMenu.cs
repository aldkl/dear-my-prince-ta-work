#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.IO;

/// <summary>
/// 싱글톤 스크립터블 오브젝트 관리를 위한 에디터 메뉴
/// </summary>
public static class SingletonSOMenu
{
    private const string SINGLETON_FOLDER_PATH = "Assets/SingletonSO";
    private const string RESOURCES_FOLDER_PATH = "Assets/Resources/SingletonSO";
    
    [MenuItem("Tools/SingletonSO/Setup Folders")]
    public static void SetupFolders()
    {
        // SingletonSO 폴더 생성
        if (!AssetDatabase.IsValidFolder(SINGLETON_FOLDER_PATH))
        {
            AssetDatabase.CreateFolder("Assets", "SingletonSO");
        }
        
        // Resources 폴더 생성
        string resourcesPath = "Assets/Resources";
        if (!AssetDatabase.IsValidFolder(resourcesPath))
        {
            AssetDatabase.CreateFolder("Assets", "Resources");
        }
        
        // Resources/SingletonSO 폴더 생성
        if (!AssetDatabase.IsValidFolder(RESOURCES_FOLDER_PATH))
        {
            AssetDatabase.CreateFolder(resourcesPath, "SingletonSO");
        }
        
        AssetDatabase.Refresh();
        Debug.Log("SingletonSO folders setup complete.");
    }
    
    [MenuItem("Tools/SingletonSO/Sync to Resources")]
    public static void SyncToResources()
    {
        // 먼저 폴더 설정
        SetupFolders();
        
        // SingletonSO 폴더의 모든 에셋을 Resources/SingletonSO로 복사
        string[] guids = AssetDatabase.FindAssets("t:ScriptableObject", new[] { SINGLETON_FOLDER_PATH });
        
        foreach (string guid in guids)
        {
            string sourcePath = AssetDatabase.GUIDToAssetPath(guid);
            string fileName = Path.GetFileName(sourcePath);
            string destPath = Path.Combine(RESOURCES_FOLDER_PATH, fileName);
            
            // 에셋 복사 (이미 있으면 덮어쓰기)
            AssetDatabase.CopyAsset(sourcePath, destPath);
            Debug.Log($"Synced {fileName} to Resources folder");
        }
        
        AssetDatabase.Refresh();
        Debug.Log("Sync to Resources complete.");
    }
    
    // 에디터가 시작될 때 폴더 설정 확인
    [InitializeOnLoadMethod]
    private static void Initialize()
    {
        SetupFolders();
    }
}
#endif