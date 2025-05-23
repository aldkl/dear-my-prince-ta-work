#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[Serializable]
public class SequenceItem
{
    public string AnimationClip;
    public List<int> LinkedParticleIndices = new();
    public bool Loop;
    public float TransitionTime = 0.2f;
    public WrapMode WrapMode = WrapMode.Default;
}

public class AnimationSequenceTab : IEditorTab
{
    // 시퀀스 상태
    private readonly List<SequenceItem> _sequenceItems = new();
    private bool _autoRefresh = true;

    private int _currentItemIndex;

    // 코어 상태 관련 필드
    private bool _isInitialized;
    private bool _isPaused;
    private bool _isPlaying;
    private float _lastUpdateTime;
    private float _playbackSpeed = 1.0f;

    // UI 상태 관련 필드
    private Vector2 _scrollPosition;
    private GameObject _selectedModel;
    private int _selectedSequenceIndex = -1;
    private float _currentSequenceTime = 0f;
    private SequenceTimelineRenderer _timelineRenderer = new SequenceTimelineRenderer();
    public void Initialize()
    {
        if (!_isInitialized)
        {
            EditorApplication.update += HandleEditorUpdate;
            _timelineRenderer.OnSequenceIndexChange = OnSequenceIndexChange;
            _isInitialized = true;
            Debug.Log("AnimationSequenceTab 초기화 완료");
        }
    }

    private void OnSequenceIndexChange(int idx)
    {
        _selectedSequenceIndex = idx;
    }

    public void OnTabUnselected()
    {
        if (_isPlaying) StopSequence();
    }

    public void OnTabSelected()
    {
        _selectedModel = AnimationEditorManager.Instance.SelectedModel;
        LoadSequenceForModel(_selectedModel);
    }

    public void Cleanup()
    {
        if (_isInitialized)
        {
            EditorApplication.update -= HandleEditorUpdate;
            _isInitialized = false;
        }

        if (_isPlaying) StopSequence();

        Debug.Log("AnimationSequenceTab 정리 완료");
    }

    public void OnGUI()
    {
        var selectedModel = AnimationEditorManager.Instance.SelectedModel;
        if (selectedModel == null)
        {
            EditorGUILayout.HelpBox("모델을 선택해주세요.", MessageType.Info);
            return;
        }

        _scrollPosition = EditorGUILayout.BeginScrollView(_scrollPosition);

        var hasAnimationComponent = selectedModel.GetComponentInChildren<Animation>() != null ||
                                    selectedModel.GetComponentInChildren<Animator>() != null;

        if (!hasAnimationComponent)
        {
            EditorGUILayout.HelpBox("선택한 모델에 Animation 또는 Animator 컴포넌트가 없습니다.", MessageType.Warning);
            EditorGUILayout.EndScrollView();
            return;
        }

        DrawSequenceControls(selectedModel);
        // AnimationSequenceTab의 OnGUI 메서드 내부에서
        _timelineRenderer.Draw(selectedModel, _sequenceItems, ref _currentItemIndex, 
            ref _currentSequenceTime, ref _isPlaying, ref _isPaused);
        DrawSequenceList(selectedModel);
        DrawSequenceEditor(selectedModel);

        EditorGUILayout.EndScrollView();
    }

    public void OnTabChanged()
    {
        var model = AnimationEditorManager.Instance.SelectedModel;
        if (model != _selectedModel)
        {
            if (_isPlaying) StopSequence();
            _selectedModel = model;
            LoadSequenceForModel(_selectedModel);
        }
    }

