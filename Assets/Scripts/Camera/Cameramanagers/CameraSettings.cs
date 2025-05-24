using UnityEngine;

using UnityEditor;
[CreateAssetMenu(fileName = "CameraSetting", menuName = "ScriptableObjects/Camera Setting Preset")]
public class CameraSettings : ScriptableObject
{
    [System.Serializable]
    public class PositionComposerSettings
    {
        [Header("Camera Distance")]
        public bool useCameraDistance = false;
        [ConditionalHide("useCameraDistance")]
        public float cameraDistance = 8f;
        
        [Header("Composition - Screen Position")]
        public bool useScreenPosition = false;
        [ConditionalHide("useScreenPosition")]
        public Vector2 screenPosition = Vector2.zero;
        
        [Header("Composition - Dead Zone")]
        public bool useDeadZone = false;
        [ConditionalHide("useDeadZone")]
        public Vector2 deadZoneSize = Vector2.zero;
        
        [Header("Composition - Herd Limits")]
        public bool useHerdLimits = false;
        [ConditionalHide("useHerdLimits")]
        public Vector2 herdLimitsSize = Vector2.zero;
        [ConditionalHide("useHerdLimits")]
        public Vector2 herdLimitsOffset = Vector2.zero;
        
        [Header("Target Tracking")]
        public bool useTargetOffset = false;
        [ConditionalHide("useTargetOffset")]
        public Vector3 targetOffset;
        
        public bool useCenterOnActivate = false;
        [ConditionalHide("useCenterOnActivate")]
        public bool centerOnActivate = true;
    }
    
    [System.Serializable]
    public class TransitionSettings
    {
        public bool useTransitionSettings = false;
        [ConditionalHide("useTransitionSettings")]
        public AnimationCurve transitionCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
        [ConditionalHide("useTransitionSettings")]
        [Range(0f, 5f)] public float duration = 0.5f;
    }
    
    [Header("Position Composer Settings")]
    public PositionComposerSettings composerSettings = new PositionComposerSettings();
    
    [Header("Transition Settings")]
    public TransitionSettings transitionSettings = new TransitionSettings();
    
    [Header("Target Settings")]
    public bool useTargetSettings = false;
    [ConditionalHide("useTargetSettings")]
    public AnimationCurve targetCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
    [ConditionalHide("useTargetSettings")]
    public float defaultTargetWeight = 1f;
    [ConditionalHide("useTargetSettings")]
    public float defaultTargetRadius = 1f;
}

// ConditionalHide Attribute를 위한 클래스들
public class ConditionalHideAttribute : PropertyAttribute
{
    public string ConditionalSourceField = "";
    
    public ConditionalHideAttribute(string conditionalSourceField)
    {
        this.ConditionalSourceField = conditionalSourceField;
    }
}

#if UNITY_EDITOR

[CustomPropertyDrawer(typeof(ConditionalHideAttribute))]
public class ConditionalHidePropertyDrawer : PropertyDrawer
{
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        ConditionalHideAttribute condHAtt = (ConditionalHideAttribute)attribute;
        bool enabled = GetConditionalHideAttributeResult(condHAtt, property);
        
        if (enabled)
        {
            EditorGUI.PropertyField(position, property, label, true);
        }
    }
    
    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        ConditionalHideAttribute condHAtt = (ConditionalHideAttribute)attribute;
        bool enabled = GetConditionalHideAttributeResult(condHAtt, property);
        
        if (enabled)
        {
            return EditorGUI.GetPropertyHeight(property, label);
        }
        else
        {
            return -EditorGUIUtility.standardVerticalSpacing;
        }
    }
    
    private bool GetConditionalHideAttributeResult(ConditionalHideAttribute condHAtt, SerializedProperty property)
    {
        bool enabled = true;
        string propertyPath = property.propertyPath;
        string conditionPath = propertyPath.Replace(property.name, condHAtt.ConditionalSourceField);
        SerializedProperty sourcePropertyValue = property.serializedObject.FindProperty(conditionPath);
        
        if (sourcePropertyValue != null)
        {
            enabled = sourcePropertyValue.boolValue;
        }
        
        return enabled;
    }
}
#endif