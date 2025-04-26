using System.Collections.Generic;
using System.Reflection;
using System.Linq;
using UnityEditor;
using UnityEngine;

public class TagSelectorWindow : EditorWindow
{
    private Vector2 scrollPos;
    private List<string> allTags = new List<string>();
    private List<string> filteredTags = new List<string>();
    private int selectedIdx = 0;
    private string searchQuery = "";

    [MenuItem("Window/Tag Selector %,")] // Ctrl + , 단축키
    public static void ShowWindow()
    {
        var window = GetWindow<TagSelectorWindow>("Tag Selector");
        window.minSize = new Vector2(300, 200);
        window.Focus();
    }
    
    [MenuItem("Window/Close Locked Project Browser %#,")] // Ctrl + Shift + , 단축키
    private static void CloseLockedProjectBrowser()
    {
        var projectBrowserType = typeof(Editor).Assembly.GetType("UnityEditor.ProjectBrowser");
        if (projectBrowserType == null) return;
    
        var isLockedProp = projectBrowserType.GetProperty(
            "isLocked",
            BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.GetProperty
        );
    
        if (isLockedProp == null) return;
    
        var projectWindows = Resources.FindObjectsOfTypeAll(projectBrowserType);
        foreach (EditorWindow window in projectWindows)
        {
            bool isLocked = (bool)isLockedProp.GetValue(window);
            if (isLocked)
            {
                window.Close();
            }
        }
    }

    private void OnEnable()
    {
        LoadTags();
        filteredTags = new List<string>(allTags);
    }

    private void LoadTags()
    {
        var tagsData = ProjectTagsData.Inst;
        if (tagsData != null)
            allTags = new List<string>(tagsData.tags);
        else
        {
            Debug.LogError("ProjectTagsData SO not found. Create it first.");
            allTags = new List<string>();
        }
    }

    private void OnGUI()
    {
        HandleKeyboardInput();
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Select a tag to search:", EditorStyles.boldLabel);

        if (allTags.Count == 0)
        {
            EditorGUILayout.HelpBox("No tags found in ProjectTagsData. Please add tags to the ScriptableObject.", MessageType.Info);
            return;
        }

        DrawSearchBar();

        scrollPos = EditorGUILayout.BeginScrollView(scrollPos);
        DrawTagList();
        EditorGUILayout.EndScrollView();

        if (GUI.changed)
            Repaint();
    }

    private void DrawSearchBar()
    {
        EditorGUILayout.BeginHorizontal();
        GUI.SetNextControlName("TagSearchField");
        EditorGUI.FocusTextInControl("TagSearchField");
        string newQuery = EditorGUILayout.TextField("Search:", searchQuery);

        if (newQuery != searchQuery)
        {
            searchQuery = newQuery;
            FilterTags();
            selectedIdx = filteredTags.Count > 0 ? 0 : -1;
        }

        if (GUILayout.Button("Clear", GUILayout.Width(60)))
        {
            searchQuery = "";
            FilterTags();
            GUI.FocusControl("TagSearchField");
        }
        EditorGUILayout.EndHorizontal();
    }

    private void FilterTags()
    {
        if (string.IsNullOrEmpty(searchQuery))
        {
            filteredTags = new List<string>(allTags);
        }
        else
        {
            filteredTags = allTags.Where(t => t.ToLower().Contains(searchQuery.ToLower())).ToList();
        }
    }

    private void DrawTagList()
    {
        var normalStyle = new GUIStyle(GUI.skin.button);
        var selectedStyle = new GUIStyle(GUI.skin.button) { normal = { textColor = Color.blue }, hover = { textColor = Color.blue } };

        for (int i = 0; i < filteredTags.Count; i++)
        {
            bool isSelected = (i == selectedIdx);
            if (GUILayout.Button(filteredTags[i], isSelected ? selectedStyle : normalStyle))
            {
                selectedIdx = i;
                CreateLockedProjectWindowWithSearch(filteredTags[i]);
            }
        }

        if (filteredTags.Count == 0 && !string.IsNullOrEmpty(searchQuery))
        {
            EditorGUILayout.HelpBox("No matching tags found.", MessageType.Info);
        }
    }

