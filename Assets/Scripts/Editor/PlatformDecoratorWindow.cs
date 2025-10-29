#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System.Linq;

public class PlatformDecoratorWindow : EditorWindow
{
    [SerializeField] private PlatformPropSet propSet;

    // UI 상태
    private bool autoUpdate         = true;
    private bool decorateNow        = true;

    private PlatformDecorator.RowMode rowMode = PlatformDecorator.RowMode.DoubleFrontAndBack;
    private float rowGapZ = 0.5f;

    private float startOffsetX = 0f;
    private float spacingX     = 1f;
    private float maxLengthX   = -1f;
    private float edgePadX     = 0f;
    private float seamPadX     = 0f;

    private float yOffsetOverride     = 0f;
    private float baseZOffsetOverride = 0f;

    private bool autoDetectEdges = false;
    private PlatformDecorator.EdgeSpawnMode edgeMode = PlatformDecorator.EdgeSpawnMode.Both;
    private float edgeXSnapTolerance = 0.06f;
    private float edgeMinDropY       = 0.15f;
    private bool debugAutoEdges      = false;
    private bool showAutoEdgeGizmos  = false;

    private bool lockRandomSeed = false;
    private int  randomSeed     = 0;

    // 레이어 관련 UI
    private bool   addAsNewLayer       = false;
    private string layerTag            = "";   // 비워두면 자동 생성
    private bool   spawnVerticalSeams  = true; // 이 레이어에서 seam 생성?

    private Vector2 scrollPos;

    [MenuItem("TA/Tools/Platform Decorator")]
    public static void ShowWindow()
    {
        var win = GetWindow<PlatformDecoratorWindow>("Platform Decorator");
        win.minSize = new Vector2(340, 520);
    }

    private void OnEnable()
    {
        if (propSet != null) LoadDefaultsFromSO();
    }

    private void OnGUI()
    {
        // 상단: PropSet & SO 버튼
        EditorGUILayout.LabelField("Prop Set", EditorStyles.boldLabel);
        propSet = (PlatformPropSet)EditorGUILayout.ObjectField("Prop Set", propSet, typeof(PlatformPropSet), false);

        EditorGUILayout.BeginHorizontal();
        GUI.enabled = (propSet != null);
        if (GUILayout.Button("기본값으로 되돌리기 (SO → UI & 적용)"))
        {
            LoadDefaultsFromSO();
            DecorateSelection();
        }
        if (GUILayout.Button("현재 값을 SO에 저장"))
        {
            SaveDefaultsToSO();
        }
        GUI.enabled = true;
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.Space();

        scrollPos = EditorGUILayout.BeginScrollView(scrollPos);

        // Core
        EditorGUILayout.LabelField("Core", EditorStyles.boldLabel);
        autoUpdate  = EditorGUILayout.Toggle("Auto Update", autoUpdate);
        decorateNow = EditorGUILayout.Toggle("Decorate This Platform", decorateNow);

        EditorGUILayout.Space();

        // Row / Layout
        EditorGUILayout.LabelField("Row / Layout", EditorStyles.boldLabel);
        rowMode = (PlatformDecorator.RowMode)EditorGUILayout.EnumPopup("Row Mode", rowMode);
        rowGapZ = EditorGUILayout.FloatField(new GUIContent("Row Gap Z", "frontZ = centerZ - rowGapZ, backZ = centerZ + rowGapZ"), rowGapZ);

        startOffsetX = EditorGUILayout.FloatField(new GUIContent("Start Offset X", "왼쪽에서 얼마나 띄우고 시작할지"), startOffsetX);
        spacingX     = EditorGUILayout.FloatField(new GUIContent("Spacing X", "원하는 기본 간격(폭)"), spacingX);
        maxLengthX   = EditorGUILayout.FloatField(new GUIContent("Max Length X", "-1 = collider width"), maxLengthX);
        edgePadX     = EditorGUILayout.FloatField(new GUIContent("Edge Pad X", "행 전체 좌우 연장"), edgePadX);
        seamPadX     = EditorGUILayout.FloatField(new GUIContent("Seam Pad X", "vertical seam(\"|\")만 별도 이동"), seamPadX);

        EditorGUILayout.Space();

        // Offsets
        EditorGUILayout.LabelField("Offsets", EditorStyles.boldLabel);
        yOffsetOverride     = EditorGUILayout.FloatField(new GUIContent("Y Offset Override", "경사면 법선 방향 높이"), yOffsetOverride);
        baseZOffsetOverride = EditorGUILayout.FloatField(new GUIContent("Base Z Offset Override", "기준 Z 오프셋"), baseZOffsetOverride);

        EditorGUILayout.Space();

        // Edge Detect
        EditorGUILayout.LabelField("Edge Detect", EditorStyles.boldLabel);
        autoDetectEdges = EditorGUILayout.Toggle("Auto Detect Edges", autoDetectEdges);
        edgeMode = (PlatformDecorator.EdgeSpawnMode)EditorGUILayout.EnumPopup(new GUIContent("Manual Edge Mode", "Auto Detect 꺼짐일 때"), edgeMode);
        edgeXSnapTolerance = EditorGUILayout.FloatField(new GUIContent("Edge X Snap Tol", "X축 인접 허용 오차"), edgeXSnapTolerance);
        edgeMinDropY       = EditorGUILayout.FloatField(new GUIContent("Edge Min Drop Y", "이웃이 이만큼 낮아야 OPEN"), edgeMinDropY);
        debugAutoEdges     = EditorGUILayout.Toggle("Debug Auto Edges", debugAutoEdges);
        showAutoEdgeGizmos = EditorGUILayout.Toggle("Show Edge Gizmos", showAutoEdgeGizmos);

        EditorGUILayout.Space();

        // Random
        EditorGUILayout.LabelField("Random", EditorStyles.boldLabel);
        lockRandomSeed = EditorGUILayout.Toggle("Lock Random Seed", lockRandomSeed);
        randomSeed     = EditorGUILayout.IntField("Random Seed", randomSeed);

        EditorGUILayout.Space();

        // Layering
        EditorGUILayout.LabelField("Layering", EditorStyles.boldLabel);
        addAsNewLayer      = EditorGUILayout.Toggle(new GUIContent("Add as New Layer", "체크하면 항상 새 컴포넌트를 추가"), addAsNewLayer);
        layerTag           = EditorGUILayout.TextField(new GUIContent("Layer Tag", "루트 이름 suffix. 비우면 자동 생성"), layerTag);
        spawnVerticalSeams = EditorGUILayout.Toggle(new GUIContent("Spawn Vertical Seams", "이 레이어에서 '|' 생성 여부"), spawnVerticalSeams);

        EditorGUILayout.Space();

        if (GUILayout.Button("Decorate Selection"))  DecorateSelection();
        if (GUILayout.Button("Clear Generated On Selection")) ClearSelection();

        EditorGUILayout.EndScrollView();
    }

