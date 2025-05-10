using UnityEngine;

[CreateAssetMenu(fileName = "CameraSetting", menuName = "ScriptableObjects/Camera Setting Preset")]
public class CameraSettings : ScriptableObject
{
    [System.Serializable]
    public class PositionComposerSettings
    {
        [Header("Framing")]
        [Range(0f, 1f)] public float deadZoneWidth = 0.1f;
        [Range(0f, 1f)] public float deadZoneHeight = 0.1f;
        [Range(0f, 2f)] public float softZoneWidth = 0.8f;
        [Range(0f, 2f)] public float softZoneHeight = 0.5f;
        
        [Header("Composition")]
        [Range(-0.5f, 0.5f)] public float biasX = 0f;
        [Range(-0.5f, 0.5f)] public float biasY = 0f;
        public bool centerOnActivate = true;
        
        // Damping 제거 - Cinemachine 3.x에서는 다르게 처리됨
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