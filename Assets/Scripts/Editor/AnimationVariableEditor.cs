using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
///     애니메이션 클립에 컴포넌트 변수 값을 특정 프레임에 추가하는 에디터 윈도우
/// </summary>
public class AnimationVariableEditor : EditorWindow
{
    private List<AnimationFrameData> animationFrameDataList = new();
    private AnimatorController animatorController;
    private readonly List<EditorCurveBinding> existingCurveBindings = new();
    private Vector2 existingCurvesScrollPosition;
    private int frameNumber; // 프레임 번호
    private float frameRate = 60f; // 애니메이션 프레임 레이트
    private float frameTime;
    private float normalizedTime; // 0-1 사이의 정규화된 시간 (슬라이더용)
    private Vector2 scrollPosition;
    private AnimationClip selectedClip;
    private int selectedClipIndex;
    private Component selectedComponent;
    private int selectedComponentIndex;
    private int selectedVariableIndex;
    private SerializedProperty[] serializableProperties;

    private bool showExistingCurves;
    private bool showFrameData = true;

    private bool showTransferSection;

    // 클래스 변수 수정
    private AnimationClip sourceTransferClip;

    private Type[] supportedTypes =
    {
        typeof(float),
        typeof(int),
        typeof(bool),
        typeof(Vector2),
        typeof(Vector3),
        typeof(Vector4),
        typeof(Color)
    };

    private GameObject targetObject;
    private AnimationClip targetTransferClip;

    // 트랜스폼 필터링용 속성 이름 목록
    private readonly string[] transformPropertyNames =
    {
        "m_LocalPosition", "m_LocalRotation", "m_LocalScale",
        "localPosition", "localRotation", "localScale",
        "position", "rotation", "scale", "eulerAngles"
    };

    private bool useFrameNumbers; // 프레임 번호 사용 여부
    private object variableValue;

    private void OnGUI()
    {
        EditorGUILayout.LabelField("애니메이션 변수 데이터 이전 에디터", EditorStyles.boldLabel);
        EditorGUILayout.Space();
        // 데이터 이전 섹션 추가
        DrawDataTransferSection();
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("애니메이션 변수 프레임 에디터", EditorStyles.boldLabel);
        DrawControllerSelectionArea(); // 이전의 DrawObjectSelectionArea() 대신 사용

        if (targetObject != null && selectedClip != null)
        {
            EditorGUILayout.BeginVertical("box");

            DrawComponentSelectionArea();

            if (selectedComponent != null)
            {
                DrawVariableSelectionArea();
                DrawAnimationFrameControls();

                EditorGUILayout.Space();
                EditorGUI.indentLevel++;

                // 기존 커브 관리 섹션
                showExistingCurves = EditorGUILayout.Foldout(showExistingCurves, "등록된 변수 관리", true);
                if (showExistingCurves) DrawExistingCurvesSection();

                // 프레임 데이터 목록 섹션
                showFrameData = EditorGUILayout.Foldout(showFrameData, "프레임 데이터 목록", true);
                if (showFrameData) DrawAnimationFrameDataList();

                EditorGUI.indentLevel--;
            }

            EditorGUILayout.EndVertical();
        }
    }

    [MenuItem("Window/Animation/Variable Frame Editor")]
    public static void ShowWindow()
    {
        GetWindow<AnimationVariableEditor>("Animation Variable Editor");
    }

    /// <summary>
    ///     애니메이션 컨트롤러 및 클립 선택 영역 그리기
    /// </summary>
    private void DrawControllerSelectionArea()
    {
        EditorGUILayout.BeginVertical("box");

        // 애니메이션 컨트롤러 선택
        EditorGUI.BeginChangeCheck();
        animatorController =
            EditorGUILayout.ObjectField("애니메이터 컨트롤러", animatorController, typeof(AnimatorController), false) as
                AnimatorController;
        if (EditorGUI.EndChangeCheck())
        {
            // 컨트롤러 변경 시 리셋
            selectedClipIndex = 0;
            selectedClip = null;
            targetObject = null; // 기존 타겟 오브젝트 초기화
        }
// 게임 오브젝트 선택
        EditorGUI.BeginChangeCheck();
        var prevObject = targetObject;
        targetObject = EditorGUILayout.ObjectField("대상 오브젝트", targetObject, typeof(GameObject), true) as GameObject;
        if (EditorGUI.EndChangeCheck())
        {
            // 애니메이터 컴포넌트 존재 여부 확인
            if (targetObject && !targetObject.GetComponent<Animator>())
            {
                EditorUtility.DisplayDialog("오류", "선택한 게임오브젝트에 Animator 컴포넌트가 없습니다. Animator를 포함한 오브젝트를 선택해주세요.",
                    "확인");
                targetObject = prevObject; // 이전 오브젝트로 되돌림
            }
            else
            {
                // 오브젝트가 변경되면 컴포넌트 목록 초기화
                selectedComponent = null;
                selectedComponentIndex = 0;
                selectedVariableIndex = 0;
            }
        }
        
        if (animatorController)
        {
            // 애니메이션 클립 목록 표시
            var clips = animatorController.animationClips;
            if (clips.Length > 0)
            {
                var clipNames = new string[clips.Length];
                for (var i = 0; i < clips.Length; i++) clipNames[i] = clips[i].name;

                EditorGUI.BeginChangeCheck();
                selectedClipIndex = EditorGUILayout.Popup("애니메이션 클립", selectedClipIndex, clipNames);

                if (EditorGUI.EndChangeCheck())
                {
                    selectedClip = clips[selectedClipIndex];

                    // 클립이 변경되면 기존 커브 정보 업데이트
                    UpdateExistingCurves();
                }

                if (selectedClip != null)
                {
                    EditorGUILayout.LabelField($"클립 길이: {selectedClip.length}초", EditorStyles.miniLabel);
                    EditorGUILayout.LabelField($"샘플 레이트: {selectedClip.frameRate}fps", EditorStyles.miniLabel);
                    frameRate = selectedClip.frameRate;
                }
            }
            else
            {
                EditorGUILayout.HelpBox("애니메이터 컨트롤러에 클립이 없습니다.", MessageType.Warning);
            }
        }

        EditorGUILayout.EndVertical();
    }