    // SO -> UI
    private void LoadDefaultsFromSO()
    {
        if (!propSet) return;
        autoUpdate         = propSet.defaultAutoUpdate;
        decorateNow        = propSet.defaultDecorateNow;
        rowMode            = propSet.defaultRowMode;
        rowGapZ            = propSet.defaultRowGapZ;
        startOffsetX       = propSet.defaultStartOffsetX;
        spacingX           = propSet.defaultSpacingX;
        maxLengthX         = propSet.defaultMaxLengthX;
        edgePadX           = propSet.defaultEdgePadX;
        seamPadX           = propSet.defaultSeamPadX;
        yOffsetOverride     = propSet.defaultYOffset;
        baseZOffsetOverride = propSet.defaultZOffset;
        autoDetectEdges     = propSet.defaultAutoDetectEdges;
        edgeMode            = propSet.defaultEdgeMode;
        edgeXSnapTolerance  = propSet.defaultEdgeXSnapTolerance;
        edgeMinDropY        = propSet.defaultEdgeMinDropY;
        debugAutoEdges      = propSet.defaultDebugAutoEdges;
        showAutoEdgeGizmos  = propSet.defaultShowAutoEdgeGizmos;
        lockRandomSeed      = propSet.defaultLockRandomSeed;
        randomSeed          = propSet.defaultRandomSeed;
        // 레이어 UI 요소는 SO 기본값과 무관(행동 옵션이므로) → 그대로 유지
    }

    // UI -> SO
    private void SaveDefaultsToSO()
    {
        if (!propSet) return;
        Undo.RecordObject(propSet, "Save PlatformPropSet Defaults");

        propSet.defaultAutoUpdate         = autoUpdate;
        propSet.defaultDecorateNow        = decorateNow;
        propSet.defaultRowMode            = rowMode;
        propSet.defaultRowGapZ            = rowGapZ;
        propSet.defaultStartOffsetX       = startOffsetX;
        propSet.defaultSpacingX           = spacingX;
        propSet.defaultMaxLengthX         = maxLengthX;
        propSet.defaultEdgePadX           = edgePadX;
        propSet.defaultSeamPadX           = seamPadX;
        propSet.defaultYOffset            = yOffsetOverride;
        propSet.defaultZOffset            = baseZOffsetOverride;
        propSet.defaultAutoDetectEdges    = autoDetectEdges;
        propSet.defaultEdgeMode           = edgeMode;
        propSet.defaultEdgeXSnapTolerance = edgeXSnapTolerance;
        propSet.defaultEdgeMinDropY       = edgeMinDropY;
        propSet.defaultDebugAutoEdges     = debugAutoEdges;
        propSet.defaultShowAutoEdgeGizmos = showAutoEdgeGizmos;
        propSet.defaultLockRandomSeed     = lockRandomSeed;
        propSet.defaultRandomSeed         = randomSeed;

        EditorUtility.SetDirty(propSet);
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
            if (!go.GetComponent<BoxCollider>()) continue;

            PlatformDecorator deco = null;
            if (addAsNewLayer)
            {
                deco = Undo.AddComponent<PlatformDecorator>(go);
                // 자동 태그: 비어 있으면 L<index>
                if (string.IsNullOrEmpty(layerTag))
                {
                    int idx = go.GetComponents<PlatformDecorator>().Length; // 방금 추가 포함
                    layerTag = $"L{idx}";
                }
            }
            else
            {
                // 기존 있으면 첫 번째 사용, 없으면 추가
                deco = go.GetComponent<PlatformDecorator>() ?? Undo.AddComponent<PlatformDecorator>(go);
                // 태그 비어있고 기존 컴포넌트라면 건드리지 않음(해당 컴포넌트의 기존 tag 유지)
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
                edgePadX,
                seamPadX,
                yOffsetOverride,
                baseZOffsetOverride,
                rowGapZ,
                edgeXSnapTolerance,
                edgeMinDropY,
                debugAutoEdges,
                showAutoEdgeGizmos,
                lockRandomSeed,
                randomSeed,
                layerTag,            // ★ 레이어 태그 전달
                spawnVerticalSeams   // ★ seam 생성 여부 전달
            );
        }
    }

    private void ClearSelection()
    {
        foreach (GameObject go in Selection.gameObjects)
        {
            foreach (var deco in go.GetComponents<PlatformDecorator>())
            {
                Undo.RecordObject(deco, "Clear PlatformDecorator Generated");
                deco.ClearGenerated();
            }
        }
    }
}
#endif
