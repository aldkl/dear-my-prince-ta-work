using UnityEngine;

[CreateAssetMenu(fileName = "CameraSetting", menuName = "ScriptableObjects/Camera Setting Preset")]
public class CameraSettings : ScriptableObject
{
    [System.Serializable]
    public class PositionComposerSettings
    {

        [Header("Camera Position")] 
        public float cameraDistance = 8f;
        
        
        [Header("Composition")]
        public Vector2 screenPosition = Vector2.zero;
        public Vector2 deadZoneSize = Vector2.zero;
        public Vector2 herdLimitsSize = Vector2.zero;
        public Vector2 herdLimitsOffset = Vector2.zero;
        
        [Header("Target Tracking")]
        public Vector3 targetOffset;
        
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
    public AnimationCurve targetCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
    public float defaultTargetWeight = 1f;
    public float defaultTargetRadius = 1f;
}