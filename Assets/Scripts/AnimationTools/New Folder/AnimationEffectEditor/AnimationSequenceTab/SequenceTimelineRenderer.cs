using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class SequenceTimelineRenderer
{
    private float _totalSequenceTime;
    private readonly List<float> _itemStartTimes = new();
    private readonly List<float> _itemDurations = new();
    public Action<int> OnSequenceIndexChange { get; set; }

    // 위치를 위쪽으로 옮김 (시퀀스 타임라인)
    public void Draw(GameObject model, List<AnimationSequenceTab.SequenceItem> sequenceItems,
        ref int currentItemIndex, ref float currentTime, ref bool isPlaying, ref bool isPaused)
    {
        if (sequenceItems.Count == 0) return;

        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("시퀀스 타임라인", EditorStyles.boldLabel);

        // 시퀀스 길이 계산
        CalculateSequenceTimes(model, sequenceItems);

        // 타임라인 영역 설정 - 높이를 늘려서 기존 타임라인과 충분히 분리
        var timelineRect = GUILayoutUtility.GetRect(GUIContent.none, GUIStyle.none,
            GUILayout.Height(60), GUILayout.ExpandWidth(true));

        // 타임라인 배경 그리기 - 다른 색상으로 구분
        EditorGUI.DrawRect(timelineRect, new Color(0.25f, 0.1f, 0.3f, 0.3f));

        // 시퀀스 라벨 추가하여 구분
        var labelRect = new Rect(timelineRect.x, timelineRect.y, 80, 18);
        EditorGUI.LabelField(labelRect, "시퀀스:", EditorStyles.boldLabel);

        // 아이템 그리기 영역을 아래쪽으로 조정
        var itemsRect = new Rect(
            timelineRect.x,
            timelineRect.y + 20, // 위쪽에 여백 추가
            timelineRect.width,
            timelineRect.height - 20 // 높이 조정
        );

        // 아이템 그리기
        DrawSequenceItems(itemsRect, model, sequenceItems, currentItemIndex);

        // 스크러버 그리기 및 처리 - 아이템 영역에만 적용
        DrawAndHandleScrubber(itemsRect, model, sequenceItems, ref currentItemIndex, ref currentTime, ref isPlaying,
            ref isPaused);

        // 시간 정보 표시
        DrawTimeInfo(model, sequenceItems, currentItemIndex);

        EditorGUILayout.EndVertical();

        // 추가 공간으로 타임라인 분리
        EditorGUILayout.Space(5);
    }

    private void CalculateSequenceTimes(GameObject model, List<AnimationSequenceTab.SequenceItem> sequenceItems)
    {
        _totalSequenceTime = 0f;
        _itemStartTimes.Clear();
        _itemDurations.Clear();

        foreach (var item in sequenceItems)
        {
            _itemStartTimes.Add(_totalSequenceTime);
            var clipDuration = AnimationUtils.GetAnimationClipLength(model, item.AnimationClip);
            _itemDurations.Add(clipDuration);
            _totalSequenceTime += clipDuration;
        }
    }

    private void DrawSequenceItems(Rect timelineRect, GameObject model,
        List<AnimationSequenceTab.SequenceItem> sequenceItems, int currentItemIndex)
    {
        if (_totalSequenceTime <= 0f) return;

        for (var i = 0; i < sequenceItems.Count; i++)
        {
            var startX = timelineRect.x + _itemStartTimes[i] / _totalSequenceTime * timelineRect.width;
            var width = _itemDurations[i] / _totalSequenceTime * timelineRect.width;

            var itemRect = new Rect(startX, timelineRect.y, width, timelineRect.height);

            // 아이템 배경색 설정
            var itemColor = i == currentItemIndex
                ? new Color(0.4f, 0.8f, 0.4f, 0.8f) // 현재 아이템
                : new Color(0.5f, 0.5f, 0.7f, 0.7f); // 기본 아이템

            EditorGUI.DrawRect(itemRect, itemColor);

            // 아이템 텍스트
            var labelStyle = new GUIStyle(EditorStyles.boldLabel);
            labelStyle.alignment = TextAnchor.MiddleCenter;
            labelStyle.normal.textColor = Color.white;
            labelStyle.fontSize = 12;

            var itemLabel = $"{i + 1}";
            EditorGUI.LabelField(itemRect, itemLabel, labelStyle);

            // 아이템 경계선
            if (i < sequenceItems.Count - 1)
            {
                Handles.color = Color.white;

                for (var t = 0; t < 3; t++)
                    Handles.DrawLine(
                        new Vector3(itemRect.x + itemRect.width + t * 0.5f - 1f, itemRect.y),
                        new Vector3(itemRect.x + itemRect.width + t * 0.5f - 1f, itemRect.y + itemRect.height)
                    );
            }

            // 클릭 처리
            if (Event.current.type == EventType.MouseDown &&
                itemRect.Contains(Event.current.mousePosition))
                if (Event.current.button == 0) // 왼쪽 마우스 버튼
                {
                    // AnimationSequenceTab 클래스에서 사용하는 방식과 동일하게 처리
                    // _selectedSequenceIndex 설정
                    OnSequenceIndexChange.Invoke(i);

                    // 이벤트 소비
                    Event.current.Use();
                    GUI.changed = true;

                    // 선택된 항목 디버그 로그로 확인
                    Debug.Log($"시퀀스 아이템 선택됨: {i + 1}");
                }
        }
    }

   private void DrawAndHandleScrubber(Rect timelineRect, GameObject model,
    List<AnimationSequenceTab.SequenceItem> sequenceItems,
    ref int currentItemIndex, ref float currentTime, ref bool isPlaying, ref bool isPaused)
{
    if (_totalSequenceTime <= 0f) return;

    // ===== 1. 현재 위치 계산 =====
    if (currentItemIndex < sequenceItems.Count)
        if (isPlaying)
        {
            var normalizedItemTime = AnimationControlSystem.Instance.GetNormalizedTime(model);
            currentTime = _itemStartTimes[currentItemIndex] + normalizedItemTime * _itemDurations[currentItemIndex];
        }

    var normalizedPosition = _totalSequenceTime > 0f ? currentTime / _totalSequenceTime : 0f;

    // ===== 2. 독립적인 커스텀 슬라이더 구현 =====
    
    // 컨트롤 ID 가져오기 - 드래그 상태 유지에 사용
    int controlID = GUIUtility.GetControlID(FocusType.Passive);
    
    // 슬라이더 배경 그리기 (타임라인 위에 투명한 레이어)
    var sliderControlRect =
        new Rect(timelineRect.x, timelineRect.y - 30, timelineRect.width, timelineRect.height + 50);
    EditorGUI.DrawRect(sliderControlRect, new Color(1, 1, 0, 0.2f)); // 거의 보이지 않는 배경

    // 현재 이벤트 가져오기
    var currentEvent = Event.current;
    
    // 마우스 다운 이벤트 처리 - 드래그 시작
    if (currentEvent.type == EventType.MouseDown && sliderControlRect.Contains(currentEvent.mousePosition))
    {
        // 핫 컨트롤 획득 - 마우스 캡처
        GUIUtility.hotControl = controlID;
        EditorGUIUtility.SetWantsMouseJumping(1); // 마우스 점프 활성화 (영역 밖으로 나가도 이벤트 계속 수신)
        
        // 현재 이벤트 소비
        currentEvent.Use();
    }
    
    // 마우스 드래그 이벤트 처리 - 핫 컨트롤이 우리 컨트롤일 때만
    if ((currentEvent.type == EventType.MouseDrag || currentEvent.type == EventType.MouseDown) && 
        GUIUtility.hotControl == controlID)
    {
        // 마우스 X 위치 계산 - 타임라인 범위로 제한
        float mouseX = Mathf.Clamp(currentEvent.mousePosition.x, timelineRect.x, timelineRect.x + timelineRect.width);
        var newPositionNormalized = (mouseX - timelineRect.x) / timelineRect.width;
        var newTime = newPositionNormalized * _totalSequenceTime;

        if (Mathf.Abs(currentTime - newTime) > 0.001f) // 작은 변화는 무시
        {
            currentTime = newTime;

            // 새 위치에 해당하는 아이템 찾기
            var newItemIndex = 0;
            var itemTime = 0f;

            for (var i = 0; i < sequenceItems.Count; i++)
                if (newTime >= _itemStartTimes[i] &&
                    (i == sequenceItems.Count - 1 || newTime < _itemStartTimes[i + 1]))
                {
                    newItemIndex = i;
                    itemTime = newTime - _itemStartTimes[i];
                    break;
                }

            // 아이템이 변경되었거나 재생 중이 아닌 경우
            if (currentItemIndex != newItemIndex || !isPlaying)
            {
                // 일시중지 상태 설정
                var wasPlaying = isPlaying && !isPaused;
                if (wasPlaying)
                {
                    isPaused = true;
                    AnimationControlSystem.Instance.PauseAnimation(model, true);
                }

                // 새 아이템으로 변경
                currentItemIndex = newItemIndex;
                var item = sequenceItems[currentItemIndex];
                AnimationControlSystem.Instance.AssignClip(model, item.AnimationClip);

                // 파티클 효과 초기화 및 연결된 파티클 처리
                UpdateParticlesForScrubbing(model, item, true);
            }

            // 새 시간으로 설정
            if (_itemDurations[currentItemIndex] > 0)
            {
                var normalizedItemTime = itemTime / _itemDurations[currentItemIndex];
                AnimationControlSystem.Instance.SetAnimationTime(model, Mathf.Clamp01(normalizedItemTime));
                
                // 파티클 효과 업데이트
                var currentItem = sequenceItems[currentItemIndex];
                UpdateParticlesForScrubbing(model, currentItem, false, Mathf.Clamp01(normalizedItemTime));
            }
            
            GUI.changed = true;
        }
        
        // 이벤트 소비
        currentEvent.Use();
    }

    // 마우스 업 이벤트 처리 - 드래그 종료
    if (currentEvent.type == EventType.MouseUp && GUIUtility.hotControl == controlID)
    {
        // 핫 컨트롤 해제
        GUIUtility.hotControl = 0;
        EditorGUIUtility.SetWantsMouseJumping(0); // 마우스 점프 비활성화
        
        // 이벤트 소비
        currentEvent.Use();
    }

    // 스크럽바 시각적 표시 (기존 코드 유지)
    if (normalizedPosition > 0f)
    {
        var scrubberX = timelineRect.x + normalizedPosition * timelineRect.width;

        // 배경 그림자 효과로 더 눈에 띄게 만들기
        for (var i = 0; i < 10; i++)
        {
            var alpha = 0.5f - i * 0.05f;
            Handles.color = new Color(0, 0, 0, alpha);

            var width = i * 0.5f;
            Handles.DrawLine(
                new Vector3(scrubberX - width, timelineRect.y - 2),
                new Vector3(scrubberX - width, timelineRect.y + timelineRect.height + 2)
            );
            Handles.DrawLine(
                new Vector3(scrubberX + width, timelineRect.y - 2),
                new Vector3(scrubberX + width, timelineRect.y + timelineRect.height + 2)
            );
        }

        // 밝은 빨간색 스크럽바
        Handles.color = new Color(1f, 0.2f, 0.2f, 1f);
        var lineWidth = 2f;

        for (var offset = -lineWidth; offset <= lineWidth; offset += 0.5f)
            Handles.DrawLine(
                new Vector3(scrubberX + offset, timelineRect.y - 5),
                new Vector3(scrubberX + offset, timelineRect.y + timelineRect.height + 5)
            );

        // 스크러버 핸들
        var handleRect = new Rect(scrubberX - 8, timelineRect.y - 8, 16, 16);
        GUI.color = new Color(1f, 0.2f, 0.2f, 1f);
        EditorGUI.DrawRect(handleRect, new Color(1f, 0.2f, 0.2f, 1f));
        GUI.color = Color.white;

        // 스크러버 현재 위치 표시 레이블
        GUI.contentColor = Color.white;
        GUI.backgroundColor = new Color(0.3f, 0.3f, 0.3f, 0.8f);
        var labelRect = new Rect(scrubberX - 25, timelineRect.y - 25, 50, 20);
        GUI.Label(labelRect, $"{currentTime:F2}s", EditorStyles.helpBox);
        GUI.backgroundColor = Color.white;
        GUI.contentColor = Color.white;
    }
}
// 스크러빙 시 파티클 효과 업데이트 메서드 (SequenceTimelineRenderer용)
private void UpdateParticlesForScrubbing(GameObject model, AnimationSequenceTab.SequenceItem item, bool forceReset, float normalizedTime = 0f)
{
    if (model == null || string.IsNullOrEmpty(item.AnimationClip)) return;

    string clipName = item.AnimationClip;
    float clipDuration = AnimationUtils.GetAnimationClipLength(model, clipName);
    
    // 현재 클립의 모든 파티클 가져오기
    var particles = ParticleEffectSystem.Instance.GetParticleEffects(model, clipName);
    
    for (int i = 0; i < particles.Count; i++)
    {
        bool shouldBeActive = item.LinkedParticleIndices.Contains(i);
        
        // 연결된 파티클만 처리
        if (shouldBeActive)
        {
            // 현재 시간이 파티클 시작 시간보다 작으면 표시하지 않음
            if (normalizedTime < particles[i].NormalizedTime)
            {
                if (particles[i].ParticleInstance != null)
                {
                    particles[i].ParticleInstance.SetActive(false);
                }
                continue;
            }
            
            if (forceReset || particles[i].ParticleInstance == null)
            {
                // 파티클 새로 생성
                ParticleUpdater.UpdateParticlesAtTime(model, clipName, normalizedTime);
            }
            else
            {
                // 기존 파티클 인스턴스 활성화 및 시간 설정
                particles[i].ParticleInstance.SetActive(true);
                
                // 파티클 시스템 컴포넌트 가져오기
                var ps = particles[i].ParticleInstance.GetComponent<ParticleSystem>();
                if (ps != null)
                {
                    // 시간이 역행했거나, 플레이 시점 이전인지 확인
                    if (normalizedTime < particles[i].lastTimeSeen || particles[i].lastTimeSeen < 0)
                    {
                        // 시간이 역행하거나 처음 재생하는 경우 리셋
                        ps.Stop(true);
                        ps.Clear();
                        
                        // 시작 시간부터 현재 시간까지의 경과 시간 계산
                        float elapsedTime = (normalizedTime - particles[i].NormalizedTime) * clipDuration;
                        
                        // 시작 지연 시간 적용 (파티클 이펙트 속성)
                        if (elapsedTime > particles[i].Delay)
                        {
                            // 실제 시뮬레이션 시간 = 경과 시간 - 지연 시간
                            float simTime = elapsedTime - particles[i].Delay;
                            ps.Simulate(simTime, true, true);
                            ps.Play();
                        }
                    }
                    else
                    {
                        // 정상적인 시간 진행인 경우는 시뮬레이션 진행
                        float deltaTime = (normalizedTime - particles[i].lastTimeSeen) * clipDuration;
                        if (deltaTime > 0)
                        {
                            if (!ps.isPlaying)
                            {
                                ps.Play();
                            }
                            ps.Simulate(deltaTime, true, false); // 추가 모드로 시뮬레이션
                        }
                    }
                }
                
                // 마지막 본 시간 업데이트
                particles[i].lastTimeSeen = normalizedTime;
            }
        }
        else if (particles[i].ParticleInstance != null)
        {
            // 연결되지 않은 파티클은 비활성화
            particles[i].ParticleInstance.SetActive(false);
        }
    }
}
    private void DrawTimeInfo(GameObject model, List<AnimationSequenceTab.SequenceItem> sequenceItems, int currentItemIndex)
    {
        if (currentItemIndex < sequenceItems.Count)
        {
            float normalizedTime = AnimationControlSystem.Instance.GetNormalizedTime(model);
            float currentItemTime = normalizedTime * _itemDurations[currentItemIndex];
            float sequenceTime = _itemStartTimes[currentItemIndex] + currentItemTime;

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField($"시퀀스 시간: {sequenceTime:F2} / {_totalSequenceTime:F2} 초");
            EditorGUILayout.LabelField(
                $"클립 시간: {currentItemTime:F2} / {_itemDurations[currentItemIndex]:F2} 초 ({normalizedTime:P0})");
            EditorGUILayout.EndHorizontal();
        }
    }
}