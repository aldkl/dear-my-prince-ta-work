using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Cysharp.Threading.Tasks;
using LogSystem;
using UnityEngine;

public class DataRepository<T> : IDataRepository<T>, IReloadable, IResolveRepository where T : class, new()
{
    private readonly IDataLoader _dataLoader;
    private readonly CsvRepositoryParser _csvParser;
    private readonly DataEntityMapper _entityMapper;
    
    private List<T> _entities;
    private readonly string _dataName;

    public DataRepository(IDataLoader dataLoader, CsvRepositoryParser csvParser, DataEntityMapper entityMapper)
    {
        _dataLoader = dataLoader;
        _csvParser = csvParser;
        _entityMapper = entityMapper;
        _dataName = typeof(T).Name;
    }
    
    public async UniTask LoadAsync()
    {
        try
        {
            string csvContent = await _dataLoader.LoadRepositoryDataAsync(_dataName);
            var (comment, headers, rows) = _csvParser.ParseCsvRepository(csvContent);
    
            StringBuilder s = new StringBuilder();
            s.AppendLine(comment);
            s.AppendLine(string.Join(",", headers));
    
            foreach (var row in rows)
            {
                s.AppendLine(string.Join(",", row));
            }
    
            DevLog.Log(s);
            _entities = _entityMapper.MapToEntities<T>(headers, rows);
        }
        catch (Exception ex)
        {
            Debug.LogError($"Failed to load repository {_dataName}: {ex.Message}");
            throw;
        }
    }
    
    public async UniTask ReloadAsync()
    {
        Clear();
        await LoadAsync();
    }
    
    // 의존성 해결 메서드 구현
    public bool ResolveDependencies(DataManager dataManager)
    {
        EnsureLoaded();
        
        bool allResolved = true;
        foreach (var entity in _entities)
        {
            if (entity is IDependentData dependentEntity)
            {
                if (!dependentEntity.ResolveDependencies(dataManager))
                {
                    allResolved = false;
                }
            }
        }
        
        return allResolved;
    }
    
    public List<T> GetAll()
    {
        EnsureLoaded();
        return _entities;
    }
    
    public T FindById<TKey>(Func<T, TKey> idSelector, TKey id)
    {
        EnsureLoaded();
        return _entities.FirstOrDefault(e => EqualityComparer<TKey>.Default.Equals(idSelector(e), id));
    }
    
    public T FindByCompositeKey<TKey>(params (Func<T, TKey> keySelector, TKey keyValue)[] keys)
    {
        EnsureLoaded();
        
        return _entities.FirstOrDefault(entity => 
        {
            for (int i = 0; i < keys.Length; i++)
            {
                var (keySelector, keyValue) = keys[i];
                if (!EqualityComparer<TKey>.Default.Equals(keySelector(entity), keyValue))
                    return false;
            }
            return true;
        });
    }
    
    public List<T> FindAllByCompositeKey<TKey>(params (Func<T, TKey> keySelector, TKey keyValue)[] keys)
    {
        EnsureLoaded();
        
        return _entities.Where(entity => 
        {
            for (int i = 0; i < keys.Length; i++)
            {
                var (keySelector, keyValue) = keys[i];
                if (!EqualityComparer<TKey>.Default.Equals(keySelector(entity), keyValue))
                    return false;
            }
            return true;
        }).ToList();
    }
    
    public List<T> FindAll(Predicate<T> predicate)
    {
        EnsureLoaded();
        return _entities.FindAll(predicate);
    }
    
    public T Find(Predicate<T> predicate)
    {
        EnsureLoaded();
        return _entities.Find(predicate);
    }
    
    public void Clear()
    {
        _entities = null;
    }
    
    private void EnsureLoaded()
    {
        if (_entities == null)
            throw new InvalidOperationException($"Repository {_dataName} not loaded.");
    }
}