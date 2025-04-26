// IReloadable.cs
using Cysharp.Threading.Tasks;

public interface IReloadable
{
    UniTask ReloadAsync();
}