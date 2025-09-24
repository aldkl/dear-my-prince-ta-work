using UnityEngine;
using UnityEditor;
using System;
using System.IO;

public class FogLightSaver
{
    private const string SaveFolder = "Assets/Resources/SO/FogLightSO";

    [MenuItem("TA/Save Current Fog & Light Settings")]
    public static void SaveCurrentSettings()
    {
        // 저장 폴더 확인 및 생성
        if (!Directory.Exists(SaveFolder))
        {
            Directory.CreateDirectory(SaveFolder);
            AssetDatabase.Refresh();
        }

        // 새 SO 인스턴스 생성
        FogLightSettingsSO asset = ScriptableObject.CreateInstance<FogLightSettingsSO>();

        // 현재 Fog 값 저장
        asset.enableFogOnTrigger = RenderSettings.fog;
        asset.fogStartDistance = RenderSettings.fogStartDistance;
        asset.fogEndDistance = RenderSettings.fogEndDistance;
        asset.fogColor = RenderSettings.fogColor;

        // Light 저장 (DirectionalLight 태그 기준)
        Light dirLight = GameObject.FindGameObjectWithTag("DirectionalLight")?.GetComponent<Light>();
        if (dirLight != null)
        {
            asset.lightColor = dirLight.color;
            asset.lightIntensity = dirLight.intensity;
        }

        // 기본 전환값 세팅 (필요 시 수정 가능)
        asset.transitionDuration = 2.0f;
        asset.transitionCurve = AnimationCurve.Linear(0, 0, 1, 1);

        // 고유한 이름으로 저장
        string fileName = $"FogLightSettings_{DateTime.Now:yyyyMMdd_HHmmss}.asset";
        string path = Path.Combine(SaveFolder, fileName);

        AssetDatabase.CreateAsset(asset, path);
        AssetDatabase.SaveAssets();

        EditorUtility.FocusProjectWindow();
        Selection.activeObject = asset;

        Debug.Log($"FogLightSettings 저장 완료: {path}");
    }
}