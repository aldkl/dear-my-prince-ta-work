#if UNITY_EDITOR
using Cysharp.Threading.Tasks;
using UnityEngine;
using System;
using UnityEditor;

public class AssetDatabaseLoader : IDataLoader
{
    private readonly string _assetPath;
    private readonly string _extension;

    public AssetDatabaseLoader(string assetPath = "Assets/DataRepositories", string extension = ".csv")
    {
        _assetPath = assetPath;
        _extension = extension;
    }

    public async UniTask<string> LoadRepositoryDataAsync(string dataName)
    {
        string fullPath = $"{_assetPath}/{dataName}{_extension}";
        var textAsset = AssetDatabase.LoadAssetAtPath<TextAsset>(fullPath);
        
        if (textAsset == null)
            throw new Exception($"Repository not found at path: {fullPath}");
            
        return textAsset.text;
    }

    /// <summary>
    /// �����Ϳ��� ������ ���� ����� ������ �ε��մϴ�.
    /// </summary>
    /// <typeparam name="T">�ε��� ���� Ÿ��</typeparam>
    /// <param name="dataPath">������ ������Ʈ �� ���� ��� (��: "Assets/Prefabs/Player.prefab")</param>
    /// <returns>�ε�� ����</returns>
    public UniTask<T> LoadAsync<T>(string dataPath) where T : UnityEngine.Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(dataPath);
        if (asset == null)
            throw new Exception($"Asset not found at path: {dataPath}");

        return UniTask.FromResult(asset);
    }

    public bool IsRepositoryExist(string dataName)
    {
        string fullPath = $"{_assetPath}/{dataName}{_extension}";
        return AssetDatabase.LoadAssetAtPath<TextAsset>(fullPath) != null;
    }
}
#endif