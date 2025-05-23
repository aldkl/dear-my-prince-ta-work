using UnityEditor;
using UnityEngine;

public class ModelInfoRenderer
{
    public void Draw(GameObject model)
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);

        EditorGUILayout.LabelField("모델 정보", EditorStyles.boldLabel);
        EditorGUI.indentLevel++;

        EditorGUILayout.LabelField("이름", model.name);

        var componentType = "";
        if (model.GetComponentInChildren<Animation>() != null)
        {
            componentType = "Legacy Animation";
        }
        else if (model.GetComponentInChildren<Animator>() != null)
        {
            componentType = "Mecanim Animator";

            var animator = model.GetComponentInChildren<Animator>();
            if (animator.runtimeAnimatorController != null)
                EditorGUILayout.LabelField("컨트롤러", animator.runtimeAnimatorController.name);
            else
                EditorGUILayout.HelpBox("애니메이터 컨트롤러가 할당되지 않았습니다.", MessageType.Warning);
        }

        EditorGUILayout.LabelField("애니메이션 시스템", componentType);

        EditorGUI.indentLevel--;
        EditorGUILayout.EndVertical();
    }
}