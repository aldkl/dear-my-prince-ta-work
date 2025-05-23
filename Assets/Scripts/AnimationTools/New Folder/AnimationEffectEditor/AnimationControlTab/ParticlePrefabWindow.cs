// 파티클 프리팹 선택 윈도우 (간소화)

using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

public class ParticlePrefabWindow : EditorWindow
{
    private static GameObject targetModel;
    private static string clipName;
    private static float scrubberPosition;
    
    private Vector2 scrollPosition;
    private string searchFilter = "";
    private List<ParticlePrefabItem> prefabItems = new List<ParticlePrefabItem>();
    private bool showPresets = true;
    
    private class ParticlePrefabItem
    {
        public GameObject Prefab;
        public string Path;
        public string Name;
        public Texture2D Preview;
    }
    
    public static void Open(GameObject model, string clip, float position)
    {
        targetModel = model;
        clipName = clip;
        scrubberPosition = position;
        
        var window = GetWindow<ParticlePrefabWindow>(true, "파티클 프리팹 선택", true);
        window.minSize = new Vector2(350, 500);
        window.maxSize = new Vector2(500, 800);
        window.LoadPrefabs();
        window.Show();
    }
    
    private void LoadPrefabs()
    {
        prefabItems.Clear();
        
        string[] guids = AssetDatabase.FindAssets("t:prefab");
        foreach (var guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            
            if (prefab != null && prefab.GetComponent<ParticleSystem>() != null)
            {
                ParticlePrefabItem item = new ParticlePrefabItem
                {
                    Prefab = prefab,
                    Path = path,
                    Name = prefab.name,
                    Preview = AssetPreview.GetAssetPreview(prefab)
                };
                
                prefabItems.Add(item);
            }
        }
        
        prefabItems = prefabItems.OrderBy(p => p.Name).ToList();
    }
    
    private void OnGUI()
    {
        DrawToolbar();
        DrawSearchBar();
        
        if (showPresets)
        {
            DrawPresets();
        }
        else
        {
            DrawAllPrefabs();
        }
    }
    
    private void DrawToolbar()
    {
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
        
        showPresets = GUILayout.Toggle(showPresets, "프리셋", EditorStyles.toolbarButton, GUILayout.Width(60));
        GUILayout.Toggle(!showPresets, "모든 프리팹", EditorStyles.toolbarButton, GUILayout.Width(80));
        
        GUILayout.FlexibleSpace();
        
        if (GUILayout.Button("새로고침", EditorStyles.toolbarButton, GUILayout.Width(60)))
        {
            LoadPrefabs();
        }
        
        EditorGUILayout.EndHorizontal();
    }
    
    private void DrawSearchBar()
    {
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
        
        GUILayout.Label("검색:", GUILayout.Width(45));
        string newSearchFilter = EditorGUILayout.TextField(searchFilter);
        
        if (newSearchFilter != searchFilter)
        {
            searchFilter = newSearchFilter;
            GUI.FocusControl(null);
        }
        
        if (GUILayout.Button("x", EditorStyles.miniButton, GUILayout.Width(20)))
        {
            searchFilter = "";
            GUI.FocusControl(null);
        }
        
        EditorGUILayout.EndHorizontal();
    }
    
