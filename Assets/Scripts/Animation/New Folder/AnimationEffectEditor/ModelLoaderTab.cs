using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class ModelLoaderTab
{
    private ModelLoader _modelLoader;
    private string _searchQuery = "";
    private List<string> _searchResults = new List<string>();
    private Vector2 _scrollPosition;
    private bool _isLoading = false;

    public ModelLoaderTab()
    {
        _modelLoader = new ModelLoader(GridSystem.Instance);
        _searchQuery = EditorPrefsManager.LoadLastSearchQuery();
        
        // 초기 검색 결과 로드
        if (!string.IsNullOrEmpty(_searchQuery))
        {
            PerformSearch();
        }
    }

    public void OnGUI()
    {
        EditorGUILayout.BeginVertical();
        
        DrawSearchPanel();
        EditorGUILayout.Space();
        DrawGridSettingsPanel();
        EditorGUILayout.Space();
        DrawModelListPanel();
        
        if (AnimationEditorManager.Instance.SelectedModel != null)
        {
            EditorGUILayout.Space();
            DrawSelectedModelPanel();
        }
        
        EditorGUILayout.EndVertical();
    }

    private void DrawSearchPanel()
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("모델 검색", EditorStyles.boldLabel);
        
        EditorGUILayout.BeginHorizontal();
        
        string newQuery = EditorGUILayout.TextField("검색어", _searchQuery);
        if (newQuery != _searchQuery)
        {
            _searchQuery = newQuery;
            EditorPrefsManager.SaveLastSearchQuery(_searchQuery);
        }
        
        EditorGUI.BeginDisabledGroup(_isLoading);
        if (GUILayout.Button("검색", GUILayout.Width(60)))
        {
            PerformSearch();
        }
        EditorGUI.EndDisabledGroup();
        
        EditorGUILayout.EndHorizontal();
        
        if (_isLoading)
        {
            EditorGUILayout.HelpBox("검색 중...", MessageType.Info);
        }
        
        EditorGUILayout.EndVertical();
    }

    private void DrawGridSettingsPanel()
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("그리드 설정", EditorStyles.boldLabel);
        
        float newCellSize = EditorGUILayout.FloatField("셀 크기", GridSystem.Instance.CellSize);
        if (newCellSize != GridSystem.Instance.CellSize && newCellSize > 0)
        {
            GridSystem.Instance.CellSize = newCellSize;
            EditorPrefsManager.SaveGridSettings(GridSystem.Instance.CellSize, GridSystem.Instance.GridSize);
        }
        
        Vector2Int newGridSize = EditorGUILayout.Vector2IntField("그리드 크기", GridSystem.Instance.GridSize);
        if (newGridSize != GridSystem.Instance.GridSize && newGridSize.x > 0 && newGridSize.y > 0)
        {
            GridSystem.Instance.GridSize = newGridSize;
            EditorPrefsManager.SaveGridSettings(GridSystem.Instance.CellSize, GridSystem.Instance.GridSize);
        }
        
        if (GUILayout.Button("그리드 초기화"))
        {
            GridSystem.Instance.ResetGrid();
            SceneView.RepaintAll();
        }
        
        EditorGUILayout.EndVertical();
    }

    private void DrawModelListPanel()
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("검색 결과", EditorStyles.boldLabel);
        
        if (_searchResults.Count == 0)
        {
            EditorGUILayout.HelpBox(
                string.IsNullOrEmpty(_searchQuery) ? 
                "검색어를 입력하고 검색 버튼을 누르세요." : 
                "검색 결과가 없습니다.",
                MessageType.Info
            );
        }
        else
        {
            EditorGUILayout.LabelField($"총 {_searchResults.Count}개의 모델을 찾았습니다.");
            
            _scrollPosition = EditorGUILayout.BeginScrollView(_scrollPosition, GUILayout.Height(200));
            
            foreach (string modelPath in _searchResults)
            {
                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                
                // 모델 이름 표시
                string modelName = System.IO.Path.GetFileNameWithoutExtension(modelPath);
                EditorGUILayout.LabelField(modelName, GUILayout.MaxWidth(EditorGUIUtility.currentViewWidth - 140));
                
                // 로드 버튼
                if (GUILayout.Button("로드", GUILayout.Width(60)))
                {
                    LoadSelectedModel(modelPath);
                    GUIUtility.ExitGUI(); // UI 리프레시 방지
                }
                
                EditorGUILayout.EndHorizontal();
            }
            
            EditorGUILayout.EndScrollView();
        }
        
        EditorGUILayout.EndVertical();
    }

    private void DrawSelectedModelPanel()
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("선택된 모델", EditorStyles.boldLabel);
        
        GameObject selectedModel = AnimationEditorManager.Instance.SelectedModel;
        EditorGUILayout.LabelField("이름: " + selectedModel.name);
        
        ModelController controller = selectedModel.GetComponent<ModelController>();
        if (controller != null)
        {
            DrawRotationControls(controller);
        }
        
        if (GUILayout.Button("선택 해제"))
        {
            AnimationEditorManager.Instance.ClearSelection();
        }
        
        EditorGUILayout.EndVertical();
    }
    
    private void DrawRotationControls(ModelController controller)
    {
        EditorGUILayout.LabelField("회전 제어:", EditorStyles.boldLabel);
        
        // Y축(수직축) 회전 슬라이더
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("Y축 회전:", GUILayout.Width(60));
        
        float currentRotation = controller.CurrentRotation;
        float newRotation = EditorGUILayout.Slider(currentRotation, 0f, 360f);
        
        if (newRotation != currentRotation)
        {
            controller.SetRotation(newRotation);
            SceneView.RepaintAll();
        }
        EditorGUILayout.EndHorizontal();
        
        // 회전 버튼들
        EditorGUILayout.BeginHorizontal();
        
        if (GUILayout.Button("-90°"))
        {
            controller.Rotate90CounterClockwise();
            SceneView.RepaintAll();
        }
        
        if (GUILayout.Button("-5°"))
        {
            controller.Rotate5CounterClockwise();
            SceneView.RepaintAll();
        }
        
        if (GUILayout.Button("리셋"))
        {
            controller.ResetRotation();
            SceneView.RepaintAll();
        }
        
        if (GUILayout.Button("+5°"))
        {
            controller.Rotate5Clockwise();
            SceneView.RepaintAll();
        }
        
        if (GUILayout.Button("+90°"))
        {
            controller.Rotate90Clockwise();
            SceneView.RepaintAll();
        }
        
        EditorGUILayout.EndHorizontal();
    }

    private void PerformSearch()
    {
        // 검색어 저장
        EditorPrefsManager.SaveLastSearchQuery(_searchQuery);
        
        // 검색 시작
        _isLoading = true;
        EditorApplication.delayCall += () => {
            _searchResults = _modelLoader.SearchModelsInProject(_searchQuery);
            _isLoading = false;
            EditorApplication.delayCall += () => {
                // UI 업데이트
                Repaint();
            };
        };
    }

    private void LoadSelectedModel(string modelPath)
    {
        GameObject model = _modelLoader.LoadModel(modelPath);
        if (model != null)
        {
            GameObject instance = _modelLoader.InstantiateModelOnGrid(model);
            if (instance != null)
            {
                AnimationEditorManager.Instance.RegisterModel(instance);
                AnimationEditorManager.Instance.SelectModel(instance);
                SceneView.RepaintAll();
                
                // 로드 후 선택 유지를 위해 씬 뷰 포커스
                if (SceneView.lastActiveSceneView != null)
                {
                    Selection.activeGameObject = instance;
                    SceneView.lastActiveSceneView.FrameSelected();
                }
            }
        }
    }
    
    private void Repaint()
    {
        var window = EditorWindow.GetWindow<AnimationEditorToolWindow>();
        if (window != null)
        {
            window.Repaint();
        }
    }
}