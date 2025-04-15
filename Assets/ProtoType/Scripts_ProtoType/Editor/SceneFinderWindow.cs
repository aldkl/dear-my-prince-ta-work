using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public class SceneFinderWindow : EditorWindow
{
    private string searchQuery = "";
    private Vector2 scrollPosition;
    private List<string> filteredScenePaths = new List<string>();
    private int selectedIndex = 0;
    private bool focusSearchField = true;

    [MenuItem("Window/Scene Finder &#o")]
    public static void ShowWindow()
    {
        var window = GetWindow<SceneFinderWindow>("Scene Finder");
        window.minSize = new Vector2(300, 200);
        window.Focus();
    }

    private void OnGUI()
    {
        // 키보드 입력 처리 - 먼저 처리하여 UI 갱신 전에 선택 인덱스 업데이트
        HandleKeyboardInput();
        
        GUI.SetNextControlName("SearchField");
        string newSearchQuery = EditorGUILayout.TextField(searchQuery);
        
        if (newSearchQuery != searchQuery)
        {
            searchQuery = newSearchQuery;
            FilterScenes();
            selectedIndex = filteredScenePaths.Count > 0 ? 0 : -1;
        }

        if (focusSearchField)
        {
            EditorGUI.FocusTextInControl("SearchField");
            focusSearchField = false;
        }
        
        EditorGUILayout.Space();
        
        scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);
        DrawSceneList();
        EditorGUILayout.EndScrollView();
        
        // UI 변경사항이 있으면 윈도우 갱신
        if (GUI.changed)
        {
            Repaint();
        }
    }

    private void OnEnable()
    {
        FilterScenes();
    }

    private void FilterScenes()
    {
        string[] allScenePaths = AssetDatabase.FindAssets("t:Scene", new[] { "Assets" })
            .Select(guid => AssetDatabase.GUIDToAssetPath(guid))
            .ToArray();

        filteredScenePaths = allScenePaths
            .Where(path => string.IsNullOrEmpty(searchQuery) || 
                   Path.GetFileNameWithoutExtension(path).ToLower().Contains(searchQuery.ToLower()))
            .ToList();
    }

    private void DrawSceneList()
    {
        GUIStyle buttonStyle = new GUIStyle(GUI.skin.button);
        GUIStyle selectedButtonStyle = new GUIStyle(GUI.skin.button);
        selectedButtonStyle.normal.textColor = Color.red;
        selectedButtonStyle.hover.textColor = Color.red;
        
        for (int i = 0; i < filteredScenePaths.Count; i++)
        {
            string scenePath = filteredScenePaths[i];
            string sceneName = Path.GetFileNameWithoutExtension(scenePath);
            
            bool isSelected = i == selectedIndex;
            
            if (GUILayout.Button(sceneName, isSelected ? selectedButtonStyle : buttonStyle))
            {
                selectedIndex = i;
                OpenSelectedScene();
            }
        }
    }

    private void HandleKeyboardInput()
    {
        Event e = Event.current;
        
        if (e.type == EventType.KeyDown)
        {
            switch (e.keyCode)
            {
                case KeyCode.UpArrow:
                    if (filteredScenePaths.Count > 0)
                    {
                        selectedIndex = (selectedIndex - 1 + filteredScenePaths.Count) % filteredScenePaths.Count;
                        // 스크롤 위치 조정
                        AdjustScrollPosition();
                        e.Use(); // 이벤트 소비하여 중복 처리 방지
                    }
                    break;
                    
                case KeyCode.DownArrow:
                    if (filteredScenePaths.Count > 0)
                    {
                        selectedIndex = (selectedIndex + 1) % filteredScenePaths.Count;
                        // 스크롤 위치 조정
                        AdjustScrollPosition();
                        e.Use(); // 이벤트 소비하여 중복 처리 방지
                    }
                    break;
                    
                case KeyCode.Return:
                case KeyCode.KeypadEnter:
                    if (selectedIndex >= 0 && selectedIndex < filteredScenePaths.Count)
                    {
                        OpenSelectedScene();
                        e.Use();
                    }
                    break;
                    
                case KeyCode.Escape:
                    Close();
                    e.Use();
                    break;
            }
        }
    }

    private void AdjustScrollPosition()
    {
        // 선택된 항목이 스크롤 영역에 보이도록 스크롤 위치 조정
        if (selectedIndex >= 0)
        {
            float buttonHeight = EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
            float targetY = selectedIndex * buttonHeight;
            
            // 스크롤 영역의 위아래 경계 계산
            float visibleTop = scrollPosition.y;
            float visibleBottom = scrollPosition.y + position.height - EditorGUIUtility.singleLineHeight * 3; // 헤더 영역 고려
            
            // 선택된 항목이 스크롤 영역을 벗어나면 스크롤 위치 조정
            if (targetY < visibleTop)
            {
                scrollPosition.y = targetY;
            }
            else if (targetY > visibleBottom)
            {
                scrollPosition.y = targetY - position.height + buttonHeight + EditorGUIUtility.singleLineHeight * 3;
            }
        }
    }

    private void OpenSelectedScene()
    {
        if (selectedIndex >= 0 && selectedIndex < filteredScenePaths.Count)
        {
            string scenePath = filteredScenePaths[selectedIndex];
            
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                EditorSceneManager.OpenScene(scenePath);
                Close();
            }
        }
    }
}