    private void HandleKeyboardInput()
    {
        var e = Event.current;
        if (e.type != EventType.KeyDown) return;

        switch (e.keyCode)
        {
            case KeyCode.UpArrow:
                if (filteredTags.Count > 0) { selectedIdx = (selectedIdx - 1 + filteredTags.Count) % filteredTags.Count; AdjustScrollPosition(); e.Use(); }
                break;
            case KeyCode.DownArrow:
                if (filteredTags.Count > 0) { selectedIdx = (selectedIdx + 1) % filteredTags.Count; AdjustScrollPosition(); e.Use(); }
                break;
            case KeyCode.Return:
            case KeyCode.KeypadEnter:
                if (selectedIdx >= 0 && selectedIdx < filteredTags.Count)
                {
                    CreateLockedProjectWindowWithSearch(filteredTags[selectedIdx]);
                    e.Use();
                }
                break;
            case KeyCode.Escape:
                if (!string.IsNullOrEmpty(searchQuery))
                {
                    searchQuery = "";
                    FilterTags();
                    e.Use();
                }
                else
                {
                    Close();
                    e.Use();
                }
                break;
        }
    }

    private void AdjustScrollPosition()
    {
        float lineHeight = EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
        float targetPos = selectedIdx * lineHeight;
        float topPos = scrollPos.y;
        float bottomPos = scrollPos.y + position.height - EditorGUIUtility.singleLineHeight * 3;

        if (targetPos < topPos) scrollPos.y = targetPos;
        else if (targetPos > bottomPos) scrollPos.y = targetPos - position.height + lineHeight + EditorGUIUtility.singleLineHeight * 3;
    }

    private void CreateLockedProjectWindowWithSearch(string tag)
    {
        var projectBrowserType = typeof(Editor).Assembly.GetType("UnityEditor.ProjectBrowser");
        var window = ScriptableObject.CreateInstance(projectBrowserType) as EditorWindow;
        if (window == null) { Debug.LogError("프로젝트 창 생성 실패"); return; }

        window.titleContent = new GUIContent("Project (Locked)");
        window.Show();
        
        // 창이 완전히 생성되기를 기다린 후 잠금 설정
        EditorApplication.delayCall += () => {
            // 잠금 설정
            SetProjectWindowLocked(window, true);
            
            // 검색 설정
            string searchText = "t:" + tag + " ";
            SetProjectWindowSearch(window, searchText);
            
            // 검색 필드에 포커스
            FocusProjectWindowSearchField(window);
        };

        Close();
    }
    
    private void FocusProjectWindowSearchField(EditorWindow window)
    {
        var browserType = window.GetType();
        var focusField = browserType.GetField("m_FocusSearchField", BindingFlags.Instance | BindingFlags.NonPublic);
        if (focusField != null)
        {
            focusField.SetValue(window, true);
            window.Focus();
        }
    }

    private void SetProjectWindowLocked(EditorWindow window, bool locked)
    {
        try
        {
            var projectBrowserType = window.GetType();
            
            // ProjectBrowserLockUtility에서 사용한 방식으로 직접 isLocked 속성에 접근
            var isLockedProp = projectBrowserType.GetProperty(
                "isLocked",
                BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.SetProperty
            );
            
            if (isLockedProp != null)
            {
                isLockedProp.SetValue(window, locked);
                window.Repaint();
            }
            else
            {
                Debug.LogWarning("isLocked 속성을 찾을 수 없습니다.");
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"프로젝트 창 잠금 중 오류: {ex.Message}");
        }
    }

    private void SetProjectWindowSearch(EditorWindow window, string text)
    {
        var browserType = window.GetType();
        var setSearchMethod = browserType.GetMethod("SetSearch", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public, null, new[] { typeof(string) }, null);
        setSearchMethod?.Invoke(window, new object[] { text });
    }
}