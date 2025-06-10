Shader "Sroka/SrokaURPToonAlpha"
{
      Properties
      {
          [Header(Base Color)]
          [MainTexture]_BaseMap("Base Map", 2D) = "white" {}
          [HDR][MainColor]_BaseColor("Base Color", Color) = (1,1,1,1)
          
          [Header(Alpha Clipping)]
          [Toggle(_UseAlphaClipping)]_UseAlphaClipping("Enable?", Float) = 0
          _Cutoff("    Cutoff", Range(0.0, 1.0)) = 0.5
  
          [Header(Emission)]
          [Toggle]_UseEmission("Enable?", Float) = 0
          [HDR] _EmissionColor("    Color", Color) = (0,0,0)
          _EmissionMulByBaseColor("    Mul Base Color", Range(0,1)) = 0
          [NoScaleOffset]_EmissionMap("    Emission Map", 2D) = "white" {}
          _EmissionMapChannelMask("        ChannelMask", Vector) = (1,1,1,0)
  
          [Header(Occlusion)]
          [Toggle]_UseOcclusion("Enable?", Float) = 0
          _OcclusionStrength("    Strength", Range(0.0, 1.0)) = 1.0
          [NoScaleOffset]_OcclusionMap("    OcclusionMap", 2D) = "white" {}
          _OcclusionMapChannelMask("        ChannelMask", Vector) = (1,0,0,0)
          _OcclusionRemapStart("        RemapStart", Range(0,1)) = 0
          _OcclusionRemapEnd("        RemapEnd", Range(0,1)) = 1
  
          [Header(Indirect Light)]
          _IndirectLightMinColor("최소 색상", Color) = (0.1,0.1,0.1,1) // 라이트 프로브가 베이크되지 않은 경우 완전히 검은색이 되는 것을 방지할 수 있음
          _IndirectLightMultiplier("배율", Range(0,1)) = 1
  
          [Header(Direct Light)]
          _DirectLightMultiplier("Brightness", Range(0,1)) = 1
          _CelShadeMidPoint("MidPoint", Range(-1,1)) = -0.5
          _CelShadeSoftness("Softness", Range(0,1)) = 0.05
          _MainLightIgnoreCelShade("Remove Shadow", Range(0,1)) = 0
  
          [Header(Additional Light)]
          _AdditionalLightIgnoreCelShade("Remove Shadow", Range(0,1)) = 0.9
          _AdditionalLightIntensity("Light Intensity", Range(0,1)) = 0.25
          
          [Header(Shadow Mapping)]
          _ReceiveShadowMappingAmount("Strength", Range(0,1)) = 0.65
          _ShadowMapColor("    Shadow Color", Color) = (1,0.825,0.78)
          _ReceiveShadowMappingPosOffset("    Depth Bias", Float) = 0
  
          [Header(Outline)]
          _OutlineWidth("Width", Range(0,4)) = 1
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
              "RenderPipeline" = "UniversalPipeline"
              "RenderType" = "Opaque"
              "IgnoreProjector" = "True"
              "UniversalMaterialType" = "ComplexLit"
              "Queue"="Transparent"
          }
  
          LOD 100
  
          // 모든 패스에서 중복된 hlsl 코드를 이 HLSLINCLUDE 섹션으로 추출할 수 있습니다. 중복 코드가 적을수록 오류도 적어집니다.
          HLSLINCLUDE
          // 모든 패스에 이 키워드가 필요합니다
          #pragma shader_feature_local_fragment _UseAlphaClipping
          ENDHLSL
  

        // DepthOnly pass - 투명 오브젝트에서는 보통 필요하지 않지만, 특정 경우에 사용될 수 있음
          Pass
          {
              Name "DepthOnly"
              Tags
              {
                  "LightMode" = "DepthOnly"
              }
  
              // -------------------------------------
              // Render State Commands
              ZWrite On
              ZTest LEqual           
              ColorMask R
              Cull Off
  
              HLSLPROGRAM
              #pragma target 2.0
  
              // -------------------------------------
              // Shader Stages
              #pragma vertex VertexShaderWork
              #pragma fragment DepthOnlyFragment
  
              // -------------------------------------
              // Material Keywords
              // (필요한 모든 shader_feature가 이미 SubShader 레벨 HLSLINCLUDE 블록에 정의됨)
  
              // -------------------------------------
              // Unity defined keywords
              #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
  
              //--------------------------------------
              // GPU Instancing
              #pragma multi_compile_instancing
              #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
  
              //--------------------------------------
              // Defines
              #define ToonShaderIsOutline
              #define TOON_SHADER_TRANSPARENT
  
              // -------------------------------------
              // Includes
              #include "shaderLibrary/SimpleURPToonLitOutlineExample_Shared.hlsl"
              ENDHLSL
          }

          // [#0 패스 - ForwardLit]
          // Forward 전용 패스.
          // 지연 렌더링(deferred rendering)을 위한 불투명 forward 대체 역할도 합니다.
          // GI, 모든 조명, 그림자, 발광, 안개를 단일 패스에서 음영 처리합니다.
          // 기본 파이프라인의 forward 렌더러와 비교하여, URP forward 렌더러는
          // 다중 조명이 있는 장면을 더 적은 드로우 콜과 더 적은 오버드로우로 렌더링합니다.
          Pass
          {
              Name "ForwardLit"
              Tags
              {
                  "LightMode" = "UniversalForward"
              }
  
              // -------------------------------------
              // 렌더 상태 명령
              // 투명 블렌딩 설정
              Blend SrcAlpha OneMinusSrcAlpha
              ZWrite Off
              Cull Off
              ZTest LEqual
  
              HLSLPROGRAM
              #pragma target 2.0
  
              // -------------------------------------
              // 셰이더 스테이지
              #pragma vertex VertexShaderWork
              #pragma fragment ShadeFinalColor
  
              // -------------------------------------
              // 머티리얼 키워드
              // (필요한 모든 shader_feature가 이미 공유 SubShader 레벨 HLSL 블록으로 추출되었습니다)
  
              // -------------------------------------
              // 유니버설 파이프라인 키워드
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
              #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
  
              // -------------------------------------
              // Unity 정의 키워드
              #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
              #pragma multi_compile _ SHADOWS_SHADOWMASK
              #pragma multi_compile _ DIRLIGHTMAP_COMBINED
              #pragma multi_compile _ LIGHTMAP_ON
              #pragma multi_compile _ DYNAMICLIGHTMAP_ON
              #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
              #pragma multi_compile_fog
              #pragma multi_compile_fragment _ DEBUG_DISPLAY
  
              //--------------------------------------
              // GPU 인스턴싱
              #pragma multi_compile_instancing
              #pragma instancing_options renderinglayer
              #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
  
              //--------------------------------------
              // 정의
              // 투명 셰이더 정의 추가
              #define TOON_SHADER_TRANSPARENT
              
              // -------------------------------------
              // 포함 파일
              #include "shaderLibrary/SimpleURPToonLitOutlineExample_Shared.hlsl"
              ENDHLSL
          }
  
          // [#1 패스 - 외곽선]
          Pass
          {
              Name "Outline"
              Tags
              {
                  // 외곽선 패스는 커스텀 렌더 피처를 통해 렌더링되어야 합니다
              }
  
              // -------------------------------------
              // 렌더 상태 명령
              // 투명 블렌딩 설정
              Blend SrcAlpha OneMinusSrcAlpha
              ZWrite Off
              Cull Front
              ZTest LEqual
  
              HLSLPROGRAM
              #pragma target 2.0
  
              // -------------------------------------
              // 셰이더 스테이지
              #pragma vertex VertexShaderWork
              #pragma fragment ShadeFinalColor
  
              // -------------------------------------
              // 머티리얼 키워드
              // (필요한 모든 shader_feature가 이미 공유된 SubShader 레벨 HLSL 블록으로 추출되었습니다)
  
              // -------------------------------------
              // Universal Pipeline 키워드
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
              #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
  
              // -------------------------------------
              // Unity 정의 키워드
              #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
              #pragma multi_compile _ SHADOWS_SHADOWMASK
              #pragma multi_compile _ DIRLIGHTMAP_COMBINED
              #pragma multi_compile _ LIGHTMAP_ON
              #pragma multi_compile _ DYNAMICLIGHTMAP_ON
              #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
              #pragma multi_compile_fog
              #pragma multi_compile_fragment _ DEBUG_DISPLAY
  
              //--------------------------------------
              // GPU 인스턴싱
              #pragma multi_compile_instancing
              #pragma instancing_options renderinglayer
              #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
  
              //--------------------------------------
              // 정의
              #define ToonShaderIsOutline
              #define TOON_SHADER_TRANSPARENT
  
              // -------------------------------------
              // 포함 파일
              #include "shaderLibrary/SimpleURPToonLitOutlineExample_Shared.hlsl"
              ENDHLSL
          }
  
          // ShadowCaster pass - 투명 오브젝트는 보통 그림자를 생성하지 않지만, 필요하다면 유지
          Pass
          {
              Name "ShadowCaster"
              Tags
              {
                  "LightMode" = "ShadowCaster"
              }
  
              // -------------------------------------
              // Render State Commands
              ZWrite On
              ZTest LEqual           
              ColorMask 0
              Cull Off
  
              HLSLPROGRAM
              #pragma target 2.0
  
              // -------------------------------------
              // Shader Stages
              #pragma vertex VertexShaderWork
              #pragma fragment AlphaClipAndLODTest
  
              // -------------------------------------
              // Material Keywords
              // (필요한 모든 shader_feature가 이미 SubShader 레벨 HLSLINCLUDE 블록에 정의됨)
  
              //--------------------------------------
              // GPU Instancing
              #pragma multi_compile_instancing
              #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
  
              // -------------------------------------
              // Unity defined keywords
              #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
              #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
  
              //--------------------------------------
              // Defines
              #define ToonShaderApplyShadowBiasFix
              #define TOON_SHADER_TRANSPARENT
  
              // -------------------------------------
              // Includes
              #include "shaderLibrary/SimpleURPToonLitOutlineExample_Shared.hlsl"
              ENDHLSL
          }
  
          
  
          // DepthNormalsOnly pass
          Pass
          {
              Name "DepthNormalsOnly"
              Tags
              {
                  "LightMode" = "DepthNormalsOnly"
              }
  
              // -------------------------------------
              // Render State Commands
              ZWrite On
              ZTest LEqual           
              ColorMask RGBA
              Cull Off
  
              HLSLPROGRAM
              #pragma target 2.0
  
              // -------------------------------------
              // Shader Stages
              #pragma vertex VertexShaderWork
              #pragma fragment DepthNormalsFragment
  
              // -------------------------------------
              // Material Keywords
              // (필요한 모든 shader_feature가 이미 SubShader 레벨 HLSLINCLUDE 블록에 정의됨)
  
              // -------------------------------------
              // Universal Pipeline keywords
              #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
              #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
  
              // -------------------------------------
              // Unity defined keywords
              #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
  
              //--------------------------------------
              // GPU Instancing
              #pragma multi_compile_instancing
              #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
  
              //--------------------------------------
              // Defines
              #define TOON_SHADER_TRANSPARENT
  
              // -------------------------------------
              // Includes
              #include "shaderLibrary/SimpleURPToonLitOutlineExample_Shared.hlsl"
              ENDHLSL
          }
      }
  
      FallBack "Hidden/Universal Render Pipeline/FallbackError"
  
      // Custom editor is possible! We recommend checking out LWGUI(https://github.com/JasonMa0012/LWGUI)
      //CustomEditor "LWGUI.LWGUI"
}