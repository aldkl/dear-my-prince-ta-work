using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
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

                EditorGUILayout.Space();
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.FlexibleSpace();
                    GUI.enabled = _shader != null && _props.Any(pr => pr.enabled && IsSupportedForShaderDefaultWrite(pr.type));
                    if (GUILayout.Button("체크 된 파라미터를 Shader 기본값으로 저장 (.shader 수정)", GUILayout.Height(26)))
                    {
                        SaveCheckedPropertiesToShaderDefaults();
                    }
                    GUI.enabled = true;
                }
            }
        }
    }

    private static bool IsSupportedForShaderDefaultWrite(ShaderUtil.ShaderPropertyType t)
    {
        return t == ShaderUtil.ShaderPropertyType.Float ||
               t == ShaderUtil.ShaderPropertyType.Range ||
               t == ShaderUtil.ShaderPropertyType.Color ||
               t == ShaderUtil.ShaderPropertyType.Vector;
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

    
    
    // -----------------------------------------------------------------------------------------------
    // .shader 파일 기본값 저장 (IO)
    // -----------------------------------------------------------------------------------------------

    private void SaveCheckedPropertiesToShaderDefaults()
    {
        if (_shader == null)
        {
            EditorUtility.DisplayDialog("오류", "Shader를 먼저 선택하세요.", "확인");
            return;
        }

        var path = AssetDatabase.GetAssetPath(_shader);
        if (string.IsNullOrEmpty(path))
        {
            EditorUtility.DisplayDialog("오류", "선택된 Shader의 경로를 찾을 수 없습니다.", "확인");
            return;
        }

        var ext = Path.GetExtension(path).ToLowerInvariant();
        if (ext != ".shader")
        {
            EditorUtility.DisplayDialog("미지원 형식", "이 기능은 .shader 파일만 지원합니다. Shader Graph(.shadergraph) 등은 지원하지 않습니다.", "확인");
            return;
        }

        string projectRoot = Path.GetDirectoryName(Application.dataPath)?.Replace("\\", "/");
        string fullPath = Path.GetFullPath(Path.Combine(projectRoot ?? "", path)).Replace("\\", "/");

        if (!File.Exists(fullPath))
        {
            EditorUtility.DisplayDialog("오류", $"파일을 찾을 수 없습니다.\n{fullPath}", "확인");
            return;
        }

        var selected = _props.Where(p => p.enabled && IsSupportedForShaderDefaultWrite(p.type)).ToList();
        if (selected.Count == 0)
        {
            EditorUtility.DisplayDialog("알림", "체크된(수정 대상) 프로퍼티가 없습니다.", "확인");
            return;
        }

        // 읽기 + 인코딩 유지
        string originalText;
        System.Text.Encoding encoding;
        using (var sr = new StreamReader(fullPath, true))
        {
            originalText = sr.ReadToEnd();
            encoding = sr.CurrentEncoding;
        }

        string[] lineSeparators = originalText.Contains("\r\n") ? new[] { "\r\n" } : new[] { "\n" };
        string lineEnding = lineSeparators[0];

        var lines = originalText.Split(lineSeparators, StringSplitOptions.None).ToList();

        int changedLines = 0;
        var changedProps = new List<string>();

        foreach (var p in selected)
        {
            bool propChanged = false;
            for (int i = 0; i < lines.Count; i++)
            {
                if (TryReplaceDefaultInLine(lines[i], p, out var newLine))
                {
                    if (newLine != lines[i])
                    {
                        lines[i] = newLine;
                        changedLines++;
                        propChanged = true;
                    }
                    break; // 한 프로퍼티는 한 번만 변경
                }
            }

            if (propChanged)
                changedProps.Add(p.name);
        }

        if (changedLines == 0)
        {
            EditorUtility.DisplayDialog("결과", "변경할 수 있는 프로퍼티 정의를 찾지 못했습니다.\n" +
                                               "• .shader의 Properties 블록 안에 단일 라인으로 정의된 항목만 지원합니다.\n" +
                                               "• 선택한 프로퍼티 이름/타입이 .shader 내 정의와 일치하는지 확인하세요.", "확인");
            return;
        }

        // 백업 만들기
        string backupPath = fullPath + ".bak";
        try
        {
            File.Copy(fullPath, backupPath, true);
        }
        catch (Exception e)
        {
            if (!EditorUtility.DisplayDialog("백업 실패", "백업 파일 생성에 실패했습니다. 그래도 계속 진행하시겠습니까?\n\n" +
                                                         $"{e.GetType().Name}: {e.Message}", "계속", "취소"))
            {
                return;
            }
        }

        // 쓰기
        string newText = string.Join(lineEnding, lines);
        try
        {
            using (var sw = new StreamWriter(fullPath, false, encoding))
            {
                sw.Write(newText);
            }
        }
        catch (Exception e)
        {
            EditorUtility.DisplayDialog("쓰기 실패", $"파일 쓰기에 실패했습니다.\n{e.GetType().Name}: {e.Message}", "확인");
            return;
        }

        AssetDatabase.ImportAsset(path);
        AssetDatabase.Refresh();

        EditorUtility.DisplayDialog("완료",
            $"다음 프로퍼티의 기본값을 .shader에 저장했습니다.\n" +
            $"{string.Join(", ", changedProps)}\n\n" +
            $"변경된 라인 수: {changedLines}\n" +
            $"백업: {backupPath}",
            "확인");
    }

    private static bool TryReplaceDefaultInLine(string line, PropUI p, out string newLine)
    {
        newLine = line;

        // 빠른 배제: 주석 라인
        var trimmed = line.TrimStart();
        if (trimmed.StartsWith("//")) return false;
        if (!line.Contains(p.name)) return false;

        int searchStart = 0;
        while (true)
        {
            int nameIdx = line.IndexOf(p.name, searchStart, StringComparison.Ordinal);
            if (nameIdx < 0) return false;

            if (!IsIdentifierBoundary(line, nameIdx, p.name.Length))
            {
                searchStart = nameIdx + p.name.Length;
                continue;
            }

            // 주석 이후라면 무시
            int firstLineComment = IndexOfLineComment(line, 0);
            if (firstLineComment >= 0 && nameIdx > firstLineComment)
                return false;

            // '(' 찾기
            int i = nameIdx + p.name.Length;
            while (i < line.Length && char.IsWhiteSpace(line[i])) i++;
            if (i >= line.Length || line[i] != '(')
            {
                searchStart = nameIdx + p.name.Length;
                continue;
            }

            int openParenIdx = i;
            int closeParenIdx = FindMatchingParenOnLine(line, openParenIdx);
            if (closeParenIdx == -1)
            {
                // 다중 라인 정의는 미지원
                return false;
            }

            string inside = line.Substring(openParenIdx + 1, closeParenIdx - openParenIdx - 1);
            bool isRange = IndexOfWord(inside, "Range") >= 0;
            bool isColor = IndexOfWord(inside, "Color") >= 0;
            bool isVector = IndexOfWord(inside, "Vector") >= 0;
            bool isFloat = IndexOfWord(inside, "Float") >= 0;

            bool typeMatches = false;
            switch (p.type)
            {
                case ShaderUtil.ShaderPropertyType.Range: typeMatches = isRange; break;
                case ShaderUtil.ShaderPropertyType.Float: typeMatches = isFloat && !isRange; break; // Range는 별도 처리
                case ShaderUtil.ShaderPropertyType.Color: typeMatches = isColor; break;
                case ShaderUtil.ShaderPropertyType.Vector: typeMatches = isVector; break;
                default: typeMatches = false; break;
            }

            if (!typeMatches)
            {
                searchStart = nameIdx + p.name.Length;
                continue;
            }

            // '=' 찾기 (따옴표, 라인 주석 무시)
            int eqIdx = IndexOfEqualsOutsideQuotesUntilLineComment(line, closeParenIdx + 1);
            if (eqIdx < 0) return false;

            // 주석 시작
            int commentIdx = IndexOfCommentStartAfter(line, eqIdx + 1);
            int rhsEnd = commentIdx >= 0 ? commentIdx : line.Length;

            string trailing = line.Substring(rhsEnd);
            string prefix = line.Substring(0, eqIdx + 1);

            string newDefault = "";
            switch (p.type)
            {
                case ShaderUtil.ShaderPropertyType.Range:
                case ShaderUtil.ShaderPropertyType.Float:
                    newDefault = " " + F(p.floatValue);
                    break;
                case ShaderUtil.ShaderPropertyType.Color:
                    newDefault = " " + Vec(p.colorValue.r, p.colorValue.g, p.colorValue.b, p.colorValue.a);
                    break;
                case ShaderUtil.ShaderPropertyType.Vector:
                    newDefault = " " + Vec(p.vectorValue.x, p.vectorValue.y, p.vectorValue.z, p.vectorValue.w);
                    break;
                default:
                    return false;
            }

            newLine = prefix + newDefault + trailing;
            return newLine != line;
        }
    }

    private static bool IsIdentifierChar(char c) => char.IsLetterOrDigit(c) || c == '_';
    private static bool IsIdentifierBoundary(string s, int idx, int len)
    {
        bool leftOk = idx == 0 || !IsIdentifierChar(s[idx - 1]);
        int right = idx + len;
        bool rightOk = right >= s.Length || !IsIdentifierChar(s[right]);
        return leftOk && rightOk;
    }

    private static int IndexOfWord(string s, string word)
    {
        int start = 0;
        while (true)
        {
            int idx = s.IndexOf(word, start, StringComparison.OrdinalIgnoreCase);
            if (idx < 0) return -1;
            if (IsIdentifierBoundary(s, idx, word.Length)) return idx;
            start = idx + word.Length;
        }
    }

    private static int IndexOfLineComment(string s, int start)
    {
        for (int i = start; i < s.Length - 1; i++)
        {
            if (s[i] == '/' && s[i + 1] == '/') return i;
        }
        return -1;
    }

    private static int IndexOfBlockComment(string s, int start)
    {
        for (int i = start; i < s.Length - 1; i++)
        {
            if (s[i] == '/' && s[i + 1] == '*') return i;
        }
        return -1;
    }

    private static int IndexOfCommentStartAfter(string s, int start)
    {
        int lineCmt = IndexOfLineComment(s, start);
        int blockCmt = IndexOfBlockComment(s, start);
        if (lineCmt < 0) return blockCmt;
        if (blockCmt < 0) return lineCmt;
        return Math.Min(lineCmt, blockCmt);
    }

    private static int FindMatchingParenOnLine(string s, int openIdx)
    {
        int depth = 0;
        bool inStr = false;
        char prev = '\0';
        for (int i = openIdx; i < s.Length; i++)
        {
            char c = s[i];

            if (inStr)
            {
                if (c == '"' && prev != '\\') inStr = false;
            }
            else
            {
                if (c == '"') inStr = true;
                else if (c == '(') depth++;
                else if (c == ')')
                {
                    depth--;
                    if (depth == 0) return i;
                }
                else if (c == '/' && i + 1 < s.Length && s[i + 1] == '/')
                {
                    // 라인 주석 진입 -> 더 이상 파싱 불가
                    return -1;
                }
            }

            prev = c;
        }

        return -1;
    }

    private static int IndexOfEqualsOutsideQuotesUntilLineComment(string s, int start)
    {
        bool inStr = false;
        char prev = '\0';
        for (int i = start; i < s.Length; i++)
        {
            char c = s[i];
            if (inStr)
            {
                if (c == '"' && prev != '\\') inStr = false;
            }
            else
            {
                if (c == '"') inStr = true;
                else if (c == '=')
                {
                    return i;
                }
                else if (c == '/' && i + 1 < s.Length && s[i + 1] == '/')
                {
                    return -1;
                }
            }

            prev = c;
        }

        return -1;
    }

    private static string F(float v)
    {
        if (float.IsNaN(v) || float.IsInfinity(v)) v = 0f;
        return v.ToString("0.######", CultureInfo.InvariantCulture);
    }

    private static string Vec(float x, float y, float z, float w)
    {
        return $"({F(x)}, {F(y)}, {F(z)}, {F(w)})";
    }

    private class TempMaterial : IDisposable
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
                DestroyImmediate(Material);
                Material = null;
            }
        }
    }
}