using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class ModelLoaderTab: IEditorTab
{
    private ModelLoader _modelLoader;
    private string _searchQuery = "";
    private List<string> _searchResults = new List<string>();
    private Vector2 _scrollPosition;
    private bool _isLoading = false;
    
    // 그리드 레이아웃 관련 변수
    private const int GRID_PADDING = 10;
    private const int THUMBNAIL_SIZE = 80;
    private int _gridItemsPerRow = 3;
    private Dictionary<string, Texture2D> _modelPreviews = new Dictionary<string, Texture2D>();

    public void Initialize()
    {
        _modelLoader = new ModelLoader(GridSystem.Instance);
        _searchQuery = EditorPrefsManager.LoadLastSearchQuery();
        
        // 초기 검색 결과 로드
        if (!string.IsNullOrEmpty(_searchQuery))
        {
            PerformSearch();
        }
    }
    
    public void Cleanup()
    {
        // 필요한 정리 작업
    }
    
    public void OnTabSelected()
    {
        // 탭이 선택되었을 때 필요한 작업
    }
    
    public void OnTabUnselected()
    {
        // 탭이 비활성화되었을 때 필요한 작업
    }
    
    public void OnGUI()
    {
        EditorGUILayout.BeginVertical();
        
        DrawSearchPanel();
        EditorGUILayout.Space();
        DrawGridSettingsPanel();
        EditorGUILayout.Space();
        DrawModelGridPanel();
        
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
        bool cellSizeChanged = false;
        
        if (newCellSize != GridSystem.Instance.CellSize && newCellSize > 0)
        {
            GridSystem.Instance.CellSize = newCellSize;
            EditorPrefsManager.SaveGridSettings(GridSystem.Instance.CellSize, GridSystem.Instance.GridSize);
            cellSizeChanged = true;
        }
        
        Vector2Int newGridSize = EditorGUILayout.Vector2IntField("그리드 크기", GridSystem.Instance.GridSize);
        bool gridSizeChanged = false;
        
        if (newGridSize != GridSystem.Instance.GridSize && newGridSize.x > 0 && newGridSize.y > 0)
        {
            GridSystem.Instance.GridSize = newGridSize;
            EditorPrefsManager.SaveGridSettings(GridSystem.Instance.CellSize, GridSystem.Instance.GridSize);
            gridSizeChanged = true;
        }
        
        EditorGUILayout.BeginHorizontal();
        
        if (GUILayout.Button("그리드 초기화"))
        {
            GridSystem.Instance.ResetGrid();
            SceneView.RepaintAll();
        }
        
        if (GUILayout.Button("모델 재배치"))
        {
            GridSystem.Instance.RearrangeModels();
            SceneView.RepaintAll();
        }
        
        EditorGUILayout.EndHorizontal();
        
        // 그리드 설정이 변경되었을 때 안내 메시지 표시
        if (cellSizeChanged || gridSizeChanged)
        {
            EditorGUILayout.HelpBox(
                "그리드 설정이 변경되었습니다. '모델 재배치' 버튼을 클릭하여 모델들을 새 그리드에 맞게 재배치할 수 있습니다.",
                MessageType.Info
            );
        }
        
        EditorGUILayout.EndVertical();
    }

    private void DrawModelGridPanel()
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
            
            // 현재 윈도우 너비에 따라 그리드의 열 수 계산
            _gridItemsPerRow = Mathf.Max(1, Mathf.FloorToInt((EditorGUIUtility.currentViewWidth - 40) / (THUMBNAIL_SIZE + GRID_PADDING)));
            
            _scrollPosition = EditorGUILayout.BeginScrollView(_scrollPosition, GUILayout.Height(300));
            
            // 그리드 레이아웃 시작
            EditorGUILayout.BeginVertical();
            
            for (int i = 0; i < _searchResults.Count; i += _gridItemsPerRow)
            {
                EditorGUILayout.BeginHorizontal();
                
                for (int j = 0; j < _gridItemsPerRow && i + j < _searchResults.Count; j++)
                {
                    int index = i + j;
                    string modelPath = _searchResults[index];
                    
                    DrawModelGridItem(modelPath);
                }
                
                EditorGUILayout.EndHorizontal();
            }
            
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndScrollView();
        }
        
        EditorGUILayout.EndVertical();
    }
    
    private void DrawModelGridItem(string modelPath)
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox, GUILayout.Width(THUMBNAIL_SIZE), GUILayout.Height(THUMBNAIL_SIZE + 40));
        
        // 모델 미리보기 이미지
        Texture2D preview = GetModelPreview(modelPath);
        GUILayout.Box(preview, GUIStyle.none, GUILayout.Width(THUMBNAIL_SIZE), GUILayout.Height(THUMBNAIL_SIZE));
        
        // 모델 이름
        string modelName = System.IO.Path.GetFileNameWithoutExtension(modelPath);
        EditorGUILayout.LabelField(modelName, EditorStyles.miniLabel, GUILayout.Width(THUMBNAIL_SIZE));
        
        // 로드 버튼
        if (GUILayout.Button("로드", EditorStyles.miniButton))
        {
            LoadSelectedModel(modelPath);
            GUIUtility.ExitGUI(); // UI 리프레시 방지
        }
        
        EditorGUILayout.EndVertical();
    }
    
    private Texture2D GetModelPreview(string modelPath)
    {
        // 미리보기 캐시에서 확인
        if (_modelPreviews.ContainsKey(modelPath))
        {
            return _modelPreviews[modelPath];
        }
        
        // 미리보기 생성
        Texture2D preview = null;
        
#if UNITY_EDITOR
        Object asset = AssetDatabase.LoadAssetAtPath<Object>(modelPath);
        if (asset != null)
        {
            preview = AssetPreview.GetAssetPreview(asset);
            
            // 미리보기를 즉시 얻지 못한 경우, 기본 아이콘으로 대체
            if (preview == null)
            {
                preview = AssetPreview.GetMiniThumbnail(asset);
            }
        }
#endif
        
        // 미리보기가 없는 경우 기본 이미지 사용
        if (preview == null)
        {
            preview = EditorGUIUtility.FindTexture("PrefabModel Icon");
        }
        
        // 캐시에 저장
        _modelPreviews[modelPath] = preview;
        
        return preview;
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
        
        // 미리보기 캐시 초기화
        _modelPreviews.Clear();
        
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