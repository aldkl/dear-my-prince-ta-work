using UnityEditor;
using UnityEngine;

public class AnimationEventsRenderer
{
    public void Draw(GameObject model, string[] availableClips, string selectedClip)
    {
        if (availableClips.Length == 0 || string.IsNullOrEmpty(selectedClip)) return;

        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("애니메이션 이벤트", EditorStyles.boldLabel);

        var currentClip = AnimationUtils.GetAnimationClip(model, selectedClip);
        if (currentClip != null)
        {
            var events = AnimationUtility.GetAnimationEvents(currentClip);
            if (events.Length > 0)
            {
                EditorGUILayout.LabelField($"이벤트 수: {events.Length}");

                for (var i = 0; i < events.Length; i++)
                {
                    EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                    EditorGUILayout.LabelField($"이벤트 {i + 1}:", GUILayout.Width(60));

                    var normalizedTime = events[i].time / currentClip.length;
                    EditorGUILayout.LabelField($"시간: {events[i].time:F2}s ({normalizedTime:P0})", GUILayout.Width(120));

                    if (!string.IsNullOrEmpty(events[i].functionName))
                        EditorGUILayout.LabelField($"함수: {events[i].functionName}");

                    EditorGUILayout.EndHorizontal();
                }
            }
            else
            {
                EditorGUILayout.HelpBox("이 애니메이션에는 이벤트가 없습니다.", MessageType.Info);
            }

            if (GUILayout.Button("애니메이션 이벤트 편집"))
            {
                Selection.activeObject = currentClip;
                EditorApplication.ExecuteMenuItem("Window/Animation/Animation");
            }
        }

        EditorGUILayout.EndVertical();
    }
}