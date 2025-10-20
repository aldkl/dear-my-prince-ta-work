using UnityEngine;
using UnityEngine.Rendering;

[CreateAssetMenu(fileName = "FogLightSettingsSO", menuName = "ScriptableObjects/FogLightSettingsSO")]
public class FogLightSettingsSO : ScriptableObject
{
    [Header("Fog Settings")]
    public bool  enableFogOnTrigger = true;
    public float fogStartDistance   = 10f;
    public float fogEndDistance     = 50f;
    public Color fogColor           = Color.gray;

    [Header("Directional Light Settings")]
    public float   lightIntensity = 1.2f;
    public Color   lightColor     = Color.white;
    public Texture cookie;

    [Header("Environment Lighting (RenderSettings.Ambient)")]
    [Tooltip("Skybox / Gradient(Trilight) / Color(Flat)")]
    public AmbientMode ambientMode = AmbientMode.Trilight;

    [Tooltip("Gradient 모드에서 사용")]
    [ColorUsage(false, true)] public Color ambientSkyColor     = new Color(0.9646866f, 0.8631574f, 0.5647117f, 1f);
    [ColorUsage(false, true)] public Color ambientEquatorColor = new Color(0.1620294f, 0.2961383f, 0.7912982f, 1f);
    [ColorUsage(false, true)] public Color ambientGroundColor  = new Color(0.0f, 0.0f, 0.0f, 1f);

    [Tooltip("Color(Flat) 모드에서 사용")]
    [ColorUsage(false, true)] public Color ambientLight = Color.gray;

    [Tooltip("Skybox 모드에서 사용(Intensity Multiplier)")]
    [Min(0f)] public float ambientIntensity = 1.0f;

    [Header("Animation Settings")]
    public float          transitionDuration = 0f;
    public AnimationCurve transitionCurve    = AnimationCurve.EaseInOut(0, 0, 1, 1);
}