    private void DrawSequenceTimeline(GameObject model)
    {
        if (_sequenceItems.Count == 0) return;

        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("시퀀스 타임라인", EditorStyles.boldLabel);

        // 전체 타임라인 길이 계산
        float totalLength = 0;
        var itemLengths = new List<float>();
        var startPositions = new List<float>(); // 각 아이템 시작 위치 (초 단위)

        foreach (var item in _sequenceItems)
        {
            startPositions.Add(totalLength);
            var clipLength = AnimationUtils.GetAnimationClipLength(model, item.AnimationClip);
            totalLength += clipLength;
            itemLengths.Add(clipLength);
        }

        // 타임라인 영역 설정
        var timelineRect = GUILayoutUtility.GetRect(GUIContent.none, GUIStyle.none,
            GUILayout.Height(30), GUILayout.ExpandWidth(true));

        // 타임라인 배경 그리기
        EditorGUI.DrawRect(timelineRect, new Color(0.2f, 0.2f, 0.2f, 0.3f));

        // 각 아이템 위치 계산 및 그리기
        float currentPosition = 0;

        for (var i = 0; i < _sequenceItems.Count; i++)
        {
            var normalizedStart = currentPosition / timelineRect.width;
            var itemWidth = itemLengths[i] / totalLength * timelineRect.width;
            var itemRect = new Rect(timelineRect.x + currentPosition, timelineRect.y,
                itemWidth, timelineRect.height);

            // 아이템 배경색 설정
            Color itemColor;
            if (i == _currentItemIndex && _isPlaying)
                // 현재 재생 중인 아이템
                itemColor = new Color(0.3f, 0.8f, 0.3f, 0.7f);
            else if (i == _selectedSequenceIndex)
                // 선택된 아이템
                itemColor = new Color(0.3f, 0.6f, 0.9f, 0.7f);
            else
                // 기본 아이템
                itemColor = new Color(0.4f, 0.4f, 0.6f, 0.5f);

            // 아이템 배경 그리기
            EditorGUI.DrawRect(itemRect, itemColor);

            // 아이템 텍스트 그리기
            var itemLabel = $"{i + 1}. {_sequenceItems[i].AnimationClip}";
            var labelStyle = new GUIStyle(EditorStyles.miniBoldLabel);
            labelStyle.alignment = TextAnchor.MiddleCenter;
            labelStyle.normal.textColor = Color.white;

            EditorGUI.LabelField(itemRect, itemLabel, labelStyle);

            // 아이템 경계선 그리기
            if (i < _sequenceItems.Count - 1)
            {
                Handles.color = Color.white;
                Handles.DrawLine(
                    new Vector3(itemRect.x + itemRect.width, itemRect.y),
                    new Vector3(itemRect.x + itemRect.width, itemRect.y + itemRect.height)
                );
            }

            // 클릭 감지
            if (Event.current.type == EventType.MouseDown && itemRect.Contains(Event.current.mousePosition))
            {
                _selectedSequenceIndex = i;

                // 프레임 이동 처리 (애니메이션 내 시간 설정)
                if (Event.current.clickCount == 2)
                {
                    // 더블클릭: 해당 아이템 재생
                    if (!_isPlaying)
                    {
                        _currentItemIndex = i;
                        PlaySequence();
                    }
                    else
                    {
                        // 이미 재생 중이면 해당 아이템으로 점프
                        StopSequence();
                        _currentItemIndex = i;
                        PlaySequence();
                    }
                }

                Event.current.Use();
            }

            // 다음 아이템 위치 갱신
            currentPosition += itemWidth;
        }

        // 스크러버 위치 계산
        float scrubberPosition = 0;
        if (_isPlaying && _currentItemIndex < _sequenceItems.Count)
        {
            // 이전 아이템들의 길이 합산
            for (var i = 0; i < _currentItemIndex; i++) scrubberPosition += itemLengths[i];

            // 현재 아이템 내의 시간 추가
            var normalizedTime = AnimationControlSystem.Instance.GetNormalizedTime(model);
            scrubberPosition += normalizedTime * itemLengths[_currentItemIndex];
        }

        // 정규화된 스크러버 위치
        var normalizedScrubberPosition = totalLength > 0 ? scrubberPosition / totalLength : 0;

        // 스크러버 슬라이더 (드래그 가능)
        EditorGUI.BeginChangeCheck();
        var newNormalizedScrubberPosition = GUI.HorizontalSlider(timelineRect, normalizedScrubberPosition, 0f, 1f);
        if (EditorGUI.EndChangeCheck())
        {
            // 스크러버 위치가 변경됨
            var newScrubberPosition = newNormalizedScrubberPosition * totalLength;

            // 해당 위치에 해당하는 아이템과 상대적 위치 찾기
            var newItemIndex = 0;
            float relativePosition = 0;

            for (var i = 0; i < _sequenceItems.Count; i++)
                if (newScrubberPosition >= startPositions[i] &&
                    (i == _sequenceItems.Count - 1 || newScrubberPosition < startPositions[i + 1]))
                {
                    newItemIndex = i;
                    relativePosition = (newScrubberPosition - startPositions[i]) / itemLengths[i];
                    break;
                }

            // 플레이 중이면 일시 정지
            var wasPlaying = _isPlaying && !_isPaused;
            if (wasPlaying) PauseSequence(true);

            // 새 아이템으로 이동 및 시간 설정
            if (_currentItemIndex != newItemIndex || !_isPlaying)
            {
                // 다른 아이템이거나 재생 중이 아니면 아이템 변경
                _currentItemIndex = newItemIndex;

                // 애니메이션 변경
                var currentItem = _sequenceItems[_currentItemIndex];
                AnimationControlSystem.Instance.StopAnimation(model);
                AnimationControlSystem.Instance.AssignClip(model, currentItem.AnimationClip);
                AnimationControlSystem.Instance.PlayAnimation(model, currentItem.AnimationClip);
                AnimationControlSystem.Instance.SetAnimationWrapMode(model, currentItem.WrapMode);
                AnimationControlSystem.Instance.SetAnimationSpeed(model, _playbackSpeed);

                // 파티클 효과 업데이트
                UpdateParticleEffects(model, currentItem, true);
            }

            // 선택한 시간으로 설정
            AnimationControlSystem.Instance.SetAnimationTime(model, Mathf.Clamp01(relativePosition));

            // 이전 상태로 복원 (재생 중이었다면)
            if (wasPlaying) PauseSequence(false);
        }

        // 스크러버 라인 그리기
        if (_isPlaying || normalizedScrubberPosition > 0)
        {
            var scrubberX = timelineRect.x + normalizedScrubberPosition * timelineRect.width;
            Handles.color = Color.red;
            Handles.DrawLine(
                new Vector3(scrubberX, timelineRect.y),
                new Vector3(scrubberX, timelineRect.y + timelineRect.height)
            );
        }

        EditorGUILayout.Space();

        // 시간 정보 표시
        if (_isPlaying || normalizedScrubberPosition > 0)
        {
            var currentTime = normalizedScrubberPosition * totalLength;

            // 현재 선택된 아이템 및 그 아이템 내 시간
            var currentIndex = _currentItemIndex;
            float itemTime = 0;

            if (currentIndex < _sequenceItems.Count)
            {
                var normalizedItemTime = AnimationControlSystem.Instance.GetNormalizedTime(model);
                itemTime = normalizedItemTime * itemLengths[currentIndex];

                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField($"전체 위치: {currentTime:F2} / {totalLength:F2} 초");
                EditorGUILayout.LabelField(
                    $"현재 아이템: {itemTime:F2} / {itemLengths[currentIndex]:F2} 초 ({normalizedItemTime:P0})");
                EditorGUILayout.EndHorizontal();
            }
        }

        EditorGUILayout.EndVertical();
    }

