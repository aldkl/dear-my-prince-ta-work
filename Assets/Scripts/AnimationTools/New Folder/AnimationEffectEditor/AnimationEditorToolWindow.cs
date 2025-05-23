#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System.Collections.Generic;
using System;

[Serializable]
public class TabMenu
{
    public string Name;
    public Action DrawGUI;

    public TabMenu(string name, Action drawGUI)
    {
        Name = name;
        DrawGUI = drawGUI;
    }
}

public class AnimationEditorToolWindow : EditorWindow
{
    [SerializeField] private int _selectedTab = 0;
    private TabManager _tabManager = new TabManager();
    
    // 탭 관련 변수들
    private ModelLoaderTab _modelLoaderTab;
    private SceneModelManagerTab _sceneModelManagerTab;
    private AnimationControlTab _animationControlTab;
    private AnimationSequenceTab _animationSequenceTab;
    private CameraControlTab _cameraControlTab;
    
    public CameraControlTab CameraTab => _cameraControlTab;
    public AnimationSequenceTab SequenceTab => _animationSequenceTab;
    public AnimationControlTab ControlTab => _animationControlTab;
    
    [MenuItem("Tools/Animation Editor Tool")]
    public static void ShowWindow()
    {
        GetWindow<AnimationEditorToolWindow>("Animation Editor Tool");
    }

    private void OnEnable()
    {
        // 초기 설정 로드
        float cellSize;
        Vector2Int gridSize;
        EditorPrefsManager.LoadGridSettings(out cellSize, out gridSize);

        GridSystem.Instance.CellSize = cellSize;
        GridSystem.Instance.GridSize = gridSize;

        // 탭 초기화
        _modelLoaderTab = new ModelLoaderTab();
        _sceneModelManagerTab = new SceneModelManagerTab();
        _animationControlTab = new AnimationControlTab();   // 시퀀스 탭 초기화
        _animationSequenceTab = new AnimationSequenceTab();
        _cameraControlTab = new CameraControlTab();
    
        // 탭 매니저에 탭 등록
        _tabManager.RegisterTab(_modelLoaderTab);
        _tabManager.RegisterTab(_sceneModelManagerTab);
        _tabManager.RegisterTab(_animationControlTab);
        _tabManager.RegisterTab(_animationSequenceTab);
        _tabManager.RegisterTab(_cameraControlTab);
        
        // 첫 번째 탭 선택
        _tabManager.SelectTab(0);
        _selectedTab = 0;

        // 그리드 상태 복원
        GridSystem.Instance.RebuildGridOccupancy();

        // 기존 씬의 모델들 등록
        RegisterExistingModels();

        // 씬 뷰에서 그리드 그리기 이벤트 등록
        SceneView.duringSceneGui += OnSceneGUI;
    }

    private void OnDisable()
    {
        // 설정 저장
        EditorPrefsManager.SaveGridSettings(GridSystem.Instance.CellSize, GridSystem.Instance.GridSize);
        
        // 모든 탭 정리
        _tabManager.CleanupAllTabs();
        
        // 씬 뷰 이벤트 해제
        SceneView.duringSceneGui -= OnSceneGUI;
    }

    private void RegisterExistingModels()
    {
        ModelController[] existingControllers = FindObjectsOfType<ModelController>();
        foreach (ModelController controller in existingControllers)
        {
            AnimationEditorManager.Instance.RegisterModel(controller.gameObject);
        }
    }

    private void OnSceneGUI(SceneView sceneView)
    {
        // 씬 뷰에서 그리드 그리기
        GridSystem.Instance.DrawGridGizmos();

        // 선택된 모델 하이라이트
        if (AnimationEditorManager.Instance.SelectedModel != null)
        {
            GameObject selectedModel = AnimationEditorManager.Instance.SelectedModel;

            Handles.color = Color.yellow;
            Handles.DrawWireCube(
                selectedModel.transform.position,
                selectedModel.GetComponentInChildren<Renderer>()?.bounds.size ?? Vector3.one
            );
        }

        // 씬 뷰 변경 사항 적용
        sceneView.Repaint();
    }

    private void OnGUI()
    {
        EditorGUILayout.BeginVertical();

        // 탭 메뉴 그리기 (탭 이름 사용)
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
        
        // 탭 메뉴 배열 수정
        var tabNames = new string[] { "모델 로드", "씬 모델 관리", "애니메이션 제어", "애니메이션 시퀀스", "카메라 제어" };
        for (int i = 0; i < tabNames.Length; i++)
        {
            bool selected = GUILayout.Toggle(i == _selectedTab, tabNames[i], EditorStyles.toolbarButton);
            if (selected && i != _selectedTab)
            {
                _selectedTab = i;
                _tabManager.SelectTab(i);
                GUI.FocusControl(null);
            }
        }

        EditorGUILayout.EndHorizontal();

        // 선택된 탭 내용 그리기
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        
        if (_selectedTab < _tabManager.GetTabCount())
        {
            _tabManager.DrawCurrentTab();
        }
        else
        {
            EditorGUILayout.LabelField("이 탭은 아직 구현되지 않았습니다.");
        }
        
        EditorGUILayout.EndVertical();

        EditorGUILayout.EndVertical();

        // 변경 사항 감지시 윈도우 다시 그리기
        if (GUI.changed)
        {
            Repaint();
        }
    }

    public void OnModelSelectionChanged(GameObject model)
    {
        if (_animationControlTab != null)
        {
            _animationControlTab.UpdateUIForSelectedModel(model);
        }
    }
    
    [InitializeOnLoadMethod]
    private static void RegisterDomainReloadCallback()
    {
        // 도메인 리로드 후 그리드 상태를 복원하기 위한 콜백
        EditorApplication.delayCall += () => {
            if (GridSystem.Instance != null)
            {
                GridSystem.Instance.RebuildGridOccupancy();
            }
        };
    }
    
    // private void InitializeTabs()
    // {
    //     _tabMenus.Clear();
    //     _tabMenus.Add(new TabMenu("모델 로드", _modelLoaderTab.OnGUI));
    //     _tabMenus.Add(new TabMenu("씬 모델 관리", _sceneModelManagerTab.OnGUI));
    //     _tabMenus.Add(new TabMenu("애니메이션 제어", _animationControlTab.OnGUI));
    //     _tabMenus.Add(new TabMenu("카메라 제어", null));
    //     
    //     _animationControlTab.Initialize();
    // }
}
#endif