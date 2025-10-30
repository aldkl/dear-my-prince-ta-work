#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System.Linq;
using System;

public class PlatformDecoratorWindow : EditorWindow
{
    [SerializeField] private PlatformPropSet propSet;

    // UI 상태
    private bool autoUpdate = true;
    private bool decorateNow = true;

    private PlatformDecorator.RowMode rowMode = PlatformDecorator.RowMode.DoubleFrontAndBack;
    private float rowGapZ = 0.5f;

    private float startOffsetX = 0f;
    private float spacingX = 1f;
    private float maxLengthX = -1f;
    private float edgePadX = 0f;
    private float seamPadX = 0f;
    private PlatformDecorator.MiddleYFlipTarget middleYFlipTarget =
        PlatformDecorator.MiddleYFlipTarget.None;
    private PlatformDecorator.VerticalSeamYFlipTarget verticalSeamYFlipTarget =
        PlatformDecorator.VerticalSeamYFlipTarget.None;
    private float yOffsetOverride = 0f;
    private float baseZOffsetOverride = 0f;

    private bool autoDetectEdges = false;
    private PlatformDecorator.EdgeSpawnMode edgeMode = PlatformDecorator.EdgeSpawnMode.Both;
    private float edgeXSnapTolerance = 0.06f;
    private float edgeMinDropY = 0.15f;
    private bool debugAutoEdges = false;
    private bool showAutoEdgeGizmos = false;

    private bool lockRandomSeed = false;
    private int randomSeed = 0;

    // 레이어 관련 UI
    private bool addAsNewLayer = false;
    private string layerTag = ""; // 비워두면 자동 생성됨
    private bool spawnVerticalSeams = true; // 이 레이어에서 seam 생성?
    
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
        // 상단: PropSet & SO 버튼들
        EditorGUILayout.LabelField("Prop Set", EditorStyles.boldLabel);
        propSet = (PlatformPropSet)EditorGUILayout.ObjectField("Prop Set", propSet, typeof(PlatformPropSet), false);

