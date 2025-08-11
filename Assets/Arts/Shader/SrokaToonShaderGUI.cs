#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

public class SrokaToonShaderGUI : ShaderGUI
{
    // 접힘 상태 저장용
    private bool showAlphaClipping = false;
    private bool showEmission = false;
    private bool showOcclusion = false;
    private bool showIndirectLight = false;
    private bool showDirectLight = false;
    private bool showAdditionalLight = false;
    private bool showShadowMapping = false;
    private bool showOutline = false;
    private bool showOutlineZOffset = false;

    public override void OnGUI(MaterialEditor materialEditor, MaterialProperty[] properties)
    {
        Material material = materialEditor.target as Material;

        // 프로퍼티 가져오기
        MaterialProperty useAlphaClipping = FindProperty("_UseAlphaClipping", properties, false);
        MaterialProperty useEmission = FindProperty("_UseEmission", properties, false);
        MaterialProperty useOcclusion = FindProperty("_UseOcclusion", properties, false);

        // Alpha Clipping
        EditorGUILayout.BeginVertical(GUI.skin.box);
        showAlphaClipping = EditorGUILayout.Foldout(showAlphaClipping, "Alpha Clipping");
        if (showAlphaClipping)
        {
            EditorGUI.indentLevel++;
            EditorGUI.BeginChangeCheck();
            materialEditor.ShaderProperty(useAlphaClipping, useAlphaClipping.displayName);
            if (EditorGUI.EndChangeCheck())
            {
                SetKeyword(material, "_UseAlphaClipping", useAlphaClipping.floatValue > 0);
            }
            if (useAlphaClipping.floatValue > 0)
            {
                DisplayProperty(materialEditor, properties, "_Cutoff");
                DisplayProperty(materialEditor, properties, "_UseDither");
                DisplayProperty(materialEditor, properties, "_DitherMinDist");
                DisplayProperty(materialEditor, properties, "_DitherMaxDist");
                DisplayProperty(materialEditor, properties, "_UseGroupDither");
            }
            EditorGUI.indentLevel--;
        }
        EditorGUILayout.EndVertical();

        // Emission
        EditorGUILayout.BeginVertical(GUI.skin.box);
        showEmission = EditorGUILayout.Foldout(showEmission, "Emission");
        if (showEmission)
        {
            EditorGUI.indentLevel++;
            EditorGUI.BeginChangeCheck();
            materialEditor.ShaderProperty(useEmission, useEmission.displayName);
            if (EditorGUI.EndChangeCheck())
            {
                SetKeyword(material, "_UseEmission", useEmission.floatValue > 0);
            }
            if (useEmission.floatValue > 0)
            {
                DisplayProperty(materialEditor, properties, "_EmissionColor");
                DisplayProperty(materialEditor, properties, "_EmissionMulByBaseColor");
                DisplayProperty(materialEditor, properties, "_EmissionMap");
                DisplayProperty(materialEditor, properties, "_EmissionMapChannelMask");
            }
            EditorGUI.indentLevel--;
        }
        EditorGUILayout.EndVertical();

        // Occlusion
        EditorGUILayout.BeginVertical(GUI.skin.box);
        showOcclusion = EditorGUILayout.Foldout(showOcclusion, "Occlusion");
        if (showOcclusion)
        {
            EditorGUI.indentLevel++;
            EditorGUI.BeginChangeCheck();
            materialEditor.ShaderProperty(useOcclusion, useOcclusion.displayName);
            if (EditorGUI.EndChangeCheck())
            {
                SetKeyword(material, "_UseOcclusion", useOcclusion.floatValue > 0);
            }
            if (useOcclusion.floatValue > 0)
            {
                DisplayProperty(materialEditor, properties, "_OcclusionStrength");
                DisplayProperty(materialEditor, properties, "_OcclusionMap");
                DisplayProperty(materialEditor, properties, "_OcclusionMapChannelMask");
                DisplayProperty(materialEditor, properties, "_OcclusionRemapStart");
                DisplayProperty(materialEditor, properties, "_OcclusionRemapEnd");
            }
            EditorGUI.indentLevel--;
        }
        EditorGUILayout.EndVertical();

        // 기타 섹션은 이런 식으로 필요하면 추가

        // 기본 프로퍼티
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Base", EditorStyles.boldLabel);
        DisplayProperty(materialEditor, properties, "_BaseMap");
        DisplayProperty(materialEditor, properties, "_BaseColor");

        // 추가 설정들
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Indirect Light");
        DisplayProperty(materialEditor, properties, "_IndirectLightMinColor");
        DisplayProperty(materialEditor, properties, "_IndirectLightMultiplier");

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Direct Light");
        DisplayProperty(materialEditor, properties, "_DirectLightMultiplier");
        DisplayProperty(materialEditor, properties, "_CelShadeMidPoint");
        DisplayProperty(materialEditor, properties, "_CelShadeSoftness");
        DisplayProperty(materialEditor, properties, "_MainLightIgnoreCelShade");

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Additional Light");
        DisplayProperty(materialEditor, properties, "_AdditionalLightIgnoreCelShade");
        DisplayProperty(materialEditor, properties, "_AdditionalLightIntensity");

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Shadow Mapping");
        DisplayProperty(materialEditor, properties, "_ReceiveShadowMappingAmount");
        DisplayProperty(materialEditor, properties, "_ShadowMapColor");
        DisplayProperty(materialEditor, properties, "_ReceiveShadowMappingPosOffset");

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Outline");
        DisplayProperty(materialEditor, properties, "_OutlineWidth");
        DisplayProperty(materialEditor, properties, "_OutlineColor");

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Outline ZOffset");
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

    private void SetKeyword(Material mat, string keyword, bool enabled)
    {
        if (enabled) mat.EnableKeyword(keyword);
        else mat.DisableKeyword(keyword);
    }
}
#endif
