using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class SceneModelManagerTab
{
    private Vector2 _scrollPosition;
    private bool _groupByType = false;
    private Dictionary<string, List<GameObject>> _groupedModels = new Dictionary<string, List<GameObject>>();
    
    public void OnGUI()
    {
        EditorGUILayout.BeginVertical();
        
        DrawModelListHeader();
        DrawModelList();
        
        if (AnimationEditorManager.Instance.SelectedModel != null)
        {
            EditorGUILayout.Space();
            DrawSelectedModelControls();
        }
        
        EditorGUILayout.EndVertical();
    }
    
    private void DrawModelListHeader()
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("현재 씬 모델 관리", EditorStyles.boldLabel);
        
        // 그룹화 옵션
        _groupByType = EditorGUILayout.Toggle("모델 타입별 그룹화", _groupByType);
        
        // 모델 정보
        List<GameObject> sceneModels = AnimationEditorManager.Instance.GetAllModelsInScene();
        EditorGUILayout.LabelField($"씬에 {sceneModels.Count}개의 모델이 로드되어 있습니다.");
        
        // 모델 그룹화 (선택 시)
        if (_groupByType && sceneModels.Count > 0)
        {
            _groupedModels.Clear();
            foreach (GameObject model in sceneModels)
            {
                string typeName = model.name.Split('_')[0];
                if (string.IsNullOrEmpty(typeName)) typeName = "기타";
                
                if (!_groupedModels.ContainsKey(typeName))
                {
                    _groupedModels[typeName] = new List<GameObject>();
                }
                _groupedModels[typeName].Add(model);
            }
        }
        
        EditorGUILayout.EndVertical();
    }
    
    private void DrawModelList()
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        
        List<GameObject> sceneModels = AnimationEditorManager.Instance.GetAllModelsInScene();
        if (sceneModels.Count == 0)
        {
            EditorGUILayout.HelpBox("씬에 로드된 모델이 없습니다.", MessageType.Info);
            EditorGUILayout.EndVertical();
            return;
        }
        
        _scrollPosition = EditorGUILayout.BeginScrollView(_scrollPosition, GUILayout.Height(300));
        
        if (_groupByType)
        {
            // 그룹별 표시
            foreach (var group in _groupedModels)
            {
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.LabelField($"{group.Key} ({group.Value.Count}개)", EditorStyles.boldLabel);
                
                foreach (GameObject model in group.Value)
                {
                    DrawModelListItem(model);
                }
                
                EditorGUILayout.EndVertical();
            }
        }
        else
        {
            // 단순 리스트 표시
            foreach (GameObject model in sceneModels)
            {
                DrawModelListItem(model);
            }
        }
        
        EditorGUILayout.EndScrollView();
        
        // 전체 관리 버튼
        EditorGUILayout.BeginHorizontal();
        
        if (GUILayout.Button("전체 선택 해제"))
        {
            AnimationEditorManager.Instance.ClearSelection();
        }
        
        if (GUILayout.Button("모든 모델 삭제"))
        {
            if (EditorUtility.DisplayDialog("모든 모델 삭제", 
                "정말로 로드된 모든 모델을 삭제하시겠습니까?", 
                "삭제", "취소"))
            {
                DeleteAllModels();
            }
        }
        
        EditorGUILayout.EndHorizontal();
        
        EditorGUILayout.EndVertical();
    }

    private void DrawModelListItem(GameObject model)
    {
        if (model == null) return;

        EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);

        // 선택 토글
        bool isSelected = model == AnimationEditorManager.Instance.SelectedModel;
        bool newSelected = EditorGUILayout.ToggleLeft(model.name, isSelected,
            GUILayout.MaxWidth(EditorGUIUtility.currentViewWidth - 120));

        if (newSelected != isSelected)
        {
            if (newSelected)
            {
                AnimationEditorManager.Instance.SelectModel(model);
            
                // 선택된 모델에 씬 뷰 포커스
                if (SceneView.lastActiveSceneView != null)
                {
                    Selection.activeGameObject = model;
                    SceneView.lastActiveSceneView.FrameSelected();
                }
            }
            else
            {
                AnimationEditorManager.Instance.ClearSelection();
            }
        }
    
        // 삭제 버튼
        if (GUILayout.Button("삭제", GUILayout.Width(60)))
        {
            if (model == AnimationEditorManager.Instance.SelectedModel)
            {
                AnimationEditorManager.Instance.ClearSelection();
            }
        
            // 그리드 셀 해제
            GridSystem gridSystem = GridSystem.Instance;
            Vector2Int gridPos = gridSystem.WorldToGridPosition(model.transform.position);
            gridSystem.ReleaseCell(gridPos);
        
            // 매니저에서 등록 해제 및 삭제
            AnimationEditorManager.Instance.UnregisterModel(model);
            Object.DestroyImmediate(model);
        
            GUIUtility.ExitGUI(); // UI 리프레시 방지
        }
    
        EditorGUILayout.EndHorizontal(); // 누락된 EndHorizontal 추가
    }

    private void DrawSelectedModelControls()
    {
        GameObject selectedModel = AnimationEditorManager.Instance.SelectedModel;
        if (selectedModel == null) return;
        
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("선택된 모델 제어", EditorStyles.boldLabel);
        
        // 기본 정보 표시
        EditorGUILayout.LabelField("이름:", selectedModel.name);
        
        // 위치 제어
        Vector3 currentPosition = selectedModel.transform.position;
        Vector3 newPosition = EditorGUILayout.Vector3Field("위치", currentPosition);
        
        if (newPosition != currentPosition)
        {
            // 이전 그리드 셀 위치 해제
            GridSystem gridSystem = GridSystem.Instance;
            Vector2Int oldGridPos = gridSystem.WorldToGridPosition(currentPosition);
            gridSystem.ReleaseCell(oldGridPos);
            
            // 새 위치로 이동
            selectedModel.transform.position = newPosition;
            
            // 새 그리드 셀 점유
            Vector2Int newGridPos = gridSystem.WorldToGridPosition(newPosition);
            gridSystem.OccupyCell(newGridPos);
            
            SceneView.RepaintAll();
        }
        
        // 회전 제어
        ModelController controller = selectedModel.GetComponent<ModelController>();
        if (controller != null)
        {
            EditorGUILayout.Space();
            DrawRotationControls(controller);
        }
        
        // 삭제 버튼
        EditorGUILayout.Space();
        if (GUILayout.Button("선택된 모델 삭제", GUILayout.Height(30)))
        {
            AnimationEditorManager.Instance.DeleteSelectedModel();
            GUIUtility.ExitGUI(); // UI 리프레시 방지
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
    
    private void DeleteAllModels()
    {
        List<GameObject> modelsToDelete = new List<GameObject>(AnimationEditorManager.Instance.GetAllModelsInScene());
        
        foreach (GameObject model in modelsToDelete)
        {
            if (model != null)
            {
                // 그리드 셀 해제
                GridSystem gridSystem = GridSystem.Instance;
                Vector2Int gridPos = gridSystem.WorldToGridPosition(model.transform.position);
                gridSystem.ReleaseCell(gridPos);
                
                // 모델 삭제
                AnimationEditorManager.Instance.UnregisterModel(model);
                Object.DestroyImmediate(model);
            }
        }
        
        AnimationEditorManager.Instance.ClearSelection();
        GridSystem.Instance.ResetGrid();
        SceneView.RepaintAll();
    }
}