    /// <summary>
    ///     프레임 데이터 목록 표시
    /// </summary>
    private void DrawAnimationFrameDataList()
    {
        EditorGUILayout.BeginVertical("box");

        // null 값이 된 프레임 데이터 제거
        CleanupNullFrameData();

        if (animationFrameDataList.Count == 0)
        {
            EditorGUILayout.HelpBox("추가된 프레임 데이터가 없습니다.", MessageType.Info);
        }
        else
        {
            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition, GUILayout.Height(150));

            for (var i = 0; i < animationFrameDataList.Count; i++)
            {
                var data = animationFrameDataList[i];
                EditorGUILayout.BeginHorizontal();

                var valueString = data.value != null ? data.value.ToString() : "null";

                if (useFrameNumbers)
                {
                    // 프레임 번호로 표시
                    var frameNum = Mathf.FloorToInt(data.time * frameRate);
                    EditorGUILayout.LabelField($"프레임 {frameNum}", GUILayout.Width(80));
                }
                else
                {
                    // 시간으로 표시
                    EditorGUILayout.LabelField($"{data.time:F2}초", GUILayout.Width(60));
                }

                EditorGUILayout.LabelField(data.componentName, GUILayout.Width(100));
                EditorGUILayout.LabelField(data.propertyPath, GUILayout.Width(120));
                EditorGUILayout.LabelField(valueString, GUILayout.ExpandWidth(true));

                if (GUILayout.Button("삭제", GUILayout.Width(60)))
                {
                    animationFrameDataList.RemoveAt(i);
                    GUIUtility.ExitGUI();
                }

                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.EndScrollView();
        }

        EditorGUILayout.Space();

        if (GUILayout.Button("애니메이션에 적용"))
        {
            ApplyToAnimationClip();
            // 애니메이션 적용 후 기존 커브 목록 업데이트
            UpdateExistingCurves();
        }

        if (animationFrameDataList.Count > 0 && GUILayout.Button("모든 프레임 데이터 삭제"))
            if (EditorUtility.DisplayDialog("확인", "추가된 모든 프레임 데이터를 삭제하시겠습니까?", "예", "아니오"))
                animationFrameDataList.Clear();

        EditorGUILayout.EndVertical();
    }

    /// <summary>
    ///     null 값이 된 프레임 데이터를 제거하는 함수
    /// </summary>
    private void CleanupNullFrameData()
    {
        for (var i = animationFrameDataList.Count - 1; i >= 0; i--)
            if (animationFrameDataList[i] == null || animationFrameDataList[i].value == null ||
                string.IsNullOrEmpty(animationFrameDataList[i].componentName) ||
                string.IsNullOrEmpty(animationFrameDataList[i].propertyPath))
                animationFrameDataList.RemoveAt(i);
    }

    /// <summary>
    ///     컴포넌트 선택 영역 그리기
    /// </summary>
    private void DrawComponentSelectionArea()
    {
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("컴포넌트 선택", EditorStyles.boldLabel);

        if (targetObject != null)
        {
            var components = targetObject.GetComponents<Component>();
            var componentNames = new string[components.Length];

            for (var i = 0; i < components.Length; i++) componentNames[i] = components[i].GetType().Name;

            EditorGUI.BeginChangeCheck();
            selectedComponentIndex = EditorGUILayout.Popup("컴포넌트", selectedComponentIndex, componentNames);

            if (EditorGUI.EndChangeCheck())
                if (selectedComponentIndex >= 0 && selectedComponentIndex < components.Length)
                {
                    selectedComponent = components[selectedComponentIndex];
                    UpdateSerializableProperties();
                    selectedVariableIndex = 0;
                }
        }
    }

    /// <summary>
    ///     변수 선택 영역 그리기
    /// </summary>
    private void DrawVariableSelectionArea()
    {
        if (serializableProperties == null || serializableProperties.Length == 0)
        {
            EditorGUILayout.HelpBox("직렬화된 변수가 없습니다.", MessageType.Info);
            return;
        }

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("변수 선택", EditorStyles.boldLabel);

        var variableNames = new string[serializableProperties.Length];
        for (var i = 0; i < serializableProperties.Length; i++) variableNames[i] = serializableProperties[i].name;

        EditorGUI.BeginChangeCheck();
        selectedVariableIndex = EditorGUILayout.Popup("변수", selectedVariableIndex, variableNames);

        if (EditorGUI.EndChangeCheck() && selectedVariableIndex < serializableProperties.Length)
        {
            // 변수 선택 시 기본 값 설정
            var selectedProperty = serializableProperties[selectedVariableIndex];
            variableValue = GetDefaultValueForType(selectedProperty);
        }
    }

    /// <summary>
    ///     애니메이션 프레임 컨트롤 영역 그리기
    /// </summary>
    private void DrawAnimationFrameControls()
    {
        if (serializableProperties == null || selectedVariableIndex >= serializableProperties.Length)
            return;

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("프레임 설정", EditorStyles.boldLabel);

        if (selectedClip != null)
        {
            // 시간 입력 방식 선택 (시간 기반 vs 프레임 기반)
            useFrameNumbers = EditorGUILayout.Toggle("프레임 번호 사용", useFrameNumbers);

            EditorGUILayout.BeginHorizontal();

            if (useFrameNumbers)
            {
                // 프레임 번호로 입력
                EditorGUILayout.BeginVertical();

                var totalFrames = Mathf.FloorToInt(selectedClip.length * frameRate);
                EditorGUI.BeginChangeCheck();
                frameNumber = EditorGUILayout.IntSlider("프레임 번호", frameNumber, 0, totalFrames);
                if (EditorGUI.EndChangeCheck())
                {
                    frameTime = frameNumber / frameRate;
                    normalizedTime = frameTime / selectedClip.length;
                }

                EditorGUILayout.LabelField($"총 프레임: {totalFrames}", EditorStyles.miniLabel);
                EditorGUILayout.EndVertical();
            }
            else
            {
                // 시간 기반으로 입력
                EditorGUILayout.BeginVertical();

                // 슬라이더로 프레임 위치 선택
                EditorGUI.BeginChangeCheck();
                normalizedTime = EditorGUILayout.Slider("타임라인 위치", normalizedTime, 0f, 1f);
                if (EditorGUI.EndChangeCheck())
                {
                    frameTime = normalizedTime * selectedClip.length;
                    frameNumber = Mathf.FloorToInt(frameTime * frameRate);
                }

                EditorGUILayout.EndVertical();

                EditorGUILayout.BeginVertical();

                // 직접 시간 입력
                EditorGUI.BeginChangeCheck();
                frameTime = EditorGUILayout.FloatField("시간 (초)", frameTime);
                if (EditorGUI.EndChangeCheck())
                {
                    normalizedTime = Mathf.Clamp01(frameTime / selectedClip.length);
                    frameNumber = Mathf.FloorToInt(frameTime * frameRate);
                }

                EditorGUILayout.EndVertical();
            }

            EditorGUILayout.EndHorizontal();
        }

        // 선택된 변수 타입에 따른 값 입력 UI 표시
        var selectedProperty = serializableProperties[selectedVariableIndex];
        DrawPropertyValueField(selectedProperty);

        if (GUILayout.Button("프레임 추가")) AddAnimationFrame();
    }

