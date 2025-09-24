using UnityEngine;

[CreateAssetMenu(fileName = "FogLightSettingsSO", menuName = "ScriptableObjects/FogLightSettingsSO")]
public class FogLightSettingsSO : ScriptableObject
{
    [Header("Fog Settings")]
    public bool enableFogOnTrigger = true;
    public float fogStartDistance = 10f;
    public float fogEndDistance = 50f;
    public Color fogColor = Color.gray;

    [Header("Directional Light Settings")]
    public float lightIntensity = 1.2f;
    public Color lightColor = Color.white;
    public Texture cookie;

    [Header("Animation Settings")]
    public float transitionDuration = 2f;
    public AnimationCurve transitionCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
}