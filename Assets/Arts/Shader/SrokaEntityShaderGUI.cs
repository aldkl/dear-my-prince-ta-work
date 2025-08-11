#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

public class SrokaEntityShaderGUI : ShaderGUI
{
    // 프로퍼티 그룹 표시 상태
    private bool showFaceSettings = false;
    private bool showSDFSettings = false;
    private bool showAlphaClippingSettings = false;
    private bool showEmissionSettings = false;
    private bool showOcclusionSettings = false;
    private bool showRimLightSettings = false;

    public override void OnGUI(MaterialEditor materialEditor, MaterialProperty[] properties)
    {
        Material material = materialEditor.target as Material;

        // 프로퍼티 찾기
        FindProperties(properties, out var isFace, out var enableSDFShadow,
                       out var useAlphaClipping, out var useEmission,
                       out var useOcclusion, out var enableRimLight);

        // 기능 활성화 레이블
        EditorGUILayout.LabelField("기능 활성화", EditorStyles.boldLabel);

        // Face 토글 및 상태 처리
        EditorGUI.BeginChangeCheck();
        materialEditor.ShaderProperty(isFace, isFace.displayName);
        if (EditorGUI.EndChangeCheck())
        {
            showFaceSettings = isFace.floatValue > 0;

            if (!showFaceSettings && enableSDFShadow.floatValue > 0)
            {
                enableSDFShadow.floatValue = 0;
                SetKeyword(material, "ENABLE_SDF_SHADOW", false);
                showSDFSettings = false;
            }
        }
        else
        {
            showFaceSettings = isFace.floatValue > 0;
        }

        // Face 설정 접힘 UI
        showFaceSettings = EditorGUILayout.Foldout(showFaceSettings, "Face 설정");
        if (showFaceSettings)
        {
            EditorGUI.indentLevel++;
            // 필요시 Face 관련 프로퍼티 추가 표시
            EditorGUI.indentLevel--;
            EditorGUILayout.Space();
        }

        // SDF Shadow 토글 (Face가 활성화된 경우에만)
        EditorGUI.BeginDisabledGroup(!showFaceSettings);
        EditorGUI.BeginChangeCheck();
        materialEditor.ShaderProperty(enableSDFShadow, enableSDFShadow.displayName);
        if (EditorGUI.EndChangeCheck())
        {
            bool enabled = enableSDFShadow.floatValue > 0;
            SetKeyword(material, "ENABLE_SDF_SHADOW", enabled);
            showSDFSettings = enabled;
        }
        else
        {
            showSDFSettings = material.IsKeywordEnabled("ENABLE_SDF_SHADOW");
        }
        EditorGUI.EndDisabledGroup();

        // SDF 그림자 설정 접힘 UI
        showSDFSettings = EditorGUILayout.Foldout(showSDFSettings, "SDF 그림자 설정");
        if (showSDFSettings)
        {
            EditorGUI.indentLevel++;
            DisplayProperty(materialEditor, properties, "_SDFTexture");
            DisplayProperty(materialEditor, properties, "_SDFLerp");
            EditorGUI.indentLevel--;
            EditorGUILayout.Space();
        }

        // Alpha Clipping 토글 및 처리
        EditorGUI.BeginChangeCheck();
        materialEditor.ShaderProperty(useAlphaClipping, useAlphaClipping.displayName);
        if (EditorGUI.EndChangeCheck())
        {
            bool enabled = useAlphaClipping.floatValue > 0;
            SetKeyword(material, "_UseAlphaClipping", enabled);
            showAlphaClippingSettings = enabled;
        }
        else
        {
            showAlphaClippingSettings = material.IsKeywordEnabled("_UseAlphaClipping");
        }

        showAlphaClippingSettings = EditorGUILayout.Foldout(showAlphaClippingSettings, "Alpha Clipping 설정");
        if (showAlphaClippingSettings)
        {
            EditorGUI.indentLevel++;
            DisplayProperty(materialEditor, properties, "_Cutoff");
            EditorGUI.indentLevel--;
            EditorGUILayout.Space();
        }

        // Emission 토글 및 처리
        EditorGUI.BeginChangeCheck();
        materialEditor.ShaderProperty(useEmission, useEmission.displayName);
        if (EditorGUI.EndChangeCheck())
        {
            showEmissionSettings = useEmission.floatValue > 0;
        }
        else
        {
            showEmissionSettings = useEmission.floatValue > 0;
        }

        showEmissionSettings = EditorGUILayout.Foldout(showEmissionSettings, "Emission 설정");
        if (showEmissionSettings)
        {
            EditorGUI.indentLevel++;
            DisplayProperty(materialEditor, properties, "_EmissionColor");
            DisplayProperty(materialEditor, properties, "_EmissionMulByBaseColor");
            DisplayProperty(materialEditor, properties, "_EmissionMap");
            DisplayProperty(materialEditor, properties, "_EmissionMapChannelMask");
            EditorGUI.indentLevel--;
            EditorGUILayout.Space();
        }

        // Occlusion 토글 및 처리
        EditorGUI.BeginChangeCheck();
        materialEditor.ShaderProperty(useOcclusion, useOcclusion.displayName);
        if (EditorGUI.EndChangeCheck())
        {
            showOcclusionSettings = useOcclusion.floatValue > 0;
        }
        else
        {
            showOcclusionSettings = useOcclusion.floatValue > 0;
        }

        showOcclusionSettings = EditorGUILayout.Foldout(showOcclusionSettings, "Occlusion 설정");
        if (showOcclusionSettings)
        {
            EditorGUI.indentLevel++;
            DisplayProperty(materialEditor, properties, "_OcclusionStrength");
            DisplayProperty(materialEditor, properties, "_OcclusionMap");
            DisplayProperty(materialEditor, properties, "_OcclusionMapChannelMask");
            DisplayProperty(materialEditor, properties, "_OcclusionRemapStart");
            DisplayProperty(materialEditor, properties, "_OcclusionRemapEnd");
            EditorGUI.indentLevel--;
            EditorGUILayout.Space();
        }

        // Rim Light 토글 및 처리
        EditorGUI.BeginChangeCheck();
        materialEditor.ShaderProperty(enableRimLight, enableRimLight.displayName);
        if (EditorGUI.EndChangeCheck())
        {
            bool enabled = enableRimLight.floatValue > 0;
            SetKeyword(material, "ENABLE_RIM_LIGHT", enabled);
            showRimLightSettings = enabled;
        }
        else
        {
            showRimLightSettings = material.IsKeywordEnabled("ENABLE_RIM_LIGHT");
        }

        showRimLightSettings = EditorGUILayout.Foldout(showRimLightSettings, "Rim Light 설정");
        if (showRimLightSettings)
        {
            EditorGUI.indentLevel++;
            DisplayProperty(materialEditor, properties, "_RimLightOffset");
            DisplayProperty(materialEditor, properties, "_RimLightThreshold");
            DisplayProperty(materialEditor, properties, "_RimLightIntensity");
            DisplayProperty(materialEditor, properties, "_RimLightMask");
            DisplayProperty(materialEditor, properties, "_RimLightColor");
            EditorGUI.indentLevel--;
            EditorGUILayout.Space();
        }

        // 기본 프로퍼티들
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("기본 설정", EditorStyles.boldLabel);
        DisplayProperty(materialEditor, properties, "_BaseMap");
        DisplayProperty(materialEditor, properties, "_BaseColor");

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("범용 효과 설정", EditorStyles.boldLabel);
        DisplayProperty(materialEditor, properties, "_FresnelPower");
        DisplayProperty(materialEditor, properties, "_FresnelValue");
        DisplayProperty(materialEditor, properties, "_FresnelColor");

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("간접 조명 설정", EditorStyles.boldLabel);
        DisplayProperty(materialEditor, properties, "_IndirectLightMinColor");
        DisplayProperty(materialEditor, properties, "_IndirectLightMultiplier");

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("직접 조명 설정", EditorStyles.boldLabel);
        DisplayProperty(materialEditor, properties, "_DirectLightMultiplier");
        DisplayProperty(materialEditor, properties, "_CelShadeMidPoint");
        DisplayProperty(materialEditor, properties, "_CelShadeSoftness");
        DisplayProperty(materialEditor, properties, "_MainLightIgnoreCelShade");

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("추가 조명 설정", EditorStyles.boldLabel);
        DisplayProperty(materialEditor, properties, "_AdditionalLightIgnoreCelShade");
        DisplayProperty(materialEditor, properties, "_AdditionalLightIntensity");

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("그림자 매핑 설정", EditorStyles.boldLabel);
        DisplayProperty(materialEditor, properties, "_ReceiveShadowMappingAmount");
        DisplayProperty(materialEditor, properties, "_ShadowMapColor");
        DisplayProperty(materialEditor, properties, "_ReceiveShadowMappingPosOffset");

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("아웃라인 설정", EditorStyles.boldLabel);
        DisplayProperty(materialEditor, properties, "_OutlineWidth");
        DisplayProperty(materialEditor, properties, "_OutlineColor");
        DisplayProperty(materialEditor, properties, "_OutlineZOffset");
        DisplayProperty(materialEditor, properties, "_OutlineZOffsetMaskTex");
        DisplayProperty(materialEditor, properties, "_OutlineZOffsetMaskRemapStart");
        DisplayProperty(materialEditor, properties, "_OutlineZOffsetMaskRemapEnd");
    }

    private void DisplayProperty(MaterialEditor editor, MaterialProperty[] properties, string name)
    {
        var prop = FindProperty(name, properties, false);
        if (prop != null)
        {
            editor.ShaderProperty(prop, prop.displayName);
        }
    }

    private void FindProperties(MaterialProperty[] properties, out MaterialProperty isFace, out MaterialProperty enableSDFShadow,
                                out MaterialProperty useAlphaClipping, out MaterialProperty useEmission,
                                out MaterialProperty useOcclusion, out MaterialProperty enableRimLight)
    {
        isFace = FindProperty("_IsFace", properties, false);
        enableSDFShadow = FindProperty("_EnableSDFShadow", properties, false);
        useAlphaClipping = FindProperty("_UseAlphaClipping", properties, false);
        useEmission = FindProperty("_UseEmission", properties, false);
        useOcclusion = FindProperty("_UseOcclusion", properties, false);
        enableRimLight = FindProperty("_EnableRimLight", properties, false);
    }

    private void SetKeyword(Material material, string keyword, bool enabled)
    {
        if (enabled) material.EnableKeyword(keyword);
        else material.DisableKeyword(keyword);
    }
}
#endif
