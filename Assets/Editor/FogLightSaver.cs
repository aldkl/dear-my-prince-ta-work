using UnityEngine;
using UnityEditor;
using System;
using System.IO;
using UnityEngine.Rendering;

public class FogLightSaver
{
    private const string SaveFolder = "Assets/Resources/SO/FogLightSO";

    [MenuItem("TA/Save Current Fog & Light Settings")]
    public static void SaveCurrentSettings()
    {
        if (!Directory.Exists(SaveFolder))
        {
            Directory.CreateDirectory(SaveFolder);
            AssetDatabase.Refresh();
        }

        var asset = ScriptableObject.CreateInstance<FogLightSettingsSO>();

        // Fog
        asset.enableFogOnTrigger = RenderSettings.fog;
        asset.fogStartDistance   = RenderSettings.fogStartDistance;
        asset.fogEndDistance     = RenderSettings.fogEndDistance;
        asset.fogColor           = RenderSettings.fogColor;

        // Directional Light (tag: DirectionalLight)
        Light dirLight = GameObject.FindGameObjectWithTag("DirectionalLight")?.GetComponent<Light>();
        if (dirLight != null)
        {
            asset.lightColor     = dirLight.color;
            asset.lightIntensity = dirLight.intensity;
        }

        // Environment Lighting (Ambient)
        asset.ambientMode       = RenderSettings.ambientMode;
        asset.ambientSkyColor   = RenderSettings.ambientSkyColor;
        asset.ambientEquatorColor = RenderSettings.ambientEquatorColor;
        asset.ambientGroundColor  = RenderSettings.ambientGroundColor;
        asset.ambientLight      = RenderSettings.ambientLight;
        asset.ambientIntensity  = RenderSettings.ambientIntensity;

        // Defaults for transition
        asset.transitionDuration = 0.0f;
        asset.transitionCurve    = AnimationCurve.Linear(0, 0, 1, 1);

        string fileName = $"FogLightSettings_{DateTime.Now:yyyyMMdd_HHmmss}.asset";
        string path     = Path.Combine(SaveFolder, fileName);

        AssetDatabase.CreateAsset(asset, path);
        AssetDatabase.SaveAssets();

        EditorUtility.FocusProjectWindow();
        Selection.activeObject = asset;

        Debug.Log($"FogLightSettings 저장 완료: {path}");
    }
}
