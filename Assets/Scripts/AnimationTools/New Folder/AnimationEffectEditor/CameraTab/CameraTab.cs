using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;


// CustomViewData 구조체 수정
[Serializable]
public struct CustomViewData
{
    public Vector3 Pivot;
    public float RotationX;
    public float RotationY;
    public float RotationZ;
    public float RotationW;
    public float Size;
    public bool IsOrthographic;
    public string Name;

    // 생성자
    public CustomViewData(Vector3 pivot, Quaternion rotation, float size, bool isOrthographic, string name)
    {
        Pivot = pivot;
        RotationX = rotation.x;
        RotationY = rotation.y;
        RotationZ = rotation.z;
        RotationW = rotation.w;
        Size = size;
        IsOrthographic = isOrthographic;
        Name = name;
    }

    // Quaternion을 얻기 위한 속성
    public Quaternion Rotation => new(RotationX, RotationY, RotationZ, RotationW);
}

public class CameraControlTab : IEditorTab
{
    // 카메라 모드 열거형
    public enum CameraMode
    {
        Standard, // 기본 모드
        Orthographic, // 직교 투영 모드
        Perspective, // 원근 투영 모드
        ModelFocus, // 모델 포커스 모드
        Wireframe, // 와이어프레임 모드
        ShadedWireframe, // 쉐이더 + 와이어프레임 모드
        Unlit, // 언릿 모드
        TextureShaded // 텍스처 + 쉐이딩 모드
    }

// 클래스 상단에 상수 정의
    private const int MAX_CUSTOM_VIEWS = 5; // 이 값만 변경하면 저장 가능한 커스텀 뷰 개수가 변경됨

    private static readonly string[] PrefsKeys = { "CustomView0", "CustomView1", "CustomView2" };

// 커스텀 뷰 관련 필드
    private readonly List<CustomViewData> _customViews = new(MAX_CUSTOM_VIEWS);

    // CameraControlTab 클래스에 추가할 필드
    private readonly Dictionary<int, bool> _savedObjectVisibility = new();

    // 현재 카메라 모드
    private CameraMode _currentMode = CameraMode.Standard;
    private bool _customViewOrthographic;

    // 커스텀 뷰 설정
    private Vector3 _customViewPivot;
    private Quaternion _customViewRotation;
    private float _customViewSize;
    private Vector2 _dragOffset;
    private bool _isDraggingOverlay;

    // 오버레이 위치 및 크기
    private Rect _overlayRect = new(10, 10, 200, 200); 


    // Plane 참조
    private GameObject _plane;

    // Plane 투명도
    private float _planeOpacity = 1.0f;
    private int _selectedCustomViewIndex = -1;

    // 모델/파티클 가시성 토글
    private bool _showOtherModels = true;

    // 오버레이 표시 여부
    private bool _showOverlay = true;
    private bool _showParticles = true;

    // Plane 표시 여부
    private bool _showPlane = true;
    private GameObject plane => _plane ??= GameObject.Find("Plane");

    public void Initialize()
    {
        // 에디터 이벤트 등록
        SceneView.duringSceneGui += OnSceneGUI;

        // 기존 설정 로드
        _currentMode = (CameraMode)EditorPrefs.GetInt("CameraControlTab_CurrentMode", 0);
        _showPlane = EditorPrefs.GetBool("CameraControlTab_ShowPlane", true);
        _planeOpacity = EditorPrefs.GetFloat("CameraControlTab_PlaneOpacity", 1.0f);
        _showOverlay = EditorPrefs.GetBool("CameraControlTab_ShowOverlay", true);
        _showOtherModels = EditorPrefs.GetBool("CameraControlTab_ShowOtherModels", true);
        _showParticles = EditorPrefs.GetBool("CameraControlTab_ShowParticles", true);

        // 커스텀 뷰 설정 로드
        _customViewPivot = new Vector3(
            EditorPrefs.GetFloat("CameraControlTab_CustomViewPivotX", 0),
            EditorPrefs.GetFloat("CameraControlTab_CustomViewPivotY", 0),
            EditorPrefs.GetFloat("CameraControlTab_CustomViewPivotZ", 0)
        );

        _customViewRotation = new Quaternion(
            EditorPrefs.GetFloat("CameraControlTab_CustomViewRotationX", 0),
            EditorPrefs.GetFloat("CameraControlTab_CustomViewRotationY", 0),
            EditorPrefs.GetFloat("CameraControlTab_CustomViewRotationZ", 0),
            EditorPrefs.GetFloat("CameraControlTab_CustomViewRotationW", 1)
        );


        _customViewSize = EditorPrefs.GetFloat("CameraControlTab_CustomViewSize", 5);
        _customViewOrthographic = EditorPrefs.GetBool("CameraControlTab_CustomViewOrthographic", false);
        // 저장된 커스텀 뷰 로드
        _customViews.Clear();
        for (var i = 0; i < MAX_CUSTOM_VIEWS; i++)
        {
            var jsonData = EditorPrefs.GetString($"CameraControlTab_CustomView_{i}", "");
            if (!string.IsNullOrEmpty(jsonData))
                try
                {
                    var viewData = JsonUtility.FromJson<CustomViewData>(jsonData);
                    _customViews.Add(viewData);
                }
                catch
                {
                    // 손상된 데이터는 무시
                }
        }
    }