    /// <summary>
    ///     변수 타입에 따라 적절한 값 입력 필드를 표시
    /// </summary>
    private void DrawPropertyValueField(SerializedProperty property)
    {
        EditorGUILayout.LabelField("변수 값 설정");

        // 선택된 프로퍼티에 해당하는 기존 커브 값 불러오기 (프리뷰용)
        var existingValue = GetExistingCurveValueAtTime(property);

        switch (property.propertyType)
        {
            case SerializedPropertyType.Float:
                // float는 그대로 사용
                variableValue =
                    EditorGUILayout.FloatField("값", variableValue != null ? (float)variableValue : existingValue);
                break;

            case SerializedPropertyType.Integer:
                // Int는 내부적으로 float로 저장되므로, 기존 값을 int로 변환
                var intDefaultValue = existingValue != float.MinValue ? Mathf.RoundToInt(existingValue) : 0;
                variableValue =
                    EditorGUILayout.IntField("값", variableValue != null ? (int)variableValue : intDefaultValue);
                break;

            case SerializedPropertyType.Boolean:
                // Bool은 내부적으로 0(false) 또는 1(true)로 저장됨
                var boolDefaultValue = existingValue >= 0.5f; // 0.5 이상이면 true로 간주
                variableValue =
                    EditorGUILayout.Toggle("값", variableValue != null ? (bool)variableValue : boolDefaultValue);
                break;

            case SerializedPropertyType.Vector2:
                var vec2DefaultValue = Vector2.zero;
                if (existingValue != float.MinValue && variableValue == null)
                    // 기존 값이 있으면 불러오기 시도
                    vec2DefaultValue = GetExistingVector2ValueAtTime(property);
                else if (variableValue != null) vec2DefaultValue = (Vector2)variableValue;
                variableValue = EditorGUILayout.Vector2Field("값", vec2DefaultValue);
                break;

            case SerializedPropertyType.Vector3:
                var vec3DefaultValue = Vector3.zero;
                if (existingValue != float.MinValue && variableValue == null)
                    vec3DefaultValue = GetExistingVector3ValueAtTime(property);
                else if (variableValue != null) vec3DefaultValue = (Vector3)variableValue;
                variableValue = EditorGUILayout.Vector3Field("값", vec3DefaultValue);
                break;

            case SerializedPropertyType.Vector4:
                var vec4DefaultValue = Vector4.zero;
                if (existingValue != float.MinValue && variableValue == null)
                    vec4DefaultValue = GetExistingVector4ValueAtTime(property);
                else if (variableValue != null) vec4DefaultValue = (Vector4)variableValue;
                variableValue = EditorGUILayout.Vector4Field("값", vec4DefaultValue);
                break;

            case SerializedPropertyType.Color:
                var colorDefaultValue = Color.white;
                if (existingValue != float.MinValue && variableValue == null)
                    colorDefaultValue = GetExistingColorValueAtTime(property);
                else if (variableValue != null) colorDefaultValue = (Color)variableValue;
                variableValue = EditorGUILayout.ColorField("값", colorDefaultValue);
                break;

            default:
                EditorGUILayout.HelpBox("지원되지 않는 변수 타입입니다.", MessageType.Warning);
                break;
        }

        // 현재 타임라인 위치에서 현재 값 표시 (있을 경우)
        if (existingValue != float.MinValue)
            EditorGUILayout.HelpBox("현재 시간에 이미 설정된 값이 있습니다. 새 값을 추가하면 덮어씌워집니다.", MessageType.Info);
    }

    /// <summary>
    ///     선택한 프로퍼티의 현재 타임라인 위치에 있는 기존 커브 값 가져오기
    /// </summary>
    private float GetExistingCurveValueAtTime(SerializedProperty property)
    {
        if (selectedClip == null || selectedComponent == null || property == null)
            return float.MinValue;

        var componentType = selectedComponent.GetType();
        var binding = EditorCurveBinding.FloatCurve("", componentType, property.name);

        // 단일 값 (float, int, bool) 경우
        var curve = AnimationUtility.GetEditorCurve(selectedClip, binding);
        if (curve != null && curve.keys.Length > 0) return curve.Evaluate(frameTime);

        return float.MinValue;
    }

    /// <summary>
    ///     현재 타임라인 위치에서 Vector2 값 가져오기
    /// </summary>
    private Vector2 GetExistingVector2ValueAtTime(SerializedProperty property)
    {
        if (selectedClip == null || selectedComponent == null || property == null)
            return Vector2.zero;

        var componentType = selectedComponent.GetType();
        var result = Vector2.zero;

        // X 컴포넌트
        var bindingX = EditorCurveBinding.FloatCurve("", componentType, property.name + ".x");
        var curveX = AnimationUtility.GetEditorCurve(selectedClip, bindingX);
        if (curveX != null && curveX.keys.Length > 0) result.x = curveX.Evaluate(frameTime);

        // Y 컴포넌트
        var bindingY = EditorCurveBinding.FloatCurve("", componentType, property.name + ".y");
        var curveY = AnimationUtility.GetEditorCurve(selectedClip, bindingY);
        if (curveY != null && curveY.keys.Length > 0) result.y = curveY.Evaluate(frameTime);

        return result;
    }

