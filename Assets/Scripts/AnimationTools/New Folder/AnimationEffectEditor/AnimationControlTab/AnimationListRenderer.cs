using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class AnimationListRenderer
{
    public void Draw(ref Vector2 scrollPosition)
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("현재 실행 중인 애니메이션", EditorStyles.boldLabel);

        var activeAnimations = AnimationControlSystem.Instance.GetActiveAnimations();

        EditorGUILayout.BeginHorizontal();

        if (GUILayout.Button("모든 애니메이션 정지", GUILayout.Height(24)))
        {
            StopAllAnimations(activeAnimations);
        }

        if (GUILayout.Button("모든 애니메이션 재생", GUILayout.Height(24)))
        {
            PlayAllAnimations(activeAnimations);
        }

        EditorGUILayout.EndHorizontal();

        if (activeAnimations.Count == 0)
        {
            EditorGUILayout.HelpBox("현재 실행 애니메이션이 없습니다.", MessageType.Info);
        }
        else
        {
            DrawAnimationList(ref scrollPosition, activeAnimations);
        }

        EditorGUILayout.EndVertical();
    }
    
    private void StopAllAnimations(List<AnimationStateInfo> activeAnimations)
    {
        foreach (var anim in activeAnimations)
        {
            if (anim.Model != null && anim.IsPlaying)
            {
                AnimationControlSystem.Instance.StopAnimation(anim.Model);
        
                var controller = anim.Model.GetComponent<ModelController>();
                if (controller != null)
                {
                    controller.ResetToInitialTransform();
                }
            }
        }
        
        SceneView.RepaintAll();
    }
    
    private void PlayAllAnimations(List<AnimationStateInfo> activeAnimations)
    {
        foreach (var anim in activeAnimations)
            if (anim.Model != null)
                AnimationControlSystem.Instance.PlayAnimation(anim.Model, anim.CurrentClip);
    }
    
    private void DrawAnimationList(ref Vector2 scrollPosition, List<AnimationStateInfo> activeAnimations)
    {
        scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition, GUILayout.Height(100));

        foreach (var animInfo in activeAnimations)
        {
            if (animInfo.Model == null) continue;

            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);

            DrawModelNameButton(animInfo);
            DrawAnimationInfo(animInfo);
            DrawAnimationControls(animInfo);

            EditorGUILayout.EndHorizontal();
        }

        EditorGUILayout.EndScrollView();
    }
    
    private void DrawModelNameButton(AnimationStateInfo animInfo)
    {
        if (GUILayout.Button(animInfo.Model.name, GUILayout.Width(150)))
        {
            AnimationEditorManager.Instance.SelectModel(animInfo.Model);
            if (SceneView.lastActiveSceneView != null)
            {
                Selection.activeGameObject = animInfo.Model;
                SceneView.lastActiveSceneView.FrameSelected();
            }
        }
    }
    
    private void DrawAnimationInfo(AnimationStateInfo animInfo)
    {
        EditorGUILayout.LabelField(animInfo.CurrentClip, GUILayout.Width(100));

        var stateText = animInfo.IsPlaying
            ? animInfo.IsPaused ? "일시정지됨" : "재생 중"
            : "정지됨";
        EditorGUILayout.LabelField(stateText, GUILayout.Width(80));
    }
    
    private void DrawAnimationControls(AnimationStateInfo animInfo)
    {
        if (animInfo.IsPlaying && !animInfo.IsPaused)
        {
            if (GUILayout.Button(EditorGUIUtility.IconContent("PauseButton"), GUILayout.Width(24),
                    GUILayout.Height(18)))
                AnimationControlSystem.Instance.PauseAnimation(animInfo.Model, true);
        }
        else if (animInfo.IsPlaying && animInfo.IsPaused)
        {
            if (GUILayout.Button(EditorGUIUtility.IconContent("Animation.Play"), GUILayout.Width(24),
                    GUILayout.Height(18)))
            {
                if (animInfo.NormalizedTime > 0.95f)
                    AnimationControlSystem.Instance.SetAnimationTime(animInfo.Model, 0);
                AnimationControlSystem.Instance.PauseAnimation(animInfo.Model, false);
            }
        }
        else
        {
            if (GUILayout.Button(EditorGUIUtility.IconContent("Animation.Play"), GUILayout.Width(24),
                    GUILayout.Height(18)))
            {
                if (animInfo.NormalizedTime > 0.95f)
                    AnimationControlSystem.Instance.SetAnimationTime(animInfo.Model, 0);
                AnimationControlSystem.Instance.PlayAnimation(animInfo.Model, animInfo.CurrentClip);
            }
        }

        if (GUILayout.Button(EditorGUIUtility.IconContent("d_Record Off"), GUILayout.Width(24),
                GUILayout.Height(18)))
            AnimationControlSystem.Instance.StopAnimation(animInfo.Model);
    }
}