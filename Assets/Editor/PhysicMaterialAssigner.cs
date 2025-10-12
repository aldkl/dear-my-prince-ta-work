// File: PhysicsMaterialAssigner.cs
// Put under an Editor/ folder.

#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditorInternal;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_2021_2_OR_NEWER
using UnityEditor.SceneManagement; // PrefabStageUtility (non-experimental)
#else
using UnityEditor.Experimental.SceneManagement;
#endif

public class PhysicsMaterialAssigner : EditorWindow
{
    private const string WindowTitle = "PhysicsMaterial Assigner";
    private const string MenuPath    = "TA/" + WindowTitle; // 메뉴는 그대로 "TA/" 루트에 둡니다.

    // Scan options
    [SerializeField] private LayerMask layerMask = ~0;
    [SerializeField] private bool includeInactive = true;
    [SerializeField] private bool includeTriggers = true;
    [SerializeField] private bool onlyIfMaterialIsNull = false;

    // UI state
    private Vector2 scroll;
    private string quickFilter = "";
    private bool showSummary = true;

    // Target Physics Material (Unity 6: PhysicsMaterial)
    private PhysicsMaterial targetMaterial;

    [Serializable]
    private class Row
    {
        public Collider collider;
        public bool selected = true;
    }
    private readonly List<Row> rows = new List<Row>();

    [MenuItem(MenuPath, priority = 100)]
    public static void Open()
    {
        var win = GetWindow<PhysicsMaterialAssigner>(false, WindowTitle, true);
        win.minSize = new Vector2(520, 360);
        win.Show();
    }

    private void OnGUI()
    {
        HeaderGUI();
        EditorGUILayout.Space(4);
        OptionsGUI();
        EditorGUILayout.Space(4);
        ControlsGUI();
        EditorGUILayout.Space(6);
        ResultsGUI();
        BottomBarGUI();
    }

    private void HeaderGUI()
    {
        EditorGUILayout.LabelField("레이어 기반 PhysicsMaterial 일괄 적용", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "1) 레이어 선택 후 [대상 검색]\n" +
            "2) 리스트에서 적용할 오브젝트만 체크\n" +
            "3) 프로젝트에서 PhysicsMaterial 지정 → [적용]",
            MessageType.Info
        );
    }

    private void OptionsGUI()
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("검색 옵션", EditorStyles.boldLabel);

            layerMask = LayerMaskField("레이어", layerMask);
            using (new EditorGUILayout.HorizontalScope())
            {
                includeInactive = EditorGUILayout.ToggleLeft("비활성 오브젝트 포함", includeInactive, GUILayout.Width(170));
                includeTriggers = EditorGUILayout.ToggleLeft("트리거 콜라이더 포함", includeTriggers, GUILayout.Width(150));
                onlyIfMaterialIsNull = EditorGUILayout.ToggleLeft("현재 소재 없음만", onlyIfMaterialIsNull);
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("대상 검색", GUILayout.Height(24)))
                    FindTargets();

