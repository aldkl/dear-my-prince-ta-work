using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class ClipSelectorRenderer
{
    public void Draw(GameObject model, ref string[] availableClips, ref string selectedClip, ref float scrubberPosition)
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("애니메이션 클립", EditorStyles.boldLabel);

        availableClips = AnimationControlSystem.Instance.GetAnimationClips(model);

        if (availableClips.Length == 0)
        {
            DrawNoClipsAvailable(model);
        }
        else
        {
            DrawClipSelector(model, availableClips, ref selectedClip, ref scrubberPosition);
        }

        EditorGUILayout.EndVertical();
    }
    
    private void DrawNoClipsAvailable(GameObject model)
    {
        EditorGUILayout.HelpBox("사용 가능한 애니메이션 클립이 없습니다.", MessageType.Info);

        var animator = model.GetComponentInChildren<Animator>();
        if (animator != null && animator.runtimeAnimatorController == null)
        {
            EditorGUILayout.HelpBox("이 객체에는 Animator는 있지만 Animator Controller가 할당되지 않았습니다.", MessageType.Warning);

            EditorGUI.BeginChangeCheck();
            var newController = (RuntimeAnimatorController)EditorGUILayout.ObjectField(
                "Animator Controller",
                animator.runtimeAnimatorController,
                typeof(RuntimeAnimatorController),
                false
            );
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(animator, "Set Animator Controller");
                animator.runtimeAnimatorController = newController;
            }
        }
    }
    
    private void DrawClipSelector(GameObject model, string[] availableClips, ref string selectedClip, ref float scrubberPosition)
    {
        var selectedIndex = -1;
        var clipNames = new List<string>(availableClips);

        if (!string.IsNullOrEmpty(selectedClip)) 
            selectedIndex = clipNames.IndexOf(selectedClip);

        if (selectedIndex < 0 && clipNames.Count > 0)
        {
            selectedIndex = 0;
            selectedClip = clipNames[0];
        }

        var newSelectedIndex = EditorGUILayout.Popup("클립 선택", selectedIndex, clipNames.ToArray());
        if (newSelectedIndex != selectedIndex && newSelectedIndex >= 0 && newSelectedIndex < clipNames.Count)
        {
            var newClip = clipNames[newSelectedIndex];
            selectedClip = newClip;
            scrubberPosition = 0f;

            if (model != null)
            {
                var controller = AnimationControlSystem.Instance;
                controller.AssignClip(model, newClip);
                controller.SetAnimationTime(model, 0f);
            }
        }
    }
}