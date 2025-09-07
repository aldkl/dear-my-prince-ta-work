using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

public class ShaderBatchEditorWindow : EditorWindow
{
    private Shader _shader;
    private Vector2 _scroll;
    private string _propNameFilter = "";
    private int _materialsPerRow = 3; // 기본 한 줄 3개

    private enum ApplyScope
    {
        ShaderAllMaterials,
        SelectedMaterials,
        DraggedMaterials
    }

    private ApplyScope _scope = ApplyScope.SelectedMaterials;

    private class PropUI
    {
        public string name;
        public ShaderUtil.ShaderPropertyType type;
        public bool enabled;
        public float floatValue;
        public float rangeMin = 0f, rangeMax = 1f;
        public bool isRange;
        public Color colorValue;
        public Vector4 vectorValue;
    }

    private readonly List<PropUI> _props = new List<PropUI>();
    private readonly List<Material> _draggedMaterials = new List<Material>();
    private readonly Dictionary<Material, bool> _targetToggles = new Dictionary<Material, bool>();
    private Vector2 _targetScroll;

    [MenuItem("TA/ShaderParamEditWindow")]
    public static void Open()
    {
        var win = GetWindow<ShaderBatchEditorWindow>(true, "Shader Batch Editor");
        win.minSize = new Vector2(600, 500);
        win.Show();
    }

    private void OnEnable()
    {
        TryAutoPickShaderFromSelection();
    }

    private void OnGUI()
    {
        EditorGUILayout.Space();
        using (new EditorGUILayout.VerticalScope("box"))
        {
            EditorGUILayout.LabelField("1) Shader 선택", EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            _shader = (Shader)EditorGUILayout.ObjectField("Shader", _shader, typeof(Shader), false);
            if (EditorGUI.EndChangeCheck())
                RebuildPropertyList();

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("선택 Shader 파라미터 가져오기"))
                    TryAutoPickShaderFromSelection();
                if (GUILayout.Button("수정한 모든 프로퍼티 되돌리기"))
                    RebuildPropertyList();
            }
        }

        EditorGUILayout.Space();
        DrawPropertyEditor();

        EditorGUILayout.Space();
        DrawApplyScopeEditor();

        EditorGUILayout.Space();
        using (new EditorGUILayout.VerticalScope("box"))
        {
            EditorGUILayout.LabelField("팁", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("• Selected Materials는 Project창에서 선택한 메테리얼입니다.");
            EditorGUILayout.LabelField("• 2025-09-07 ver 1.0");
        }
    }

    private void DrawPropertyEditor()
    {
        using (new EditorGUILayout.VerticalScope("box"))
        {
            EditorGUILayout.LabelField("2) 수정할 파라미터값 지정", EditorStyles.boldLabel);

            if (_shader == null)
            {
                EditorGUILayout.HelpBox("먼저 Shader를 선택해 주세요.", MessageType.Info);
            }
            else
            {
                DrawPropertyToolbar();
                EditorGUILayout.Space();

                _scroll = EditorGUILayout.BeginScrollView(_scroll);
                foreach (var p in _props)
                {
                    if (!string.IsNullOrEmpty(_propNameFilter) && !p.name.ToLower().Contains(_propNameFilter.ToLower()))
                        continue;

                    using (new EditorGUILayout.HorizontalScope("box"))
                    {
                        p.enabled = EditorGUILayout.Toggle(p.enabled, GUILayout.Width(22));
                        EditorGUILayout.LabelField(p.name, GUILayout.Width(220));
                        GUILayout.FlexibleSpace();

                        switch (p.type)
                        {
                            case ShaderUtil.ShaderPropertyType.Range:
                                EditorGUILayout.LabelField("Range", GUILayout.Width(60));
                                p.floatValue = EditorGUILayout.Slider(p.floatValue, p.rangeMin, p.rangeMax);
                                EditorGUILayout.MinMaxSlider(ref p.rangeMin, ref p.rangeMax, -999f, 999f);
                                break;
                            case ShaderUtil.ShaderPropertyType.Float:
                                EditorGUILayout.LabelField("Float", GUILayout.Width(60));
                                p.floatValue = EditorGUILayout.FloatField(p.floatValue);
                                break;
                            case ShaderUtil.ShaderPropertyType.Color:
                                EditorGUILayout.LabelField("Color", GUILayout.Width(60));
                                p.colorValue = EditorGUILayout.ColorField(p.colorValue);
                                break;
                            case ShaderUtil.ShaderPropertyType.Vector:
                                EditorGUILayout.LabelField("Vector", GUILayout.Width(60));
                                p.vectorValue = EditorGUILayout.Vector4Field("", p.vectorValue);
                                break;
                            default:
                                EditorGUILayout.LabelField(p.type.ToString());
                                EditorGUILayout.LabelField("(미지원 타입)");
                                break;
                        }
                    }
                }

                EditorGUILayout.EndScrollView();
            }
        }
    }