        EditorGUILayout.BeginHorizontal();
        GUI.enabled = (propSet != null);
        if (GUILayout.Button("기본값으로 되돌리기 (SO → UI 적용)"))
        {
            LoadDefaultsFromSO();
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
        autoUpdate = EditorGUILayout.Toggle("Auto Update", autoUpdate);
        decorateNow = EditorGUILayout.Toggle("Decorate This Platform", decorateNow);

        EditorGUILayout.Space();
        
        middleYFlipTarget = (PlatformDecorator.MiddleYFlipTarget)
            EditorGUILayout.EnumPopup(new GUIContent("Middle Y Flip (Front/Back)"),
                middleYFlipTarget);
        verticalSeamYFlipTarget = (PlatformDecorator.VerticalSeamYFlipTarget)
            EditorGUILayout.EnumPopup(new GUIContent("Vertical Seam Y Flip (Left/Right)"),
                verticalSeamYFlipTarget);
        // Row / Layout
        EditorGUILayout.LabelField("Row / Layout", EditorStyles.boldLabel);
        rowMode = (PlatformDecorator.RowMode)EditorGUILayout.EnumPopup("Row Mode", rowMode);
        rowGapZ = EditorGUILayout.FloatField(
            new GUIContent("Row Gap Z", "frontZ = centerZ - rowGapZ, backZ = centerZ + rowGapZ"),
            rowGapZ
        );

        startOffsetX = EditorGUILayout.FloatField(
            new GUIContent("Start Offset X", "왼쪽에서 얼마나 띄우고 시작할지"),
            startOffsetX
        );
        spacingX = EditorGUILayout.FloatField(
            new GUIContent("Spacing X", "원하는 기본 간격(폭)"),
            spacingX
        );
        maxLengthX = EditorGUILayout.FloatField(
            new GUIContent("Max Length X", "-1 = collider width"),
            maxLengthX
        );
        edgePadX = EditorGUILayout.FloatField(
            new GUIContent("Edge Pad X", "행 전체 좌우 연장"),
            edgePadX
        );
        seamPadX = EditorGUILayout.FloatField(
            new GUIContent("Seam Pad X", "vertical seam(\"|\")만 별도 이동"),
            seamPadX
        );

        EditorGUILayout.Space();

        // Offsets
        EditorGUILayout.LabelField("Offsets", EditorStyles.boldLabel);
        yOffsetOverride = EditorGUILayout.FloatField(
            new GUIContent("Y Offset Override", "경사면 법선 방향 높이"),
            yOffsetOverride
        );
        baseZOffsetOverride = EditorGUILayout.FloatField(
            new GUIContent("Base Z Offset Override", "기준 Z 오프셋"),
            baseZOffsetOverride
        );

        EditorGUILayout.Space();

        // Edge Detect
        EditorGUILayout.LabelField("Edge Detect", EditorStyles.boldLabel);
        autoDetectEdges = EditorGUILayout.Toggle("Auto Detect Edges", autoDetectEdges);
        edgeMode = (PlatformDecorator.EdgeSpawnMode)EditorGUILayout.EnumPopup(
            new GUIContent("Manual Edge Mode", "Auto Detect 꺼짐일 때"),
            edgeMode
        );
        edgeXSnapTolerance = EditorGUILayout.FloatField(
            new GUIContent("Edge X Snap Tol", "X축 인접 허용 오차"),
            edgeXSnapTolerance
        );
        edgeMinDropY = EditorGUILayout.FloatField(
            new GUIContent("Edge Min Drop Y", "이웃이 이만큼 낮아야 OPEN"),
            edgeMinDropY
        );
        debugAutoEdges = EditorGUILayout.Toggle("Debug Auto Edges", debugAutoEdges);
        showAutoEdgeGizmos = EditorGUILayout.Toggle("Show Edge Gizmos", showAutoEdgeGizmos);

        EditorGUILayout.Space();

        // Random
        EditorGUILayout.LabelField("Random", EditorStyles.boldLabel);
        lockRandomSeed = EditorGUILayout.Toggle("Lock Random Seed", lockRandomSeed);
        randomSeed = EditorGUILayout.IntField("Random Seed", randomSeed);

        EditorGUILayout.Space();

        // Layering
        EditorGUILayout.LabelField("Layering", EditorStyles.boldLabel);
        addAsNewLayer = EditorGUILayout.Toggle(
            new GUIContent("Add as New Layer", "체크하면 새 레이어(컴포넌트)를 만듦"),
            addAsNewLayer
        );
        layerTag = EditorGUILayout.TextField(
            new GUIContent("Layer Tag", "루트 이름 suffix. 비우면 자동 생성 (L1, L2 ...)"),
            layerTag
        );
        spawnVerticalSeams = EditorGUILayout.Toggle(
            new GUIContent("Spawn Vertical Seams", "이 레이어에서 '|' 생성할지"),
            spawnVerticalSeams
        );

        EditorGUILayout.Space();

        if (GUILayout.Button("Decorate Selection"))
        {
            DecorateSelection();
        }

        if (GUILayout.Button("Clear Generated On Selection"))
        {
            ClearSelection();
        }
        if (GUILayout.Button(new GUIContent("Clear ALL (Selected)",
                    "선택한 오브젝트와 자식들에서 PlatformDecorator와 모든 __DECOR_GENERATED__* 오브젝트를 삭제"),
                GUILayout.Height(26)))
        {
            ClearSelectionAll();
        }

        EditorGUILayout.EndScrollView();
    }

    // SO -> UI
    private void LoadDefaultsFromSO()
    {
        if (!propSet) return;

        autoUpdate = propSet.defaultAutoUpdate;
        decorateNow = propSet.defaultDecorateNow;

        rowMode = propSet.defaultRowMode;
        rowGapZ = propSet.defaultRowGapZ;

        startOffsetX = propSet.defaultStartOffsetX;
        spacingX = propSet.defaultSpacingX;
        maxLengthX = propSet.defaultMaxLengthX;
        edgePadX = propSet.defaultEdgePadX;
        seamPadX = propSet.defaultSeamPadX;

        yOffsetOverride = propSet.defaultYOffset;
        baseZOffsetOverride = propSet.defaultZOffset;

        autoDetectEdges = propSet.defaultAutoDetectEdges;
        edgeMode = propSet.defaultEdgeMode;
        edgeXSnapTolerance = propSet.defaultEdgeXSnapTolerance;
        edgeMinDropY = propSet.defaultEdgeMinDropY;
        debugAutoEdges = propSet.defaultDebugAutoEdges;
        showAutoEdgeGizmos = propSet.defaultShowAutoEdgeGizmos;

        lockRandomSeed = propSet.defaultLockRandomSeed;
        randomSeed = propSet.defaultRandomSeed;
        
        middleYFlipTarget      = propSet.defaultMiddleYFlipTarget;
        verticalSeamYFlipTarget = propSet.defaultVerticalSeamYFlipTarget;

        // layerTag / spawnVerticalSeams / addAsNewLayer 는 SO에 저장 안 함
    }

