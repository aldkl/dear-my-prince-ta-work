using UnityEditor;
using UnityEngine;

public static class CreateNewLockedInspector
{
    [MenuItem("Window/Create Locked Inspector %w")]
    public static void CreateLockedInspector()
    {
        // 현재 선택된 객체 저장
        Object selectedObject = Selection.activeObject;
        if (selectedObject == null)
            return;

        // 새로운 인스펙터 창 생성
        var inspectorType = typeof(Editor).Assembly.GetType("UnityEditor.InspectorWindow");
        var inspectorWindow = ScriptableObject.CreateInstance(inspectorType) as EditorWindow;
        
        // 창 초기화
        inspectorWindow.titleContent = new GUIContent("Inspector (Locked)");
        inspectorWindow.Show();
        
        // 트래커 필드 가져오기
        var trackerField = inspectorType.GetField("m_Tracker", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        if (trackerField != null)
        {
            var tracker = trackerField.GetValue(inspectorWindow);
            
            // 트래커 잠금
            var isLockedProperty = tracker.GetType().GetProperty("isLocked");
            isLockedProperty?.SetValue(tracker, true);
            
            // 현재 선택된 객체 설정
            var setObjectMethod = tracker.GetType().GetMethod("SetObjectsLockedUnchecked",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
            
            if (setObjectMethod != null)
            {
                setObjectMethod.Invoke(tracker, new object[] { new Object[] { selectedObject } });
            }
            else
            {
                // 대체 방법: 선택된 객체 다시 설정하여 트래커가 업데이트되도록 함
                var tempSelection = Selection.objects;
                Selection.objects = new Object[] { selectedObject };
                inspectorWindow.Repaint();
                EditorApplication.delayCall += () => Selection.objects = tempSelection;
            }
        }
    }
}