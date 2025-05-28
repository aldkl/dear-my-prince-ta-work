using Cysharp.Threading.Tasks;
using UnityEngine;
using System;
using System.Collections.Generic;

public class ResourcesLoader : IDataLoader
{
    private readonly string _basePath;
    private readonly Dictionary<string, string> _textCache = new Dictionary<string, string>();
    private readonly Dictionary<string, UnityEngine.Object> _assetCache = new Dictionary<string, UnityEngine.Object>();

    public ResourcesLoader(string basePath = "DataRepositories/")
    {
        _basePath = basePath;
    }

    public async UniTask<string> LoadRepositoryDataAsync(string dataName)
    {
        string fullPath = $"{_basePath}{dataName}";
        
        if (_textCache.TryGetValue(fullPath, out string cachedText))
        {
            return cachedText;
        }

        var textAsset = Resources.Load<TextAsset>(fullPath);
        if (textAsset == null)
            throw new Exception($"Repository not found: {dataName}");
        
        string text = textAsset.text;
        _textCache[fullPath] = text;
        
        return text;
    }

    /// <summary>
    /// Resources 폴더에서 에셋을 로드하고 캐싱합니다.
    /// </summary>
    /// <typeparam name="T">로드할 에셋 타입</typeparam>
    /// <param name="dataPath">Resources 폴더 내 에셋 경로 (예: "Prefabs/Player", "UI/MainMenu")</param>
    /// <returns>로드된 에셋</returns>
    public UniTask<T> LoadAsync<T>(string dataPath) where T : UnityEngine.Object
    {
        string path = dataPath.Contains(".")
            ? dataPath.Substring(0, dataPath.LastIndexOf('.'))
            : dataPath;

        string cacheKey = $"{typeof(T).Name}:{path}";
        
        if (_assetCache.TryGetValue(cacheKey, out UnityEngine.Object cachedAsset))
        {
            return UniTask.FromResult(cachedAsset as T);
        }

        var asset = Resources.Load<T>(path);
        if (asset == null)
            throw new Exception($"Asset not found in Resources: {path}");

        _assetCache[cacheKey] = asset;
        return UniTask.FromResult(asset);
    }

    public bool IsRepositoryExist(string dataName)
    {
        string fullPath = $"{_basePath}{dataName}";
        
        if (_textCache.ContainsKey(fullPath))
            return true;
            
        return Resources.Load<TextAsset>(fullPath) != null;
    }
}