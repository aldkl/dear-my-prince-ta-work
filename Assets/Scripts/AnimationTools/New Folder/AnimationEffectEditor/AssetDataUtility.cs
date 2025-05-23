using System.Collections.Generic;
using UnityEngine;

public static class AssetDatabaseUtility
{
    #if UNITY_EDITOR
    public static List<string> FindAssets(string searchQuery, string[] searchIn, string[] extensions)
    {
        List<string> results = new List<string>();
        
        string filter = searchQuery;
        string[] guids = UnityEditor.AssetDatabase.FindAssets(filter, searchIn);
        
        foreach (string guid in guids)
        {
            string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
            string extension = System.IO.Path.GetExtension(path).ToLower();
            
            if (System.Array.IndexOf(extensions, extension) != -1)
            {
                results.Add(path);
            }
        }
        
        return results;
    }

    public static GameObject LoadAssetAtPath(string assetPath)
    {
        return UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
    }
    #endif
}