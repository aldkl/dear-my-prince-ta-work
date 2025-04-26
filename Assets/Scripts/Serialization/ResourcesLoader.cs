using Cysharp.Threading.Tasks;
using UnityEngine;
using System;

public class ResourcesLoader : IDataLoader
{
    private readonly string _basePath;

    public ResourcesLoader(string basePath = "DataRepositories/")
    {
        _basePath = basePath;
    }

    public async UniTask<string> LoadRepositoryDataAsync(string dataName)
    {
        var textAsset = Resources.Load<TextAsset>($"{_basePath}{dataName}");
        if (textAsset == null)
            throw new Exception($"Repository not found: {dataName}");
        
        return textAsset.text;
    }

    /// <summary>
    /// Resources �������� ������ ����� ������ �ε��մϴ�.
    /// </summary>
    /// <typeparam name="T">�ε��� ���� Ÿ��</typeparam>
    /// <param name="dataPath">Resources ���� �� ��� ��� (��: "Prefabs/Player", "UI/MainMenu")</param>
    /// <returns>�ε�� ����</returns>
    public UniTask<T> LoadAsync<T>(string dataPath) where T : UnityEngine.Object
    {
        // Resources ��ο����� Ȯ���ڸ� ����
        string path = dataPath.Contains(".")
            ? dataPath.Substring(0, dataPath.LastIndexOf('.'))
            : dataPath;

        var asset = Resources.Load<T>(path);
        if (asset == null)
            throw new Exception($"Asset not found in Resources: {path}");

        return UniTask.FromResult(asset);
    }

    public bool IsRepositoryExist(string dataName)
    {
        return Resources.Load<TextAsset>($"{_basePath}{dataName}") != null;
    }
}