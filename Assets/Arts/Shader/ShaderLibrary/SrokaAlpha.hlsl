
#pragma once

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

// Forward declare the main shared functions we'll need
#include "SimpleURPToonLitOutlineExample_Shared.hlsl"

///////////////////////////////////////////////////////////////////////////////////////
// Depth Testing Structures and Functions
///////////////////////////////////////////////////////////////////////////////////////

struct DepthTestData
{
    float3 positionWS;
    float4 positionCS;
    float deviceDepth;
    float sceneDepth;
    bool isVisible;
};

// Depth comparison with small epsilon for floating point precision
bool IsPixelVisible(float fragmentDepth, float sceneDepth)
{
    const float DEPTH_EPSILON = 0.00001;
    
    #if UNITY_REVERSED_Z
    // In reversed Z, closer objects have higher Z values
    return fragmentDepth >= (sceneDepth - DEPTH_EPSILON);
    #else
    // In standard Z, closer objects have lower Z values  
    return fragmentDepth <= (sceneDepth + DEPTH_EPSILON);
    #endif
}

// Early depth rejection - discard invisible pixels immediately
void PerformEarlyDepthTest(DepthTestData depthData)
{
    if (!depthData.isVisible)
    {
        discard;
    }
}
// Initialize depth testing data from vertex output
DepthTestData InitializeDepthTestData(Varyings input)
{
    DepthTestData depthData;
    depthData.positionWS = input.positionWSAndFogFactor.xyz;
    depthData.positionCS = input.positionCS;
    
    // Get current fragment's depth in device coordinates
    depthData.deviceDepth = input.positionCS.z / input.positionCS.w;
    
    // Sample scene depth from depth texture
    float2 screenUV = input.positionCS.xy / input.positionCS.w * 0.5 + 0.5;
    #if UNITY_REVERSED_Z
        depthData.sceneDepth = SampleSceneDepth(screenUV);
    #else
        depthData.sceneDepth = lerp(UNITY_NEAR_CLIP_VALUE, 1, SampleSceneDepth(screenUV));
    #endif
    
    // Determine if pixel should be rendered based on depth test
    depthData.isVisible = IsPixelVisible(depthData.deviceDepth, depthData.sceneDepth);
    
    return depthData;
}


///////////////////////////////////////////////////////////////////////////////////////
// Optimized Fragment Shader for Transparent Rendering
///////////////////////////////////////////////////////////////////////////////////////

// Enhanced version of ShadeFinalColor that includes depth testing
half4 ShadeFinalColorWithDepthTest(Varyings input) : SV_TARGET
{
    // Setup instance and stereo data
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    
    // Perform depth test early to avoid unnecessary computation
    DepthTestData depthData = InitializeDepthTestData(input);
    PerformEarlyDepthTest(depthData);
    
    // Continue with normal surface shading only for visible pixels
    ToonSurfaceData surfaceData = InitializeSurfaceData(input);
    ToonLightingData lightingData = InitializeLightingData(input);
    RimLightData rimlightData = InitializeRimLightData(input);
    
    // Apply all lighting calculations
    half3 color = ShadeAllLights(surfaceData, lightingData, rimlightData);
    
    #ifdef ToonShaderIsOutline
        color = ConvertSurfaceColorToOutlineColor(color);
    #endif
    
    color = ApplyFog(color, input);
    
    return half4(color, surfaceData.alpha);
}

///////////////////////////////////////////////////////////////////////////////////////
// Depth Pre-Pass Functions
///////////////////////////////////////////////////////////////////////////////////////

// Optimized depth-only vertex shader for pre-pass
Varyings DepthPrePassVertex(Attributes input)
{
    Varyings output;
    
    // Minimal vertex processing for depth pre-pass
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
    
    VertexPositionInputs vertexInput = GetVertexPositionInputs(input.positionOS);
    
    output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
    output.positionCS = vertexInput.positionCS;
    output.positionWSAndFogFactor = float4(vertexInput.positionWS, 0);
    
    return output;
}

// Depth-only fragment for pre-pass with alpha testing
void DepthPrePassFragment(Varyings input)
{
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    
    // Only perform alpha clipping if enabled
    #if _UseAlphaClipping
        half4 baseColor = GetFinalBaseColor(input);
        DoClipTestToTargetAlphaValue(baseColor.a);
    #endif
}

///////////////////////////////////////////////////////////////////////////////////////
// Utility Functions for Depth Buffer Management
///////////////////////////////////////////////////////////////////////////////////////

// Get normalized screen space UV from clip space position
float2 GetScreenSpaceUV(float4 positionCS)
{
    float2 screenUV = positionCS.xy / positionCS.w;
    screenUV = screenUV * 0.5 + 0.5;
    
    #if UNITY_UV_STARTS_AT_TOP
        screenUV.y = 1.0 - screenUV.y;
    #endif
    
    return screenUV;
}

// Sample depth texture with proper platform handling
float SampleDepthTexture(float2 screenUV)
{
    return SAMPLE_TEXTURE2D_X(_CameraDepthTexture, sampler_CameraDepthTexture, screenUV).r;
}

// Convert depth buffer value to linear depth
float ConvertToLinearDepth(float depthBufferValue, float2 screenUV)
{
    #if defined(_ORTHOGRAPHIC)
        return LinearDepthToEyeDepth(depthBufferValue);
    #else
        return LinearEyeDepth(depthBufferValue, _ZBufferParams);
    #endif
}

///////////////////////////////////////////////////////////////////////////////////////
// Debug Visualization Functions (Optional)
///////////////////////////////////////////////////////////////////////////////////////

#ifdef DEPTH_DEBUG_VISUALIZATION
// Visualize depth testing results for debugging
half3 VisualizeDepthTest(DepthTestData depthData)
{
    half3 debugColor = half3(0, 1, 0); // Green for visible
    
    if (!depthData.isVisible)
    {
        debugColor = half3(1, 0, 0); // Red for occluded
    }
    
    // Blend with depth gradient for additional visualization
    float depthGradient = saturate(depthData.deviceDepth);
    debugColor *= depthGradient;
    
    return debugColor;
}
#endif