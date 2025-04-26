// ITableDataLoader.cs
using Cysharp.Threading.Tasks;

public interface IDataLoader
{
    UniTask<string> LoadRepositoryDataAsync(string dataName);
    bool IsRepositoryExist(string dataName);
    UniTask<T> LoadAsync<T>(string dataPath) where T : UnityEngine.Object;
}