    /// <summary>
    ///     현재 타임라인 위치에서 Vector3 값 가져오기
    /// </summary>
    private Vector3 GetExistingVector3ValueAtTime(SerializedProperty property)
    {
        if (selectedClip == null || selectedComponent == null || property == null)
            return Vector3.zero;

        var componentType = selectedComponent.GetType();
        var result = Vector3.zero;

        // X 컴포넌트
        var bindingX = EditorCurveBinding.FloatCurve("", componentType, property.name + ".x");
        var curveX = AnimationUtility.GetEditorCurve(selectedClip, bindingX);
        if (curveX != null && curveX.keys.Length > 0) result.x = curveX.Evaluate(frameTime);

        // Y 컴포넌트
        var bindingY = EditorCurveBinding.FloatCurve("", componentType, property.name + ".y");
        var curveY = AnimationUtility.GetEditorCurve(selectedClip, bindingY);
        if (curveY != null && curveY.keys.Length > 0) result.y = curveY.Evaluate(frameTime);

        // Z 컴포넌트
        var bindingZ = EditorCurveBinding.FloatCurve("", componentType, property.name + ".z");
        var curveZ = AnimationUtility.GetEditorCurve(selectedClip, bindingZ);
        if (curveZ != null && curveZ.keys.Length > 0) result.z = curveZ.Evaluate(frameTime);

        return result;
    }

    /// <summary>
    ///     현재 타임라인 위치에서 Vector4 값 가져오기
    /// </summary>
    private Vector4 GetExistingVector4ValueAtTime(SerializedProperty property)
    {
        if (selectedClip == null || selectedComponent == null || property == null)
            return Vector4.zero;

        var componentType = selectedComponent.GetType();
        var result = Vector4.zero;

        // X 컴포넌트
        var bindingX = EditorCurveBinding.FloatCurve("", componentType, property.name + ".x");
        var curveX = AnimationUtility.GetEditorCurve(selectedClip, bindingX);
        if (curveX != null && curveX.keys.Length > 0) result.x = curveX.Evaluate(frameTime);

        // Y 컴포넌트
        var bindingY = EditorCurveBinding.FloatCurve("", componentType, property.name + ".y");
        var curveY = AnimationUtility.GetEditorCurve(selectedClip, bindingY);
        if (curveY != null && curveY.keys.Length > 0) result.y = curveY.Evaluate(frameTime);

        // Z 컴포넌트
        var bindingZ = EditorCurveBinding.FloatCurve("", componentType, property.name + ".z");
        var curveZ = AnimationUtility.GetEditorCurve(selectedClip, bindingZ);
        if (curveZ != null && curveZ.keys.Length > 0) result.z = curveZ.Evaluate(frameTime);

        // W 컴포넌트
        var bindingW = EditorCurveBinding.FloatCurve("", componentType, property.name + ".w");
        var curveW = AnimationUtility.GetEditorCurve(selectedClip, bindingW);
        if (curveW != null && curveW.keys.Length > 0) result.w = curveW.Evaluate(frameTime);

        return result;
    }

    /// <summary>
    ///     현재 타임라인 위치에서 Color 값 가져오기
    /// </summary>
    private Color GetExistingColorValueAtTime(SerializedProperty property)
    {
        if (selectedClip == null || selectedComponent == null || property == null)
            return Color.white;

        var componentType = selectedComponent.GetType();
        var result = Color.white;

        // R 컴포넌트
        var bindingR = EditorCurveBinding.FloatCurve("", componentType, property.name + ".r");
        var curveR = AnimationUtility.GetEditorCurve(selectedClip, bindingR);
        if (curveR != null && curveR.keys.Length > 0) result.r = curveR.Evaluate(frameTime);

        // G 컴포넌트
        var bindingG = EditorCurveBinding.FloatCurve("", componentType, property.name + ".g");
        var curveG = AnimationUtility.GetEditorCurve(selectedClip, bindingG);
        if (curveG != null && curveG.keys.Length > 0) result.g = curveG.Evaluate(frameTime);

        // B 컴포넌트
        var bindingB = EditorCurveBinding.FloatCurve("", componentType, property.name + ".b");
        var curveB = AnimationUtility.GetEditorCurve(selectedClip, bindingB);
        if (curveB != null && curveB.keys.Length > 0) result.b = curveB.Evaluate(frameTime);

        // A 컴포넌트
        var bindingA = EditorCurveBinding.FloatCurve("", componentType, property.name + ".a");
        var curveA = AnimationUtility.GetEditorCurve(selectedClip, bindingA);
        if (curveA != null && curveA.keys.Length > 0) result.a = curveA.Evaluate(frameTime);

        return result;
    }

    /// <summary>
    ///     등록된 애니메이션 커브 목록 표시 및 관리
    /// </summary>
    private void DrawExistingCurvesSection()
    {
        EditorGUILayout.BeginVertical("box");

        if (existingCurveBindings.Count == 0)
        {
            EditorGUILayout.HelpBox("애니메이션 클립에 등록된 변수가 없습니다.", MessageType.Info);
        }
        else
        {
            EditorGUILayout.LabelField("등록된 변수 목록", EditorStyles.boldLabel);

            // 새로고침 버튼
            if (GUILayout.Button("목록 새로고침", GUILayout.Width(100))) UpdateExistingCurves();

            existingCurvesScrollPosition =
                EditorGUILayout.BeginScrollView(existingCurvesScrollPosition, GUILayout.Height(150));

            // 각 컴포넌트 타입별로 그룹화
            var groupedBindings = GroupCurveBindingsByType();

            foreach (var typeGroup in groupedBindings)
            {
                var componentType = typeGroup.Key;
                var bindings = typeGroup.Value;

                EditorGUILayout.LabelField(componentType.Name, EditorStyles.boldLabel);

                // 각 컴포넌트의 변수 목록
                var groupedProperties = GroupCurveBindingsByProperty(bindings);

                foreach (var propertyGroup in groupedProperties)
                {
                    var propertyName = propertyGroup.Key;
                    var propertyBindings = propertyGroup.Value;

                    EditorGUILayout.BeginHorizontal();
                    EditorGUILayout.LabelField($"  • {propertyName}", GUILayout.Width(200));

                    // 모든 관련 커브 삭제 버튼
                    if (GUILayout.Button("삭제", GUILayout.Width(60)))
                    {
                        DeleteAnimationCurves(propertyBindings);
                        UpdateExistingCurves();
                        GUIUtility.ExitGUI();
                    }

                    EditorGUILayout.EndHorizontal();
                }

                EditorGUILayout.Space();
            }

            EditorGUILayout.EndScrollView();
        }

        EditorGUILayout.EndVertical();
    }