    private void DrawPresets()
    {
        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField("파티클 효과 프리셋", EditorStyles.boldLabel);
        
        var presets = ParticleEffectSystem.Instance.GetPresets();
        
        if (presets.Count == 0)
        {
            EditorGUILayout.HelpBox("저장된 프리셋이 없습니다.", MessageType.Info);
            
            if (GUILayout.Button("프리셋 저장 방법 알아보기"))
            {
                EditorUtility.DisplayDialog("프리셋 저장 방법", 
                    "1. 파티클 효과를 추가하고 위치와 속성을 설정합니다.\n" +
                    "2. 타임라인에서 파티클 효과 마커를 우클릭합니다.\n" +
                    "3. 컨텍스트 메뉴에서 '프리셋으로 저장'을 선택합니다.",
                    "확인");
            }
        }
        else
        {
            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);
            
            foreach (var preset in presets)
            {
                if (!string.IsNullOrEmpty(searchFilter) && 
                    !preset.Name.ToLower().Contains(searchFilter.ToLower()))
                    continue;
                
                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                
                Texture icon = EditorGUIUtility.IconContent("Preset.Context").image;
                GUILayout.Label(icon, GUILayout.Width(32), GUILayout.Height(32));
                
                EditorGUILayout.BeginVertical();
                EditorGUILayout.LabelField(preset.Name, EditorStyles.boldLabel);
                EditorGUILayout.LabelField("지연: " + preset.Delay + "초", EditorStyles.miniLabel);
                EditorGUILayout.EndVertical();
                
                if (GUILayout.Button("적용", GUILayout.Width(60), GUILayout.Height(32)))
                {
                    AttachParticleFromPreset(targetModel, preset);
                    Close();
                }
                
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.Space(2);
            }
            
            EditorGUILayout.EndScrollView();
        }
    }
    
    private void DrawAllPrefabs()
    {
        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField("파티클 효과 프리팹", EditorStyles.boldLabel);
        
        if (prefabItems.Count == 0)
        {
            EditorGUILayout.HelpBox("프로젝트에 파티클 시스템 프리팹이 없습니다.", MessageType.Info);
            return;
        }
        
        scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);
        
        var categories = prefabItems
            .Where(item => string.IsNullOrEmpty(searchFilter) || 
                   item.Name.ToLower().Contains(searchFilter.ToLower()))
            .GroupBy(item => GetCategory(item.Path))
            .OrderBy(g => g.Key);
        
        foreach (var category in categories)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField(category.Key, EditorStyles.boldLabel);
            
            foreach (var item in category)
            {
                EditorGUILayout.BeginHorizontal();
                
                Texture preview = item.Preview;
                if (preview == null)
                    preview = EditorGUIUtility.IconContent("Particle Effect").image;
                
                GUILayout.Label(preview, GUILayout.Width(40), GUILayout.Height(40));
                
                EditorGUILayout.BeginVertical();
                EditorGUILayout.LabelField(item.Name, EditorStyles.boldLabel);
                EditorGUILayout.LabelField(GetShortPath(item.Path), EditorStyles.miniLabel);
                EditorGUILayout.EndVertical();
                
                if (GUILayout.Button("추가", GUILayout.Width(60), GUILayout.Height(40)))
                {
                    AddParticleFromPrefab(targetModel, item.Prefab);
                    Close();
                }
                
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.Space(2);
            }
            
            EditorGUILayout.EndVertical();
            EditorGUILayout.Space(5);
        }
        
        EditorGUILayout.EndScrollView();
    }
    
    private void AttachParticleFromPreset(GameObject model, ParticleEffectPreset preset)
    {
        Transform parent = null;
        if (!preset.IsWorldSpace && !string.IsNullOrEmpty(preset.ParentName))
        {
            Transform[] allTransforms = model.GetComponentsInChildren<Transform>(true);
            foreach (var t in allTransforms)
            {
                if (t.name == preset.ParentName)
                {
                    parent = t;
                    break;
                }
            }
        }
        
        int index = ParticleEffectSystem.Instance.AttachParticle(
            model,
            clipName,
            preset.PrefabPath,
            scrubberPosition,
            preset.LocalPosition,
            preset.LocalRotation,
            preset.Delay,
            parent,
            preset.IsWorldSpace
        );
        
        Selection.activeGameObject = ParticleEffectSystem.Instance.CreateEditableInstance(model, clipName, index);
        if (SceneView.lastActiveSceneView != null)
            SceneView.lastActiveSceneView.FrameSelected();
    }
    
    private void AddParticleFromPrefab(GameObject model, GameObject prefab)
    {
        string path = AssetDatabase.GetAssetPath(prefab);
        
        int index = ParticleEffectSystem.Instance.AttachParticle(
            model,
            clipName,
            path,
            scrubberPosition,
            Vector3.zero,
            Quaternion.identity,
            0f,
            null,
            true
        );
    
        GameObject instance = ParticleEffectSystem.Instance.CreateEditableInstance(model, clipName, index);
        if (instance != null)
        {
            Selection.activeGameObject = instance;
            AnimationEditorUtil.FocusOnGameObject(instance);
        }
    }
    
    private string GetCategory(string path)
    {
        string[] parts = path.Split('/');
        
        if (parts.Length <= 2)
            return "기본";
        
        return parts[1];
    }
    
    private string GetShortPath(string path)
    {
        if (path.Length <= 40)
            return path;
        
        return "..." + path.Substring(path.Length - 37);
    }
}