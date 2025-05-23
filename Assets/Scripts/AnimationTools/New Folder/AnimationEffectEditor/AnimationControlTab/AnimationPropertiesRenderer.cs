using UnityEditor;
using UnityEngine;

public class AnimationPropertiesRenderer
{
    public void DrawUpdateIntervalField(ref float updateInterval)
    {
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("파티클 업데이트 속도 설정", EditorStyles.boldLabel);
    
        EditorGUI.BeginChangeCheck();
        var newInterval = EditorGUILayout.FloatField("업데이트 간격 (초)", updateInterval);
        if (EditorGUI.EndChangeCheck())
        {
            updateInterval = Mathf.Clamp(newInterval, 0.001f, 1f);
        }
    
        EditorGUILayout.HelpBox("값이 작을수록 더 빈번하게 업데이트됩니다. 범위: 0.001 ~ 1초", MessageType.Info);
    }
    
    public void Draw(GameObject model, string[] availableClips, string selectedClip, ref float playbackSpeed, ref WrapMode selectedWrapMode)
    {
        if (availableClips.Length == 0 || string.IsNullOrEmpty(selectedClip)) return;

        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("애니메이션 속성", EditorStyles.boldLabel);

        EditorGUI.BeginChangeCheck();
        playbackSpeed = EditorGUILayout.Slider("재생 속도", playbackSpeed, 0.1f, 2f);
        if (EditorGUI.EndChangeCheck()) 
            AnimationControlSystem.Instance.SetAnimationSpeed(model, playbackSpeed);

        EditorGUI.BeginChangeCheck();
        selectedWrapMode = (WrapMode)EditorGUILayout.EnumPopup("반복 모드", selectedWrapMode);
        if (EditorGUI.EndChangeCheck()) 
            AnimationControlSystem.Instance.SetAnimationWrapMode(model, selectedWrapMode);

        EditorGUILayout.Space();
        
        var currentClip = AnimationUtils.GetAnimationClip(model, selectedClip);
        if (currentClip != null)
        {
            EditorGUI.BeginDisabledGroup(true);
            EditorGUILayout.LabelField("클립 길이", currentClip.length.ToString("F2") + " 초");
            EditorGUILayout.LabelField("프레임 레이트", currentClip.frameRate.ToString("F2") + " FPS");
            EditorGUILayout.Toggle("루프 타입", currentClip.isLooping);
            EditorGUI.EndDisabledGroup();
        }

        EditorGUILayout.EndVertical();
    }
}