    private void DrawSequenceControls(GameObject model)
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("시퀀스 제어", EditorStyles.boldLabel);

        EditorGUILayout.BeginHorizontal();

        // 재생 버튼
        if (GUILayout.Button(EditorGUIUtility.IconContent("Animation.Play"), GUILayout.Width(40), GUILayout.Height(24)))
        {
            if (!_isPlaying)
            {
                PlaySequence();
            }
            else if (_isPaused)
            {
                _isPaused = false;
                AnimationControlSystem.Instance.PauseAnimation(model, false);
            }
        }

        // 일시정지 버튼
        if (GUILayout.Button(EditorGUIUtility.IconContent("PauseButton"), GUILayout.Width(40), GUILayout.Height(24)))
            if (_isPlaying)
            {
                _isPaused = !_isPaused;
                AnimationControlSystem.Instance.PauseAnimation(model, _isPaused);
            }

        // 정지 버튼
        if (GUILayout.Button(EditorGUIUtility.IconContent("d_Record Off"), GUILayout.Width(40), GUILayout.Height(24)))
            StopSequence();

        EditorGUILayout.EndHorizontal();

        // 현재 재생 정보
        if (_isPlaying && _currentItemIndex < _sequenceItems.Count)
        {
            var currentItem = _sequenceItems[_currentItemIndex];
            var statusText = _isPaused ? " (일시정지됨)" : "";

            EditorGUILayout.LabelField($"현재 재생 중: {_currentItemIndex + 1}. {currentItem.AnimationClip}{statusText}");

            // 현재 애니메이션 진행 상태
            var normalized = AnimationControlSystem.Instance.GetNormalizedTime(model);
            var clip = AnimationUtils.GetAnimationClip(model, currentItem.AnimationClip);
            if (clip != null)
            {
                var currentTime = normalized * clip.length;
                EditorGUILayout.LabelField($"진행 상태: {currentTime:F2} / {clip.length:F2} 초 ({normalized:P0})");
            }
        }
        else
        {
            EditorGUILayout.LabelField("현재 재생 중인 시퀀스 없음");
        }