    /// <summary>
    ///     데이터 이전 섹션 그리기
    /// </summary>
    private void DrawDataTransferSection()
    {
        EditorGUILayout.Space();
        showTransferSection = EditorGUILayout.Foldout(showTransferSection, "애니메이션 클립 간 데이터 이전", true);

        if (!showTransferSection)
            return;

        EditorGUILayout.BeginVertical("box");

        EditorGUILayout.HelpBox("한 애니메이션 클립의 변수 키프레임 데이터를 다른 클립으로 이전합니다.", MessageType.Info);

        // 소스 클립 선택
        EditorGUI.BeginChangeCheck();
        sourceTransferClip =
            EditorGUILayout.ObjectField("소스 애니메이션 클립", sourceTransferClip, typeof(AnimationClip), false) as
                AnimationClip;

        // 타겟 클립 선택
        targetTransferClip =
            EditorGUILayout.ObjectField("대상 애니메이션 클립", targetTransferClip, typeof(AnimationClip), false) as
                AnimationClip;

        var canTransfer = sourceTransferClip != null && targetTransferClip != null &&
                          sourceTransferClip != targetTransferClip;

        if (canTransfer)
        {
            EditorGUILayout.LabelField(
                $"소스 클립 길이: {sourceTransferClip.length}초, 대상 클립 길이: {targetTransferClip.length}초",
                EditorStyles.miniLabel);

            if (sourceTransferClip.length > targetTransferClip.length)
                EditorGUILayout.HelpBox("소스 클립이 대상 클립보다 깁니다. 일부 데이터가 클램핑됩니다.", MessageType.Warning);

            EditorGUILayout.Space();

            // 필터링 옵션
            EditorGUILayout.LabelField("이전 옵션", EditorStyles.boldLabel);

            var transferTransformData = EditorGUILayout.Toggle("트랜스폼 데이터 포함", false);

            if (GUILayout.Button("데이터 이전")) TransferDataBetweenClips(transferTransformData);
        }
        else if (sourceTransferClip != null && targetTransferClip != null && sourceTransferClip == targetTransferClip)
        {
            EditorGUILayout.HelpBox("소스와 대상 클립이 동일합니다.", MessageType.Warning);
        }
        else if (sourceTransferClip == null || targetTransferClip == null)
        {
            EditorGUILayout.HelpBox("소스와 대상 클립을 모두 선택해주세요.", MessageType.Info);
        }

        EditorGUILayout.EndVertical();
    }

    /// <summary>
    ///     두 애니메이션 클립 간에 데이터 이전
    /// </summary>
    private void TransferDataBetweenClips(bool includeTransformData)
    {
        if (sourceTransferClip == null || targetTransferClip == null)
            return;

        var isReadOnly = AssetDatabase.IsOpenForEdit(AssetDatabase.GetAssetPath(targetTransferClip)) == false;
        if (isReadOnly)
        {
            EditorUtility.DisplayDialog("오류", "대상 애니메이션 클립이 읽기 전용입니다.", "확인");
            return;
        }

        // 소스 클립의 모든 커브 가져오기
        var sourceBindings = AnimationUtility.GetCurveBindings(sourceTransferClip);

        // 트랜스폼 데이터 필터링 (옵션에 따라)
        var filteredBindings = new List<EditorCurveBinding>();
        foreach (var binding in sourceBindings)
            if (includeTransformData || !IsTransformProperty(binding.propertyName))
                filteredBindings.Add(binding);

        if (filteredBindings.Count == 0)
        {
            EditorUtility.DisplayDialog("알림", "이전할 데이터가 없습니다.", "확인");
            return;
        }

        // 언두 설정
        Undo.RecordObject(targetTransferClip, "Transfer Animation Data");

        // 클램핑 필요 여부 확인
        var clampingRequired = sourceTransferClip.length > targetTransferClip.length;

        // 각 커브 이전
        var transferredCurves = 0;
        foreach (var binding in filteredBindings)
        {
            var sourceCurve = AnimationUtility.GetEditorCurve(sourceTransferClip, binding);
            if (sourceCurve == null) continue;

            // 새 커브 생성
            var targetCurve = new AnimationCurve();

            // 키프레임 복사
            foreach (var key in sourceCurve.keys)
            {
                var time = key.time;

                // 필요시 클램핑
                if (clampingRequired && time > targetTransferClip.length)
                    time = targetTransferClip.length - 1f / targetTransferClip.frameRate;

                // 가속도, 접선 모드 등 모든 키프레임 속성 복사
                var newKey = new Keyframe(time, key.value, key.inTangent, key.outTangent)
                {
                    inWeight = key.inWeight,
                    outWeight = key.outWeight,
                    weightedMode = key.weightedMode
                };

                targetCurve.AddKey(newKey);
            }

            // 대상 클립에 커브 적용
            AnimationUtility.SetEditorCurve(targetTransferClip, binding, targetCurve);
            transferredCurves++;
        }

        // 변경사항 저장
        EditorUtility.SetDirty(targetTransferClip);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        // 결과 알림
        var message = $"{transferredCurves}개의 커브가 성공적으로 이전되었습니다.";
        if (clampingRequired) message += "\n소스 클립이 더 길어서 일부 키프레임이 대상 클립의 끝으로 조정되었습니다.";

        EditorUtility.DisplayDialog("데이터 이전 완료", message, "확인");

        // 현재 선택된 클립이 대상 클립이면 커브 목록 갱신
        if (selectedClip == targetTransferClip) UpdateExistingCurves();
    }

