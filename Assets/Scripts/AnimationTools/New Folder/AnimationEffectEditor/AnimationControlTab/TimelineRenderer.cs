using System.Linq;
using UnityEditor;
using UnityEngine;

public class TimelineRenderer
{
    private ParticleTimelineRenderer _particleRenderer = new ParticleTimelineRenderer();
    private string _selectedClip;
    private float _scrubberPosition;

    public void Draw(GameObject model, string[] availableClips, string selectedClip, ref float scrubberPosition, 
                   ref GameObject lastEditModel, ref string lastEditClip, ref int draggedParticleIndex, 
                   ref Vector2 dragStartPosition, bool autoRefresh)
    {
        if (availableClips.Length == 0 || string.IsNullOrEmpty(selectedClip)) return;

        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("타임라인", EditorStyles.boldLabel);

        // 편집 모드 체크 및 버튼
        CheckEditModeAndDraw(model, selectedClip, ref lastEditModel, ref lastEditClip);
        
        // 자동 적용 체크박스
        DrawMotionDataAutoApplyToggle(model, selectedClip, scrubberPosition);
        
        // 편집 모드 컨트롤
        DrawEditModeControls(model);
        
        // 경고 메시지
        DrawWarningForActiveAnimations();
        
        // 타임라인 영역
        var timelineRect = GUILayoutUtility.GetRect(GUIContent.none, GUIStyle.none, GUILayout.Height(30),
            GUILayout.ExpandWidth(true));
            
        // 파티클 영역
        var particleAreaRect = GUILayoutUtility.GetRect(GUIContent.none, GUIStyle.none, GUILayout.Height(20),
            GUILayout.ExpandWidth(true));
            
        // 파티클 영역 배경
        EditorGUI.DrawRect(particleAreaRect, new Color(0.2f, 0.2f, 0.2f, 0.3f));
        
        // 키프레임 마커
        DrawKeyframeMarkers(timelineRect);
        
        // 파티클 마커
        _particleRenderer.DrawParticleMarkers(timelineRect, particleAreaRect, model, selectedClip, 
            ref draggedParticleIndex, ref dragStartPosition, ref scrubberPosition);
                                             
        // 스크러버 슬라이더
        DrawScrubber(model, selectedClip, timelineRect, ref scrubberPosition, autoRefresh);
        
        // 타임라인 마우스 이벤트 처리
        HandleTimelineMouseEvents(timelineRect);
        
        // 애니메이션 클립 정보 표시
        DrawAnimationClipInfo(model, selectedClip, scrubberPosition);
        
        EditorGUILayout.Space();
        
        // 자동 갱신 토글
        DrawAutoRefreshToggle(ref autoRefresh);
        
        EditorGUILayout.EndVertical();
        
        // 파티클 섹션
        DrawParticleSection(model, selectedClip, scrubberPosition);;
    }
    
    private void CheckEditModeAndDraw(GameObject model, string selectedClip, ref GameObject lastEditModel, ref string lastEditClip)
    {
        if (RootMotionEditorManager.Instance.IsEditModeActive)
            if (model != lastEditModel || selectedClip != lastEditClip)
            {
                RootMotionEditorManager.Instance.ToggleEditMode(null, null);
                Debug.Log("모델 또는 클립이 변경되어 편집 모드가 종료되었습니다.");
            }

        EditorGUILayout.BeginHorizontal();

        if (GUILayout.Button("Root 모션 편집모드"))
        {
            if (RootMotionEditorManager.Instance.IsEditModeActive)
            {
                RootMotionEditorManager.Instance.ToggleEditMode(null, null);
            }
            else
            {
                RootMotionEditorManager.Instance.ToggleEditMode(model, selectedClip);
                lastEditModel = model;
                lastEditClip = selectedClip;
            }
        }

        if (RootMotionEditorManager.Instance.IsEditModeActive && GUILayout.Button("선택된 모델 선택"))
        {
            Selection.activeGameObject = model;
            AnimationEditorUtil.FocusOnGameObject(model);
        }

        var controller = model.GetComponent<ModelController>();
        if (controller != null && GUILayout.Button("초기 상태로 리셋"))
        {
            controller.ResetToInitialTransform();
            SceneView.RepaintAll();
        }

        EditorGUILayout.EndHorizontal();
    }
    
