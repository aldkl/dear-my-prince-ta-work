using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class ParticleTimelineRenderer
{
    public void DrawParticleMarkers(Rect timelineRect, Rect particleAreaRect, GameObject model, string clipName, 
                                  ref int draggedParticleIndex, ref Vector2 dragStartPosition, ref float scrubberPosition)
    {
        var particleEffects = ParticleEffectSystem.Instance.GetParticleEffects(model, clipName);
        
        foreach (var effect in particleEffects)
        {
            float markerX = timelineRect.x + effect.NormalizedTime * timelineRect.width;
            float markerY = particleAreaRect.y + particleAreaRect.height / 2 - 8;
            
            Rect markerRect = new Rect(markerX - 8, markerY, 16, 16);
            GUI.DrawTexture(markerRect, EditorGUIUtility.IconContent("Particle Effect").image);
            
            if (Event.current.type == EventType.MouseDown && markerRect.Contains(Event.current.mousePosition))
            {
                if (Event.current.button == 1) // 우클릭
                {
                    ShowParticleContextMenu(model, effect, clipName, particleEffects.IndexOf(effect));
                    Event.current.Use();
                }
                else if (Event.current.button == 0) // 좌클릭 - 드래그 시작
                {
                    EditorGUIUtility.hotControl = GUIUtility.GetControlID(FocusType.Passive);
                    EditorGUIUtility.SetWantsMouseJumping(1);
                    draggedParticleIndex = particleEffects.IndexOf(effect);
                    dragStartPosition = Event.current.mousePosition;
                    Event.current.Use();
                }
            }
        }
        
        HandleParticleDragging(timelineRect, model, clipName, particleEffects, ref draggedParticleIndex, 
                              ref dragStartPosition, ref scrubberPosition);
    }
    
    private void HandleParticleDragging(Rect timelineRect, GameObject model, string clipName, 
                                      List<ParticleEffectInfo> particleEffects, ref int draggedParticleIndex, 
                                      ref Vector2 dragStartPosition, ref float scrubberPosition)
    {
        if (draggedParticleIndex >= 0 && Event.current.type == EventType.MouseDrag)
        {
            if (draggedParticleIndex < particleEffects.Count)
            {
                float newTime = Mathf.Clamp01((Event.current.mousePosition.x - timelineRect.x) / timelineRect.width);
                
                ParticleEffectSystem.Instance.UpdateParticleTime(
                    model, 
                    clipName, 
                    draggedParticleIndex, 
                    newTime
                );
                
                EditorWindow.GetWindow<AnimationEditorToolWindow>().Repaint();
                Event.current.Use();
            }
        }
        
        if (draggedParticleIndex >= 0 && Event.current.type == EventType.MouseUp)
        {
            float dragDistance = Mathf.Abs(Event.current.mousePosition.x - dragStartPosition.x);
    
            if (dragDistance < 3f && draggedParticleIndex < particleEffects.Count)
            {
                var effect = particleEffects[draggedParticleIndex];
                scrubberPosition = effect.NormalizedTime;
                AnimationControlSystem.Instance.SetAnimationTime(model, scrubberPosition);
        
                // 인스턴스가 있든 없든 항상 시뮬레이션 실행
                ParticleUpdater.UpdateParticlesAtTime(model, clipName, scrubberPosition);

                if (effect.ParticleInstance != null)
                {
                    // 선택 및 포커스도 여전히 수행
                    Selection.activeGameObject = effect.ParticleInstance;
                    AnimationEditorUtil.FocusOnGameObject(effect.ParticleInstance);
                }
            }
        
            EditorGUIUtility.hotControl = 0;
            EditorGUIUtility.SetWantsMouseJumping(0);
            draggedParticleIndex = -1;
            Event.current.Use();
        }
    }
    
    private void ShowParticleContextMenu(GameObject model, ParticleEffectInfo effect, string clipName, int index)
    {
        GenericMenu menu = new GenericMenu();

        menu.AddItem(new GUIContent("편집"), false, () => {
            ParticleEffectEditorWindow.ShowWindow(model, clipName, index);
        });

        menu.AddItem(new GUIContent("저장"), false, () =>
        {
            SaveParticleEffect(model, clipName, effect);
        });

        menu.AddItem(new GUIContent("복제"), false, () => {
            ParticleEffectSystem.Instance.DuplicateParticle(model, clipName, index);
        });

        menu.AddItem(new GUIContent("삭제"), false, () => {
            ParticleEffectSystem.Instance.RemoveParticle(model, clipName, index);
        });
    
        Transform[] transforms = model.GetComponentsInChildren<Transform>();
        if (transforms.Length > 0)
        {
            bool isCurrentlyWorldSpace = effect.IsWorldSpace;
            menu.AddItem(new GUIContent("부모 변경/없음 (월드 공간)"), 
                isCurrentlyWorldSpace, 
                () => ParticleEffectSystem.Instance.SetParticleParent(model, clipName, effect, null, true));
            
            // 모델 자체의 Transform 추가
            menu.AddItem(new GUIContent("부모 변경/Root"), 
                !isCurrentlyWorldSpace && effect.Parent == model.transform, 
                () => ParticleEffectSystem.Instance.SetParticleParent(model, clipName, effect, model.transform, false));

            foreach (var t in transforms)
            {
                if (t == model.transform) continue;
    
                menu.AddItem(new GUIContent("부모 변경/" + GetHierarchyPath(t)), 
                    !isCurrentlyWorldSpace && effect.Parent == t, 
                    () => ParticleEffectSystem.Instance.SetParticleParent(model, clipName, effect, t, false));
            }
        }
    
        menu.ShowAsContext();
    }
    
    private void SaveParticleEffect(GameObject model, string clipName, ParticleEffectInfo effect)
    {
        // ParticleEffectSystem.Instance.UpdateParticleTransform 호출
        ParticleEffectSystem.Instance.UpdateParticleTransform(model, clipName, effect);

        // 현재 transform 정보를 저장
        if (effect.ParticleInstance != null)
        {
            Transform particleTransform = effect.ParticleInstance.transform;
            
            if (effect.IsWorldSpace || particleTransform.parent == null)
            {
                effect.LocalPosition = particleTransform.position;
                effect.LocalRotation = particleTransform.rotation;
                effect.LocalScale = particleTransform.localScale;
            }
            else
            {
                effect.LocalPosition = particleTransform.localPosition;
                effect.LocalRotation = particleTransform.localRotation;
                effect.LocalScale = particleTransform.localScale;
            }
            
            // 파티클 시스템 루프 설정 적용
            ParticleSystem ps = effect.ParticleInstance.GetComponent<ParticleSystem>();
            if (ps != null)
            {
                var main = ps.main;
                effect.Loop = main.loop;
            }
        }
        
        // 메시지 표시
        EditorUtility.DisplayDialog("파티클 저장", "현재 파티클 효과 설정이 저장되었습니다.", "확인");
    }
    
    private string GetHierarchyPath(Transform t)
    {
        string path = t.name;
        Transform parent = t.parent;
    
        int depth = 0;
        while (parent != null && depth < 2)
        {
            path = parent.name + "/" + path;
            parent = parent.parent;
            depth++;
        }
    
        if (parent != null)
            path = ".../" + path;
        
        return path;
    }
}
