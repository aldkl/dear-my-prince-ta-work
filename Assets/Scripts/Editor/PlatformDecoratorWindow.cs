#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public class PlatformDecoratorWindow : EditorWindow
{
    private PlatformPropSet propSet;

    // 공통 옵션
    private bool autoUpdate = true;
    private bool decorateNow = true;

    // 엣지 스폰 관련
    private PlatformDecorator.EdgeSpawnMode edgeMode =
        PlatformDecorator.EdgeSpawnMode.Both;
    private bool autoDetectEdges = true; // 기본값은 자동 켠 상태로 해보자

    // 레이아웃 파라미터
    private float startOffsetX = 0f;
    private float spacingX = 1f;
    private float maxLengthX = -1f;

    // 오프셋 오버라이드
    private float yOffsetOverride = 0f;
    private float zOffsetOverride = 0f;

    [MenuItem("Tools/Platform Decorator Batch")]
    public static void Open()
    {
        GetWindow<PlatformDecoratorWindow>("Platform Decorator");
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("Prop Settings", EditorStyles.boldLabel);
        propSet = (PlatformPropSet)EditorGUILayout.ObjectField("Prop Set", propSet, typeof(PlatformPropSet), false);

        EditorGUILayout.Space();

        EditorGUILayout.LabelField("Options", EditorStyles.boldLabel);
        autoUpdate = EditorGUILayout.Toggle("Auto Update", autoUpdate);
        decorateNow = EditorGUILayout.Toggle("Decorate This Platform", decorateNow);

        EditorGUILayout.Space();

        EditorGUILayout.LabelField("Edge Spawn", EditorStyles.boldLabel);
        edgeMode = (PlatformDecorator.EdgeSpawnMode)EditorGUILayout.EnumPopup("Edge Mode", edgeMode);
        autoDetectEdges = EditorGUILayout.Toggle(new GUIContent("Auto Detect Edges", "양옆 박스를 보고 왼/오 캡 자동 판단"), autoDetectEdges);

        EditorGUILayout.Space();

        EditorGUILayout.LabelField("Layout (Per Platform)", EditorStyles.boldLabel);
        startOffsetX = EditorGUILayout.FloatField(new GUIContent("Start Offset X", "왼쪽에서 얼마나 띄우고 시작할지"), startOffsetX);
        spacingX     = EditorGUILayout.FloatField(new GUIContent("Spacing X", "타일 간격 / 타일 폭"), spacingX);
        maxLengthX   = EditorGUILayout.FloatField(new GUIContent("Max Length X", "-1이면 콜라이더 폭 전부"), maxLengthX);

        EditorGUILayout.Space();

        EditorGUILayout.LabelField("Offset Override", EditorStyles.boldLabel);
        yOffsetOverride = EditorGUILayout.FloatField("Y Offset", yOffsetOverride);
        zOffsetOverride = EditorGUILayout.FloatField("Z Offset", zOffsetOverride);

        EditorGUILayout.Space();
        if (GUILayout.Button("Decorate Selection"))
        {
            DecorateSelection();
        }

        if (GUILayout.Button("Clear Generated On Selection"))
        {
            ClearSelection();
        }
    }

    private void DecorateSelection()
    {
        if (!propSet)
        {
            Debug.LogWarning("[PlatformDecoratorWindow] PropSet이 지정 안 됨.");
            return;
        }

        foreach (GameObject go in Selection.gameObjects)
        {
            var collider = go.GetComponent<BoxCollider>();
            if (!collider) continue;

            var deco = go.GetComponent<PlatformDecorator>();
            if (!deco)
            {
                deco = Undo.AddComponent<PlatformDecorator>(go);
            }

            Undo.RecordObject(deco, "Configure PlatformDecorator");

            deco.ConfigureFromWindow(
                propSet,
                autoUpdate,
                decorateNow,
                edgeMode,
                autoDetectEdges,
                startOffsetX,
                spacingX,
                maxLengthX,
                yOffsetOverride,
                zOffsetOverride
            );

            EditorUtility.SetDirty(deco);
        }
    }

    private void ClearSelection()
    {
        foreach (GameObject go in Selection.gameObjects)
        {
            var deco = go.GetComponent<PlatformDecorator>();
            if (!deco) continue;

            Undo.RecordObject(deco, "Clear PlatformDecorator Generated");
            deco.ClearGenerated();
            EditorUtility.SetDirty(deco);
        }
    }
}
#endif