    public void Cleanup()
    {
        // 에디터 이벤트 해제
        SceneView.duringSceneGui -= OnSceneGUI;

        // 설정 저장
        EditorPrefs.SetInt("CameraControlTab_CurrentMode", (int)_currentMode);
        EditorPrefs.SetBool("CameraControlTab_ShowPlane", _showPlane);
        EditorPrefs.SetFloat("CameraControlTab_PlaneOpacity", _planeOpacity);
        EditorPrefs.SetBool("CameraControlTab_ShowOverlay", _showOverlay);
        EditorPrefs.SetBool("CameraControlTab_ShowOtherModels", _showOtherModels);
        EditorPrefs.SetBool("CameraControlTab_ShowParticles", _showParticles);

        // 커스텀 뷰 데이터 저장
        SaveCustomViewsToPrefs();

        // 표준 모드로 복원
        SetCameraMode(CameraMode.Standard);

        // 숨겨진 오브젝트들 모두 복원
        RestoreAllObjectVisibility();
    
        // 씬 뷰 갱신
        SceneView.RepaintAll();
    }

    public void OnTabSelected()
    {
        // 탭이 선택되었을 때 호출
        // 저장된 설정 로드하여 확실히 적용
        _showOtherModels = EditorPrefs.GetBool("CameraControlTab_ShowOtherModels", true);
        _showParticles = EditorPrefs.GetBool("CameraControlTab_ShowParticles", true);
    
        // 현재 설정에 따라 카메라 모드 적용
        ApplyCameraMode(_currentMode);

        // 오브젝트 가시성 적용
        ApplyObjectVisibility();
    
        // 씬 뷰 갱신
        SceneView.RepaintAll();
    }

    public void OnTabUnselected()
    {
        // 탭이 비활성화되었을 때 호출
        // 표준 모드로 복원
        SetCameraMode(CameraMode.Standard);
    }

    public void OnGUI()
    {
        EditorGUILayout.BeginVertical();

        DrawModeSelectionPanel();
        EditorGUILayout.Space();
        DrawPlaneSettings();
        EditorGUILayout.Space();
        DrawOverlaySettings();
        EditorGUILayout.Space();
        DrawVisibilitySettings();
        EditorGUILayout.Space();
        DrawViewPresets();
        EditorGUILayout.Space();
        DrawCustomViewSettings();

        EditorGUILayout.EndVertical();
    }

    private void SaveCustomViewsToPrefs()
    {
        // 기존 데이터 삭제
        for (var i = 0; i < MAX_CUSTOM_VIEWS; i++) EditorPrefs.DeleteKey($"CameraControlTab_CustomView_{i}");

        // 새 데이터 저장
        for (var i = 0; i < _customViews.Count && i < MAX_CUSTOM_VIEWS; i++)
        {
            var jsonData = JsonUtility.ToJson(_customViews[i]);
            EditorPrefs.SetString($"CameraControlTab_CustomView_{i}", jsonData);
        }
    }

    private void DrawModeSelectionPanel()
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("카메라 모드 선택", EditorStyles.boldLabel);

        // 카메라 모드 선택 (라디오 버튼 스타일)
        var newMode = (CameraMode)GUILayout.SelectionGrid(
            (int)_currentMode,
            new[]
            {
                "표준", "직교 투영", "원근 투영", "모델 포커스",
                "와이어프레임", "쉐이딩+와이어", "언릿", "텍스처+쉐이딩"
            },
            2, // 2열 그리드
            EditorStyles.radioButton
        );

        // 모드가 변경된 경우
        if (newMode != _currentMode) SetCameraMode(newMode);

        EditorGUILayout.Space();
        EditorGUILayout.HelpBox(
            "단축키: Ctrl+2 - 다음 모드로 전환\n" +
            "현재 모드: " + _currentMode,
            MessageType.Info
        );