    private void DrawPropertyToolbar()
    {
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("전체 체크")) _props.ForEach(p => p.enabled = true);
            if (GUILayout.Button("전체 해제")) _props.ForEach(p => p.enabled = false);
            if (GUILayout.Button("이름에 'Shadow' 포함만 체크"))
                _props.ForEach(p => p.enabled = p.name.ToLower().Contains("shadow"));
            GUILayout.FlexibleSpace();
            _propNameFilter = EditorGUILayout.TextField("이름 필터", _propNameFilter, GUILayout.MaxWidth(320));
        }
    }

    private void DrawApplyScopeEditor()
    {
        using (new EditorGUILayout.VerticalScope("box"))
        {
            EditorGUILayout.LabelField("3) 적용 범위 선택", EditorStyles.boldLabel);
            _scope = (ApplyScope)EditorGUILayout.EnumPopup("적용 범위", _scope);

            if (_scope == ApplyScope.DraggedMaterials)
                DrawDragAndDropArea();

            EditorGUILayout.Space();
            DrawTargetList();

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("대상 미리 보기"))
                {
                    var targets = CollectTargetMaterials();
                    ShowTargetsPopup(targets);
                }

                GUILayout.FlexibleSpace();

                GUI.enabled = _shader != null;
                if (GUILayout.Button("적용 (Undo 지원)", GUILayout.Height(28)))
                    ApplyToTargets();
                GUI.enabled = true;
            }
        }
    }

    private void DrawDragAndDropArea()
    {
        EditorGUILayout.HelpBox("이 영역에 메테리얼을 드래그하세요.", MessageType.Info);
        Rect dropArea = GUILayoutUtility.GetRect(0f, 50f, GUILayout.ExpandWidth(true));
        GUI.Box(dropArea, "Drag & Drop Materials Here");

        Event evt = Event.current;
        if ((evt.type == EventType.DragUpdated || evt.type == EventType.DragPerform) &&
            dropArea.Contains(evt.mousePosition))
        {
            DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
            if (evt.type == EventType.DragPerform)
            {
                DragAndDrop.AcceptDrag();
                foreach (var dragged in DragAndDrop.objectReferences)
                {
                    if (dragged is Material mat && (_shader == null || mat.shader == _shader))
                    {
                        if (!_draggedMaterials.Contains(mat))
                            _draggedMaterials.Add(mat);
                    }
                }
            }

            evt.Use();
        }
    }


    private void DrawTargetList()
    {
        var targets = CollectTargetMaterials();
        if (!_targetToggles.Keys.SequenceEqual(targets))
        {
            _targetToggles.Clear();
            foreach (var m in targets) _targetToggles[m] = true;
        }


        EditorGUILayout.BeginHorizontal();
        GUILayout.Label("한 줄 표시 개수", GUILayout.Width(120));
        GUILayout.Space(25); // 시작 위치 조정
        _materialsPerRow = EditorGUILayout.IntSlider(_materialsPerRow, 1, 10, GUILayout.Width(200));
        EditorGUILayout.EndHorizontal();

        _targetScroll = EditorGUILayout.BeginScrollView(_targetScroll, GUILayout.Height(200));

        int count = 0;
        EditorGUILayout.BeginVertical();
        EditorGUILayout.BeginHorizontal();

        foreach (var mat in targets)
        {
            bool showPreview = _scope == ApplyScope.DraggedMaterials; // 드래그 대상만 이미지
            EditorGUILayout.BeginVertical("box", GUILayout.Width(100));

            _targetToggles[mat] = EditorGUILayout.Toggle(_targetToggles[mat], GUILayout.Width(22));

            if (showPreview)
            {
                Texture2D preview = AssetPreview.GetAssetPreview(mat);
                GUILayout.Label(preview != null ? preview : Texture2D.grayTexture, GUILayout.Width(60),
                    GUILayout.Height(60));
            }

            GUILayout.Label(mat.name, GUILayout.Width(80), GUILayout.Height(16));

            EditorGUILayout.EndVertical();

            count++;
            if (count % _materialsPerRow == 0)
            {
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.BeginHorizontal();
            }
        }

        EditorGUILayout.EndHorizontal();
        EditorGUILayout.EndVertical();
        EditorGUILayout.EndScrollView();
    }

    private void TryAutoPickShaderFromSelection()
    {
        foreach (var obj in Selection.objects)
        {
            if (obj is Material m && m != null)
            {
                _shader = m.shader;
                RebuildPropertyList();
                return;
            }
        }

        foreach (var go in Selection.gameObjects)
        {
            var renderers = go.GetComponentsInChildren<Renderer>(true);
            foreach (var r in renderers)
            {
                foreach (var mat in r.sharedMaterials)
                {
                    if (mat == null) continue;
                    _shader = mat.shader;
                    RebuildPropertyList();
                    return;
                }
            }
        }
    }

    private void RebuildPropertyList()
    {
        _props.Clear();
        if (_shader == null) return;

        using (var tempMat = new TempMaterial(_shader))
        {
            int count = ShaderUtil.GetPropertyCount(_shader);
            for (int i = 0; i < count; i++)
            {
                string name = ShaderUtil.GetPropertyName(_shader, i);
                var type = ShaderUtil.GetPropertyType(_shader, i);

                var ui = new PropUI
                {
                    name = name,
                    type = type,
                    enabled = false
                };

                switch (type)
                {
                    case ShaderUtil.ShaderPropertyType.Range:
                        ui.isRange = true;
                        ui.rangeMin = 0f;
                        ui.rangeMax = 1f;
                        if (tempMat.Material.HasProperty(name))
                            ui.floatValue = tempMat.Material.GetFloat(name);
                        break;
                    case ShaderUtil.ShaderPropertyType.Float:
                        if (tempMat.Material.HasProperty(name))
                            ui.floatValue = tempMat.Material.GetFloat(name);
                        break;
                    case ShaderUtil.ShaderPropertyType.Color:
                        if (tempMat.Material.HasProperty(name))
                            ui.colorValue = tempMat.Material.GetColor(name);
                        break;
                    case ShaderUtil.ShaderPropertyType.Vector:
                        if (tempMat.Material.HasProperty(name))
                            ui.vectorValue = tempMat.Material.GetVector(name);
                        break;
                }

                //만약에 자동으로 켜야 하는게 있으면 이렇게 키면 된다
                /*if (name == "_ReceiveShadowMappingAmount" ||
                    name == "_ShadowMapColor" ||
                    name == "_ReceiveShadowMappingPosOffset")
                {
                    ui.enabled = true;
                }*/

                _props.Add(ui);
            }
        }
    }

    private List<Material> CollectTargetMaterials()
    {
        var result = new HashSet<Material>();
        if (_shader == null) return result.ToList();

        if (_scope == ApplyScope.SelectedMaterials)
        {
            foreach (var obj in Selection.objects)
            {
                if (obj is Material m && m != null && m.shader == _shader)
                    result.Add(m);
            }

            foreach (var go in Selection.gameObjects)
            {
                var renderers = go.GetComponentsInChildren<Renderer>(true);
                foreach (var r in renderers)
                foreach (var mat in r.sharedMaterials)
                    if (mat != null && mat.shader == _shader)
                        result.Add(mat);
            }
        }
        else if (_scope == ApplyScope.ShaderAllMaterials)
        {
            string[] guids = AssetDatabase.FindAssets("t:Material");
            foreach (var guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat != null && mat.shader == _shader)
                    result.Add(mat);
            }
        }
        else if (_scope == ApplyScope.DraggedMaterials)
        {
            foreach (var mat in _draggedMaterials)
                if (mat != null && (_shader == null || mat.shader == _shader))
                    result.Add(mat);
        }

        return result.ToList();
    }

    private void ShowTargetsPopup(List<Material> targets)
    {
        if (targets == null || targets.Count == 0)
        {
            EditorUtility.DisplayDialog("대상 미리 보기", "대상 메테리얼이 없습니다.", "확인");
            return;
        }

        var names = string.Join("\n", targets.Take(100).Select(m => m.name));
        var more = targets.Count > 100 ? $"\n... 외 {targets.Count - 100}개" : string.Empty;
        EditorUtility.DisplayDialog("대상 미리 보기", $"총 {targets.Count}개 메테리얼\n\n{names}{more}", "확인");
    }

    private void ApplyToTargets()
    {
        var targets = CollectTargetMaterials().Where(m => _targetToggles.ContainsKey(m) && _targetToggles[m]).ToList();
        if (targets.Count == 0)
        {
            EditorUtility.DisplayDialog("적용", "적용할 메테리얼이 없습니다.", "확인");
            return;
        }

        var activeProps = _props.Where(p => p.enabled).ToList();
        if (activeProps.Count == 0)
        {
            EditorUtility.DisplayDialog("적용", "체크된 프로퍼티가 없습니다.", "확인");
            return;
        }

        int changedCount = 0;
        try
        {
            AssetDatabase.StartAssetEditing();
            foreach (var mat in targets)
            {
                bool matChanged = false;
                Undo.RecordObject(mat, "Shader Batch Edit");

                foreach (var p in activeProps)
                {
                    if (!mat.HasProperty(p.name)) continue;

                    switch (p.type)
                    {
                        case ShaderUtil.ShaderPropertyType.Range:
                        case ShaderUtil.ShaderPropertyType.Float:
                            if (!Mathf.Approximately(mat.GetFloat(p.name), p.floatValue))
                            {
                                mat.SetFloat(p.name, p.floatValue);
                                matChanged = true;
                            }

                            break;
                        case ShaderUtil.ShaderPropertyType.Color:
                            if (mat.GetColor(p.name) != p.colorValue)
                            {
                                mat.SetColor(p.name, p.colorValue);
                                matChanged = true;
                            }

                            break;
                        case ShaderUtil.ShaderPropertyType.Vector:
                            if (mat.GetVector(p.name) != p.vectorValue)
                            {
                                mat.SetVector(p.name, p.vectorValue);
                                matChanged = true;
                            }

                            break;
                    }
                }

                if (matChanged)
                {
                    EditorUtility.SetDirty(mat);
                    changedCount++;
                }
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
            AssetDatabase.SaveAssets();
        }

        EditorUtility.DisplayDialog("적용 완료", $"변경된 메테리얼: {changedCount}개 / 대상: {targets.Count}개", "확인");
    }

    private class TempMaterial : System.IDisposable
    {
        public Material Material { get; private set; }

        public TempMaterial(Shader s)
        {
            Material = new Material(s) { hideFlags = HideFlags.HideAndDontSave };
        }

        public void Dispose()
        {
            if (Material != null)
            {
                Object.DestroyImmediate(Material);
                Material = null;
            }
        }
    }
}