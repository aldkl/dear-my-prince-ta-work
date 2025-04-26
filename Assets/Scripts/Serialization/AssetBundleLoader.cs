// AssetBundleTableLoader.cs
using Cysharp.Threading.Tasks;
using UnityEngine;
using System;

public class AssetBundleLoader : IDataLoader
{
    private readonly AssetBundle _assetBundle;

    public AssetBundleLoader(AssetBundle assetBundle)
    {
        _assetBundle = assetBundle ?? throw new ArgumentNullException(nameof(assetBundle));
    }

    public async UniTask<string> LoadRepositoryDataAsync(string dataName)
    {
        var request = _assetBundle.LoadAssetAsync<TextAsset>(dataName);
        await request;
        
        var textAsset = request.asset as TextAsset;
        if (textAsset == null)
            throw new Exception($"Table not found in bundle: {dataName}");
        
        return textAsset.text;
    }

    public bool IsRepositoryExist(string dataName)
    {
        return _assetBundle.Contains(dataName);
    }

    /// <summary>
    /// ���� ���鿡�� ������ �̸��� ������ �ε��մϴ�.
    /// </summary>
    /// <typeparam name="T">�ε��� ���� Ÿ��</typeparam>
    /// <param name="dataPath">���� �� ���� �̸� (��: "Player.prefab", "Monster")</param>
    /// <returns>�ε�� ����</returns>
    public async UniTask<T> LoadAsync<T>(string dataPath) where T : UnityEngine.Object
    {
        var request = _assetBundle.LoadAssetAsync<T>(dataPath);
        await request;

        var asset = request.asset as T;
        if (asset == null)
            throw new Exception($"Asset not found in bundle: {dataPath}");

        return asset;
    }
}