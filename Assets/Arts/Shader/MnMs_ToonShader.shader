Shader "Universal Render Pipeline/ToonShader"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _ShadowSmooth ("Shadow Smoothness", Range(0.001, 0.3)) = 0.05
        _ShadowThreshold1 ("Shadow Threshold 1", Range(0, 0.5)) = 0.25
        _ShadowThreshold2 ("Shadow Threshold 2", Range(0.5, 1)) = 0.75
        _ShadowStrength ("Shadow Strength", Range(0, 1)) = 0.5
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        LOD 100

        // ───────────── ForwardLit Pass ─────────────
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            // Main light shadows, cascades, screen-based
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            // Additional light shadows
            #pragma multi_compile _ _ADDITIONAL_LIGHT_SHADOWS
            // Soft shadow quality
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"    // Core에 Shadows.hlsl, RealtimeLights.hlsl 포함 :contentReference[oaicite:1]{index=1}
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl" // GetShadowCoord, GetMainLight 등 :contentReference[oaicite:2]{index=2}

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS  : SV_POSITION;
                float2 uv           : TEXCOORD0;
                float3 normalWS     : TEXCOORD1;
                float3 positionWS   : TEXCOORD2;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float _ShadowSmooth;
                float _ShadowThreshold1;
                float _ShadowThreshold2;
                float _ShadowStrength;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;

                // 기본 변환
                VertexPositionInputs vpi = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs   npi = GetVertexNormalInputs(input.normalOS);

                output.positionHCS = vpi.positionCS;
                output.positionWS  = vpi.positionWS;
                output.normalWS    = npi.normalWS;
                output.uv          = TRANSFORM_TEX(input.uv, _MainTex);

                // 그림자 맵 좌표 계산
                //output.shadowCoords = GetShadowCoord(vpi);

                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 albedo = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);

                // Main Light 정보 (shadowAttenuation 포함)
                half4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                float3 normalWS = normalize(input.normalWS);

                float diffuse = saturate(dot(normalWS, mainLight.direction));

                // Toon 단계별 Threshold
                float shadow1 = smoothstep(_ShadowThreshold1 - _ShadowSmooth, _ShadowThreshold1 + _ShadowSmooth, diffuse);
                float shadow2 = smoothstep(_ShadowThreshold2 - _ShadowSmooth, _ShadowThreshold2 + _ShadowSmooth, diffuse);

                float toonShadow = lerp(shadow1, shadow2, 0.5);
                // Shadow Attenuation 적용
                float threshold = 0.0f;
                // toonShadow = lerp(toonShadow, mainLight.shadowAttenuation, shadowMask);

                float3 direct  = albedo.xyz * toonShadow;// * mainLight.color;
                float3 ambient = SampleSH(normalWS) * albedo.xyz;

                return half4(direct * mainLight.shadowAttenuation + ambient, 1.0);
            }
            ENDHLSL
        }

        // ───────────── ShadowCaster Pass ─────────────
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma shader_feature_local_fragment _SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A
            #pragma multi_compile_instancing
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }

        // ───────────── DepthOnly Pass ─────────────
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }

            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma shader_feature_local_fragment _SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