    /// <summary>
    ///     현재 데이터를 새 클립으로 이전
    /// </summary>
    private void TransferDataToNewClip()
    {
        if (targetTransferClip == null || animationFrameDataList.Count == 0)
            return;

        var isReadOnly = AssetDatabase.IsOpenForEdit(AssetDatabase.GetAssetPath(targetTransferClip)) == false;
        if (isReadOnly)
        {
            EditorUtility.DisplayDialog("오류", "대상 애니메이션 클립이 읽기 전용입니다.", "확인");
            return;
        }

        // 클램핑 필요 여부 확인
        var clampingRequired = false;
        var clonedDataList = new List<AnimationFrameData>();

        // 데이터 복제 및 필요시 클램핑
        foreach (var data in animationFrameDataList)
        {
            var clonedData = new AnimationFrameData
            {
                time = data.time,
                componentName = data.componentName,
                propertyPath = data.propertyPath,
                value = data.value,
                valueType = data.valueType
            };

            // 타겟 클립 길이를 초과하는 경우 클램핑
            if (clonedData.time > targetTransferClip.length)
            {
                clampingRequired = true;
                clonedData.time = targetTransferClip.length - 1f / targetTransferClip.frameRate;
            }

            clonedDataList.Add(clonedData);
        }

        // 기존 선택 클립과 데이터 저장
        var originalClip = selectedClip;
        var originalDataList = new List<AnimationFrameData>(animationFrameDataList);

        // 대상 클립으로 임시 전환
        selectedClip = targetTransferClip;
        animationFrameDataList = clonedDataList;

        // 데이터 적용
        ApplyToAnimationClip();

        // 원래 상태로 복원
        selectedClip = originalClip;
        animationFrameDataList = originalDataList;

        // 클램핑이 필요했다면 알림
        if (clampingRequired)
            EditorUtility.DisplayDialog("시간 클램핑",
                "일부 프레임 데이터가 대상 클립의 길이를 초과하여 마지막 프레임 앞으로 조정되었습니다.",
                "확인");
    }

    /// <summary>
    ///     애니메이션 클립의 기존 커브 바인딩 업데이트
    /// </summary>
    private void UpdateExistingCurves()
    {
        if (selectedClip == null) return;

        existingCurveBindings.Clear();
        var allBindings = AnimationUtility.GetCurveBindings(selectedClip);

        // 트랜스폼 속성 필터링
        foreach (var binding in allBindings)
            // 트랜스폼 관련 속성 필터링
            if (!IsTransformProperty(binding.propertyName))
                existingCurveBindings.Add(binding);
    }

    /// <summary>
    ///     트랜스폼 관련 속성인지 확인
    /// </summary>
    private bool IsTransformProperty(string propertyName)
    {
        foreach (var transformProp in transformPropertyNames)
            if (propertyName.Contains(transformProp))
                return true;

        return false;
    }

    /// <summary>
    ///     커브 바인딩을 컴포넌트 타입별로 그룹화
    /// </summary>
    private Dictionary<Type, List<EditorCurveBinding>> GroupCurveBindingsByType()
    {
        var result = new Dictionary<Type, List<EditorCurveBinding>>();

        foreach (var binding in existingCurveBindings)
        {
            if (!result.ContainsKey(binding.type)) result[binding.type] = new List<EditorCurveBinding>();

            result[binding.type].Add(binding);
        }

        return result;
    }

    /// <summary>
    ///     커브 바인딩을 프로퍼티별로 그룹화 (x, y, z 등 속성 제외)
    /// </summary>
    private Dictionary<string, List<EditorCurveBinding>> GroupCurveBindingsByProperty(List<EditorCurveBinding> bindings)
    {
        var result = new Dictionary<string, List<EditorCurveBinding>>();

        foreach (var binding in bindings)
        {
            // 프로퍼티 경로에서 기본 이름 추출 (x, y, z 등의 접미사 제거)
            var basePath = GetBasePropertyPath(binding.propertyName);

            if (!result.ContainsKey(basePath)) result[basePath] = new List<EditorCurveBinding>();

            result[basePath].Add(binding);
        }

        return result;
    }

    /// <summary>
    ///     프로퍼티 경로에서 기본 이름 추출 (x, y, z 등의 접미사 제거)
    /// </summary>
    private string GetBasePropertyPath(string propertyPath)
    {
        // .x, .y, .z, .r, .g, .b, .a와 같은 접미사 제거
        var lastDotIndex = propertyPath.LastIndexOf('.');
        if (lastDotIndex > 0 && lastDotIndex < propertyPath.Length - 2)
        {
            var suffix = propertyPath.Substring(lastDotIndex + 1);
            if (suffix == "x" || suffix == "y" || suffix == "z" || suffix == "w" ||
                suffix == "r" || suffix == "g" || suffix == "b" || suffix == "a")
                return propertyPath.Substring(0, lastDotIndex);
        }

        return propertyPath;
    }