    // UI -> SO
    private void SaveDefaultsToSO()
    {
        if (!propSet) return;
        Undo.RecordObject(propSet, "Save PlatformPropSet Defaults");

        propSet.defaultAutoUpdate = autoUpdate;
        propSet.defaultDecorateNow = decorateNow;

        propSet.defaultRowMode = rowMode;
        propSet.defaultRowGapZ = rowGapZ;

        propSet.defaultStartOffsetX = startOffsetX;
        propSet.defaultSpacingX = spacingX;
        propSet.defaultMaxLengthX = maxLengthX;
        propSet.defaultEdgePadX = edgePadX;
        propSet.defaultSeamPadX = seamPadX;

        propSet.defaultYOffset = yOffsetOverride;
        propSet.defaultZOffset = baseZOffsetOverride;

        propSet.defaultAutoDetectEdges = autoDetectEdges;
        propSet.defaultEdgeMode = edgeMode;
        propSet.defaultEdgeXSnapTolerance = edgeXSnapTolerance;
        propSet.defaultEdgeMinDropY = edgeMinDropY;
        propSet.defaultDebugAutoEdges = debugAutoEdges;
        propSet.defaultShowAutoEdgeGizmos = showAutoEdgeGizmos;

        propSet.defaultLockRandomSeed = lockRandomSeed;
        propSet.defaultRandomSeed = randomSeed;

        propSet.defaultMiddleYFlipTarget       = middleYFlipTarget;
        propSet.defaultVerticalSeamYFlipTarget = verticalSeamYFlipTarget;
        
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
            // 이 오브젝트는 PlatformDecorator를 쓸 자격이 있는가? (BoxCollider 필수)
            if (!go.GetComponent<BoxCollider>())
                continue;

            // 이미 붙어있는 모든 레이어
            var allDecorators = go.GetComponents<PlatformDecorator>();

            // ===== 최종적으로 쓸 tag를 먼저 결정 =====
            // addAsNewLayer == true 인 경우:
            //   - 비어있으면 자동으로 L1, L2, L3 ... 중 안 쓰인 거 찾아서 finalTag 부여
            //   - 이미 그 태그를 가진 레이어가 있으면 그 레이어 재사용 (중복 추가 금지)
            // addAsNewLayer == false 인 경우:
            //   - layerTag 비어있지 않다면 그 태그를 가진 레이어를 우선적으로 찾는다
            //   - layerTag 비어있다면 그냥 첫 번째 레이어를 대상으로 하고,
            //     그 첫 번째 레이어의 기존 tag를 그대로 finalTag로 쓴다 (기존 방식 fallback)
            //
            // 결과적으로 finalTag는 이 호출에서 우리가 적용하려는 "타겟 레이어 이름"이 된다.

            string finalTag = layerTag;

            PlatformDecorator decoToUse = null;

            if (addAsNewLayer)
            {
                // (A) 새 레이어 모드

                // 1) finalTag가 비어있으면 자동 태그 생성: L1, L2, L3, ...
                if (string.IsNullOrEmpty(finalTag))
                {
                    int autoIndex = 1;
                    while (true)
                    {
                        string candidate = "L" + autoIndex;
                        bool used = allDecorators.Any(d => d != null && d.LayerTag == candidate);
                        if (!used)
                        {
                            finalTag = candidate;
                            break;
                        }

                        autoIndex++;
                    }
                }

                // 2) 이미 같은 태그 가진 레이어 있는지 찾는다
                decoToUse = allDecorators.FirstOrDefault(d => d.LayerTag == finalTag);

                // 3) 없으면 새로 추가
                if (decoToUse == null)
                {
                    decoToUse = Undo.AddComponent<PlatformDecorator>(go);
                }

                // 이제 decoToUse + finalTag 확정
            }
            else
            {
                // (B) 기존 레이어 업데이트 모드

                if (!string.IsNullOrEmpty(finalTag))
                {
                    // 사용자가 Layer Tag를 지정한 경우:
                    // 그 태그와 같은 레이어를 먼저 찾는다
                    decoToUse = allDecorators.FirstOrDefault(d => d.LayerTag == finalTag);

                    if (decoToUse == null)
                    {
                        // 그런 태그가 아직 없으면:
                        //  - 아무 레이어도 없으면 새로 하나 만든다
                        //  - 이미 뭔가 있다면 첫 번째 걸 재사용하되, 그걸 이 태그(finalTag)로 갱신한다
                        if (allDecorators.Length == 0)
                        {
                            decoToUse = Undo.AddComponent<PlatformDecorator>(go);
                        }
                        else
                        {
                            decoToUse = allDecorators[0];
                        }
                    }
                }
                else
                {
                    // 사용자가 Layer Tag 비웠음:
                    // 그냥 첫 번째 레이어를 기본 대상으로 삼거나(없으면 새로 만들고),
                    // 그 첫 번째의 기존 tag를 그대로 finalTag로 사용해준다.
                    decoToUse = allDecorators.FirstOrDefault();
                    if (decoToUse == null)
                    {
                        decoToUse = Undo.AddComponent<PlatformDecorator>(go);
                    }

                    // finalTag가 비어있으면 현재 decoToUse의 기존 tag를 따라감
                    if (string.IsNullOrEmpty(finalTag))
                    {
                        finalTag = decoToUse.LayerTag;
                    }
                }

                // 여기까지 오면 decoToUse는 null이면 안 됨. 그래도 혹시 몰라서 보강
                if (decoToUse == null)
                {
                    decoToUse = Undo.AddComponent<PlatformDecorator>(go);
                }

                // 만약 사용자가 layerTag를 지정했고, 그 태그로 맞출 의도가 있었다면
                // 위 분기에서 first를 재사용했을 수 있다.
                // 이 경우 finalTag는 우리가 의도한 값(사용자가 준 layerTag)이 이미 채워져 있음.
                // 별도 수정은 ConfigureFromWindow 쪽에서 해줄 거라 여기선 추가 작업 필요 없음.
            }

            // --------- 여기서 decoToUse, finalTag 확정 완료 ---------

            Undo.RecordObject(decoToUse, "Configure PlatformDecorator");

            decoToUse.ConfigureFromWindow(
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
                finalTag, 
                spawnVerticalSeams,
                middleYFlipTarget,
                verticalSeamYFlipTarget
            );
        }
    }


    private void ClearSelection()
    {
#if UNITY_EDITOR
        var selected = Selection.gameObjects;
        if (selected == null || selected.Length == 0) return;

        string tagToClear = (layerTag ?? string.Empty).Trim();

        Undo.SetCurrentGroupName("Clear Decorators (Tag-matched) & Generated Root");
        int group = Undo.GetCurrentGroup();

        foreach (var go in selected)
        {
            if (!go) continue;

            // 1) 같은 LayerTag의 PlatformDecorator만 제거
            var decorators = go.GetComponents<PlatformDecorator>();
            foreach (var deco in decorators)
            {
                if (deco == null) continue;

                string compTag = (deco.LayerTag ?? string.Empty).Trim();
                if (!string.Equals(compTag, tagToClear, StringComparison.Ordinal)) continue;

                Undo.DestroyObjectImmediate(deco);
            }

            // 2) 생성 루트 "__DECOR_GENERATED__" + layerTag 제거
            string generatedRootName = "__DECOR_GENERATED__" + tagToClear;
            var generatedRoot = go.transform.Find(generatedRootName);
            if (generatedRoot != null)
            {
                Undo.DestroyObjectImmediate(generatedRoot.gameObject);
            }
        }

        Undo.CollapseUndoOperations(group);
#endif
    }

    private void ClearSelectionAll()
    {
#if UNITY_EDITOR
        var selected = Selection.gameObjects;
        if (selected == null || selected.Length == 0) return;

        // 안전장치: 확인 다이얼로그
        if (!EditorUtility.DisplayDialog(
                "Clear ALL decorations",
                "선택한 오브젝트와 모든 자식에서 PlatformDecorator 컴포넌트와\n이름이 '__DECOR_GENERATED__*' 인 생성 루트를 전부 삭제합니다.\n진행할까요?",
                "Delete All", "Cancel"))
            return;

        Undo.SetCurrentGroupName("Clear ALL Decorators & Generated Roots");
        int group = Undo.GetCurrentGroup();

        foreach (var go in selected)
        {
            if (!go) continue;

            // 1) 모든 PlatformDecorator 컴포넌트 삭제(자식 포함)
            var decorators = go.GetComponentsInChildren<PlatformDecorator>(true);
            foreach (var deco in decorators)
            {
                if (deco == null) continue;
                Undo.DestroyObjectImmediate(deco);
            }

            // 2) 모든 "__DECOR_GENERATED__*" 생성 루트 삭제(자식 포함)
            var allTransforms = go.GetComponentsInChildren<Transform>(true);
            foreach (var t in allTransforms)
            {
                if (t == null) continue;
                var n = t.name;
                if (!string.IsNullOrEmpty(n) &&
                    n.StartsWith("__DECOR_GENERATED__", StringComparison.Ordinal))
                {
                    Undo.DestroyObjectImmediate(t.gameObject);
                }
            }
        }

        Undo.CollapseUndoOperations(group);
#endif
    }

    
}
#endif