        // 재생 속도 조절
        EditorGUI.BeginChangeCheck();
        _playbackSpeed = EditorGUILayout.Slider("재생 속도", _playbackSpeed, 0.1f, 2f);
        if (EditorGUI.EndChangeCheck() && _isPlaying)
            AnimationControlSystem.Instance.SetAnimationSpeed(model, _playbackSpeed);

        EditorGUILayout.EndVertical();
    }

    private void DrawSequenceList(GameObject model)
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("애니메이션 시퀀스", EditorStyles.boldLabel);

        if (_sequenceItems.Count == 0)
        {
            EditorGUILayout.HelpBox("시퀀스에 애니메이션이 없습니다. 아래에서 애니메이션을 추가하세요.", MessageType.Info);
        }
        else
        {
            float totalTime = 0;
            foreach (var item in _sequenceItems)
            {
                var clipLength = AnimationUtils.GetAnimationClipLength(model, item.AnimationClip);
                totalTime += clipLength;
            }

            EditorGUILayout.LabelField($"총 시퀀스 길이: {totalTime:F2} 초");

            EditorGUILayout.Space();

            // 시퀀스 아이템 목록
            for (var i = 0; i < _sequenceItems.Count; i++)
            {
                var item = _sequenceItems[i];
                var style = new GUIStyle(EditorStyles.helpBox);

                if (i == _selectedSequenceIndex)
                    GUI.backgroundColor = new Color(0.8f, 0.9f, 1f);
                else if (i == _currentItemIndex && _isPlaying) GUI.backgroundColor = new Color(0.8f, 1f, 0.8f);

                EditorGUILayout.BeginVertical(style);

                EditorGUILayout.BeginHorizontal();

                if (GUILayout.Button($"{i + 1}. {item.AnimationClip}", EditorStyles.boldLabel))
                    _selectedSequenceIndex = i;

                var clipLength = AnimationUtils.GetAnimationClipLength(model, item.AnimationClip);
                EditorGUILayout.LabelField($"길이: {clipLength:F2}초", GUILayout.Width(80));

                EditorGUILayout.EndHorizontal();

                // 연결된 파티클 정보
                if (item.LinkedParticleIndices.Count > 0)
                {
                    var particles = ParticleEffectSystem.Instance.GetParticleEffects(model, item.AnimationClip);
                    EditorGUILayout.LabelField($"연결된 파티클: {item.LinkedParticleIndices.Count}개");
                }

                // 옵션 정보
                EditorGUILayout.LabelField(
                    $"루프: {(item.Loop ? "예" : "아니오")}, 전환 시간: {item.TransitionTime:F2}초, 랩 모드: {item.WrapMode}");

                GUI.backgroundColor = Color.white;
                EditorGUILayout.EndVertical();

                EditorGUILayout.Space(2);
            }
        }

        EditorGUILayout.EndVertical();
    }

    private void DrawSequenceEditor(GameObject model)
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("시퀀스 편집", EditorStyles.boldLabel);

        if (_selectedSequenceIndex >= 0 && _selectedSequenceIndex < _sequenceItems.Count)
        {
            // 선택된 시퀀스 아이템 편집
            var item = _sequenceItems[_selectedSequenceIndex];

            // 애니메이션 클립 선택
            var availableClips = AnimationControlSystem.Instance.GetAnimationClips(model);
            var clipIndex = Array.IndexOf(availableClips, item.AnimationClip);

            var newClipIndex = EditorGUILayout.Popup("애니메이션 클립", clipIndex, availableClips);
            if (newClipIndex != clipIndex && newClipIndex >= 0)
            {
                item.AnimationClip = availableClips[newClipIndex];

                // 연결된 파티클 인덱스 초기화 (새 클립으로 변경했으므로)
                item.LinkedParticleIndices.Clear();
            }

            // 파티클 효과 연결
            EditorGUILayout.LabelField("연결된 파티클 효과", EditorStyles.boldLabel);
            var particles = ParticleEffectSystem.Instance.GetParticleEffects(model, item.AnimationClip);

            if (particles.Count == 0)
                EditorGUILayout.HelpBox("이 애니메이션에 연결된 파티클 효과가 없습니다.", MessageType.Info);
            else
                for (var i = 0; i < particles.Count; i++)
                {
                    var particle = particles[i];
                    var isLinked = item.LinkedParticleIndices.Contains(i);

                    EditorGUILayout.BeginHorizontal();
                    var newIsLinked = EditorGUILayout.Toggle(isLinked, GUILayout.Width(20));

                    if (newIsLinked != isLinked)
                    {
                        if (newIsLinked)
                            item.LinkedParticleIndices.Add(i);
                        else
                            item.LinkedParticleIndices.Remove(i);

                        // 변경 사항 저장
                        SaveSequenceForModel(model);
                    }

                    var particleName = particle.PrefabPath;
                    var lastSlash = particleName.LastIndexOf('/');
                    if (lastSlash >= 0 && lastSlash < particleName.Length - 1)
                        particleName = particleName.Substring(lastSlash + 1);

                    EditorGUILayout.LabelField(particleName);
                    EditorGUILayout.EndHorizontal();
                }

            EditorGUILayout.Space();

            // 옵션 설정
            EditorGUI.BeginChangeCheck();
            item.Loop = EditorGUILayout.Toggle("루프", item.Loop);
            item.TransitionTime = EditorGUILayout.Slider("전환 시간", item.TransitionTime, 0f, 1f);
            item.WrapMode = (WrapMode)EditorGUILayout.EnumPopup("랩 모드", item.WrapMode);
            if (EditorGUI.EndChangeCheck()) SaveSequenceForModel(model);

            // 아이템 순서 변경 버튼
            EditorGUILayout.BeginHorizontal();

            if (_selectedSequenceIndex > 0)
                if (GUILayout.Button("위로 이동"))
                {
                    var temp = _sequenceItems[_selectedSequenceIndex];
                    _sequenceItems[_selectedSequenceIndex] = _sequenceItems[_selectedSequenceIndex - 1];
                    _sequenceItems[_selectedSequenceIndex - 1] = temp;
                    _selectedSequenceIndex--;
                    SaveSequenceForModel(model);
                }

            if (_selectedSequenceIndex < _sequenceItems.Count - 1)
                if (GUILayout.Button("아래로 이동"))
                {
                    var temp = _sequenceItems[_selectedSequenceIndex];
                    _sequenceItems[_selectedSequenceIndex] = _sequenceItems[_selectedSequenceIndex + 1];
                    _sequenceItems[_selectedSequenceIndex + 1] = temp;
                    _selectedSequenceIndex++;
                    SaveSequenceForModel(model);
                }

            if (GUILayout.Button("삭제", GUILayout.Width(60)))
            {
                _sequenceItems.RemoveAt(_selectedSequenceIndex);
                _selectedSequenceIndex = Mathf.Min(_selectedSequenceIndex, _sequenceItems.Count - 1);
                SaveSequenceForModel(model);
            }

            EditorGUILayout.EndHorizontal();
        }

        // 새 아이템 추가 버튼
        EditorGUILayout.Space();

        if (GUILayout.Button("새 시퀀스 아이템 추가"))
        {
            var availableClips = AnimationControlSystem.Instance.GetAnimationClips(model);
            if (availableClips.Length > 0)
            {
                var newItem = new SequenceItem
                {
                    AnimationClip = availableClips[0],
                    Loop = false,
                    TransitionTime = 0.2f,
                    WrapMode = WrapMode.Default
                };

                _sequenceItems.Add(newItem);
                _selectedSequenceIndex = _sequenceItems.Count - 1;
                SaveSequenceForModel(model);
            }
            else
            {
                EditorUtility.DisplayDialog("오류", "모델에 사용 가능한 애니메이션 클립이 없습니다.", "확인");
            }
        }

        EditorGUILayout.EndVertical();
    }

    // 시퀀스 제어 메서드
    public void PlaySequence()
    {
        if (_sequenceItems.Count == 0 || _selectedModel == null) return;

        _isPlaying = true;
        _isPaused = false;
        _currentItemIndex = 0;
        _lastUpdateTime = (float)EditorApplication.timeSinceStartup;

        // 이전 애니메이션 정지
        AnimationControlSystem.Instance.StopAnimation(_selectedModel);

        // 첫 번째 아이템 재생
        PlayCurrentSequenceItem();

        Debug.Log("시퀀스 재생 시작");
    }

    public void StopSequence()
    {
        if (!_isPlaying) return;

        _isPlaying = false;
        _isPaused = false;

        if (_selectedModel != null)
        {
            // 재생 중인 애니메이션 정지
            AnimationControlSystem.Instance.StopAnimation(_selectedModel);

            // 모델 초기 상태로 리셋
            var controller = _selectedModel.GetComponent<ModelController>();
            if (controller != null) controller.ResetToInitialTransform();
        }

        Debug.Log("시퀀스 재생 정지");
    }

    private void PlayCurrentSequenceItem()
    {
        if (_selectedModel == null || _currentItemIndex >= _sequenceItems.Count) return;

        var currentItem = _sequenceItems[_currentItemIndex];

        // 애니메이션 재생
        AnimationControlSystem.Instance.AssignClip(_selectedModel, currentItem.AnimationClip);
        AnimationControlSystem.Instance.PlayAnimation(_selectedModel, currentItem.AnimationClip);
        AnimationControlSystem.Instance.SetAnimationWrapMode(_selectedModel, currentItem.WrapMode);
        AnimationControlSystem.Instance.SetAnimationSpeed(_selectedModel, _playbackSpeed);

        // 애니메이션 시간을 처음으로 설정
        AnimationControlSystem.Instance.SetAnimationTime(_selectedModel, 0f);

        // 파티클 효과 처리
        UpdateParticleEffects(_selectedModel, currentItem, true);

        Debug.Log($"시퀀스 아이템 재생: {_currentItemIndex} - {currentItem.AnimationClip}");
    }

    private void HandleEditorUpdate()
    {
        if (!_isPlaying || _isPaused || _selectedModel == null) return;

        // 현재 시간 체크
        var currentTime = (float)EditorApplication.timeSinceStartup;
        var deltaTime = currentTime - _lastUpdateTime;
        _lastUpdateTime = currentTime;

        // 현재 아이템 정보
        if (_currentItemIndex >= _sequenceItems.Count) return;

        var currentItem = _sequenceItems[_currentItemIndex];
        var normalized = AnimationControlSystem.Instance.GetNormalizedTime(_selectedModel);

        // 애니메이션이 끝났는지 확인
        if (!currentItem.Loop && normalized >= 0.97f)
        {
            // 다음 아이템으로 이동
            _currentItemIndex++;

            // 모든 아이템 재생 완료 시
            if (_currentItemIndex >= _sequenceItems.Count)
                // 시퀀스 종료
                StopSequence();
            else
                // 다음 아이템 재생
                PlayCurrentSequenceItem();
        }

        // 파티클 업데이트
        UpdateParticleEffects(_selectedModel, currentItem, false);
    }

    private void UpdateParticleEffects(GameObject model, SequenceItem currentItem, bool forceReset)
    {
        var clipName = currentItem.AnimationClip;
        var normalized = AnimationControlSystem.Instance.GetNormalizedTime(model);

        // 현재 클립의 모든 파티클 처리
        var particles = ParticleEffectSystem.Instance.GetParticleEffects(model, clipName);
        for (var i = 0; i < particles.Count; i++)
        {
            var shouldBeActive = currentItem.LinkedParticleIndices.Contains(i);

            // 연결된 파티클만 업데이트
            if (shouldBeActive)
            {
                if (forceReset || particles[i].ParticleInstance == null)
                {
                    // 파티클 새로 생성 및 초기화
                    ParticleUpdater.UpdateParticlesAtTime(model, clipName, 0f);

                    // 현재 시간에 맞게 시뮬레이션 진행
                    if (normalized > 0.01f && particles[i].ParticleInstance != null)
                    {
                        var ps = particles[i].ParticleInstance.GetComponent<ParticleSystem>();
                        if (ps != null)
                            ps.Simulate(normalized * AnimationUtils.GetAnimationClipLength(model, clipName), true,
                                true);
                    }
                }
                else
                {
                    // 이미 존재하는 파티클 업데이트
                    particles[i].ParticleInstance.SetActive(true);
                }
            }
            else if (particles[i].ParticleInstance != null)
            {
                // 연결되지 않은 파티클은 비활성화
                particles[i].ParticleInstance.SetActive(false);
            }
        }
    }

    public void PauseSequence(bool isPaused)
    {
        if (!_isPlaying) return;

        _isPaused = isPaused;

        if (_selectedModel != null)
            // 현재 재생 중인 애니메이션 일시정지/재개
            AnimationControlSystem.Instance.PauseAnimation(_selectedModel, isPaused);

        if (!isPaused) _lastUpdateTime = (float)EditorApplication.timeSinceStartup;

        Debug.Log($"시퀀스 {(isPaused ? "일시정지" : "재개")}");
    }

    // 시퀀스 저장 및 로드
    private void SaveSequenceForModel(GameObject model)
    {
        if (model == null) return;
        var data = new SequenceData();

        // 데이터 변환
        foreach (var item in _sequenceItems)
        {
            var itemData = new SequenceItemData
            {
                clipName = item.AnimationClip,
                particleIndices = new List<int>(item.LinkedParticleIndices),
                loop = item.Loop,
                transitionTime = item.TransitionTime,
                wrapMode = (int)item.WrapMode
            };

            data.items.Add(itemData);
        }

        // JSON 직렬화
        var json = JsonUtility.ToJson(data);

        // EditorPrefs에 저장
        var key = "AnimSequence_" + model.GetInstanceID();
        EditorPrefs.SetString(key, json);

        Debug.Log($"시퀀스 저장 완료: {model.name} - {_sequenceItems.Count}개 항목");
    }

    private void LoadSequenceForModel(GameObject model)
    {
        if (model == null) return;

        _sequenceItems.Clear();
        // EditorPrefs에서 로드
        var key = "AnimSequence_" + model.GetInstanceID();
        var json = EditorPrefs.GetString(key, "");

        if (!string.IsNullOrEmpty(json))
            try
            {
                // JSON 역직렬화
                var data = JsonUtility.FromJson<SequenceData>(json);

                // 데이터 변환
                foreach (var itemData in data.items)
                {
                    var item = new SequenceItem
                    {
                        AnimationClip = itemData.clipName,
                        LinkedParticleIndices = new List<int>(itemData.particleIndices),
                        Loop = itemData.loop,
                        TransitionTime = itemData.transitionTime,
                        WrapMode = (WrapMode)itemData.wrapMode
                    };

                    _sequenceItems.Add(item);
                }

                Debug.Log($"시퀀스 로드 완료: {model.name} - {_sequenceItems.Count}개 항목");
            }
            catch (Exception e)
            {
                Debug.LogError($"시퀀스 로드 실패: {e.Message}");
                _sequenceItems.Clear();
            }
        else
            Debug.Log($"저장된 시퀀스가 없음: {model.name}");
    }

    [Serializable]
    public class SequenceItem
    {
        public string AnimationClip;
        public List<int> LinkedParticleIndices = new();
        public bool Loop;
        public float TransitionTime = 0.2f;
        public WrapMode WrapMode = WrapMode.Default;
    }

    // 직렬화를 위한 임시 컨테이너
    [Serializable]
    private class SequenceData
    {
        public List<SequenceItemData> items = new();
    }

    [Serializable]
    private class SequenceItemData
    {
        public string clipName;
        public List<int> particleIndices = new();
        public bool loop;
        public float transitionTime;
        public int wrapMode;
    }
}
#endif