        EditorGUILayout.EndVertical();
    }

    private void DrawPlaneSettings()
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("Plane 설정", EditorStyles.boldLabel);

        var newShowPlane = EditorGUILayout.Toggle("Plane 표시", _showPlane);
        if (newShowPlane != _showPlane)
        {
            _showPlane = newShowPlane;
            UpdatePlaneVisibility();
        }

        var newOpacity = EditorGUILayout.Slider("Plane 투명도", _planeOpacity, 0, 1);
        if (newOpacity != _planeOpacity)
        {
            _planeOpacity = newOpacity;
            UpdatePlaneOpacity();
        }

        EditorGUILayout.EndVertical();
    }

    private void DrawOverlaySettings()
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("오버레이 설정", EditorStyles.boldLabel);

        var newShowOverlay = EditorGUILayout.Toggle("씬 뷰 오버레이 표시", _showOverlay);
        if (newShowOverlay != _showOverlay)
        {
            _showOverlay = newShowOverlay;
            SceneView.RepaintAll();
        }

        EditorGUILayout.EndVertical();
    }

    private void DrawVisibilitySettings()
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("오브젝트 가시성", EditorStyles.boldLabel);

        var newShowOtherModels = EditorGUILayout.Toggle("다른 모델 표시", _showOtherModels);
        if (newShowOtherModels != _showOtherModels)
        {
            _showOtherModels = newShowOtherModels;
            ApplyObjectVisibility();
            // 씬 뷰 갱신 - 오버레이 반영을 위해
            SceneView.RepaintAll();
        }

        var newShowParticles = EditorGUILayout.Toggle("파티클 표시", _showParticles);
        if (newShowParticles != _showParticles)
        {
            _showParticles = newShowParticles;
            ApplyObjectVisibility();
            // 씬 뷰 갱신 - 오버레이 반영을 위해
            SceneView.RepaintAll();
        }

        EditorGUILayout.BeginHorizontal();

        if (GUILayout.Button("모든 오브젝트 표시"))
        {
            _showOtherModels = true;
            _showParticles = true;
            ApplyObjectVisibility();
            // 씬 뷰 갱신 - 오버레이 반영을 위해
            SceneView.RepaintAll();
        }

        if (GUILayout.Button("선택 모델만 표시"))
        {
            _showOtherModels = false;
            ApplyObjectVisibility();
            // 씬 뷰 갱신 - 오버레이 반영을 위해
            SceneView.RepaintAll();
        }

        EditorGUILayout.EndHorizontal();

        // 추가: 파티클 제거 버튼
        if (GUILayout.Button("모든 파티클 제거", GUILayout.Height(30)))
        {
            DestroyAllParticles();
            // 씬 뷰 갱신 - 오버레이 반영을 위해
            SceneView.RepaintAll();
        }

        EditorGUILayout.EndVertical();
    }

    private void DestroyAllParticles()
    {
        var allParticleSystems = 
            Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
    
        var particlesToDestroy = new List<ParticleSystem>(allParticleSystems);
    
        foreach (var ps in particlesToDestroy)
        {
            if (ps != null)
            {
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                ps.Clear();
            
                if (ps.gameObject != null)
                    Object.DestroyImmediate(ps.gameObject);
            }
        }
    
        EditorUtility.DisplayDialog("파티클 삭제", "모든 파티클이 삭제되었습니다.", "확인");
    }
    private void DrawViewPresets()
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("뷰 프리셋", EditorStyles.boldLabel);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("전면 뷰", GUILayout.MinWidth(70))) SetFrontView();

        if (GUILayout.Button("후면 뷰", GUILayout.MinWidth(70))) SetBackView();

        if (GUILayout.Button("좌측 뷰", GUILayout.MinWidth(70))) SetLeftView();

        if (GUILayout.Button("우측 뷰", GUILayout.MinWidth(70))) SetRightView();
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("상단 뷰", GUILayout.MinWidth(70))) SetTopView();

        if (GUILayout.Button("하단 뷰", GUILayout.MinWidth(70))) SetBottomView();

        if (GUILayout.Button("등각 뷰", GUILayout.MinWidth(70))) SetIsometricView();

        if (GUILayout.Button("모델 포커스", GUILayout.MinWidth(70))) FocusOnSelectedModel();
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("직교 전환", GUILayout.MinWidth(150))) ToggleOrthographic();
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.EndVertical();
    }

    private void DrawCustomViewSettings()
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("커스텀 뷰 설정", EditorStyles.boldLabel);

        // 현재 저장된 뷰 개수 표시
        EditorGUILayout.LabelField($"저장된 뷰 개수: {_customViews.Count}/{MAX_CUSTOM_VIEWS}");

        EditorGUILayout.Space();

        // 저장된 뷰 목록 표시
        if (_customViews.Count > 0)
        {
            EditorGUILayout.LabelField("저장된 커스텀 뷰:", EditorStyles.boldLabel);

            for (var i = 0; i < _customViews.Count; i++)
            {
                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);

                var viewName = string.IsNullOrEmpty(_customViews[i].Name)
                    ? $"커스텀 뷰 {i + 1}"
                    : _customViews[i].Name;

                // 뷰 선택 버튼
                if (GUILayout.Button(viewName, GUILayout.MinWidth(120)))
                {
                    ApplyCustomView(i);
                    _selectedCustomViewIndex = i;
                }

                // 이름 변경 버튼
                if (GUILayout.Button("이름 변경", GUILayout.Width(80)))
                {
                    var newName = EditorInputDialog.Show(
                        "이름 변경",
                        "새 이름을 입력하세요:",
                        _customViews[i].Name);

                    if (!string.IsNullOrEmpty(newName)) RenameCustomView(i, newName);
                }

                // 삭제 버튼
                if (GUILayout.Button("삭제", GUILayout.Width(60)))
                    if (EditorUtility.DisplayDialog("커스텀 뷰 삭제",
                            $"{viewName} 뷰를 삭제하시겠습니까?",
                            "삭제", "취소"))
                    {
                        DeleteCustomView(i);
                        if (_selectedCustomViewIndex == i) _selectedCustomViewIndex = -1;
                    }

                EditorGUILayout.EndHorizontal();
            }
        }
        else
        {
            EditorGUILayout.HelpBox("저장된 커스텀 뷰가 없습니다.", MessageType.Info);
        }

        EditorGUILayout.Space();

        // 뷰 저장 버튼 부분
        if (_customViews.Count < MAX_CUSTOM_VIEWS)
        {
            if (GUILayout.Button("현재 뷰 저장", GUILayout.Height(30))) SaveCurrentViewAsCustom();
        }
        else
        {
            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("기존 뷰 덮어쓰기", GUILayout.Height(30)))
            {
                // 덮어쓸 슬롯 선택
                var slotOptions = new string[_customViews.Count];
                for (var i = 0; i < _customViews.Count; i++)
                    slotOptions[i] = string.IsNullOrEmpty(_customViews[i].Name)
                        ? $"커스텀 뷰 {i + 1}"
                        : _customViews[i].Name;

                var menu = new GenericMenu();

                for (var i = 0; i < slotOptions.Length; i++)
                {
                    var index = i; // 클로저에서 사용하기 위한 복사본
                    menu.AddItem(new GUIContent(slotOptions[i]), false,
                        () => { SaveCurrentViewAsCustom(index, _customViews[index].Name); });
                }

                menu.ShowAsContext();
            }

            EditorGUILayout.EndHorizontal();
        }

        EditorGUILayout.EndVertical();
    }

    private void ApplyCustomView(int index)
    {
        if (index < 0 || index >= _customViews.Count) return;

        var sceneView = SceneView.lastActiveSceneView;
        if (sceneView == null) return;

        // 선택된 모델 가져오기
        var selectedModel = AnimationEditorManager.Instance.SelectedModel;
        if (selectedModel == null)
        {
            EditorUtility.DisplayDialog("오류", "선택된 모델이 없습니다. 먼저 모델을 선택해주세요.", "확인");
            return; // 선택된 모델이 없으면 진행하지 않음
        }

        // 상대 좌표를 월드 좌표로 변환
        var modelPosition = selectedModel.transform.position;
        var modelRotation = selectedModel.transform.rotation;

        var worldPivot = modelPosition + _customViews[index].Pivot;

        // 상대 회전값을 월드 회전값으로 변환
        var worldRotation = modelRotation * _customViews[index].Rotation;

        Debug.Log($"적용 - 모델 위치: {modelPosition}, 모델 회전: {modelRotation}");
        Debug.Log($"적용 - 상대 피벗: {_customViews[index].Pivot}, 상대 회전: {_customViews[index].Rotation}");
        Debug.Log($"적용 - 월드 피벗: {worldPivot}, 월드 회전: {worldRotation}");

        // 저장된 카메라 설정 적용
        sceneView.LookAt(
            worldPivot,
            worldRotation,
            _customViews[index].Size,
            _customViews[index].IsOrthographic
        );
    }

    private void DeleteCustomView(int index)
    {
        if (index < 0 || index >= _customViews.Count) return;

        _customViews.RemoveAt(index);
        SaveCustomViewsToPrefs();
    }

    private void RenameCustomView(int index, string newName)
    {
        if (index < 0 || index >= _customViews.Count) return;

        var viewData = _customViews[index];
        viewData.Name = newName;
        _customViews[index] = viewData;

        SaveCustomViewsToPrefs();
    }

    private void OnSceneGUI(SceneView sceneView)
    {
        // 단축키 처리
        HandleKeyboardShortcuts(sceneView);

        // 오버레이 UI 그리기
        if (_showOverlay)
        {
            Handles.BeginGUI();
            DrawSceneOverlay(sceneView);
            Handles.EndGUI();
        }

        // 씬 뷰 변경 사항 적용
        sceneView.Repaint();
    }

    private void DrawSceneOverlay(SceneView sceneView)
    {
        // 드래그 가능한 오버레이 창 - 배경
        GUI.Box(_overlayRect, "");

        // 제목 부분 스타일 정의
        var titleStyle = new GUIStyle(EditorStyles.boldLabel);
        titleStyle.normal.textColor = Color.white;
        titleStyle.fontSize = 12;
        titleStyle.alignment = TextAnchor.MiddleCenter;

        // 제목 표시 - 배경과 텍스트
        EditorGUI.DrawRect(new Rect(_overlayRect.x, _overlayRect.y, _overlayRect.width, 25), 
            new Color(0.2f, 0.2f, 0.2f, 0.9f)); // 어두운 배경
        GUI.Label(new Rect(_overlayRect.x, _overlayRect.y, _overlayRect.width, 25), 
            "카메라 모드", titleStyle);

        // 드래그 핸들 부분
        var dragHandleRect = new Rect(_overlayRect.x, _overlayRect.y, _overlayRect.width, 20);

        // 드래그 로직
        var evt = Event.current;
        switch (evt.type)
        {
            case EventType.MouseDown:
                if (dragHandleRect.Contains(evt.mousePosition))
                {
                    _isDraggingOverlay = true;
                    _dragOffset = evt.mousePosition - new Vector2(_overlayRect.x, _overlayRect.y);
                    evt.Use();
                }

                break;

            case EventType.MouseDrag:
                if (_isDraggingOverlay)
                {
                    _overlayRect.position = evt.mousePosition - _dragOffset;
                    evt.Use();
                }

                break;

            case EventType.MouseUp:
                _isDraggingOverlay = false;
                break;
        }

        var buttonY = _overlayRect.y + 30;
        float buttonHeight = 24;
        float buttonWidth = _overlayRect.width - 10;
        float padding = 3; // 버튼 간격

        // 기본 모드 버튼들
        if (GUI.Button(new Rect(_overlayRect.x + 5, buttonY, buttonWidth, buttonHeight),
                _currentMode == CameraMode.Orthographic ? "✓ 직교 투영" : "직교 투영"))
            SetCameraMode(CameraMode.Orthographic);

        buttonY += buttonHeight + 5;
        if (GUI.Button(new Rect(_overlayRect.x + 5, buttonY, buttonWidth, buttonHeight),
                _currentMode == CameraMode.Perspective ? "✓ 원근 투영" : "원근 투영"))
            SetCameraMode(CameraMode.Perspective);

        buttonY += buttonHeight + 5;
        if (GUI.Button(new Rect(_overlayRect.x + 5, buttonY, buttonWidth, buttonHeight),
                _currentMode == CameraMode.ModelFocus ? "✓ 모델 포커스" : "모델 포커스"))
            SetCameraMode(CameraMode.ModelFocus);

        buttonY += buttonHeight + 5;
        if (GUI.Button(new Rect(_overlayRect.x + 5, buttonY, buttonWidth, buttonHeight),
                "선택 모델에 포커스"))
            FocusOnSelectedModel();

        // 다른 모델 표시 토글 - 메인 탭과 동기화
        buttonY += buttonHeight + 5;
        var newShowOtherModels = GUI.Toggle(
            new Rect(_overlayRect.x + 5, buttonY, buttonWidth, buttonHeight),
            _showOtherModels, "다른 모델 표시");

        // 값이 변경되었을 때만 적용하여 무한 루프 방지
        if (newShowOtherModels != _showOtherModels)
        {
            _showOtherModels = newShowOtherModels;
            ApplyObjectVisibility();
            // 메인 탭 UI 갱신
            var window = EditorWindow.GetWindow<AnimationEditorToolWindow>();
            if (window != null) window.Repaint();
        }

        // 파티클 표시 토글 추가 - 메인 탭과 동기화
        buttonY += buttonHeight + 5;
        var newShowParticles = GUI.Toggle(
            new Rect(_overlayRect.x + 5, buttonY, buttonWidth, buttonHeight),
            _showParticles, "파티클 표시");

        // 값이 변경되었을 때만 적용
        if (newShowParticles != _showParticles)
        {
            _showParticles = newShowParticles;
            ApplyObjectVisibility();
            // 메인 탭 UI 갱신
            var window = EditorWindow.GetWindow<AnimationEditorToolWindow>();
            if (window != null) window.Repaint();
        }
    }


    private void HandleKeyboardShortcuts(SceneView sceneView)
    {
        var evt = Event.current;

        // Ctrl+2: 다음 카메라 모드로 전환
        if (evt.type == EventType.KeyDown && evt.control && evt.keyCode == KeyCode.Alpha2)
        {
            CycleToNextCameraMode();
            evt.Use();
        }
    }

    private void CycleToNextCameraMode()
    {
        // 다음 모드로 순환
        var nextMode = ((int)_currentMode + 1) % Enum.GetValues(typeof(CameraMode)).Length;
        SetCameraMode((CameraMode)nextMode);
    }

    public void SetCameraMode(CameraMode mode)
    {
        // 새 모드 설정
        _currentMode = mode;

        // 새 모드 적용
        ApplyCameraMode(_currentMode);

        // UI 갱신
        var window = EditorWindow.GetWindow<AnimationEditorToolWindow>();
        if (window != null) window.Repaint();

        // 씬 뷰 갱신
        SceneView.RepaintAll();
    }

    private void ApplyCameraMode(CameraMode mode)
    {
        var sceneView = SceneView.lastActiveSceneView;
        if (sceneView == null)
            return;

        switch (mode)
        {
            case CameraMode.Standard:
                sceneView.cameraMode = SceneView.GetBuiltinCameraMode(DrawCameraMode.Textured);
                sceneView.sceneLighting = true;
                break;

            case CameraMode.Orthographic:
                sceneView.orthographic = true;
                sceneView.cameraMode = SceneView.GetBuiltinCameraMode(DrawCameraMode.Textured);
                break;

            case CameraMode.Perspective:
                sceneView.orthographic = false;
                sceneView.cameraMode = SceneView.GetBuiltinCameraMode(DrawCameraMode.Textured);
                break;

            case CameraMode.ModelFocus:
                FocusOnSelectedModel();
                sceneView.cameraMode = SceneView.GetBuiltinCameraMode(DrawCameraMode.Textured);
                break;

            case CameraMode.Wireframe:
                sceneView.cameraMode = SceneView.GetBuiltinCameraMode(DrawCameraMode.Wireframe);
                break;

            case CameraMode.ShadedWireframe:
                sceneView.cameraMode = SceneView.GetBuiltinCameraMode(DrawCameraMode.TexturedWire);
                break;

            case CameraMode.Unlit:
                sceneView.cameraMode = SceneView.GetBuiltinCameraMode(DrawCameraMode.Textured);
                sceneView.sceneLighting = false;
                break;

            case CameraMode.TextureShaded:
                sceneView.cameraMode = SceneView.GetBuiltinCameraMode(DrawCameraMode.Textured);
                sceneView.sceneLighting = true;
                break;
        }
    }

    private void UpdatePlaneVisibility()
    {
        var renderer = plane?.GetComponent<Renderer>();
        if (renderer != null) renderer.enabled = _showPlane;
    }

    private void UpdatePlaneOpacity()
    {
        if (plane == null) return;

        var renderer = plane.GetComponent<Renderer>();
        if (renderer != null)
        {
            // 마테리얼이 없으면 생성
            if (renderer.sharedMaterial == null)
            {
                var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                mat.SetFloat("_Surface", 1); // 0=Opaque, 1=Transparent
                mat.SetFloat("_Blend", 0); // 0=Alpha, 1=Premultiply, 2=Additive, 3=Multiply
                mat.SetColor("_BaseColor", new Color(1, 1, 1, _planeOpacity));
                mat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
                mat.renderQueue = 3000;
                renderer.sharedMaterial = mat;
            }
            else
            {
                // 기존 마테리얼이 있는 경우, 투명 모드로 설정
                renderer.sharedMaterial.SetFloat("_Surface", 1);
                renderer.sharedMaterial.EnableKeyword("_ALPHAPREMULTIPLY_ON");
                renderer.sharedMaterial.renderQueue = 3000;

                // 알파 값 업데이트
                var color = renderer.sharedMaterial.GetColor("_BaseColor");
                color.a = _planeOpacity;
                renderer.sharedMaterial.SetColor("_BaseColor", color);
            }
        }
    }

    private void ApplyObjectVisibility()
{
    // 선택된 모델 가져오기
    var selectedModel = AnimationEditorManager.Instance.SelectedModel;
    if (selectedModel == null)
        return;

    // 선택된 모델의 모든 렌더러는 항상 활성화
    if (selectedModel != null)
    {
        var selectedRenderers = selectedModel.GetComponentsInChildren<Renderer>(true);
        foreach (var renderer in selectedRenderers)
        {
            // 선택된 모델의 파티클 시스템인 경우
            var ps = renderer.GetComponent<ParticleSystem>();
            if (ps != null)
            {
                // 파티클은 _showParticles 설정에 따라 표시
                SetObjectVisibility(renderer.gameObject, _showParticles);
                if (_showParticles)
                    ps.Play(true);
                else
                    ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            else
            {
                // 일반 렌더러는 항상 표시
                if (!renderer.gameObject.activeSelf)
                {
                    SetObjectVisibility(renderer.gameObject, true);
                }
            }
        }
    }

    // 씬에 있는 모든 파티클 시스템 가져오기 (활성/비활성 모두)
    var allParticleSystems = Object.FindObjectsOfType<ParticleSystem>(true);

    // 파티클 시스템 처리
    foreach (var ps in allParticleSystems)
    {
        var psObj = ps.gameObject;

        // 선택된 모델의 파티클 시스템인지 확인
        var isPartOfSelectedModel = psObj == selectedModel || IsChildOf(psObj.transform, selectedModel.transform);

        if (!isPartOfSelectedModel)
        {
            // 파티클 시스템 저장 및 가시성 설정
            SetObjectVisibility(psObj, _showParticles);

            // 파티클이 표시되지 않아야 하는 경우, 추가 처리
            if (!_showParticles)
                // 파티클 시스템 중지 (이미 재생 중인 파티클도 중지)
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            else if (_showParticles && !ps.isPlaying)
                // 파티클이 표시되어야 하고 현재 재생 중이 아니면 재생
                ps.Play(true);
        }
    }

    // 씬에 있는 모든 렌더러 가져오기 (파티클 시스템 제외)
    var allRenderers = Object.FindObjectsOfType<Renderer>(true);

    foreach (var renderer in allRenderers)
    {
        var rendererObj = renderer.gameObject;

        // ParticleSystemRenderer인 경우 스킵 (이미 파티클 시스템에서 처리함)
        if (renderer is ParticleSystemRenderer)
            continue;

        // 만약 현재 오브젝트가 선택된 모델이거나 그 하위 오브젝트인 경우 스킵
        if (rendererObj == selectedModel || IsChildOf(rendererObj.transform, selectedModel.transform))
            continue;

        // 만약 오브젝트가 Plane인 경우 스킵
        if (rendererObj == plane)
            continue;

        // 다른 모델 표시 여부에 따라 처리
        SetObjectVisibility(rendererObj, _showOtherModels);
    }
    
    // 설정 저장 - 다른 탭에서 돌아왔을 때 설정 유지를 위해
    EditorPrefs.SetBool("CameraControlTab_ShowOtherModels", _showOtherModels);
    EditorPrefs.SetBool("CameraControlTab_ShowParticles", _showParticles);
}

// RestoreAllObjectVisibility 메서드 수정
    private void RestoreAllObjectVisibility()
    {
        // 저장된 모든 객체의 가시성 복원
        foreach (var pair in _savedObjectVisibility)
        {
            var obj = EditorUtility.InstanceIDToObject(pair.Key) as GameObject;
            if (obj != null)
            {
                // 원래 상태로 복원
                if (obj.activeSelf != pair.Value)
                    obj.SetActive(pair.Value);

                // 파티클 시스템인 경우 재생 여부 확인
                var ps = obj.GetComponent<ParticleSystem>();
                if (ps != null && pair.Value)
                    // 원래 재생 중이었을 수 있는 파티클 시스템은 재시작
                    ps.Play(true);
            }
        }

        // 저장된 가시성 정보 초기화
        _savedObjectVisibility.Clear();
    }

    // SetObjectVisibility 메서드 수정 - 가시성 설정 로직 개선
    private void SetObjectVisibility(GameObject obj, bool isVisible)
    {
        if (obj == null) return;
    
        // 객체의 instanceID 가져오기
        var instanceID = obj.GetInstanceID();

        // 객체의 현재 활성화 상태 가져오기
        var isActive = obj.activeSelf;

        // 이미 가시성이 변경된 객체인지 확인
        if (!_savedObjectVisibility.ContainsKey(instanceID))
            // 객체의 원래 활성화 상태 저장
            _savedObjectVisibility.Add(instanceID, isActive);

        // 객체의 가시성 변경 - 이미 원하는 상태라면 변경하지 않음
        if (obj.activeSelf != isVisible)
            obj.SetActive(isVisible);
    }


    private bool IsChildOf(Transform child, Transform parent)
    {
        // 자식 오브젝트인지 확인하는 재귀 함수
        var current = child;
        while (current != null)
        {
            if (current == parent)
                return true;

            current = current.parent;
        }

        return false;
    }

    // 모델에 포커스하는 메서드 수정
    private void FocusOnSelectedModel()
    {
        var selectedModel = AnimationEditorManager.Instance.SelectedModel;

        if (selectedModel != null) AnimationEditorUtil.FocusOnGameObject(selectedModel);
    }

    // 각 방향별 뷰 설정 메서드 수정
    private void SetFrontView()
    {
        var selectedModel = AnimationEditorManager.Instance.SelectedModel;
        if (selectedModel == null) return;

        var sceneView = SceneView.lastActiveSceneView;
        if (sceneView != null)
        {
            // 모델의 로컬 전방 벡터 계산
            var frontDirection = selectedModel.transform.forward;

            // 모델을 바라보는 방향 (모델의 전방 반대 방향)
            sceneView.LookAt(
                selectedModel.transform.position,
                Quaternion.LookRotation(-frontDirection),
                sceneView.size
            );
        }
    }

    private void SetBackView()
    {
        var selectedModel = AnimationEditorManager.Instance.SelectedModel;
        if (selectedModel == null) return;

        var sceneView = SceneView.lastActiveSceneView;
        if (sceneView != null)
        {
            // 모델의 로컬 후방 벡터 계산
            var backDirection = -selectedModel.transform.forward;

            // 모델을 바라보는 방향
            sceneView.LookAt(
                selectedModel.transform.position,
                Quaternion.LookRotation(-backDirection),
                sceneView.size
            );
        }
    }

    private void SetLeftView()
    {
        var selectedModel = AnimationEditorManager.Instance.SelectedModel;
        if (selectedModel == null) return;

        var sceneView = SceneView.lastActiveSceneView;
        if (sceneView != null)
        {
            // 모델의 로컬 좌측 벡터 계산
            var leftDirection = -selectedModel.transform.right;

            // 모델을 바라보는 방향
            sceneView.LookAt(
                selectedModel.transform.position,
                Quaternion.LookRotation(-leftDirection),
                sceneView.size
            );
        }
    }

    private void SetRightView()
    {
        var selectedModel = AnimationEditorManager.Instance.SelectedModel;
        if (selectedModel == null) return;

        var sceneView = SceneView.lastActiveSceneView;
        if (sceneView != null)
        {
            // 모델의 로컬 우측 벡터 계산
            var rightDirection = selectedModel.transform.right;

            // 모델을 바라보는 방향
            sceneView.LookAt(
                selectedModel.transform.position,
                Quaternion.LookRotation(-rightDirection),
                sceneView.size
            );
        }
    }

    private void SetTopView()
    {
        var selectedModel = AnimationEditorManager.Instance.SelectedModel;
        if (selectedModel == null) return;

        var sceneView = SceneView.lastActiveSceneView;
        if (sceneView != null)
        {
            // 모델의 로컬 상단 벡터 계산
            var topDirection = selectedModel.transform.up;

            // 모델을 바라보는 방향 (모델의 상단 반대 방향)
            sceneView.LookAt(
                selectedModel.transform.position,
                Quaternion.LookRotation(-topDirection),
                sceneView.size
            );
        }
    }

    private void SetBottomView()
    {
        var selectedModel = AnimationEditorManager.Instance.SelectedModel;
        if (selectedModel == null) return;

        var sceneView = SceneView.lastActiveSceneView;
        if (sceneView != null)
        {
            // 모델의 로컬 하단 벡터 계산
            var bottomDirection = -selectedModel.transform.up;

            // 모델을 바라보는 방향
            sceneView.LookAt(
                selectedModel.transform.position,
                Quaternion.LookRotation(-bottomDirection),
                sceneView.size
            );
        }
    }

    private void SetIsometricView()
    {
        var selectedModel = AnimationEditorManager.Instance.SelectedModel;
        if (selectedModel == null) return;

        var sceneView = SceneView.lastActiveSceneView;
        if (sceneView != null)
        {
            // 모델의 로컬 공간 기준 등각 방향 계산
            var dir = (selectedModel.transform.forward + selectedModel.transform.up + selectedModel.transform.right)
                .normalized;

            // 모델을 바라보는 방향
            sceneView.LookAt(
                selectedModel.transform.position,
                Quaternion.LookRotation(-dir),
                sceneView.size
            );
        }
    }

    private void ToggleOrthographic()
    {
        var sceneView = SceneView.lastActiveSceneView;
        if (sceneView != null) sceneView.orthographic = !sceneView.orthographic;
    }

    private void SaveCurrentViewAsCustom(int index = -1, string name = "")
    {
        var sceneView = SceneView.lastActiveSceneView;
        if (sceneView == null) return;

        // 선택된 모델 가져오기
        var selectedModel = AnimationEditorManager.Instance.SelectedModel;
        if (selectedModel == null)
        {
            EditorUtility.DisplayDialog("오류", "선택된 모델이 없습니다. 먼저 모델을 선택해주세요.", "확인");
            return; // 선택된 모델이 없으면 진행하지 않음
        }

        // 모델 기준 상대 좌표 계산
        var modelPosition = selectedModel.transform.position;
        var relativePivot = sceneView.pivot - modelPosition;

        // 모델 로컬 공간 기준의 회전값 계산
        // 월드 회전값을 저장하는 대신, 모델의 로컬 공간 기준으로 회전값을 계산
        var modelRotation = selectedModel.transform.rotation;
        var relativeRotation = Quaternion.Inverse(modelRotation) * sceneView.rotation;

        Debug.Log($"모델 위치: {modelPosition}, 모델 회전: {modelRotation}");
        Debug.Log($"카메라 피벗: {sceneView.pivot}, 카메라 회전: {sceneView.rotation}");
        Debug.Log($"상대 피벗: {relativePivot}, 상대 회전: {relativeRotation}");

        // 뷰 이름이 비어있으면 기본 이름 설정
        if (string.IsNullOrEmpty(name))
        {
            name = EditorInputDialog.Show(
                "뷰 이름 설정",
                "커스텀 뷰의 이름을 입력하세요:",
                $"커스텀 뷰 {_customViews.Count + 1}");

            // 사용자가 취소했거나 빈 이름을 입력한 경우
            if (string.IsNullOrEmpty(name)) name = $"커스텀 뷰 {_customViews.Count + 1}";
        }

        // 새 커스텀 뷰 데이터 생성 - 상대적인 회전값 저장
        CustomViewData viewData = new(
            relativePivot,
            relativeRotation, // 모델 기준의 상대적인 회전값 저장
            sceneView.size,
            sceneView.orthographic,
            name
        );

        // 인덱스가 지정되지 않았거나 범위를 벗어나면 새로 추가
        if (index < 0 || index >= _customViews.Count)
        {
            _customViews.Add(viewData);
            index = _customViews.Count - 1;
        }
        else
        {
            // 기존 뷰 덮어쓰기
            _customViews[index] = viewData;
        }

        // 저장
        SaveCustomViewsToPrefs();

        // 선택된 인덱스 업데이트
        _selectedCustomViewIndex = index;

        // UI 갱신
        var window = EditorWindow.GetWindow<AnimationEditorToolWindow>();
        if (window != null) window.Repaint();
    }

    private void ApplyCustomView()
    {
        var sceneView = SceneView.lastActiveSceneView;
        if (sceneView != null)
            // 저장된 카메라 설정 적용
            sceneView.LookAt(
                _customViewPivot,
                _customViewRotation,
                _customViewSize,
                _customViewOrthographic
            );
    }
}