                GUILayout.Space(6);
                quickFilter = EditorGUILayout.TextField(GUIContent.none, quickFilter, "SearchTextField", GUILayout.MinWidth(120));
                if (GUILayout.Button("X", GUILayout.Width(24)))
                    quickFilter = "";
            }
        }
    }

    private void ControlsGUI()
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("적용 설정", EditorStyles.boldLabel);

            targetMaterial = (PhysicsMaterial)EditorGUILayout.ObjectField("PhysicsMaterial", targetMaterial, typeof(PhysicsMaterial), false);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("전체 선택")) SetAllSelections(true);
                if (GUILayout.Button("전체 해제")) SetAllSelections(false);
                if (GUILayout.Button("선택 반전")) InvertSelections();
                GUILayout.FlexibleSpace();

                int objCount = rows.Where(r => r.selected).Select(r => r.collider.gameObject).Distinct().Count();
                int colCount = rows.Count(r => r.selected);
                EditorGUILayout.LabelField($"선택: {objCount}개 오브젝트 / {colCount}개 콜라이더", GUILayout.Width(250));
            }
        }
    }

    private void ResultsGUI()
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("검색 결과", EditorStyles.boldLabel);
                GUILayout.FlexibleSpace();
                showSummary = EditorGUILayout.Foldout(showSummary, "요약");
            }

            if (showSummary)
            {
                var byType = rows.GroupBy(r => r.collider.GetType().Name)
                                 .OrderByDescending(g => g.Count());
                string summary = byType.Any()
                    ? string.Join("   ", byType.Select(g => $"{g.Key} x {g.Count()}"))
                    : "없음";
                EditorGUILayout.LabelField(summary, EditorStyles.miniLabel);
            }

            EditorGUILayout.Space(2);

            if (rows.Count == 0)
            {
                EditorGUILayout.HelpBox("리스트가 비었습니다. [대상 검색]을 눌러 주세요.", MessageType.Warning);
                return;
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("✓", GUILayout.Width(24));
                GUILayout.Label("오브젝트 (콜라이더 타입)", GUILayout.MinWidth(240));
                GUILayout.Label("Layer", GUILayout.Width(90));
                GUILayout.Label("Trigger", GUILayout.Width(60));
                GUILayout.Label("현재 소재", GUILayout.MinWidth(120));
            }

            EditorGUILayout.Space(2);
            var line = new GUIStyle(EditorStyles.helpBox) { padding = new RectOffset(6, 6, 6, 6) };

            scroll = EditorGUILayout.BeginScrollView(scroll, GUILayout.ExpandHeight(true));
            foreach (var row in FilteredRows())
            {
                using (new EditorGUILayout.HorizontalScope(line))
                {
                    row.selected = EditorGUILayout.Toggle(row.selected, GUILayout.Width(24));

                    using (new EditorGUILayout.VerticalScope())
                    {
                        using (new EditorGUILayout.HorizontalScope())
                        {
                            if (GUILayout.Button(
                                    EditorGUIUtility.ObjectContent(row.collider.gameObject, typeof(GameObject)),
                                    EditorStyles.objectField, GUILayout.MinWidth(240)))
                            {
                                EditorGUIUtility.PingObject(row.collider.gameObject);
                                Selection.activeObject = row.collider.gameObject;
                            }
                            GUILayout.Label(row.collider.GetType().Name, EditorStyles.miniLabel, GUILayout.Width(120));
                        }

                        var path = GetHierarchyPath(row.collider.transform);
                        EditorGUILayout.LabelField(path, EditorStyles.miniLabel, GUILayout.MaxHeight(16));
                    }

                    GUILayout.Label(LayerMaskToName(row.collider.gameObject.layer), GUILayout.Width(90));
                    GUILayout.Label(row.collider.isTrigger ? "Yes" : "No", GUILayout.Width(60));

                    var cur = row.collider.sharedMaterial; // Unity 6: type is PhysicsMaterial
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        string matName = cur ? cur.name : "(None)";
                        GUILayout.Label(matName, GUILayout.MinWidth(120));
                        if (cur && GUILayout.Button("핑", GUILayout.Width(36)))
                            EditorGUIUtility.PingObject(cur);
                    }
                }
            }
            EditorGUILayout.EndScrollView();
        }
    }

    private void BottomBarGUI()
    {
        using (new EditorGUILayout.HorizontalScope())
        {
            GUILayout.FlexibleSpace();
            using (new EditorGUI.DisabledScope(targetMaterial == null || rows.All(r => !r.selected)))
            {
                if (GUILayout.Button("적용", GUILayout.Width(120), GUILayout.Height(28)))
                    ApplyWithConfirm();
            }
        }
    }

    private void FindTargets()
    {
        rows.Clear();

        var prefabStage = GetCurrentPrefabStage();
        if (prefabStage != null)
        {
            var root = prefabStage.prefabContentsRoot;
            var colliders = root.GetComponentsInChildren<Collider>(includeInactive);
            AddFiltered(colliders);
        }
        else
        {
            foreach (var c in FindSceneObjects<Collider>(includeInactive))
            {
                if (c == null || !c.gameObject.scene.IsValid() || !c.gameObject.scene.isLoaded) continue;
                AddFiltered(new[] { c });
            }
        }

        rows.Sort((a, b) => string.Compare(a.collider.gameObject.name, b.collider.gameObject.name, StringComparison.Ordinal));
    }

    private void AddFiltered(IEnumerable<Collider> colliders)
    {
        foreach (var c in colliders)
        {
            if (c == null) continue;
            if ((layerMask.value & (1 << c.gameObject.layer)) == 0) continue;
            if (!includeTriggers && c.isTrigger) continue;
            if (onlyIfMaterialIsNull && c.sharedMaterial != null) continue;
            rows.Add(new Row { collider = c, selected = true });
        }
    }

    private void ApplyWithConfirm()
    {
        var targets = rows.Where(r => r.selected).ToList();
        if (targets.Count == 0) return;

        int colliderCount = targets.Count;
        int objectCount = targets.Select(r => r.collider.gameObject).Distinct().Count();

        string matName = targetMaterial ? targetMaterial.name : "(None)";
        bool ok = EditorUtility.DisplayDialog(
            "PhysicsMaterial 적용",
            $"선택된 {objectCount}개 오브젝트\n({colliderCount}개 콜라이더)에\n" +
            $"'{matName}' 소재를 적용하시겠습니까?",
            "예", "아니요");

        if (!ok) return;

        var changedScenes = new HashSet<Scene>();

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();

        foreach (var row in targets)
        {
            var col = row.collider;
            if (col == null) continue;

            if (col.sharedMaterial == targetMaterial) continue;

            Undo.RecordObject(col, "Assign PhysicsMaterial");
            col.sharedMaterial = targetMaterial; // Unity 6 OK (type: PhysicsMaterial)
            EditorUtility.SetDirty(col);

            var scene = col.gameObject.scene;
            if (scene.IsValid() && scene.isLoaded)
                changedScenes.Add(scene);
        }

        Undo.CollapseUndoOperations(undoGroup);
        foreach (var s in changedScenes)
            EditorSceneManager.MarkSceneDirty(s);

        EditorUtility.DisplayDialog("완료",
            $"적용 완료: {objectCount}개 오브젝트 / {colliderCount}개 콜라이더", "확인");
    }

    private IEnumerable<Row> FilteredRows()
    {
        if (string.IsNullOrEmpty(quickFilter))
            return rows;

        string f = quickFilter.ToLowerInvariant();
        return rows.Where(r =>
        {
            var go = r.collider.gameObject;
            return go.name.ToLowerInvariant().Contains(f) ||
                   GetHierarchyPath(r.collider.transform).ToLowerInvariant().Contains(f) ||
                   r.collider.GetType().Name.ToLowerInvariant().Contains(f) ||
                   (r.collider.sharedMaterial ? r.collider.sharedMaterial.name.ToLowerInvariant().Contains(f) : false);
        });
    }

    private void SetAllSelections(bool value)
    {
        foreach (var r in FilteredRows())
            r.selected = value;
    }
    private void InvertSelections()
    {
        foreach (var r in FilteredRows())
            r.selected = !r.selected;
    }

    private static string GetHierarchyPath(Transform t)
    {
        var stack = new Stack<string>();
        while (t != null)
        {
            stack.Push(t.name);
            t = t.parent;
        }
        return string.Join("/", stack);
    }

    private static string LayerMaskToName(int layer)
    {
        string n = LayerMask.LayerToName(layer);
        return string.IsNullOrEmpty(n) ? $"Layer {layer}" : n;
    }

    // LayerMask UI helper
    public static LayerMask LayerMaskField(string label, LayerMask selected)
    {
        var layers = InternalEditorUtility.layers;
        var layerNumbers = layers.Select(LayerMask.NameToLayer).ToArray();

        int maskWithoutEmpty = 0;
        for (int i = 0; i < layerNumbers.Length; i++)
            if (((selected.value >> layerNumbers[i]) & 1) == 1)
                maskWithoutEmpty |= 1 << i;

        maskWithoutEmpty = EditorGUILayout.MaskField(label, maskWithoutEmpty, layers);

        int mask = 0;
        for (int i = 0; i < layerNumbers.Length; i++)
            if ((maskWithoutEmpty & (1 << i)) != 0)
                mask |= 1 << layerNumbers[i];

        selected.value = mask;
        return selected;
    }

    private static T[] FindSceneObjects<T>(bool includeInactive) where T : UnityEngine.Object
    {
#if UNITY_2023_1_OR_NEWER
        return UnityEngine.Object.FindObjectsByType<T>(
            includeInactive ? FindObjectsInactive.Include : FindObjectsInactive.Exclude,
            FindObjectsSortMode.None);
#else
        return UnityEngine.Object.FindObjectsOfType<T>(includeInactive);
#endif
    }

    private static PrefabStage GetCurrentPrefabStage()
    {
#if UNITY_2021_2_OR_NEWER
        return PrefabStageUtility.GetCurrentPrefabStage();
#else
        return PrefabStageUtility.GetCurrentPrefabStage();
#endif
    }
}
#endif
