Shader "Sroka/SrokaURPToon_WorldTriplanar"
{
    Properties
    {
        [Header(Base Color)]
        [MainTexture]_BaseMap("Base Map", 2D) = "white" {}
        [HDR][MainColor]_BaseColor("Base Color", Color) = (1,1,1,1)

        
        [Header(World Triplanar Mapping)]
        _WorldTiling("World Tiling Scale", Float) = 0.2
        _WorldOffsetY("World Tiling OffsetY", Float) = 0.0
        _WorldOffsetZ("World Tiling OffsetZ", Float) = 0.0
        _TriplanarBlendSharpness("Triplanar Blend Sharpness", Range(1,8)) = 4
        _BottomFadeHeight("Bottom Fade Height (World Y)", Float) = 0.0
        _BottomFadeRange("Bottom Fade Range", Float) = 1.0
        [HDR]_BottomColor("Bottom Blend Color", Color) = (0.3,0.5,0.6,1)
        
        
        
        [Header(Alpha Clipping)]
        [Toggle(_UseAlphaClipping)] _UseAlphaClipping("Enable?", Float) = 0
        _Cutoff("    Cutoff", Range(0.0, 1.0)) = 0.5
        [Toggle]_UseDither("   Enable Dither", Float) = 0
        _DitherMinDist("      Min Dist", Range(0.001, 100)) = 0.5
        _DitherMaxDist("      Max Dist", Range(0.001, 100)) = 2
        [Toggle]_UseDitherSlide("   Use Slider", Float) = 0
        _DitherSlider("   Slider", Range(0.0, 1.0)) = 0.5

        [Header(Emission)]
        [Toggle]_UseEmission("Enable?", Float) = 0
        [HDR]_EmissionColor("    Color", Color) = (0,0,0)
        _EmissionMulByBaseColor("    Mul Base Color", Range(0,1)) = 0
        [NoScaleOffset]_EmissionMap("    Emission Map", 2D) = "white" {}
        _EmissionMapChannelMask("        ChannelMask", Vector) = (1,1,1,0)

        [Header(Normal Map)]
        [NoScaleOffset]_NormalMap("Normal Map", 2D) = "bump" {}
        _NormalStrength("Normal Strength", Range(-10.0, 10.0)) = 1.0
        
        [Header(Occlusion)]
        [Toggle]_UseOcclusion("Enable?", Float) = 0
        _OcclusionStrength("    Strength", Range(0.0, 1.0)) = 1.0
        [NoScaleOffset]_OcclusionMap("    OcclusionMap", 2D) = "white" {}
        _OcclusionMapChannelMask("        ChannelMask", Vector) = (1,0,0,0)
        _OcclusionRemapStart("        RemapStart", Range(0,1)) = 0
        _OcclusionRemapEnd("        RemapEnd", Range(0,1)) = 1
        
        [Header(Indirect Light)]
        _IndirectLightMinColor("Min Color", Color) = (0.1,0.1,0.1,1)
        _IndirectLightMultiplier("Multiplier", Range(0,1)) = 1

        [Header(Direct Light)]
        _DirectLightMultiplier("Brightness", Range(0,1)) = 1
        _CelShadeMidPoint("MidPoint", Range(-1,1)) = -0.5
        _CelShadeSoftness("Softness", Range(0,1)) = 0.05
        _MainLightIgnoreCelShade("Remove Shadow", Range(0,1)) = 0
        [Toggle]_UseSpec("Use Specular",Float) = 0
        _Smoothness("Smoothness", Range(0,1)) = 0.5
        _SpecColor("Specular Color", Color) = (1,1,1,1)

        [Header(Additional Light)]
        _AdditionalLightIgnoreCelShade("Remove Shadow", Range(0,1)) = 0.9
        _AdditionalLightIntensity("Light Intensity", Range(0,1)) = 1
        
        [Header(Shadow Mapping)]
        _ReceiveShadowMappingAmount("Strength", Range(0,1)) = 0.65
        _ShadowMapColor("    Shadow Color", Color) = (0.6890797,0.8555369,0.8962264)
        _ReceiveShadowMappingPosOffset("    Depth Bias", Float) = 0

        [Header(Outline)]
        _OutlineWidth("Width", Range(0,100)) = 1
        _OutlineColor("Color", Color) = (0.5,0.5,0.5,1)

        [Header(Outline ZOffset)]
        _OutlineZOffset("ZOffset (View Space)", Range(0,1)) = 0.0001
        [NoScaleOffset]_OutlineZOffsetMaskTex("    Mask (black is apply ZOffset)", 2D) = "black" {}
        _OutlineZOffsetMaskRemapStart("    RemapStart", Range(0,1)) = 0
        _OutlineZOffsetMaskRemapEnd("    RemapEnd", Range(0,1)) = 1

    }

    SubShader
    {
        Tags
        {
            "RenderPipeline"="UniversalPipeline"
            "RenderType"="Opaque"
            "IgnoreProjector"="True"
            "UniversalMaterialType"="ComplexLit"
            "Queue"="Geometry"
        }

        LOD 100

        HLSLINCLUDE
            #pragma shader_feature_local_fragment _UseAlphaClipping

            // 기타 원본 HLSLINCLUDE에 있던 주석/설명/pragma 등 그대로 유지
        ENDHLSL

        // ---------- PASS 0: ForwardLit ----------
        Pass
        {
            Name "UniversalForwardOnly"
            Tags { "LightMode"="UniversalForwardOnly" }

            Blend One Zero
            ZWrite On
            Cull Off
            ZTest LEqual

            HLSLPROGRAM
            #pragma target 2.0

            #pragma vertex   VertexShaderWork
            #pragma fragment ShadeFinalColor

            // URP / instancing / multi_compile 등 원본과 동일
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _DBUFFER_MRT1 _DBUFFER_MRT2 _DBUFFER_MRT3
            #pragma multi_compile_fragment _ _LIGHT_LAYERS
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _FORWARD_PLUS

            #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ DYNAMICLIGHTMAP_ON
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
            #pragma multi_compile_fog
            #pragma multi_compile_fragment _ DEBUG_DISPLAY

            #pragma multi_compile_instancing
            #pragma instancing_options renderinglayer
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            // 여기서 include를 새 shared (WorldTriplanar 버전)로 교체
            #include "shaderLibrary/SimpleURPToonLitOutlineExample_Shared_WorldTriplanar.hlsl"
            ENDHLSL
        }

        // ---------- PASS 1: Outline ----------
        Pass
        {
            Name "Outline"
            // LightMode 비워둬야 URP가 그냥 커스텀 패스로 그려줌

            Blend One Zero
            ZWrite On
            Cull Front
            ZTest LEqual

            HLSLPROGRAM
            #pragma target 2.0

            #pragma vertex   VertexShaderWork
            #pragma fragment ShadeFinalColor

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _DBUFFER_MRT1 _DBUFFER_MRT2 _DBUFFER_MRT3
            #pragma multi_compile_fragment _ _LIGHT_LAYERS
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _FORWARD_PLUS

            #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ DYNAMICLIGHTMAP_ON
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
            #pragma multi_compile_fog
            #pragma multi_compile_fragment _ DEBUG_DISPLAY

            #pragma multi_compile_instancing
            #pragma instancing_options renderinglayer
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            // Outline 패스에서는 VertexShaderWork/ ShadeFinalColor 안에서
            // ToonShaderIsOutline define로 외곽선 색, 두께 처리함 (원본과 동일)
            #define ToonShaderIsOutline

            #include "shaderLibrary/SimpleURPToonLitOutlineExample_Shared_WorldTriplanar.hlsl"
            ENDHLSL
        }

        // ---------- PASS 2: ShadowCaster ----------
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Off

            HLSLPROGRAM
            #pragma target 2.0

            #pragma vertex   VertexShaderWork
            #pragma fragment AlphaClipAndLODTest

            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            // ShadowCaster 패스 특수 보정(#define ToonShaderApplyShadowBiasFix)은 유지
            #define ToonShaderApplyShadowBiasFix

            #include "shaderLibrary/SimpleURPToonLitOutlineExample_Shared_WorldTriplanar.hlsl"
            ENDHLSL
        }

        // ---------- PASS 3: DepthOnly ----------
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }

            ZWrite On
            ZTest LEqual
            ColorMask R
            Cull Off

            HLSLPROGRAM
            #pragma target 2.0

            #pragma vertex   VertexShaderWork
            #pragma fragment DepthOnlyFragment

            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            // Outline 영역도 depth에 찍히도록 하는 define은 기존과 동일하게 유지
            #define ToonShaderIsOutline

            #include "shaderLibrary/SimpleURPToonLitOutlineExample_Shared_WorldTriplanar.hlsl"
            ENDHLSL
        }

        // ---------- PASS 4: DepthNormalsOnly ----------
        Pass
        {
            Name "DepthNormalsOnly"
            Tags { "LightMode"="DepthNormalsOnly" }

            ZWrite On
            ZTest LEqual
            ColorMask RGBA
            Cull Off

            HLSLPROGRAM
            #pragma target 2.0

            #pragma vertex   VertexShaderWork
            #pragma fragment DepthNormalsFragment

            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            #include "shaderLibrary/SimpleURPToonLitOutlineExample_Shared_WorldTriplanar.hlsl"
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