    private void DrawMotionDataAutoApplyToggle(GameObject model, string selectedClip, float scrubberPosition)
    {
        EditorGUILayout.BeginHorizontal();
        var useMotionData = 
            EditorPrefs.GetBool("UseMotionData_" + (model ? model.GetInstanceID().ToString() : "default"), true);
        var newUseMotionData =
            EditorGUILayout.Toggle(
                new GUIContent("MotionData 자동 적용", "편집 모드가 아닐 때도 저장된 MotionDataAsset을 사용해 움직임을 적용합니다."), 
                useMotionData);

        if (newUseMotionData != useMotionData)
        {
            EditorPrefs.SetBool("UseMotionData_" + (model ? model.GetInstanceID().ToString() : "default"),
                newUseMotionData);

            if (newUseMotionData)
                MotionDataUtils.LoadAndApplyMotionData(model, selectedClip, scrubberPosition);
            else if (!RootMotionEditorManager.Instance.IsEditModeActive)
            {
                var controller = model.GetComponent<ModelController>();
                if (controller != null)
                {
                    controller.ResetToInitialTransform();
                    SceneView.RepaintAll();
                }
            }
        }

        EditorGUILayout.EndHorizontal();
    }
    
    private void DrawEditModeControls(GameObject model)
    {
        if (RootMotionEditorManager.Instance.IsEditModeActive)
        {
            RootMotionEditorManager.Instance.DrawEditorControls();
            
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("키프레임 목록", EditorStyles.boldLabel);
            
            float btnHeight = 36;
            var scrollHeight = Mathf.Min(120, btnHeight * 2);
            
            EditorGUILayout.BeginHorizontal(GUILayout.Height(scrollHeight));
            var scrollPos = EditorGUILayout.BeginScrollView(
                Vector2.zero,
                false,
                false,
                GUILayout.Height(scrollHeight)
            );
            
            EditorGUILayout.BeginHorizontal();
            
            var keyframeTimes = RootMotionEditorManager.Instance.GetKeyframeTimes();
            var selectedIndex = RootMotionEditorManager.Instance.GetSelectedKeyframeIndex();
            
            for (var i = 0; i < keyframeTimes.Count; i++)
            {
                var btnStyle = new GUIStyle(GUI.skin.button);
                if (i == selectedIndex)
                {
                    btnStyle.normal.textColor = Color.yellow;
                    btnStyle.fontStyle = FontStyle.Bold;
                }
                
                var keyTime = keyframeTimes[i];
                
                if (GUILayout.Button($"#{i + 1}\n{keyTime:F2}", btnStyle, GUILayout.Width(50),
                        GUILayout.Height(btnHeight)))
                {
                    RootMotionEditorManager.Instance.SelectKeyframe(i);
                    AnimationControlSystem.Instance.SetAnimationTime(model, keyTime);
                }
            }
            
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
            
            EditorGUILayout.HelpBox("키프레임 버튼을 드래그하여 시간을 조절할 수 있습니다.", MessageType.Info);
        }
    }
    
