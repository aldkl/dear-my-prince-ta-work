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
    [SerializeField] private List<TabMenu> _tabMenus = new List<TabMenu>();
    [SerializeField] private int _selectedTab = 0;
    
    private ModelLoaderTab _modelLoaderTab;
    private SceneModelManagerTab _sceneModelManagerTab;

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
        
        InitializeTabs();
        
        // 씬 뷰에서 그리드 그리기 이벤트 등록
        SceneView.duringSceneGui += OnSceneGUI;
    }
    
    private void OnDisable()
    {
        // 설정 저장
        EditorPrefsManager.SaveGridSettings(GridSystem.Instance.CellSize, GridSystem.Instance.GridSize);
        
        // 씬 뷰 이벤트 해제
        SceneView.duringSceneGui -= OnSceneGUI;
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
        
        // 탭 메뉴 그리기
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
        
        for (int i = 0; i < _tabMenus.Count; i++)
        {
            bool selected = GUILayout.Toggle(i == _selectedTab, _tabMenus[i].Name, EditorStyles.toolbarButton);
            if (selected && i != _selectedTab)
            {
                _selectedTab = i;
                GUI.FocusControl(null);
            }
        }
        
        EditorGUILayout.EndHorizontal();
        
        // 선택된 탭 내용 그리기
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        if (_selectedTab >= 0 && _selectedTab < _tabMenus.Count && _tabMenus[_selectedTab].DrawGUI != null)
        {
            _tabMenus[_selectedTab].DrawGUI();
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

    private void InitializeTabs()
    {
        _tabMenus.Clear();
        _tabMenus.Add(new TabMenu("모델 로드", _modelLoaderTab.OnGUI));
        _tabMenus.Add(new TabMenu("씬 모델 관리", _sceneModelManagerTab.OnGUI));
        _tabMenus.Add(new TabMenu("애니메이션 제어", null));
        _tabMenus.Add(new TabMenu("카메라 제어", null));
    }
}
#endif