    /// <summary>
    ///     애니메이션 커브 삭제
    /// </summary>
    private void DeleteAnimationCurves(List<EditorCurveBinding> bindings)
    {
        if (selectedClip == null || bindings == null || bindings.Count == 0) return;

        Undo.RecordObject(selectedClip, "Delete Animation Curves");

        foreach (var binding in bindings) AnimationUtility.SetEditorCurve(selectedClip, binding, null);

        EditorUtility.SetDirty(selectedClip);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    /// <summary>
    ///     컴포넌트의 직렬화 가능한 프로퍼티 업데이트
    /// </summary>
    private void UpdateSerializableProperties()
    {
        if (selectedComponent == null) return;

        var serializedObject = new SerializedObject(selectedComponent);
        var property = serializedObject.GetIterator();
        var properties = new List<SerializedProperty>();

        // 첫 번째 프로퍼티로 이동 (Script 프로퍼티)
        if (property.NextVisible(true))
            // 첫 번째는 스크립트 레퍼런스이므로 건너뜀
            while (property.NextVisible(false))
                // 지원되는 타입인지 확인하고 트랜스폼 프로퍼티가 아닌지 확인
                if (IsSupportedPropertyType(property) && !IsTransformProperty(property.name))
                    properties.Add(serializedObject.FindProperty(property.name));

        serializableProperties = properties.ToArray();
    }

    /// <summary>
    ///     지원되는 프로퍼티 타입인지 확인
    /// </summary>
    private bool IsSupportedPropertyType(SerializedProperty property)
    {
        return property.propertyType == SerializedPropertyType.Float ||
               property.propertyType == SerializedPropertyType.Integer ||
               property.propertyType == SerializedPropertyType.Boolean ||
               property.propertyType == SerializedPropertyType.Vector2 ||
               property.propertyType == SerializedPropertyType.Vector3 ||
               property.propertyType == SerializedPropertyType.Vector4 ||
               property.propertyType == SerializedPropertyType.Color;
    }

    /// <summary>
    ///     프로퍼티 타입에 따른 기본값 반환
    /// </summary>
    private object GetDefaultValueForType(SerializedProperty property)
    {
        switch (property.propertyType)
        {
            case SerializedPropertyType.Float: return property.floatValue;
            case SerializedPropertyType.Integer: return property.intValue;
            case SerializedPropertyType.Boolean: return property.boolValue;
            case SerializedPropertyType.Vector2: return property.vector2Value;
            case SerializedPropertyType.Vector3: return property.vector3Value;
            case SerializedPropertyType.Vector4: return property.vector4Value;
            case SerializedPropertyType.Color: return property.colorValue;
            default: return null;
        }
    }

    /// <summary>
    ///     애니메이션 프레임 데이터 추가
    /// </summary>
    private void AddAnimationFrame()
    {
        if (selectedComponent == null ||
            selectedVariableIndex >= serializableProperties.Length ||
            variableValue == null)
            return;

        var property = serializableProperties[selectedVariableIndex];

        var frameData = new AnimationFrameData
        {
            time = frameTime,
            componentName = selectedComponent.GetType().Name,
            propertyPath = property.name,
            value = variableValue,
            valueType = variableValue.GetType()
        };

        animationFrameDataList.Add(frameData);
    }

    /// <summary>
    ///     애니메이션 클립에 프레임 데이터 적용
    /// </summary>
    private void ApplyToAnimationClip()
    {
        if (selectedClip == null || targetObject == null || animationFrameDataList.Count == 0)
        {
            EditorUtility.DisplayDialog("오류", "애니메이션 클립, 대상 오브젝트, 프레임 데이터가 필요합니다.", "확인");
            return;
        }

        var isReadOnly = AssetDatabase.IsOpenForEdit(AssetDatabase.GetAssetPath(selectedClip)) == false;
        if (isReadOnly)
        {
            EditorUtility.DisplayDialog("오류", "애니메이션 클립이 읽기 전용입니다. 에셋을 편집 가능한 상태로 만들어주세요.", "확인");
            return;
        }

        // 유효한 데이터만 필터링
        CleanupNullFrameData();

        if (animationFrameDataList.Count == 0)
        {
            EditorUtility.DisplayDialog("오류", "적용할 유효한 프레임 데이터가 없습니다.", "확인");
            return;
        }

        Undo.RecordObject(selectedClip, "Add Animation Frames");

        foreach (var frameData in animationFrameDataList)
        {
            var component = targetObject.GetComponent(frameData.componentName);
            if (component == null)
            {
                Debug.LogWarning($"컴포넌트 '{frameData.componentName}'를 찾을 수 없습니다. 해당 프레임 데이터를 건너뜁니다.");
                continue;
            }

            var componentType = component.GetType();

            // 변수 타입에 따라 적절한 커브 생성
            if (frameData.valueType == typeof(float))
                AddFloatCurve(frameData, componentType);
            else if (frameData.valueType == typeof(int))
                AddIntCurve(frameData, componentType);
            else if (frameData.valueType == typeof(bool))
                AddBoolCurve(frameData, componentType);
            else if (frameData.valueType == typeof(Vector2))
                AddVector2Curve(frameData, componentType);
            else if (frameData.valueType == typeof(Vector3))
                AddVector3Curve(frameData, componentType);
            else if (frameData.valueType == typeof(Vector4))
                AddVector4Curve(frameData, componentType);
            else if (frameData.valueType == typeof(Color)) AddColorCurve(frameData, componentType);
        }

        EditorUtility.SetDirty(selectedClip);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        EditorUtility.DisplayDialog("완료", "애니메이션 클립에 프레임 데이터가 적용되었습니다.", "확인");
    }

    /// <summary>
    ///     float 타입 커브 추가
    /// </summary>
    private void AddFloatCurve(AnimationFrameData frameData, Type componentType)
    {
        var value = (float)frameData.value;
        var binding = EditorCurveBinding.FloatCurve("", componentType, frameData.propertyPath);
        var curve = AnimationUtility.GetEditorCurve(selectedClip, binding) ?? new AnimationCurve();

        var keyframe = new Keyframe(frameData.time, value);
        curve.AddKey(keyframe);
        AnimationUtility.SetEditorCurve(selectedClip, binding, curve);
    }

    /// <summary>
    ///     int 타입 커브 추가
    /// </summary>
    private void AddIntCurve(AnimationFrameData frameData, Type componentType)
    {
        var value = (int)frameData.value;
        var binding = EditorCurveBinding.FloatCurve("", componentType, frameData.propertyPath);
        var curve = AnimationUtility.GetEditorCurve(selectedClip, binding) ?? new AnimationCurve();

        var keyframe = new Keyframe(frameData.time, value);
        curve.AddKey(keyframe);
        AnimationUtility.SetEditorCurve(selectedClip, binding, curve);
    }

    /// <summary>
    ///     bool 타입 커브 추가
    /// </summary>
    /// <summary>
    ///     bool 타입 커브 추가 (상수 보간 적용)
    /// </summary>
    private void AddBoolCurve(AnimationFrameData frameData, Type componentType)
    {
        var value = (bool)frameData.value;
        var binding = EditorCurveBinding.FloatCurve("", componentType, frameData.propertyPath);
        var curve = AnimationUtility.GetEditorCurve(selectedClip, binding) ?? new AnimationCurve();

        var keyframe = new Keyframe(frameData.time, value ? 1f : 0f);
    
        // bool 타입은 상수 보간을 사용하여 값이 변하지 않도록 설정
        keyframe.inTangent = float.PositiveInfinity;
        keyframe.outTangent = float.PositiveInfinity;
    
        curve.AddKey(keyframe);
    
        // 커브의 모든 키프레임에 상수 보간 적용
        for (int i = 0; i < curve.keys.Length; i++)
        {
            var keys = curve.keys;
            keys[i].inTangent = float.PositiveInfinity;
            keys[i].outTangent = float.PositiveInfinity;
            curve.keys = keys;
        }
    
        AnimationUtility.SetEditorCurve(selectedClip, binding, curve);
    }

    /// <summary>
    ///     Vector2 타입 커브 추가
    /// </summary>
    private void AddVector2Curve(AnimationFrameData frameData, Type componentType)
    {
        var value = (Vector2)frameData.value;

        // X 컴포넌트
        var bindingX = EditorCurveBinding.FloatCurve("", componentType, frameData.propertyPath + ".x");
        var curveX = AnimationUtility.GetEditorCurve(selectedClip, bindingX) ?? new AnimationCurve();
        curveX.AddKey(new Keyframe(frameData.time, value.x));
        AnimationUtility.SetEditorCurve(selectedClip, bindingX, curveX);

        // Y 컴포넌트
        var bindingY = EditorCurveBinding.FloatCurve("", componentType, frameData.propertyPath + ".y");
        var curveY = AnimationUtility.GetEditorCurve(selectedClip, bindingY) ?? new AnimationCurve();
        curveY.AddKey(new Keyframe(frameData.time, value.y));
        AnimationUtility.SetEditorCurve(selectedClip, bindingY, curveY);
    }

    /// <summary>
    ///     Vector3 타입 커브 추가
    /// </summary>
    private void AddVector3Curve(AnimationFrameData frameData, Type componentType)
    {
        var value = (Vector3)frameData.value;

        // X 컴포넌트
        var bindingX = EditorCurveBinding.FloatCurve("", componentType, frameData.propertyPath + ".x");
        var curveX = AnimationUtility.GetEditorCurve(selectedClip, bindingX) ?? new AnimationCurve();
        curveX.AddKey(new Keyframe(frameData.time, value.x));
        AnimationUtility.SetEditorCurve(selectedClip, bindingX, curveX);

        // Y 컴포넌트
        var bindingY = EditorCurveBinding.FloatCurve("", componentType, frameData.propertyPath + ".y");
        var curveY = AnimationUtility.GetEditorCurve(selectedClip, bindingY) ?? new AnimationCurve();
        curveY.AddKey(new Keyframe(frameData.time, value.y));
        AnimationUtility.SetEditorCurve(selectedClip, bindingY, curveY);

        // Z 컴포넌트
        var bindingZ = EditorCurveBinding.FloatCurve("", componentType, frameData.propertyPath + ".z");
        var curveZ = AnimationUtility.GetEditorCurve(selectedClip, bindingZ) ?? new AnimationCurve();
        curveZ.AddKey(new Keyframe(frameData.time, value.z));
        AnimationUtility.SetEditorCurve(selectedClip, bindingZ, curveZ);
    }

    /// <summary>
    ///     Vector4 타입 커브 추가
    /// </summary>
    private void AddVector4Curve(AnimationFrameData frameData, Type componentType)
    {
        var value = (Vector4)frameData.value;

        // X 컴포넌트
        var bindingX = EditorCurveBinding.FloatCurve("", componentType, frameData.propertyPath + ".x");
        var curveX = AnimationUtility.GetEditorCurve(selectedClip, bindingX) ?? new AnimationCurve();
        curveX.AddKey(new Keyframe(frameData.time, value.x));
        AnimationUtility.SetEditorCurve(selectedClip, bindingX, curveX);

        // Y 컴포넌트
        var bindingY = EditorCurveBinding.FloatCurve("", componentType, frameData.propertyPath + ".y");
        var curveY = AnimationUtility.GetEditorCurve(selectedClip, bindingY) ?? new AnimationCurve();
        curveY.AddKey(new Keyframe(frameData.time, value.y));
        AnimationUtility.SetEditorCurve(selectedClip, bindingY, curveY);

        // Z 컴포넌트
        var bindingZ = EditorCurveBinding.FloatCurve("", componentType, frameData.propertyPath + ".z");
        var curveZ = AnimationUtility.GetEditorCurve(selectedClip, bindingZ) ?? new AnimationCurve();
        curveZ.AddKey(new Keyframe(frameData.time, value.z));
        AnimationUtility.SetEditorCurve(selectedClip, bindingZ, curveZ);

        // W 컴포넌트
        var bindingW = EditorCurveBinding.FloatCurve("", componentType, frameData.propertyPath + ".w");
        var curveW = AnimationUtility.GetEditorCurve(selectedClip, bindingW) ?? new AnimationCurve();
        curveW.AddKey(new Keyframe(frameData.time, value.w));
        AnimationUtility.SetEditorCurve(selectedClip, bindingW, curveW);
    }

    /// <summary>
    ///     Color 타입 커브 추가
    /// </summary>
    private void AddColorCurve(AnimationFrameData frameData, Type componentType)
    {
        var value = (Color)frameData.value;

        // R 컴포넌트
        var bindingR = EditorCurveBinding.FloatCurve("", componentType, frameData.propertyPath + ".r");
        var curveR = AnimationUtility.GetEditorCurve(selectedClip, bindingR) ?? new AnimationCurve();
        curveR.AddKey(new Keyframe(frameData.time, value.r));
        AnimationUtility.SetEditorCurve(selectedClip, bindingR, curveR);

        // G 컴포넌트
        var bindingG = EditorCurveBinding.FloatCurve("", componentType, frameData.propertyPath + ".g");
        var curveG = AnimationUtility.GetEditorCurve(selectedClip, bindingG) ?? new AnimationCurve();
        curveG.AddKey(new Keyframe(frameData.time, value.g));
        AnimationUtility.SetEditorCurve(selectedClip, bindingG, curveG);

        // B 컴포넌트
        var bindingB = EditorCurveBinding.FloatCurve("", componentType, frameData.propertyPath + ".b");
        var curveB = AnimationUtility.GetEditorCurve(selectedClip, bindingB) ?? new AnimationCurve();
        curveB.AddKey(new Keyframe(frameData.time, value.b));
        AnimationUtility.SetEditorCurve(selectedClip, bindingB, curveB);

        // A 컴포넌트
        var bindingA = EditorCurveBinding.FloatCurve("", componentType, frameData.propertyPath + ".a");
        var curveA = AnimationUtility.GetEditorCurve(selectedClip, bindingA) ?? new AnimationCurve();
        curveA.AddKey(new Keyframe(frameData.time, value.a));
        curveA.AddKey(new Keyframe(frameData.time, value.a));
        AnimationUtility.SetEditorCurve(selectedClip, bindingA, curveA);
    }

    /// <summary>
    ///     애니메이션 프레임 데이터를 저장하는 클래스
    /// </summary>
    [Serializable]
    private class AnimationFrameData
    {
        public float time;
        public string componentName;
        public string propertyPath;
        public object value;
        public Type valueType;
    }
}