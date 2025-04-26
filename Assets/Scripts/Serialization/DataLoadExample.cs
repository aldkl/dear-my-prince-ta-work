// #if UNITY_EDITOR
// using System;
// using System.Collections.Generic;
// using Cysharp.Threading.Tasks;
// using UnityEngine;
//
// public class DataLoadExample : MonoBehaviour
// {
//     private async void Start()
//     {
//         await InitializeRepositoriesAsync();
//         
//         // 테이블 데이터 접근 예시
//         var characterRepo = DataManager.Instance.GetRepository<CharacterData>();
//         Debug.Log($"Loaded {characterRepo.GetAll().Count} character entries");
//         // 일반 파티클 재생
//       
//     }
//
//     private void Update()
//     {
//         if (Input.GetKeyDown(KeyCode.Space))
//         {
//             Call().Forget();
//         }
//     }
//
//     public async UniTask Call()
//     {
//         ParticleSystem particle = await ParticleManager.Instance.PlayParticleAsync(
//             "attack",      // 파티클 데이터에 정의된 ID
//             Vector3.zero // 위치
//         );
//     }
//    
//     
//     private async UniTask InitializeRepositoriesAsync()
//     {
//         // 로더 생성
//         IDataLoader loader = new AssetDatabaseLoader();
//         
//         // 데이터 매니저 초기화
//         DataManager.Instance.Initialize(loader);
//
//         // 데이터 타입 등록
//         DataManager.Instance.RegisterData<ParticleData>();
//         DataManager.Instance.RegisterData<CharacterData>();
//         DataManager.Instance.RegisterData<SkillData>();
//         DataManager.Instance.RegisterData<UIData>();
//         DataManager.Instance.RegisterData<UIStringData>();
//         
//         // 모든 테이블 로드 (의존성 순서에 따라 자동으로 로드)
//         await DataManager.Instance.LoadAllTablesAsync();
//     }
// }
// #endif