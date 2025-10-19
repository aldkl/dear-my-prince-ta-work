using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;

public class FogLightWindow : EditorWindow
{
    private FogLightSettingsSO[] settingsList;
    private Vector2 scrollPos;
    private const string folderPath = "Assets/Resources/SO/FogLightSO";

    [MenuItem("TA/FogLightWindow")]
    public static void ShowWindow()
    {
        GetWindow<FogLightWindow>("Fog Light Manager");
    }

    private void OnEnable() => LoadAllSettings();

    private void LoadAllSettings()
    {
        string[] guids = AssetDatabase.FindAssets("t:FogLightSettingsSO", new[] { folderPath });
        settingsList = new FogLightSettingsSO[guids.Length];
        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            settingsList[i] = AssetDatabase.LoadAssetAtPath<FogLightSettingsSO>(path);
        }
    }

    private void OnGUI()
    {
        EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
        if (GUILayout.Button("SO 폴더 열기", GUILayout.Height(25)))
        {
            var folderAsset = AssetDatabase.LoadAssetAtPath<DefaultAsset>(folderPath);
            if (folderAsset != null)
            {
                Selection.activeObject = folderAsset;
                EditorGUIUtility.PingObject(folderAsset);
            }
        }
        if (GUILayout.Button("다시 불러오기", GUILayout.Height(25)))
            LoadAllSettings();
        EditorGUILayout.EndHorizontal();

        if (settingsList == null || settingsList.Length == 0)
        {
            EditorGUILayout.HelpBox("저장된 FogLightSettingsSO 파일이 없습니다.", MessageType.Info);
            return;
        }

        scrollPos = EditorGUILayout.BeginScrollView(scrollPos);

        int perRow = 2;
        int count  = 0;

        EditorGUILayout.BeginHorizontal();
        foreach (var so in settingsList)
        {
            if (so == null) continue;

            EditorGUILayout.BeginVertical("box", GUILayout.Width(position.width / perRow - 15));

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(so.name, EditorStyles.boldLabel);
            if (GUILayout.Button("씬에 적용", GUILayout.Width(80)))
                ApplyToScene(so);
            EditorGUILayout.EndHorizontal();

            var soObj = new SerializedObject(so);
            var prop  = soObj.GetIterator();
            prop.NextVisible(true);
            while (prop.NextVisible(false))
                EditorGUILayout.PropertyField(prop, true);
            soObj.ApplyModifiedProperties();

            EditorGUILayout.EndVertical();

            count++;
            if (count % perRow == 0)
            {
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.BeginHorizontal();
            }
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.EndScrollView();
    }

    private void ApplyToScene(FogLightSettingsSO so)
    {
        if (so == null) return;

        // Fog
        RenderSettings.fog              = so.enableFogOnTrigger;
        RenderSettings.fogStartDistance = so.fogStartDistance;
        RenderSettings.fogEndDistance   = so.fogEndDistance;
        RenderSettings.fogColor         = so.fogColor;

        // Environment Lighting (Ambient)
        RenderSettings.ambientMode        = so.ambientMode;
        RenderSettings.ambientSkyColor    = so.ambientSkyColor;
        RenderSettings.ambientEquatorColor= so.ambientEquatorColor;
        RenderSettings.ambientGroundColor = so.ambientGroundColor;
        RenderSettings.ambientLight       = so.ambientLight;
        RenderSettings.ambientIntensity   = so.ambientIntensity;

        // Directional Light
        Light dirLight = GameObject.FindGameObjectWithTag("DirectionalLight")?.GetComponent<Light>();
        if (dirLight != null)
        {
            dirLight.color     = so.lightColor;
            dirLight.intensity = so.lightIntensity;
        }

        Debug.Log($"씬에 {so.name} 값 적용 완료!");
    }
}
