// DataManagerEditor.cs
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using Cysharp.Threading.Tasks;
using System.IO;
using System;
using System.Collections.Generic;

public class DataManagerEditor : EditorWindow
{
    private string _assetPath = "Assets/DataRepositories";
    private bool _useAssetDatabase = true;
    private readonly Dictionary<string, bool> _repositoryLoadStatus = new Dictionary<string, bool>();
    
    [MenuItem("Tools/Data Manager/Reload All Datas %#r")] // Ctrl+Shift+R 단축키
    private static async void ReloadAllDatas()
    {
        if (Application.isPlaying)
        {
            await DataManager.Instance.ReloadAllRepositoryAsync();
            Debug.Log("All Datas reloaded successfully");
        }
        else
        {
            var window = GetWindow<DataManagerEditor>();
            await window.ReloadRepositoryInEditMode();
        }
    }
    
    [MenuItem("Tools/Data Manager/Open Data Manager")]
    private static void OpenDataManager()
    {
        GetWindow<DataManagerEditor>("Data Manager");
    }
    
    private void OnGUI()
    {
        GUILayout.Label("Data Manager", EditorStyles.boldLabel);
        
        EditorGUILayout.Space();
        
        _assetPath = EditorGUILayout.TextField("CSV 파일 경로", _assetPath);
        _useAssetDatabase = EditorGUILayout.Toggle("AssetDatabase 사용", _useAssetDatabase);
        
        EditorGUILayout.Space();
        
        if (GUILayout.Button("데이터 리로드"))
        {
            if (Application.isPlaying)
            {
                DataManager.Instance.ReloadAllRepositoryAsync().Forget();
                Debug.Log("데이터 리로드 요청 (실행 모드)");
            }
            else
            {
                ReloadRepositoryInEditMode().Forget();
            }
        }
        
        EditorGUILayout.Space();
        GUILayout.Label("데이터 로드 상태", EditorStyles.boldLabel);
        
        foreach (var entry in _repositoryLoadStatus)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(entry.Key);
            EditorGUILayout.LabelField(entry.Value ? "로드됨 ✓" : "미로드 ✗");
            EditorGUILayout.EndHorizontal();
        }
    }
    
    private async UniTask ReloadRepositoryInEditMode()
    {
        if (!Directory.Exists(_assetPath))
        {
            EditorUtility.DisplayDialog("Error", $"Directory not found: {_assetPath}", "OK");
            return;
        }
        
        // 데이터 매니저 초기화 (에디터 모드)
        IDataLoader loader = new AssetDatabaseLoader(_assetPath);
        DataManager.Instance.Initialize(loader);
        
        // 사전 등록된 데이터 타입이 있다면 사용
        var registeredRepositories = DataManager.Instance.GetAllRegisteredDataNames();
        
        _repositoryLoadStatus.Clear();
        
        try
        {
            // 파일 시스템에서 CSV 파일 검색
            string[] csvFiles = Directory.GetFiles(_assetPath, "*.csv");
            Debug.Log($"{csvFiles.Length}개의 CSV 파일을 발견했습니다: {_assetPath}");
            
            // 파일 기반 데이터 목록 구성
            HashSet<string> repositorySet = new HashSet<string>();
            foreach (var file in csvFiles)
            {
                string fileName = Path.GetFileNameWithoutExtension(file);
                repositorySet.Add(fileName);
            }
            
            // 등록된 데이터과 파일 기반 데이터 합치기
            foreach (var repositoryName in registeredRepositories)
            {
                repositorySet.Add(repositoryName);
            }
            
            // 데이터 로드 시도
            foreach (var repository in repositorySet)
            {
                try
                {
                    // DataManager를 통해 데이터 로드 시도
                    await DataManager.Instance.LoadDataByName(repository);
                    _repositoryLoadStatus[repository] = true;
                    Debug.Log($"데이터 로드 성공: {repository}");
                }
                catch (Exception ex)
                {
                    _repositoryLoadStatus[repository] = false;
                    Debug.LogWarning($"데이터 로드 실패: {repository}, 에러: {ex.Message}");
                }
            }
            
            Debug.Log("에디터 모드에서 데이터 리로드 완료");
            Repaint();
        }
        catch (Exception ex)
        {
            Debug.LogError($"데이터 리로드 오류: {ex.Message}");
            EditorUtility.DisplayDialog("Error", $"데이터 리로드 실패: {ex.Message}", "OK");
        }
    }
}
#endif