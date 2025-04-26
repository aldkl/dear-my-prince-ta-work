using Cysharp.Threading.Tasks;
using UnityEngine;

public class DataLoaderInitializer : Singleton<DataLoaderInitializer>
{
    DataManager _dataManager;
    public override async void Init()
    {
        _dataManager = DataManager.Instance;
        await InitializeRepositoriesAsync();
    }
    
    private async UniTask InitializeRepositoriesAsync()
    {
        // 로더 생성
        #if UNITY_EDITOR
        // IDataLoader loader = new AssetDatabaseLoader();
        IDataLoader loader = new ResourcesLoader();
        #elif UNITY_STANDALONE
        IDataLoader loader = new ResourcesLoader();
        #endif       
        // 데이터 매니저 초기화
        _dataManager.Initialize(loader);

        // 데이터 타입 등록
        RegisterDatas();

        // 모든 테이블 로드 (의존성 순서에 따라 자동으로 로드)
        await _dataManager.LoadAllTablesAsync();
    }
 
    private void RegisterDatas()
    {
        _dataManager.RegisterData<ParticleData>();
        _dataManager.RegisterData<CharacterData>();
        _dataManager.RegisterData<SkillData>();
        _dataManager.RegisterData<UIData>();
        _dataManager.RegisterData<UIStringData>();
        _dataManager.RegisterData<MonsterData>();
        _dataManager.RegisterData<SpawnData>();
    }
}
