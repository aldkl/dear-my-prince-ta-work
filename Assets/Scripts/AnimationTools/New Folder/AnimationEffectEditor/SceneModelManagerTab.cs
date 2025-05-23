using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class SceneModelManagerTab : IEditorTab
{
    private Vector2 _scrollPosition;
    private bool _groupByType = false;
    private Dictionary<string, List<GameObject>> _groupedModels = new Dictionary<string, List<GameObject>>();

    public void Initialize()
    {
        // 초기화 작업 수행
        RefreshModelGroups();
    }

    public void Cleanup()
    {
        // 필요한 정리 작업 수행
    }

    public void OnTabSelected()
    {
        // 탭이 선택되었을 때 호출됨
        RefreshModelGroups();
    }

    public void OnTabUnselected()
    {
        // 탭이 비활성화되었을 때 호출됨
        // 필요한 경우 상태 저장
    }

    // 모델 그룹 정보 갱신
    private void RefreshModelGroups()
    {
        if (_groupByType)
        {
            List<GameObject> sceneModels = GetValidModels();
            _groupedModels.Clear();
            
            foreach (GameObject model in sceneModels)
            {
                if (model == null) continue;

                string modelName = model.name;
                string typeName = modelName.Contains("_") ? modelName.Split('_')[0] : "기타";

                if (!_groupedModels.ContainsKey(typeName))
                {
                    _groupedModels[typeName] = new List<GameObject>();
                }
                _groupedModels[typeName].Add(model);
            }
        }
    }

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
    
        // 제목과 새로고침 버튼을 같은 행에 배치
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("현재 씬 모델 관리", EditorStyles.boldLabel);
    
        // 새로고침 버튼 추가
        if (GUILayout.Button("새로고침", GUILayout.Width(80)))
        {
            // null 참조 모델 정리
            AnimationEditorManager.Instance.UnregisterModel(null);
        
            // 모델 그룹 갱신
            RefreshModelGroups();
        
            // 씬 뷰 갱신
            SceneView.RepaintAll();
        
            Debug.Log("씬 모델 정보가 새로고침되었습니다.");
        }
        EditorGUILayout.EndHorizontal();

        // 그룹화 옵션
        bool previousGroupByType = _groupByType;
        _groupByType = EditorGUILayout.Toggle("모델 타입별 그룹화", _groupByType);
    
        // 그룹화 설정이 변경된 경우 갱신
        if (_groupByType != previousGroupByType)
        {
            RefreshModelGroups();
        }

        // 모델 정보
        List<GameObject> sceneModels = GetValidModels();
        EditorGUILayout.LabelField($"씬에 {sceneModels.Count}개의 모델이 로드되어 있습니다.");

        EditorGUILayout.EndVertical();
    }

    private List<GameObject> GetValidModels()
    {
        List<GameObject> validModels = new List<GameObject>();
        List<GameObject> allModels = AnimationEditorManager.Instance.GetAllModelsInScene();

        // null 체크하여 유효한 모델만 반환
        foreach (GameObject model in allModels)
        {
            if (model != null)
            {
                validModels.Add(model);
            }
        }

        // 유효하지 않은 모델 제거
        foreach (GameObject model in allModels)
        {
            if (model == null)
            {
                AnimationEditorManager.Instance.UnregisterModel(model);
            }
        }

        return validModels;
    }

    private void DrawModelList()
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);

        List<GameObject> sceneModels = GetValidModels();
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

                List<GameObject> validGroupModels = new List<GameObject>();
                foreach (GameObject model in group.Value)
                {
                    if (model != null)
                    {
                        validGroupModels.Add(model);
                        DrawModelListItem(model);
                    }
                }

                // 그룹 내 유효하지 않은 모델 갱신
                group.Value.Clear();
                group.Value.AddRange(validGroupModels);

                EditorGUILayout.EndVertical();
            }
        }
        else
        {
            // 단순 리스트 표시
            foreach (GameObject model in sceneModels)
            {
                if (model != null)
                {
                    DrawModelListItem(model);
                }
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

        // 다중 선택 제어 - Ctrl 키 또는 쉬프트 키 체크
        bool isSelected = AnimationEditorManager.Instance.IsSelected(model);
        bool ctrlPressed = Event.current.control || Event.current.command; // macOS 지원

        // 토글 표시
        bool newSelected = EditorGUILayout.ToggleLeft(model.name, isSelected,
            isSelected ? EditorStyles.boldLabel : EditorStyles.label,
            GUILayout.MaxWidth(EditorGUIUtility.currentViewWidth - 120));

        if (newSelected != isSelected)
        {
            if (ctrlPressed)
            {
                // Ctrl 키 누른 상태에서는 토글
                AnimationEditorManager.Instance.ToggleSelection(model);
            }
            else
            {
                // 일반 클릭은 단일 선택
                if (newSelected)
                {
                    AnimationEditorManager.Instance.SelectModel(model);
                }
                else
                {
                    AnimationEditorManager.Instance.ClearSelection();
                }
            }

            // 선택된 모델에 씬 뷰 포커스 (마지막 선택된 모델)
            if (newSelected && SceneView.lastActiveSceneView != null)
            {
                Selection.activeGameObject = model;
                SceneView.lastActiveSceneView.FrameSelected();
            }
        }

        if (GUILayout.Button("삭제", GUILayout.Width(60)))
        {
            // 삭제 처리를 다음 프레임으로 지연
            EditorApplication.delayCall += () => {
                if (model == null) return;
        
                if (AnimationEditorManager.Instance.IsSelected(model))
                {
                    AnimationEditorManager.Instance.RemoveFromSelection(model);
                }

                // 그리드 셀 해제
                GridSystem gridSystem = GridSystem.Instance;
                Vector2Int gridPos = gridSystem.WorldToGridPosition(model.transform.position);
                gridSystem.ReleaseCell(gridPos);

                // 매니저에서 등록 해제 및 삭제
                AnimationEditorManager.Instance.UnregisterModel(model);
                Object.DestroyImmediate(model);
                
                // 모델 그룹 갱신
                RefreshModelGroups();
            };
        }

        EditorGUILayout.EndHorizontal();
    }

    private void DrawSelectedModelControls()
    {
        List<GameObject> selectedModels = AnimationEditorManager.Instance.SelectedModels;
        if (selectedModels.Count == 0) return;

        EditorGUILayout.BeginVertical(EditorStyles.helpBox);

        if (selectedModels.Count == 1)
        {
            // 단일 선택 인터페이스
            GameObject selectedModel = selectedModels[0];
            EditorGUILayout.LabelField("선택된 모델 제어", EditorStyles.boldLabel);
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
        }
        else
        {
            // 다중 선택 인터페이스
            EditorGUILayout.LabelField($"선택된 모델 ({selectedModels.Count}개) 일괄 제어", EditorStyles.boldLabel);

            // 공통 작업 버튼들
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("일괄 회전:", EditorStyles.boldLabel);

            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("-90°"))
            {
                foreach (GameObject obj in selectedModels)
                {
                    if (obj != null)
                    {
                        ModelController controller = obj.GetComponent<ModelController>();
                        if (controller != null)
                        {
                            controller.Rotate90CounterClockwise();
                        }
                    }
                }
                SceneView.RepaintAll();
            }

            if (GUILayout.Button("-5°"))
            {
                foreach (GameObject obj in selectedModels)
                {
                    if (obj != null)
                    {
                        ModelController controller = obj.GetComponent<ModelController>();
                        if (controller != null)
                        {
                            controller.Rotate5CounterClockwise();
                        }
                    }
                }
                SceneView.RepaintAll();
            }

            if (GUILayout.Button("리셋"))
            {
                foreach (GameObject obj in selectedModels)
                {
                    if (obj != null)
                    {
                        ModelController controller = obj.GetComponent<ModelController>();
                        if (controller != null)
                        {
                            controller.ResetRotation();
                        }
                    }
                }
                SceneView.RepaintAll();
            }

            if (GUILayout.Button("+5°"))
            {
                foreach (GameObject obj in selectedModels)
                {
                    if (obj != null)
                    {
                        ModelController controller = obj.GetComponent<ModelController>();
                        if (controller != null)
                        {
                            controller.Rotate5Clockwise();
                        }
                    }
                }
                SceneView.RepaintAll();
            }

            if (GUILayout.Button("+90°"))
            {
                foreach (GameObject obj in selectedModels)
                {
                    if (obj != null)
                    {
                        ModelController controller = obj.GetComponent<ModelController>();
                        if (controller != null)
                        {
                            controller.Rotate90Clockwise();
                        }
                    }
                }
                SceneView.RepaintAll();
            }

            EditorGUILayout.EndHorizontal();
        }

        // 삭제 버튼 (공통)
        EditorGUILayout.Space();
        if (GUILayout.Button(selectedModels.Count > 1 ? "선택된 모델 모두 삭제" : "선택된 모델 삭제", GUILayout.Height(30)))
        {
            AnimationEditorManager.Instance.DeleteSelectedModels();
            RefreshModelGroups();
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
        List<GameObject> modelsToDelete = new List<GameObject>(GetValidModels());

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
        RefreshModelGroups();
        SceneView.RepaintAll();
    }
}