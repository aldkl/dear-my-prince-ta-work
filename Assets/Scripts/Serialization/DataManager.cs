using Cysharp.Threading.Tasks;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class DataManager: Singleton<DataManager>
{
    private IDataLoader _dataLoader;
    private readonly CsvRepositoryParser _csvParser = new CsvRepositoryParser();
    private readonly DataEntityMapper _entityMapper = new DataEntityMapper();
    
    // 리포지토리 이름별 레포지토리 저장
    private readonly Dictionary<string, IReloadable> _repositories = new Dictionary<string, IReloadable>();
    
    // 타입에서 데이터 이름 매핑
    private readonly Dictionary<Type, string> _typeToDataName = new Dictionary<Type, string>();
    
    // 데이터 이름에서 타입 매핑
    private readonly Dictionary<string, Type> _dataNameToType = new Dictionary<string, Type>();
    
    // 타입별 레포지토리 생성 함수를 저장
    private readonly Dictionary<Type, Func<IReloadable>> _repositoryFactories = new Dictionary<Type, Func<IReloadable>>();
    
    // 테이블 의존성 관리
    private readonly Dictionary<Type, HashSet<Type>> _dependencies = new Dictionary<Type, HashSet<Type>>();
    
    #if UNITY_EDITOR
    private readonly HashSet<Type> _processingTypes = new HashSet<Type>(); // 순환 참조 감지용
    #endif

    public IDataLoader GetLoader()=> _dataLoader;
    public void Initialize(IDataLoader dataLoader)
    {
        _dataLoader = dataLoader;
        ParticleManager.Instance.Initialize(dataLoader);
    }

    public void RegisterData<T>() where T : class, new()
    {
        RegisterData<T>(typeof(T).Name);
    }
    
    public void RegisterData<T>(string DataName) where T : class, new()
    {
        var type = typeof(T);
        _typeToDataName[type] = DataName;
        _dataNameToType[DataName] = type;
        
        // 이 타입에 대한 레포지토리 생성 함수 등록
        _repositoryFactories[type] = () => new DataRepository<T>(_dataLoader, _csvParser, _entityMapper);
    }
    
    // 테이블 간 의존성 등록
    public void RegisterDependency<TDependent, TDependency>()
    {
        var dependentType = typeof(TDependent);
        var dependencyType = typeof(TDependency);
        
        if (!_dependencies.ContainsKey(dependentType))
            _dependencies[dependentType] = new HashSet<Type>();
            
        _dependencies[dependentType].Add(dependencyType);
    }
    
    // 모든 테이블의 종속성 등록
    public void RegisterAllDependencies()
    {
        foreach (var type in _typeToDataName.Keys)
        {
            if (typeof(IDependentData).IsAssignableFrom(type))
            {
                var instance = Activator.CreateInstance(type) as IDependentData;
                instance?.RegisterDependencies(this);
            }
        }
        
        // 에디터 모드에서만 순환 참조 검사
        #if UNITY_EDITOR
        DetectCircularDependencies();
        #endif
    }
    
    #if UNITY_EDITOR
    private void DetectCircularDependencies()
    {
        foreach (var type in _dependencies.Keys)
        {
            _processingTypes.Clear();
            var cycle = FindCycle(type, new HashSet<Type>());
            if (cycle.Count > 0)
            {
                Debug.LogError($"순환 참조 감지: {string.Join(" -> ", cycle.Select(t => t.Name))} -> {type.Name}");
            }
        }
    }

    private List<Type> FindCycle(Type current, HashSet<Type> visited)
    {
        if (_processingTypes.Contains(current))
        {
            return new List<Type> { current };
        }
        
        if (visited.Contains(current) || !_dependencies.ContainsKey(current))
        {
            return new List<Type>();
        }
        
        _processingTypes.Add(current);
        visited.Add(current);
        
        foreach (var dependency in _dependencies[current])
        {
            var cycle = FindCycle(dependency, visited);
            if (cycle.Count > 0)
            {
                cycle.Insert(0, current);
                return cycle;
            }
        }
        
        _processingTypes.Remove(current);
        return new List<Type>();
    }
    #endif
    
    // 의존성에 따른 로딩 순서 결정
    private List<Type> DetermineLoadOrder()
    {
        List<Type> result = new List<Type>();
        HashSet<Type> visited = new HashSet<Type>();
        
        foreach (var type in _typeToDataName.Keys)
        {
            VisitForLoadOrder(type, visited, result);
        }
        
        result.Reverse(); // 의존성 역순
        return result;
    }

    private void VisitForLoadOrder(Type type, HashSet<Type> visited, List<Type> result)
    {
        if (visited.Contains(type))
            return;
            
        visited.Add(type);
        
        // 이 타입이 의존하는 다른 타입들을 먼저 방문
        if (_dependencies.TryGetValue(type, out var dependencies))
        {
            foreach (var dependency in dependencies)
            {
                if (_typeToDataName.ContainsKey(dependency))
                {
                    VisitForLoadOrder(dependency, visited, result);
                }
            }
        }
        
        result.Add(type);
    }
    
    // 모든 테이블 로드 및 참조 해결
    public async UniTask LoadAllTablesAsync()
    {
        // 의존성 정보 등록
        RegisterAllDependencies();
        
        // 의존성에 따른 로딩 순서 결정
        var loadOrder = DetermineLoadOrder();
        Debug.Log($"테이블 로딩 순서: {string.Join(" -> ", loadOrder.Select(t => t.Name))}");
        
        // 로딩 순서대로 테이블 로드
        foreach (var type in loadOrder)
        {
            if (_typeToDataName.TryGetValue(type, out var dataName))
            {
                Debug.Log($"테이블 로딩 중: {dataName}");
                await LoadDataByName(dataName);
            }
        }
        
        // 종속성 해결
        ResolveAllDependencies();
    }
    
    // 종속성 해결 및 검증
    public void ResolveAllDependencies()
    {
        bool allResolved = true;
        List<string> failedEntities = new List<string>();
        
        foreach (var entry in _repositories)
        {
            var dataName = entry.Key;
            if (!_dataNameToType.TryGetValue(dataName, out var type))
                continue;
                
            if (typeof(IDependentData).IsAssignableFrom(type))
            {
                var repository = entry.Value as IResolveRepository;
                if (repository != null)
                {
                    Debug.Log($"테이블 참조 해결 중: {dataName}");
                    bool result = repository.ResolveDependencies(this);
                    if (!result)
                    {
                        allResolved = false;
                        failedEntities.Add(dataName);
                    }
                }
            }
        }
        
        // 결과 보고
        if (!allResolved)
        {
            string errorMessage = $"테이블 참조 해결 실패: {string.Join(", ", failedEntities)}";
            Debug.LogError(errorMessage);
            throw new Exception(errorMessage);
        }
        else
        {
            Debug.Log("모든 테이블 참조가 성공적으로 해결되었습니다.");
        }
    }
    
    public async UniTask LoadDataAsync<T>() where T : class, new()
    {
        if (_dataLoader == null)
            throw new InvalidOperationException("DataManager not initialized");
        
        var repository = GetRepository<T>();
        await repository.LoadAsync();
    }
    
    public async UniTask LoadDataByName(string DataName)
    {
        if (_dataLoader == null)
            throw new InvalidOperationException("DataManager not initialized");
            
        if (_dataNameToType.TryGetValue(DataName, out var type))
        {
            if (!_repositories.TryGetValue(DataName, out var repo))
            {
                if (_repositoryFactories.TryGetValue(type, out var factory))
                {
                    repo = factory();
                    _repositories[DataName] = repo;
                }
                else
                {
                    throw new InvalidOperationException($"타입 {type.Name}에 대한 레포지토리 팩토리가 등록되지 않았습니다.");
                }
            }
            
            await repo.ReloadAsync();
        }
        else
        {
            try
            {
                string csvContent = await _dataLoader.LoadRepositoryDataAsync(DataName);
                Debug.LogWarning($"CSV 파일은 존재하지만 등록된 타입이 없습니다: {DataName}");
                throw new InvalidOperationException($"리포지토리 타입이 등록되지 않았습니다: {DataName}");
            }
            catch (Exception ex)
            {
                Debug.LogError($"리포지토리 로드 실패: {DataName}, 에러: {ex.Message}");
                throw;
            }
        }
    }
    
    public IDataRepository<T> GetRepository<T>() where T : class, new()
    {
        var type = typeof(T);
        if (!_typeToDataName.TryGetValue(type, out var DataName))
        {
            DataName = type.Name;
            RegisterData<T>(DataName);
        }
        
        if (!_repositories.TryGetValue(DataName, out var repo))
        {
            var repository = new DataRepository<T>(_dataLoader, _csvParser, _entityMapper);
            _repositories[DataName] = repository;
            return repository;
        }
        
        return (IDataRepository<T>)repo;
    }
    
    public async UniTask ReloadAllRepositoryAsync()
    {
        foreach (var repository in _repositories.Values)
        {
            await repository.ReloadAsync();
        }
    }
    
    public List<string> GetAllRegisteredDataNames()
    {
        return new List<string>(_dataNameToType.Keys);
    }
    
    public void Clear()
    {
        _repositories.Clear();
    }
}