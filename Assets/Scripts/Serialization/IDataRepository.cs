using Cysharp.Threading.Tasks;
using System;
using System.Collections.Generic;

public interface IDataRepository<T> where T : class, new()
{
    UniTask LoadAsync();
    List<T> GetAll();
    T FindById<TKey>(Func<T, TKey> idSelector, TKey id);
    T FindByCompositeKey<TKey>(params (Func<T, TKey> keySelector, TKey keyValue)[] keys);
    List<T> FindAllByCompositeKey<TKey>(params (Func<T, TKey> keySelector, TKey keyValue)[] keys);
    List<T> FindAll(Predicate<T> predicate);
    T Find(Predicate<T> predicate);
    void Clear();
}