// AddressableTableLoader.cs
using Cysharp.Threading.Tasks;
using UnityEngine;
//using UnityEngine.AddressableAssets;
using System;

public class AddressableLoader : IDataLoader
{
    private readonly string _addressPrefix;

    public AddressableLoader(string addressPrefix = "table_")
    {
        _addressPrefix = addressPrefix;
    }

    public async UniTask<string> LoadRepositoryDataAsync(string dataName)
    {
        var address = $"{_addressPrefix}{dataName}";
        //var textAsset = await Addressables.LoadAssetAsync<TextAsset>(address);
        //if (textAsset == null)
        //    throw new Exception($"Table not found at address: {address}");
        
        //return textAsset.text;
        return string.Empty;
    }

    /// <summary>
    /// Addressables �ý����� ���� ������ �ּ��� ������ �ε��մϴ�.
    /// </summary>
    /// <typeparam name="T">�ε��� ���� Ÿ��</typeparam>
    /// <param name="dataPath">������ ��ü Addressable �ּ� (��: "prefabs/player", "textures/main")</param>
    /// <returns>�ε�� ����</returns>
    public async UniTask<T> LoadAsync<T>(string dataPath) where T : UnityEngine.Object
    {
        //var asset = await Addressables.LoadAssetAsync<T>(addressableKey);
        //if (asset == null)
        //    throw new Exception($"Asset not found at address: {addressableKey}");

        //return asset;

        // Addressables�� ���� �ּ�ó���Ǿ� �־� �ӽ� �ڵ�
        await UniTask.Yield();
        return null;
    }

    public bool IsRepositoryExist(string dataName)
    {
        // Simplified implementation
        return true;
    }
}