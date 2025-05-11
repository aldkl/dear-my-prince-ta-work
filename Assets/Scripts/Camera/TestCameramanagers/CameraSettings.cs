using UnityEngine;

[CreateAssetMenu(fileName = "CameraSetting", menuName = "ScriptableObjects/Camera Setting Preset")]
public class CameraSettings : ScriptableObject
{
    [System.Serializable]
    public class PositionComposerSettings
    {
        [Header("Framing")]
        [Range(0f, 1f)] public float hardLimitsWidth = 0.2f;
        [Range(0f, 1f)] public float hardLimitsHeight = 0.3f;
        [Range(0f, 2f)] public float deadZoneWidth = 0.07f;
        [Range(0f, 2f)] public float deadZoneHeight = 0.27f;
        
        [Header("Target Tracking")]
        public Vector3 targetOffset;
        
        [Header("Composition")]
        [Range(-0.5f, 0.5f)] public float biasX = 0f;
        [Range(-0.5f, 0.5f)] public float biasY = 0f;
        public bool centerOnActivate = true;
        
    }
    
    [System.Serializable]
    public class TransitionSettings
    {
        public AnimationCurve transitionCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
        [Range(0f, 5f)] public float duration = 0.5f;
    }
    
    [Header("Position Composer Settings")]
    public PositionComposerSettings composerSettings = new PositionComposerSettings();
    
    [Header("Transition Settings")]
    public TransitionSettings transitionSettings = new TransitionSettings();
    
    [Header("Target Settings")]
    public float defaultTargetWeight = 1f;
    public float defaultTargetRadius = 1f;
}