public class EditorInputDialog : EditorWindow
{
    private string _inputText;
    private string _message;
    private string _result;

    private void OnGUI()
    {
        // 여기서 BeginVertical을 추가하여 모든 내용을 하나의 레이아웃 그룹으로 묶음
        EditorGUILayout.BeginVertical();

        EditorGUILayout.LabelField(_message);
        _inputText = EditorGUILayout.TextField(_inputText);

        EditorGUILayout.BeginHorizontal();

        if (GUILayout.Button("취소"))
        {
            _result = "";
            // 닫기 전에 레이아웃 그룹을 정리하고 GUI 이벤트를 종료
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
            Close();
            GUIUtility.ExitGUI(); // GUI 이벤트 처리 종료
            return;
        }

        if (GUILayout.Button("확인"))
        {
            _result = _inputText;
            // 닫기 전에 레이아웃 그룹을 정리하고 GUI 이벤트를 종료
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
            Close();
            GUIUtility.ExitGUI(); // GUI 이벤트 처리 종료
            return;
        }

        EditorGUILayout.EndHorizontal();
        EditorGUILayout.EndVertical();
    }

    public static string Show(string title, string message, string defaultText = "")
    {
        var window = CreateInstance<EditorInputDialog>();
        window.titleContent = new GUIContent(title);
        window._message = message;
        window._inputText = defaultText;
        window.position = new Rect(Screen.width / 2, Screen.height / 2, 300, 100);
        window.ShowModalUtility();
        return window._result;
    }
}