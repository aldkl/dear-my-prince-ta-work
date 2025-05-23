using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// 키프레임 관리 클래스
public class KeyframeManager
{
    // 키프레임 시간 목록 (0-1 사이 정규화된 값)
    private readonly List<float> _keyframeTimes = new List<float>();
    
    // 현재 선택된 키프레임 인덱스
    private int _selectedKeyframeIndex = -1;
    
    // 키프레임 드래그 상태
    private bool _isDraggingKeyframe;
    private int _draggedKeyframeIndex = -1;
    
    // 스크러버 위치 변경 이벤트
    public Action<float> OnScrubberPositionChanged;
    
    // 프로퍼티
    public List<float> KeyframeTimes => _keyframeTimes;
    public int KeyframeCount => _keyframeTimes.Count;
    public int SelectedKeyframeIndex
    {
        get => _selectedKeyframeIndex;
        set => _selectedKeyframeIndex = value;
    }
    public bool HasSelectedKeyframe => _selectedKeyframeIndex >= 0 && _selectedKeyframeIndex < _keyframeTimes.Count;
    public bool IsDraggingKeyframe => _isDraggingKeyframe;
    
    // 키프레임 추가
    public void AddKeyframe(float time)
    {
        // 중복 키프레임 확인
        if (_keyframeTimes.Contains(time))
            return;
            
        // 키프레임 추가
        _keyframeTimes.Add(time);
        
        // 시간순 정렬
        _keyframeTimes.Sort();
        
        // 선택된 키프레임 인덱스 업데이트
        _selectedKeyframeIndex = _keyframeTimes.IndexOf(time);
    }
    
    // 키프레임 제거
    public void RemoveKeyframe(int index)
    {
        if (index < 0 || index >= _keyframeTimes.Count)
            return;
            
        _keyframeTimes.RemoveAt(index);
        
        // 선택된 키프레임 인덱스 업데이트
        if (_selectedKeyframeIndex >= _keyframeTimes.Count)
            _selectedKeyframeIndex = _keyframeTimes.Count - 1;
    }
    
    // 선택된 키프레임 제거
    public void RemoveSelectedKeyframe()
    {
        if (_selectedKeyframeIndex >= 0 && _selectedKeyframeIndex < _keyframeTimes.Count)
        {
            RemoveKeyframe(_selectedKeyframeIndex);
        }
    }
    
    // 모든 키프레임 제거
    public void ClearKeyframes()
    {
        _keyframeTimes.Clear();
        _selectedKeyframeIndex = -1;
        _isDraggingKeyframe = false;
        _draggedKeyframeIndex = -1;
    }
    
    // 키프레임 시간 업데이트
    public void UpdateKeyframeTime(int index, float newTime)
    {
        if (index < 0 || index >= _keyframeTimes.Count)
            return;
            
        _keyframeTimes[index] = newTime;
        
        // 시간순 정렬
        _keyframeTimes.Sort();
        
        // 선택된 키프레임 인덱스 업데이트
        _selectedKeyframeIndex = _keyframeTimes.IndexOf(newTime);
    }
    
    // 키프레임 마커 그리기
    public void DrawKeyframeMarkers(Rect timelineRect)
    {
        // 키프레임당 마커 크기
        float markerWidth = 10f;
        float markerHeight = 15f;
        
        // 키프레임 마커 그리기
        for (int i = 0; i < _keyframeTimes.Count; i++)
        {
            float keyTime = _keyframeTimes[i];
            float xPos = timelineRect.x + keyTime * timelineRect.width;
            
            // 마커 위치 및 크기 계산
            Rect markerRect = new Rect(
                xPos - markerWidth / 2,
                timelineRect.y - markerHeight / 2,
                markerWidth,
                markerHeight
            );
            
            // 선택된 키프레임은 다른 색상으로 표시
            Color markerColor = (i == _selectedKeyframeIndex) ? Color.yellow : Color.white;
            EditorGUI.DrawRect(markerRect, markerColor);
            
            // 키프레임 인덱스 표시
            GUI.color = Color.black;
            GUI.Label(markerRect, (i + 1).ToString(), EditorStyles.centeredGreyMiniLabel);
            GUI.color = Color.white;
        }
    }
    
    // 타임라인 마우스 이벤트 처리
    public void HandleTimelineMouseEvents(Rect timelineRect, Action<int> onKeyframeSelected = null)
    {
        Event evt = Event.current;
        
        // 마우스 위치가 타임라인 내부인지 확인
        bool isMouseOverTimeline = timelineRect.Contains(evt.mousePosition);
        
        // 키프레임 마커 크기
        float markerWidth = 10f;
        float markerHeight = 15f;
        
        // 각 키프레임 마커에 대해 마우스 이벤트 처리
        for (int i = 0; i < _keyframeTimes.Count; i++)
        {
            float keyTime = _keyframeTimes[i];
            float xPos = timelineRect.x + keyTime * timelineRect.width;
            
            // 마커 위치 및 크기 계산
            Rect markerRect = new Rect(
                xPos - markerWidth / 2,
                timelineRect.y - markerHeight / 2,
                markerWidth,
                markerHeight
            );
            
            // 마우스 클릭 이벤트
            if (evt.type == EventType.MouseDown && evt.button == 0 && markerRect.Contains(evt.mousePosition))
            {
                _selectedKeyframeIndex = i;
                _isDraggingKeyframe = true;
                _draggedKeyframeIndex = i;
                
                // 선택된 키프레임 콜백 호출
                onKeyframeSelected?.Invoke(i);
                
                evt.Use();
                return;
            }
        }
        
        // 키프레임 드래그
        if (_isDraggingKeyframe && _draggedKeyframeIndex >= 0 && evt.type == EventType.MouseDrag)
        {
            float normalizedX = Mathf.Clamp01((evt.mousePosition.x - timelineRect.x) / timelineRect.width);
            
            // 키프레임 시간 업데이트
            UpdateKeyframeTime(_draggedKeyframeIndex, normalizedX);
            
            // 스크러버 위치 변경 이벤트 발생
            OnScrubberPositionChanged?.Invoke(normalizedX);
            
            evt.Use();
            return;
        }
        
        // 키프레임 드래그 종료
        if (_isDraggingKeyframe && evt.type == EventType.MouseUp)
        {
            _isDraggingKeyframe = false;
            _draggedKeyframeIndex = -1;
            
            evt.Use();
            return;
        }
        
        // 타임라인 클릭시 스크러버 위치 변경
        if (isMouseOverTimeline && evt.type == EventType.MouseDown && evt.button == 0)
        {
            float normalizedX = Mathf.Clamp01((evt.mousePosition.x - timelineRect.x) / timelineRect.width);
            
            // 스크러버 위치 변경 이벤트 발생
            OnScrubberPositionChanged?.Invoke(normalizedX);
            
            evt.Use();
        }
    }
}