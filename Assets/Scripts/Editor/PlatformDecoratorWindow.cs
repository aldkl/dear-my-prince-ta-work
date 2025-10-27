#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public class PlatformDecoratorWindow : EditorWindow
{
    private PlatformPropSet propSet;

    // 기본 옵션
    private bool autoUpdate = true;
    private bool decorateNow = true;

    // 엣지(캡) 옵션
    private PlatformDecorator.EdgeSpawnMode edgeMode =
        PlatformDecorator.EdgeSpawnMode.Both;

    private bool autoDetectEdges = false; // 수동 제어 우선

    // 줄(앞/뒤) 옵션
    private PlatformDecorator.RowMode rowMode =
        PlatformDecorator.RowMode.DoubleFrontAndBack;

    // 레이아웃 파라미터
    private float startOffsetX = 0f;
    private float spacingX     = 1f;
    private float maxLengthX   = -1f;

    // 높이/깊이 파라미터
    private float yOffsetOverride     = 0f;
    private float baseZOffsetOverride = 0f;
    private float rowHalfGapZ         = 0.25f;

    [MenuItem("TA/Tools/Platform Decorator Batch")]
    public static void Open()
    {
        GetWindow<PlatformDecoratorWindow>("Platform Decorator");
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("Prop Settings", EditorStyles.boldLabel);
        propSet = (PlatformPropSet)EditorGUILayout.ObjectField("Prop Set", propSet, typeof(PlatformPropSet), false);

        EditorGUILayout.Space();

        EditorGUILayout.LabelField("General Options", EditorStyles.boldLabel);
        autoUpdate   = EditorGUILayout.Toggle("Auto Update", autoUpdate);
        decorateNow  = EditorGUILayout.Toggle("Decorate This Platform", decorateNow);

        EditorGUILayout.Space();

        EditorGUILayout.LabelField("Edge Caps", EditorStyles.boldLabel);
        edgeMode = (PlatformDecorator.EdgeSpawnMode)EditorGUILayout.EnumPopup("Edge Mode", edgeMode);
        autoDetectEdges = EditorGUILayout.Toggle(
            new GUIContent("Auto Detect Edges", "양 옆 박스와 높이를 비교해서 캡을 자동으로 뺄지/넣을지 추정"),
            autoDetectEdges
        );

        EditorGUILayout.Space();

        EditorGUILayout.LabelField("Row Layout (Front / Back)", EditorStyles.boldLabel);
        rowMode = (PlatformDecorator.RowMode)EditorGUILayout.EnumPopup("Row Mode", rowMode);
        EditorGUILayout.HelpBox(
            "SingleFront = 앞줄만 (캡 있음)\nSingleBack = 뒷줄만 (캡 있음)\nDoubleFrontAndBack = 앞줄+뒷줄, 캡은 앞줄만",
            MessageType.None
        );

        rowHalfGapZ = EditorGUILayout.FloatField(
            new GUIContent("Row Half Gap Z", "앞/뒤 줄이 얼마나 벌어질지 절반값. 앞은 +, 뒤는 -."),
            rowHalfGapZ
        );

        EditorGUILayout.Space();

        EditorGUILayout.LabelField("Horizontal Layout", EditorStyles.boldLabel);
        startOffsetX = EditorGUILayout.FloatField(new GUIContent("Start Offset X", "왼쪽에서 얼마나 띄우고 시작할지"), startOffsetX);
        spacingX     = EditorGUILayout.FloatField(new GUIContent("Desired Spacing X", "원하는 기본 간격(폭). 실제 배치 시 우측에 빈칸 없도록 약간 보정됨"), spacingX);
        maxLengthX   = EditorGUILayout.FloatField(new GUIContent("Max Length X", "-1이면 박스 전체 폭 사용"), maxLengthX);

        EditorGUILayout.Space();

        EditorGUILayout.LabelField("Vertical / Depth Offsets", EditorStyles.boldLabel);
        yOffsetOverride     = EditorGUILayout.FloatField(new GUIContent("Y Offset Override", "장식이 바닥 위로 얼마나 뜰지"), yOffsetOverride);
        baseZOffsetOverride = EditorGUILayout.FloatField(new GUIContent("Base Z Offset", "기준 Z 오프셋"), baseZOffsetOverride);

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
                rowMode,
                startOffsetX,
                spacingX,
                maxLengthX,
                yOffsetOverride,
                baseZOffsetOverride,
                rowHalfGapZ
            );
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
        }
    }
}
#endif
