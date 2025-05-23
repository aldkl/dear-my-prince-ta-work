using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class SequenceControlsRenderer
{
    public void Draw(GameObject model, List<AnimationSequenceTab.SequenceItem> sequenceItems, 
                    ref bool isPlaying, ref bool isPaused, ref int currentItemIndex, 
                    ref float playbackSpeed, AnimationSequenceTab sequenceTab)
    {
        if (sequenceItems.Count == 0) return;
        
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("시퀀스 제어", EditorStyles.boldLabel);
        
        EditorGUILayout.BeginHorizontal();
        
        // 재생 버튼
        if (GUILayout.Button(EditorGUIUtility.IconContent("Animation.Play"), GUILayout.Width(40), GUILayout.Height(24)))
        {
            if (!isPlaying)
            {
                sequenceTab.PlaySequence();
            }
            else if (isPaused)
            {
                sequenceTab.PauseSequence(false);
            }
        }
        
        // 일시정지 버튼
        if (GUILayout.Button(EditorGUIUtility.IconContent("PauseButton"), GUILayout.Width(40), GUILayout.Height(24)))
        {
            if (isPlaying)
            {
                sequenceTab.PauseSequence(!isPaused);
            }
        }
        
        // 정지 버튼
        if (GUILayout.Button(EditorGUIUtility.IconContent("d_Record Off"), GUILayout.Width(40), GUILayout.Height(24)))
        {
            sequenceTab.StopSequence();
        }
        
        EditorGUILayout.EndHorizontal();
        
        // 현재 재생 정보
        if (isPlaying && currentItemIndex < sequenceItems.Count)
        {
            var currentItem = sequenceItems[currentItemIndex];
            string statusText = isPaused ? " (일시정지됨)" : "";
            
            EditorGUILayout.LabelField($"현재 재생 중: {currentItemIndex + 1}. {currentItem.AnimationClip}{statusText}");
        }
        else
        {
            EditorGUILayout.LabelField("현재 재생 중인 시퀀스 없음");
        }
        
        // 재생 속도 조절
        EditorGUI.BeginChangeCheck();
        playbackSpeed = EditorGUILayout.Slider("재생 속도", playbackSpeed, 0.1f, 2f);
        if (EditorGUI.EndChangeCheck() && isPlaying)
        {
            AnimationControlSystem.Instance.SetAnimationSpeed(model, playbackSpeed);
        }
        
        EditorGUILayout.EndVertical();
    }
}