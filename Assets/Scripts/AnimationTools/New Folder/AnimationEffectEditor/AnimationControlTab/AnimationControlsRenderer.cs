using UnityEditor;
using UnityEngine;

public class AnimationControlsRenderer
{
    public void Draw(GameObject model, string[] availableClips, string selectedClip, ref bool isPaused, ref float scrubberPosition)
    {
        if (availableClips.Length == 0 || string.IsNullOrEmpty(selectedClip)) return;

        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("애니메이션 제어", EditorStyles.boldLabel);

        EditorGUILayout.BeginHorizontal();

        var state = AnimationControlSystem.Instance.GetAnimationState(model);

        DrawPlayButton(model, selectedClip, state, ref isPaused, ref scrubberPosition);
        DrawPauseButton(model, ref isPaused);
        DrawStopButton(model, ref scrubberPosition, ref isPaused);
        DrawFirstFrameButton(model, ref scrubberPosition);
        DrawLastFrameButton(model, ref scrubberPosition);

        EditorGUILayout.EndHorizontal();

        DrawCurrentPlaybackInfo(model);

        EditorGUILayout.EndVertical();
    }
    
    private void DrawPlayButton(GameObject model, string selectedClip, AnimationStateInfo state, ref bool isPaused, ref float scrubberPosition)
    {
        if (GUILayout.Button(EditorGUIUtility.IconContent("Animation.Play"), GUILayout.Width(40), GUILayout.Height(24)))
        {
            if (state.NormalizedTime > 0.95f)
                AnimationControlSystem.Instance.SetAnimationTime(model, 0);
            AnimationControlSystem.Instance.PlayAnimation(model, selectedClip);
            isPaused = false;
        }
    }
    
    private void DrawPauseButton(GameObject model, ref bool isPaused)
    {
        if (GUILayout.Button(EditorGUIUtility.IconContent("PauseButton"), GUILayout.Width(40), GUILayout.Height(24)))
        {
            isPaused = !isPaused;
            AnimationControlSystem.Instance.PauseAnimation(model, isPaused);
        }
    }
    
    // AnimationControlsRenderer.cs에서 DrawStopButton 메서드 수정
    private void DrawStopButton(GameObject model, ref float scrubberPosition, ref bool isPaused)
    {
        if (GUILayout.Button(EditorGUIUtility.IconContent("d_Record Off"), GUILayout.Width(40), GUILayout.Height(24)))
        {
            // 애니메이션이 재생 중인지 먼저 확인
            var state = AnimationControlSystem.Instance.GetAnimationState(model);
            if (state != null && state.IsPlaying)
            {
                AnimationControlSystem.Instance.StopAnimation(model);
                scrubberPosition = 0f;
                isPaused = false;
            }
        }
    }
    
    private void DrawFirstFrameButton(GameObject model, ref float scrubberPosition)
    {
        if (GUILayout.Button(EditorGUIUtility.IconContent("Animation.FirstKey"), GUILayout.Width(40),
                GUILayout.Height(24)))
        {
            scrubberPosition = 0f;
            AnimationControlSystem.Instance.SetAnimationTime(model, scrubberPosition);
        }
    }
    
    private void DrawLastFrameButton(GameObject model, ref float scrubberPosition)
    {
        if (GUILayout.Button(EditorGUIUtility.IconContent("Animation.LastKey"), GUILayout.Width(40),
                GUILayout.Height(24)))
        {
            scrubberPosition = 1f;
            AnimationControlSystem.Instance.SetAnimationTime(model, scrubberPosition);
        }
    }
    
    private void DrawCurrentPlaybackInfo(GameObject model)
    {
        var currentClip = AnimationControlSystem.Instance.GetCurrentAnimationName(model);
        var isPaused = AnimationControlSystem.Instance.IsPaused(model);

        if (!string.IsNullOrEmpty(currentClip))
            EditorGUILayout.LabelField("현재 재생 중: " + currentClip + (isPaused ? " (일시정지됨)" : ""));
        else
            EditorGUILayout.LabelField("현재 재생 중인 애니메이션 없음");
    }
}