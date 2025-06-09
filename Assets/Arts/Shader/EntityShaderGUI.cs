#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System;

public class EntityShaderGUI : ShaderGUI
{
    // 프로퍼티 그룹 표시 상태
    private bool showFaceSettings = false;
    private bool showSDFSettings = true;
    private bool showAlphaClippingSettings = false;
    private bool showEmissionSettings = false;
    private bool showOcclusionSettings = false;
    private bool showRimLightSettings = true;

    public override void OnGUI(MaterialEditor materialEditor, MaterialProperty[] properties)
    {
        // 기본 설정 및 프로퍼티 가져오기
        Material material = materialEditor.target as Material;
        FindProperties(properties, out MaterialProperty isFace, out MaterialProperty enableSDFShadow, 
            out MaterialProperty useAlphaClipping, out MaterialProperty useEmission, 
            out MaterialProperty useOcclusion, out MaterialProperty enableRimLight);
        
        // 기본 프로퍼티 그리기
        EditorGUILayout.LabelField("기능 활성화", EditorStyles.boldLabel);
        
        // 페이스 토글 및 설정
        bool originalIsFaceEnabled = isFace.floatValue > 0;
        EditorGUI.BeginChangeCheck();
        materialEditor.ShaderProperty(isFace, isFace.displayName);
        if (EditorGUI.EndChangeCheck())
        {
            showFaceSettings = isFace.floatValue > 0;
            
            // Face가 꺼질 때 SDF 설정도 함께 비활성화
            if (!showFaceSettings && enableSDFShadow.floatValue > 0)
            {
                enableSDFShadow.floatValue = 0;
                SetKeyword(material, "ENABLE_SDF_SHADOW", false);
                showSDFSettings = false;
            }
        }
        else
        {
            // 초기 상태 설정
            showFaceSettings = originalIsFaceEnabled;
        }
        
        // 페이스 관련 설정 (필요한 경우)
        if (showFaceSettings)
        {
            EditorGUI.indentLevel++;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Face 설정", EditorStyles.boldLabel);
            
            // Face 관련 프로퍼티 표시 (있다면)
            
            EditorGUI.indentLevel--;
            EditorGUILayout.Space();
        }
        
        // SDF 그림자 토글 및 설정 (Face가 활성화된 경우에만 활성화 가능)
        EditorGUI.BeginDisabledGroup(!showFaceSettings);
        bool originalSDFEnabled = IsKeywordEnabled(material, "ENABLE_SDF_SHADOW");
        EditorGUI.BeginChangeCheck();
        materialEditor.ShaderProperty(enableSDFShadow, enableSDFShadow.displayName);
        if (EditorGUI.EndChangeCheck())
        {
            // 토글 상태가 변경된 경우 키워드 설정
            SetKeyword(material, "ENABLE_SDF_SHADOW", enableSDFShadow.floatValue > 0);
            showSDFSettings = enableSDFShadow.floatValue > 0;
        }
        else
        {
            // 초기 상태 설정
            showSDFSettings = originalSDFEnabled;
        }
        EditorGUI.EndDisabledGroup();
        
        // SDF 그림자 세팅 (토글이 켜진 경우에만 표시)
        if (showSDFSettings)
        {
            EditorGUI.indentLevel++;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("SDF 그림자 설정", EditorStyles.boldLabel);
            
            // SDF 텍스처 및 관련 프로퍼티 표시
            DisplayProperty(materialEditor, properties, "_SDFTexture");
            DisplayProperty(materialEditor, properties, "_SDFLerp");
            
            EditorGUI.indentLevel--;
            EditorGUILayout.Space();
        }
        
        // 알파 클리핑 토글 및 설정
        bool originalAlphaClippingEnabled = IsKeywordEnabled(material, "_UseAlphaClipping");
        EditorGUI.BeginChangeCheck();
        materialEditor.ShaderProperty(useAlphaClipping, useAlphaClipping.displayName);
        if (EditorGUI.EndChangeCheck())
        {
            SetKeyword(material, "_UseAlphaClipping", useAlphaClipping.floatValue > 0);
            showAlphaClippingSettings = useAlphaClipping.floatValue > 0;
        }
        else
        {
            showAlphaClippingSettings = originalAlphaClippingEnabled;
        }
        
        // 알파 클리핑 세팅 (토글이 켜진 경우에만 표시)
        if (showAlphaClippingSettings)
        {
            EditorGUI.indentLevel++;
            EditorGUILayout.Space();
            
            // 관련 프로퍼티 표시
            DisplayProperty(materialEditor, properties, "_Cutoff");
            
            EditorGUI.indentLevel--;
            EditorGUILayout.Space();
        }
        
        // 이미션 토글 및 설정
        bool originalEmissionEnabled = useEmission.floatValue > 0;
        EditorGUI.BeginChangeCheck();
        materialEditor.ShaderProperty(useEmission, useEmission.displayName);
        if (EditorGUI.EndChangeCheck())
        {
            showEmissionSettings = useEmission.floatValue > 0;
        }
        else
        {
            showEmissionSettings = originalEmissionEnabled;
        }
        
        // 이미션 세팅 (토글이 켜진 경우에만 표시)
        if (showEmissionSettings)
        {
            EditorGUI.indentLevel++;
            EditorGUILayout.Space();
            
            // 관련 프로퍼티 표시
            DisplayProperty(materialEditor, properties, "_EmissionColor");
            DisplayProperty(materialEditor, properties, "_EmissionMulByBaseColor");
            DisplayProperty(materialEditor, properties, "_EmissionMap");
            DisplayProperty(materialEditor, properties, "_EmissionMapChannelMask");
            
            EditorGUI.indentLevel--;
            EditorGUILayout.Space();
        }
        
        // 오클루전 토글 및 설정
        bool originalOcclusionEnabled = useOcclusion.floatValue > 0;
        EditorGUI.BeginChangeCheck();
        materialEditor.ShaderProperty(useOcclusion, useOcclusion.displayName);
        if (EditorGUI.EndChangeCheck())
        {
            showOcclusionSettings = useOcclusion.floatValue > 0;
        }
        else
        {
            showOcclusionSettings = originalOcclusionEnabled;
        }
        
        // 오클루전 세팅 (토글이 켜진 경우에만 표시)
        if (showOcclusionSettings)
        {
            EditorGUI.indentLevel++;
            EditorGUILayout.Space();
            
            // 관련 프로퍼티 표시
            DisplayProperty(materialEditor, properties, "_OcclusionStrength");
            DisplayProperty(materialEditor, properties, "_OcclusionMap");
            DisplayProperty(materialEditor, properties, "_OcclusionMapChannelMask");
            DisplayProperty(materialEditor, properties, "_OcclusionRemapStart");
            DisplayProperty(materialEditor, properties, "_OcclusionRemapEnd");
            
            EditorGUI.indentLevel--;
            EditorGUILayout.Space();
        }
        
        // 림라이트 토글 및 설정
        bool originalRimLightEnabled = IsKeywordEnabled(material, "ENABLE_RIM_LIGHT");
        EditorGUI.BeginChangeCheck();
        materialEditor.ShaderProperty(enableRimLight, enableRimLight.displayName);
        if (EditorGUI.EndChangeCheck())
        {
            SetKeyword(material, "ENABLE_RIM_LIGHT", enableRimLight.floatValue > 0);
            showRimLightSettings = enableRimLight.floatValue > 0;
        }
        else
        {
            showRimLightSettings = originalRimLightEnabled;
        }
        
        // 림라이트 세팅 (토글이 켜진 경우에만 표시)
        if (showRimLightSettings)
        {
            EditorGUI.indentLevel++;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("림라이트 설정", EditorStyles.boldLabel);
            
            // 림라이트 관련 프로퍼티 표시
            DisplayProperty(materialEditor, properties, "_RimLightOffset");
            DisplayProperty(materialEditor, properties, "_RimLightThreshold");
            DisplayProperty(materialEditor, properties, "_RimLightIntensity");
            DisplayProperty(materialEditor, properties, "_RimLightMask");
            DisplayProperty(materialEditor, properties, "_RimLightColor");
            
            EditorGUI.indentLevel--;
            EditorGUILayout.Space();
        }
        
        // 나머지 일반적인 프로퍼티들 (섹션별로 표시)
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("기본 설정", EditorStyles.boldLabel);
        DisplayProperty(materialEditor, properties, "_BaseMap");
        DisplayProperty(materialEditor, properties, "_BaseColor");
        
        //범용적인 효과들
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("범용 효과 설정", EditorStyles.boldLabel);
        DisplayProperty(materialEditor, properties, "_FresnelPower");
        DisplayProperty(materialEditor, properties, "_FresnelValue");
        DisplayProperty(materialEditor, properties, "_FresnelColor");
        
        // 추가적인 섹션들 (필요에 따라)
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
    
    // 특정 이름의 프로퍼티 찾아서 표시하는 헬퍼 함수
    private void DisplayProperty(MaterialEditor editor, MaterialProperty[] properties, string name)
    {
        MaterialProperty prop = FindProperty(name, properties, false);
        if (prop != null)
        {
            editor.ShaderProperty(prop, prop.displayName);
        }
    }
    
    // 필요한 프로퍼티 찾기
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
    
    // 키워드 활성화/비활성화 확인
    private bool IsKeywordEnabled(Material material, string keyword)
    {
        return material.IsKeywordEnabled(keyword);
    }
    
    // 키워드 설정
    private void SetKeyword(Material material, string keyword, bool state)
    {
        if (state)
            material.EnableKeyword(keyword);
        else
            material.DisableKeyword(keyword);
    }
}
#endif