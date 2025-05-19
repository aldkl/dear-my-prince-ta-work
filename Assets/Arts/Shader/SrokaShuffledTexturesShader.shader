Shader "Sroka/ShuffledTexturesShader"
{
    Properties
    {
        _Texture1 ("Texture 1", 2D) = "white" {}
        _Texture2 ("Texture 2", 2D) = "white" {}
        _Texture3 ("Texture 3", 2D) = "white" {}
        _Texture4 ("Texture 4", 2D) = "white" {}
        _TileSize ("Tile Size", Vector) = (1,1,0,0)
        _TilesPerUnit ("Tile Per Unit", float) = 1
        _RandomSeed ("Random Seed", Float) = 42
        _SeamFix ("Seam Fix", Range(0.0, 0.01)) = 0.001
        [Toggle(USE_WORLD_SPACE)] _UseWorldSpace("Use World Space (Scale Independent)", Float) = 1
    }

    SubShader
    {
        Tags
        {
            "RenderType"="Opaque"
        }
        LOD 100

        Pass
        {
            HLSLPROGRAM
            #pragma target 2.0
            
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature USE_WORLD_SPACE

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            
            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
                float3 worldPos : TEXCOORD1;
            };

            TEXTURE2D(_Texture1);
            TEXTURE2D(_Texture2);
            TEXTURE2D(_Texture3);
            TEXTURE2D(_Texture4);
            SAMPLER(sampler_Texture1);
            SAMPLER(sampler_Texture2);
            SAMPLER(sampler_Texture3);
            SAMPLER(sampler_Texture4);
            
            float4 _Texture1_ST;
            float4 _Texture2_ST;
            float4 _Texture3_ST;
            float4 _Texture4_ST;
            float2 _TileSize;
            float _TilesPerUnit;
            float _RandomSeed;
            float _SeamFix;
            

            // Simple hash function
            float hash(float2 p)
            {
                p = frac(p * float2(123.34, 345.45));
                p += dot(p, p + 34.345);
                return frac(p.x * p.y);
            }

            // Function to determine texture index from 2D coordinates
            float getTextureIndex(float2 gridPos)
            {
                // Generate hash based on grid position and seed
                float h = hash(gridPos + _RandomSeed);

                // Convert hash to 0-3 range index
                return floor(h * 4);
            }

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = TransformObjectToHClip(v.vertex);
                
                // Calculate world position
                o.worldPos = TransformObjectToWorld(v.vertex.xyz);
                
                // Set UV coordinates
                o.uv = v.uv * _TilesPerUnit;
                
                return o;
            }

            // Helper function to sample texture with safe bilinear filtering
            half4 sampleTextureSafe(TEXTURE2D(tex), SAMPLER(samp), float2 uv, float2 gridPos, float textureIndex, float matchIndex)
            {
                // Only sample if this is the correct texture for this tile
                if (abs(textureIndex - matchIndex) < 0.1)
                {
                    // Use standard texture sampling
                    return SAMPLE_TEXTURE2D(tex, samp, uv);
                }
                return 0;
            }

            half4 frag(v2f i) : SV_Target
            {
                float2 tileUV;
                float2 gridPos;
                float2 inTileUV;
                
                #if defined(USE_WORLD_SPACE)
                    // Use world XZ coordinates for tiling (scale independent)
                    tileUV = i.worldPos.xz * _TilesPerUnit;
                #else
                    // Use existing UV coordinates (affected by scale)
                    tileUV = i.uv;
                #endif
                
                // Calculate current grid position
                gridPos = floor(tileUV / _TileSize);
                
                // Calculate local UV coordinates within the tile
                inTileUV = frac(tileUV / _TileSize);
                
                // Calculate the texture index for current grid position
                float textureIndex = getTextureIndex(gridPos);
                
                // Check if we're near a tile boundary
                float2 distFromEdge = min(inTileUV, 1.0 - inTileUV);
                float edgeFactor = min(distFromEdge.x, distFromEdge.y);

                
                
                // If we're very close to an edge, use the same texture as neighboring tiles
                // to avoid seams during texture filtering
                if (edgeFactor < _SeamFix)
                {
                    // Sample all relevant textures
                    half4 tex1 = sampleTextureSafe(_Texture1, sampler_Texture1, inTileUV, gridPos, textureIndex, 0);
                    half4 tex2 = sampleTextureSafe(_Texture2, sampler_Texture2, inTileUV, gridPos, textureIndex, 1);
                    half4 tex3 = sampleTextureSafe(_Texture3, sampler_Texture3, inTileUV, gridPos, textureIndex, 2);
                    half4 tex4 = sampleTextureSafe(_Texture4, sampler_Texture4, inTileUV, gridPos, textureIndex, 3);
                    
                    // Combine textures based on texture index
                    return tex1 + tex2 + tex3 + tex4;
                }
                else
                {
                    // Smooth bilinear sampling for the interior of tiles
                    // Sample all textures
                    half4 tex1 = SAMPLE_TEXTURE2D(_Texture1, sampler_Texture1, inTileUV);
                    half4 tex2 = SAMPLE_TEXTURE2D(_Texture2, sampler_Texture2, inTileUV);
                    half4 tex3 = SAMPLE_TEXTURE2D(_Texture3, sampler_Texture3, inTileUV);
                    half4 tex4 = SAMPLE_TEXTURE2D(_Texture4, sampler_Texture4, inTileUV);
                    
                    // Apply texture selection based on index (without conditionals)
                    half4 result = 0;
                    result += tex1 * (textureIndex < 0.5);
                    result += tex2 * (textureIndex >= 0.5 && textureIndex < 1.5);
                    result += tex3 * (textureIndex >= 1.5 && textureIndex < 2.5);
                    result += tex4 * (textureIndex >= 2.5);
                    
                    
                    
                    
                    
                    return result;
                }
            }

            
            ENDHLSL
        }

        // ShadowCaster pass. Used for rendering URP's shadowmaps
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

            #pragma vertex VertexShaderWork
            #pragma fragment AlphaClipAndLODTest

            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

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

            
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #define ToonShaderApplyShadowBiasFix

            #include "shaderLibrary/SimpleURPToonLitOutlineExample_Shared.hlsl"
            ENDHLSL
        }

        // DepthOnly pass. Used for rendering URP's offscreen depth prepass
        Pass
        {
            Name "DepthOnly"
            Tags
            {
                "LightMode" = "DepthOnly"
            }

            ZWrite On
            ZTest LEqual            
            ColorMask R
            Cull Off

            HLSLPROGRAM
            #pragma target 2.0

            #pragma vertex VertexShaderWork
            #pragma fragment DepthOnlyFragment

            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE

            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            #define ToonShaderIsOutline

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

            ZWrite On
            ZTest LEqual            
            ColorMask RGBA
            Cull Off

            HLSLPROGRAM
            #pragma target 2.0

            #pragma vertex VertexShaderWork
            #pragma fragment DepthNormalsFragment

            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"

            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE

            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            #include "shaderLibrary/SimpleURPToonLitOutlineExample_Shared.hlsl"
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}