    private void DrawWarningForActiveAnimations()
    {
        var activeAnimations = AnimationControlSystem.Instance.GetActiveAnimations();
        var anyAnimationPlaying = activeAnimations.Any(a => a.IsPlaying);
        
        if (anyAnimationPlaying)
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
            EditorGUILayout.LabelField("타임라인은 모든 애니메이션이 정지된 상태에서만 정확하게 동작합니다!",
                EditorStyles.wordWrappedLabel, GUILayout.ExpandWidth(true));
                
            if (GUILayout.Button("모든 애니메이션 정지", GUILayout.Width(150), GUILayout.Height(36)))
                foreach (var anim in activeAnimations)
                    if (anim.Model != null && anim.IsPlaying)
                        AnimationControlSystem.Instance.StopAnimation(anim.Model);
                        
            EditorGUILayout.EndHorizontal();
        }
    }
    
    private void DrawKeyframeMarkers(Rect timelineRect)
    {
        if (RootMotionEditorManager.Instance.IsEditModeActive)
            RootMotionEditorManager.Instance.DrawKeyframeMarkers(timelineRect);
    }
    
    private void DrawScrubber(GameObject model, string selectedClip, Rect timelineRect, ref float scrubberPosition, bool autoRefresh)
    {
        EditorGUI.BeginChangeCheck();
        var newScrubberPos = GUI.HorizontalSlider(timelineRect, scrubberPosition, 0f, 1f);
        if (EditorGUI.EndChangeCheck())
        {
            scrubberPosition = newScrubberPos;
            AnimationControlSystem.Instance.SetAnimationTime(model, scrubberPosition);
            
            if (RootMotionEditorManager.Instance.IsEditModeActive)
            {
                RootMotionEditorManager.Instance.UpdateScrubberPosition(scrubberPosition);
                RootMotionEditorManager.Instance.UpdateAnimation(scrubberPosition);
                SceneView.RepaintAll();
            }
            else
            {
                var useMotionData = EditorPrefs.GetBool("UseMotionData_" + (model ? model.GetInstanceID().ToString() : "default"), true);
                if (useMotionData)
                {
                    MotionDataUtils.LoadAndApplyMotionData(model, selectedClip, scrubberPosition);
                }
            }
            
            ParticleUpdater.UpdateParticlesAtTime(model, selectedClip, scrubberPosition);
            SceneView.RepaintAll();
        }
    }
    
    private void HandleTimelineMouseEvents(Rect timelineRect)
    {
        if (RootMotionEditorManager.Instance.IsEditModeActive)
            RootMotionEditorManager.Instance.HandleTimelineMouseEvents(timelineRect);
    }
    
    private void DrawAnimationClipInfo(GameObject model, string selectedClip, float scrubberPosition)
    {
        var currentClip = AnimationUtils.GetAnimationClip(model, selectedClip);
        if (currentClip != null)
        {
            var currentTime = scrubberPosition * currentClip.length;
            var currentFrame = Mathf.FloorToInt(currentTime * currentClip.frameRate);
            var totalFrames = Mathf.FloorToInt(currentClip.length * currentClip.frameRate);
            
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField($"시간: {currentTime:F2} / {currentClip.length:F2} 초");
            EditorGUILayout.LabelField($"프레임: {currentFrame} / {totalFrames}");
            EditorGUILayout.EndHorizontal();
            
            if (RootMotionEditorManager.Instance.IsEditModeActive &&
                RootMotionEditorManager.Instance.HasSelectedKeyframe)
                RootMotionEditorManager.Instance.DrawSelectedKeyframeInfo(currentClip);
        }
    }
    
    private void DrawAutoRefreshToggle(ref bool autoRefresh)
    {
        autoRefresh = EditorGUILayout.Toggle("자동 갱신", autoRefresh);
    }
    
    // TimelineRenderer의 DrawParticleSection 메서드 수정
    private void DrawParticleSection(GameObject model, string selectedClip, float scrubberPosition)
    {
        EditorGUILayout.BeginHorizontal();
    
        if (GUILayout.Button(new GUIContent("파티클 효과 추가", EditorGUIUtility.IconContent("Particle Effect").image)))
        {
            ParticlePrefabWindow.Open(model, selectedClip, scrubberPosition);
        }
    
        Rect dropArea = GUILayoutUtility.GetRect(0, 25, GUILayout.ExpandWidth(true));
        GUI.Box(dropArea, "파티클 프리팹 드래그");
        HandleParticleDragDrop(dropArea, model, selectedClip, scrubberPosition);
    
        EditorGUILayout.EndHorizontal();
    }

    
    // 파라미터 업데이트
    private void HandleParticleDragDrop(Rect dropArea, GameObject model, string selectedClip, float scrubberPosition)
    {
        // 기존 코드와 동일하지만 selectedClip과 scrubberPosition을 사용
        Event evt = Event.current;
        switch (evt.type)
        {
            case EventType.DragUpdated:
            case EventType.DragPerform:
                if (!dropArea.Contains(evt.mousePosition))
                    return;
                
                DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
            
                if (evt.type == EventType.DragPerform)
                {
                    DragAndDrop.AcceptDrag();
                
                    foreach (var draggedObject in DragAndDrop.objectReferences)
                    {
                        if (draggedObject is GameObject prefab && 
                            prefab.GetComponent<ParticleSystem>() != null)
                        {
                            AddParticleFromPrefab(model, prefab, selectedClip, scrubberPosition);
                            break;
                        }
                    }
                }
                evt.Use();
                break;
        }
    }
    
    // AddParticleFromPrefab 메서드도 수정
    private void AddParticleFromPrefab(GameObject model, GameObject prefab, string selectedClip, float scrubberPosition)
    {
        string path = AssetDatabase.GetAssetPath(prefab);
    
        ParticleEffectSystem.Instance.AttachParticle(
            model, 
            selectedClip, 
            path,
            scrubberPosition, 
            Vector3.zero, 
            Quaternion.identity,
            0f,
            null,
            true
        );

        GameObject instance = ParticleEffectSystem.Instance.CreateEditableInstance(model, selectedClip);
        if (instance != null)
        {
            Selection.activeGameObject = instance;
            AnimationEditorUtil.FocusOnGameObject(instance);
        }
    }
}