using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class SequenceListRenderer
{
    public void Draw(GameObject model, List<AnimationSequenceTab.SequenceItem> sequenceItems, 
                    ref int selectedIndex, AnimationSequenceTab sequenceTab)
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("애니메이션 시퀀스", EditorStyles.boldLabel);
        
        if (sequenceItems.Count == 0)
        {
            EditorGUILayout.HelpBox("시퀀스에 애니메이션이 없습니다. 아래에서 애니메이션을 추가하세요.", MessageType.Info);
        }
        else
        {
            EditorGUILayout.BeginVertical();
            
            for (int i = 0; i < sequenceItems.Count; i++)
            {
                var item = sequenceItems[i];
                var style = new GUIStyle(EditorStyles.selectionRect);
                
                if (i == selectedIndex)
                {
                    style.normal.background = Texture2D.grayTexture;
                    style.normal.textColor = Color.white;
                }
                
                EditorGUILayout.BeginHorizontal(style);
                
                if (GUILayout.Button($"{i + 1}. {item.AnimationClip}", style))
                {
                    selectedIndex = i;
                }
                
                var clipLength = AnimationUtils.GetAnimationClipLength(model, item.AnimationClip);
                EditorGUILayout.LabelField($"길이: {clipLength:F2}초", GUILayout.Width(80));
                
                EditorGUILayout.EndHorizontal();
            }
            
            EditorGUILayout.EndVertical();
        }
        
        EditorGUILayout.Space();
        
        EditorGUILayout.BeginHorizontal();
        
        if (GUILayout.Button("시퀀스 재생", GUILayout.Height(30)))
        {
            sequenceTab.PlaySequence();
        }
        
        if (GUILayout.Button("시퀀스 정지", GUILayout.Height(30)))
        {
            sequenceTab.StopSequence();
        }
        
        EditorGUILayout.EndHorizontal();
        
        EditorGUILayout.EndVertical();
    }
}