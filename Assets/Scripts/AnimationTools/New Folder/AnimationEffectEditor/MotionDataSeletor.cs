using System.Collections.Generic;
using LogSystem;
using UnityEditor;
using UnityEngine;

public class RootMotionEditorManager : Singleton<RootMotionEditorManager>
{
    private const string directory = "Assets/Resources/SO/Animation/MotionDataAssets";

    // 에셋 관리
    private readonly MotionDataAssetManager _assetManager = new();
    private readonly Dictionary<float, MotionKeyframe> _capturedFrames = new();

    // 자동 적용용 MotionDataAsset 저장 딕셔너리 추가 (모델ID_클립이름 => 에셋)
    private readonly Dictionary<string, MotionDataAsset> _autoApplyAssets = new();

    // 키프레임 관리
    private readonly KeyframeManager _keyframeManager = new();
    private string _animationClipName;
    private string _animControllerName;

    private float _currentScrubberPosition;

    // 모션 캡처
    private GameObject _targetModel;

    // 속성들
    public bool IsEditModeActive { get; private set; }

    public bool HasSelectedKeyframe => _keyframeManager.HasSelectedKeyframe;

    // 편집 모드 토글
    public void ToggleEditMode(GameObject model, string clipName)
    {
        if (!IsEditModeActive)
        {
            // 편집 모드 활성화
            IsEditModeActive = true;
            _targetModel = model;
            _animationClipName = clipName;

            // 애니메이션 컨트롤러 이름 가져오기
            _animControllerName = GetAnimatorControllerName(model);

            // 초기 위치와 회전 저장
            if (model != null)
            {
                // 초기 위치 및 회전으로 돌아가는 버튼 추가
                var controller = model.GetComponent<ModelController>();
                if (controller != null && GUILayout.Button("초기 상태로 리셋"))
                {
                    controller.ResetToInitialTransform();
                }
            }

            // 에셋 이름 조합 (애니메이션컨트롤러_클립이름)
            var assetName = $"{_animControllerName}_{clipName}";

            // 해당 이름의 에셋 찾거나 새로 생성
            var asset = FindOrCreateMotionDataAsset(assetName);
            if (asset != null)
            {
                _assetManager.SetSelectedMotionDataAsset(asset);
                LoadCapturedKeyframes();
            }
            else
            {
                // 에셋을 찾지 못한 경우 에셋 선택 창 표시
                MotionDataAssetFinder.ShowWindow();
            }

            RegisterKeyframeManager();
        }
        else
        {
            // 저장 여부 확인
            if (_assetManager.SelectedAsset != null && _capturedFrames.Count > 0)
            {
                var save = _assetManager.ShowSaveConfirmDialog();
                if (save) SaveCapturedKeyframes();
            }

            // 편집 모드 비활성화
            IsEditModeActive = false;
            _keyframeManager.ClearKeyframes();
            _capturedFrames.Clear();
        }
    }

    // 자동 적용을 위한 MotionDataAsset 선택 메서드
    public void SelectMotionDataAssetForAutoApply(GameObject model, string clipName)
    {
        if (model == null || string.IsNullOrEmpty(clipName)) return;

        var key = $"{model.GetInstanceID()}_{clipName}";

        // 정보 다이얼로그 표시
        EditorUtility.DisplayDialog("MotionDataAsset 선택", "자동 적용에 사용할 MotionDataAsset을 선택해주세요.", "확인");

        // 에셋 선택창 표시
        var controlID = EditorGUIUtility.GetControlID(FocusType.Passive);
        MotionDataAsset currentAsset = null;

        if (_autoApplyAssets.ContainsKey(key)) currentAsset = _autoApplyAssets[key];

        EditorGUIUtility.ShowObjectPicker<MotionDataAsset>(currentAsset, false, "t:MotionDataAsset", controlID);

        // 에디터 업데이트 이벤트 등록 (에셋 선택 결과 처리)
        EditorApplication.update += () =>
        {
            if (Event.current.commandName == "ObjectSelectorClosed" &&
                EditorGUIUtility.GetObjectPickerControlID() == controlID)
            {
                var asset = EditorGUIUtility.GetObjectPickerObject() as MotionDataAsset;
                if (asset != null)
                {
                    _autoApplyAssets[key] = asset;

                    // 에셋이 선택되었으므로 현재 시간에 모션 데이터 적용
                    var selectedModel = AnimationEditorManager.Instance.SelectedModel;
                    if (selectedModel == model)
                    {
                        // AnimationControlTab에서 현재 스크러버 위치 가져오기 위한 윈도우 참조
                        var window =
                            EditorWindow.GetWindow<AnimationEditorToolWindow>(false, "Animation Editor Tool", false);
                        if (window != null)
                        {
                            var scrubberPosition = window.ControlTab.GetScrubberPosition();
                            ApplyMotionDataToModel(model, asset, clipName, scrubberPosition);
                        }
                    }
                }

                EditorApplication.update -= EditorApplication.update;
            }
        };
    }

// 2. GetMotionDataAssetForAutoApply 메서드 개선 - 에셋 캐싱 강화
    public MotionDataAsset GetMotionDataAssetForAutoApply(GameObject model, string clipName)
    {
        if (model == null || string.IsNullOrEmpty(clipName)) return null;

        var key = $"{model.GetInstanceID()}_{clipName}";

        // 캐시된 에셋이 있으면 반환
        if (_autoApplyAssets.ContainsKey(key) && _autoApplyAssets[key] != null) 
            return _autoApplyAssets[key];

        // 키가 없으면 기본적으로 모델의 애니메이터 컨트롤러와 클립 이름을 조합한 에셋 검색
        var assetName = $"{GetAnimatorControllerName(model)}_{clipName}";

        // 기존 에셋 찾기
        var guids = AssetDatabase.FindAssets($"t:MotionDataAsset {assetName}");
        foreach (var guid in guids)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var asset = AssetDatabase.LoadAssetAtPath<MotionDataAsset>(path);

            if (asset != null && asset.name == assetName)
            {
                _autoApplyAssets[key] = asset;
                return asset;
            }
        }

        // 이름으로 검색 실패 시 클립 이름만으로 검색
        guids = AssetDatabase.FindAssets($"t:MotionDataAsset *_{clipName}");
        foreach (var guid in guids)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var asset = AssetDatabase.LoadAssetAtPath<MotionDataAsset>(path);

            if (asset != null && asset.name.EndsWith($"_{clipName}"))
            {
                _autoApplyAssets[key] = asset;
                return asset;
            }
        }

        return null;
    }

// 1. ApplyMotionDataAtTime 메서드 개선 - 키프레임이 없거나 보간 실패 시 안전하게 처리
public void ApplyMotionDataAtTime(GameObject model, AnimationMotionData motionData, float normalizedTime)
{
    if (model == null || motionData == null || motionData.keyframes.Count == 0) return;

    // 정렬된 키프레임 목록 확인
    var keyframes = motionData.keyframes;

    // 시간순으로 정렬
    if (keyframes.Count > 1 && keyframes[0].normalizedTime > keyframes[1].normalizedTime)
        keyframes.Sort((a, b) => a.normalizedTime.CompareTo(b.normalizedTime));

    // normalizedTime 위치에 맞는 이전/다음 키프레임 찾기
    var prevIndex = -1;
    var nextIndex = -1;

    for (var i = 0; i < keyframes.Count; i++)
        if (keyframes[i].normalizedTime <= normalizedTime)
        {
            prevIndex = i;
        }
        else
        {
            nextIndex = i;
            break;
        }

    // 범위를 벗어난 경우 처리
    if (prevIndex == -1)
    {
        // 첫 번째 키프레임보다 이전
        if (nextIndex != -1) ApplyKeyframeToModel(model, keyframes[nextIndex]);
        return;
    }

    if (nextIndex == -1)
    {
        // 마지막 키프레임 이후
        ApplyKeyframeToModel(model, keyframes[prevIndex]);
        return;
    }

    try
    {
        // 이전/다음 키프레임 사이 보간
        var prevKeyframe = keyframes[prevIndex];
        var nextKeyframe = keyframes[nextIndex];

        // 보간 계수 계산 (0-1 사이 값)
        var t = (normalizedTime - prevKeyframe.normalizedTime) /
                (nextKeyframe.normalizedTime - prevKeyframe.normalizedTime);

        // 보간 타입에 따라 계수 조정
        t = InterpolateByType(t, prevKeyframe.interpolationType, prevKeyframe.customCurve);

        // 위치 보간 - 로컬 좌표계 기준
        var localPrevOffset = prevKeyframe.position;
        var localNextOffset = nextKeyframe.position;
        var interpolatedLocalOffset = Vector3.Lerp(localPrevOffset, localNextOffset, t);

        // 회전 보간 - 로컬 좌표계 기준
        var localPrevRotation = Quaternion.Euler(prevKeyframe.rotation);
        var localNextRotation = Quaternion.Euler(nextKeyframe.rotation);
        var interpolatedLocalRotation = Quaternion.Slerp(localPrevRotation, localNextRotation, t);

        // 초기 위치 (ModelController 컴포넌트)
        var controller = model.GetComponent<ModelController>();
        if (controller == null)
        {
            DevLog.LogError("모델 컨트롤러가 없습니다. 개발자에게 버그를 알려주세요.");
            return;
        }
        
        var initialPosition = controller != null ? controller.InitialPosition : model.transform.position;
        var initialRotation = controller != null ? controller.InitialRotation : model.transform.rotation;

        // 최종 위치 계산
        var worldOffset = model.transform.TransformDirection(interpolatedLocalOffset);
        var interpolatedPosition = initialPosition + worldOffset;

        // 최종 회전 계산
        var interpolatedRotation = initialRotation * interpolatedLocalRotation;

        // 모델에 적용
        model.transform.position = interpolatedPosition;
        model.transform.rotation = interpolatedRotation;

        // 씬 뷰 업데이트
        SceneView.RepaintAll();
    }
    catch (System.Exception e)
    {
        Debug.LogError($"모션 데이터 적용 중 오류 발생: {e.Message}");
    }
}


// 특정 MotionDataAsset을 모델에 적용
    public void ApplyMotionDataToModel(GameObject model, MotionDataAsset asset, string clipName, float normalizedTime)
    {
        if (model == null || asset == null || string.IsNullOrEmpty(clipName)) return;

        var motionData = asset.GetMotionData(clipName);
        if (motionData != null && motionData.keyframes.Count > 0)
            ApplyMotionDataAtTime(model, motionData, normalizedTime);
    }

    // 애니메이터 컨트롤러 이름 가져오기
    private string GetAnimatorControllerName(GameObject model)
    {
        if (model == null) return "Unknown";

        var animator = model.GetComponentInChildren<Animator>();
        if (animator != null && animator.runtimeAnimatorController != null)
            return animator.runtimeAnimatorController.name;

        return "Unknown";
    }

    // 에셋 이름으로 MotionDataAsset 찾기 또는 생성
    private MotionDataAsset FindOrCreateMotionDataAsset(string assetName)
    {
        var guids = AssetDatabase.FindAssets($"t:MotionDataAsset {assetName}");

        foreach (var guid in guids)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var asset = AssetDatabase.LoadAssetAtPath<MotionDataAsset>(path);

            if (asset != null && asset.name == assetName) return asset;
        }

        // 에셋이 없으면 새로 생성
        var newAsset = ScriptableObject.CreateInstance<MotionDataAsset>();
        newAsset.name = assetName;

        // 저장 경로 설정 (Assets/MotionData 폴더)
        if (!AssetDatabase.IsValidFolder(directory)) AssetDatabase.CreateFolder("Assets", "MotionData");

        var assetPath = $"{directory}/{assetName}.asset";
        AssetDatabase.CreateAsset(newAsset, assetPath);
        AssetDatabase.SaveAssets();

        return newAsset;
    }

    // 에셋 설정
    public void SetMotionDataAsset(MotionDataAsset asset)
    {
        if (asset != null)
        {
            _assetManager.SetSelectedMotionDataAsset(asset);

            // 키프레임 로드
            var keyframeTimes = _assetManager.LoadKeyframesFromAsset(
                _assetManager.SelectedAsset,
                _animationClipName
            );

            _keyframeManager.ClearKeyframes();
            foreach (var time in keyframeTimes) _keyframeManager.AddKeyframe(time);

            LoadCapturedKeyframes();
        }
    }

    // 키프레임 관련 메서드들
    public List<float> GetKeyframeTimes()
    {
        return _keyframeManager.KeyframeTimes;
    }

    public int GetSelectedKeyframeIndex()
    {
        return _keyframeManager.SelectedKeyframeIndex;
    }

    public float GetKeyframeTime(int index)
    {
        if (index >= 0 && index < _keyframeManager.KeyframeTimes.Count)
            return _keyframeManager.KeyframeTimes[index];
        return 0f;
    }

    public void SelectKeyframe(int index)
    {
        if (index >= 0 && index < _keyframeManager.KeyframeTimes.Count)
        {
            // 키프레임 인덱스 설정
            var prevIndex = _keyframeManager.SelectedKeyframeIndex;
            _keyframeManager.SelectedKeyframeIndex = index;

            // 선택이 변경된 경우만 이벤트 발생
            if (prevIndex != index)
            {
                // 선택된 키프레임으로 스크러버 이동
                var keyTime = _keyframeManager.KeyframeTimes[index];
                _currentScrubberPosition = keyTime;

                // 키프레임 데이터 모델에 적용
                OnKeyframeSelected(index);

                // 에디터 윈도우 갱신
                if (EditorWindow.focusedWindow != null) EditorWindow.focusedWindow.Repaint();
            }
        }
    }

    // 타임라인 UI 요소 그리기
    public void DrawEditorControls()
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);

        // 선택된 데이터 에셋 표시
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("선택된 에셋:", GUILayout.Width(80));
        EditorGUI.BeginDisabledGroup(true);
        EditorGUILayout.ObjectField(_assetManager.SelectedAsset, typeof(MotionDataAsset), false);
        EditorGUI.EndDisabledGroup();

        if (GUILayout.Button("변경", GUILayout.Width(60))) _assetManager.SelectMotionDataAsset(OnAssetSelected);
        EditorGUILayout.EndHorizontal();

        // 저장 버튼
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("변경사항 저장"))
        {
            SaveCapturedKeyframes();
            ToggleEditMode(null, null); // 편집 모드 종료
        }

        EditorGUILayout.EndHorizontal();

        // 키프레임 툴바
        EditorGUILayout.Space();
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

        if (GUILayout.Button("키프레임 추가", EditorStyles.toolbarButton)) CaptureKeyframe(_currentScrubberPosition);

        EditorGUI.BeginDisabledGroup(!_keyframeManager.HasSelectedKeyframe);
        if (GUILayout.Button("키프레임 삭제", EditorStyles.toolbarButton))
            if (_keyframeManager.HasSelectedKeyframe)
            {
                var time = _keyframeManager.KeyframeTimes[_keyframeManager.SelectedKeyframeIndex];
                _capturedFrames.Remove(time);
                _keyframeManager.RemoveSelectedKeyframe();
            }

        EditorGUI.EndDisabledGroup();

        EditorGUILayout.EndHorizontal();

        EditorGUILayout.EndVertical();
    }

    // 에셋 선택 후 콜백
    private void OnAssetSelected(MotionDataAsset asset)
    {
        if (asset != null) LoadCapturedKeyframes();
    }

    // 키프레임 마커 표시
    public void DrawKeyframeMarkers(Rect timelineRect)
    {
        // 선택된 키프레임 인덱스 저장
        var previousSelectedIndex = _keyframeManager.SelectedKeyframeIndex;
        var wasDragging = _keyframeManager.IsDraggingKeyframe;

        // 키프레임 마커 그리기
        _keyframeManager.DrawKeyframeMarkers(timelineRect);

        // 선택된 키프레임이 변경되었거나 드래그 중이면 처리
        if (previousSelectedIndex != _keyframeManager.SelectedKeyframeIndex || wasDragging)
        {
            // 선택된 키프레임 처리
            OnKeyframeSelected(_keyframeManager.SelectedKeyframeIndex);

            // 스크러버 위치 업데이트
            if (_keyframeManager.HasSelectedKeyframe)
            {
                var keyTime = _keyframeManager.KeyframeTimes[_keyframeManager.SelectedKeyframeIndex];
                _currentScrubberPosition = keyTime;

                // 애니메이션 타임 업데이트
                if (_targetModel != null) AnimationControlSystem.Instance.SetAnimationTime(_targetModel, keyTime);
            }

            // 에디터 윈도우 갱신
            if (EditorWindow.focusedWindow != null) EditorWindow.focusedWindow.Repaint();
        }
    }

    // 타임라인 마우스 이벤트 처리
    public void HandleTimelineMouseEvents(Rect timelineRect)
    {
        _keyframeManager.HandleTimelineMouseEvents(timelineRect, OnKeyframeSelected);
    }

    // 키프레임 선택 콜백
    private void OnKeyframeSelected(int index)
    {
        if (index >= 0 && index < _keyframeManager.KeyframeTimes.Count)
        {
            var time = _keyframeManager.KeyframeTimes[index];

            // 선택된 키프레임의 데이터 가져오기
            if (_capturedFrames.TryGetValue(time, out var keyframe))
            {
                Debug.Log($"키프레임 {index + 1} 선택됨 - 시간: {time:F2}, 위치: {keyframe.position}, 회전: {keyframe.rotation}");

                ApplyKeyframeToModel(keyframe);
            }
        }
    }

    // RootMotionEditorManager 클래스에 다음 메소드 추가
    public void RegisterKeyframeManager()
    {
        // KeyframeManager에 이벤트 리스너 추가
        _keyframeManager.OnScrubberPositionChanged = position =>
        {
            UpdateScrubberPosition(position);
            UpdateAnimation(position);
            SceneView.RepaintAll();
        };
    }

    // 3. ApplyKeyframeToModel 메서드 개선 - ModelController 자동 추가
    public void ApplyKeyframeToModel(GameObject model, MotionKeyframe keyframe)
    {
        if (model == null) return;

        try
        {
            var localOffset = keyframe.position;
            var worldOffset = model.transform.TransformDirection(localOffset);

            // ModelController 사용하여 초기 상태 가져오기
            var controller = model.GetComponent<ModelController>();
            if (controller == null)
            {
                DevLog.LogError("Controller가 아직 할당 되지 않았습니다. 개발자에게 버그를 알려주세요");
                return;
            }
        
            var initialPosition = controller != null ? controller.InitialPosition : model.transform.position;
            var initialRotation = controller != null ? controller.InitialRotation : model.transform.rotation;

            // 목표 위치 계산 (초기 위치에서 월드 좌표계로 변환된 오프셋을 더함)
            var targetPosition = initialPosition + worldOffset;

            // 로컬 회전을 월드 회전으로 변환
            var localRotation = Quaternion.Euler(keyframe.rotation);
            // 초기 회전과 로컬 회전을 결합
            var targetRotation = initialRotation * localRotation;

            // 모델에 적용
            model.transform.position = targetPosition;
            model.transform.rotation = targetRotation;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"키프레임 적용 중 오류 발생: {e.Message}");
        }
    }
    // 기존 메서드 (편집 모드에서 사용)
    private void ApplyKeyframeToModel(MotionKeyframe keyframe)
    {
        if (_targetModel == null) return;

        var localOffset = keyframe.position;
        var worldOffset = _targetModel.transform.TransformDirection(localOffset);

        // 목표 위치 계산 (현재 위치에서 월드 좌표계로 변환된 오프셋을 더함)
        var controller = _targetModel.GetComponent<ModelController>();
        var targetPosition = controller.InitialPosition + worldOffset;

        // 로컬 회전을 월드 회전으로 변환
        var localRotation = Quaternion.Euler(keyframe.rotation);
        // 모델의 현재 회전과 로컬 회전을 결합
        var targetRotation = controller.InitialRotation * localRotation;

        // TODO: 여기는 원래 Rb를 사용해서 처리했어야했는데, 불가능했어서 이렇게 바꿈
        _targetModel.transform.position = targetPosition;
        _targetModel.transform.rotation = targetRotation;

        // 로그 출력
        Debug.Log($"모델에 적용 (Transform, 로컬 공간): 위치={targetPosition}, 회전={targetRotation}");
    }

    private void InterpolateMotionBetweenKeyframes(float normalizedTime)
    {
        if (_targetModel == null || _keyframeManager.KeyframeCount < 2) return;

        // 정렬된 키프레임 시간 가져오기
        var keyframeTimes = _keyframeManager.KeyframeTimes;

        // normalizedTime 위치에 맞는 이전/다음 키프레임 인덱스 찾기
        var prevIndex = -1;
        var nextIndex = -1;

        for (var i = 0; i < keyframeTimes.Count; i++)
            if (keyframeTimes[i] <= normalizedTime)
            {
                prevIndex = i;
            }
            else
            {
                nextIndex = i;
                break;
            }

        // 범위를 벗어난 경우 처리
        if (prevIndex == -1)
        {
            // 첫 번째 키프레임보다 이전
            if (nextIndex != -1 && _capturedFrames.TryGetValue(keyframeTimes[nextIndex], out var firstKeyframe))
                ApplyKeyframeToModel(firstKeyframe);
            return;
        }

        if (nextIndex == -1)
        {
            // 마지막 키프레임 이후
            if (_capturedFrames.TryGetValue(keyframeTimes[prevIndex], out var lastKeyframe))
                ApplyKeyframeToModel(lastKeyframe);
            return;
        }

        // 이전/다음 키프레임 가져오기
        var prevTime = keyframeTimes[prevIndex];
        var nextTime = keyframeTimes[nextIndex];

        if (!_capturedFrames.TryGetValue(prevTime, out var prevKeyframe) ||
            !_capturedFrames.TryGetValue(nextTime, out var nextKeyframe))
            return;

        // 보간 계수 계산 (0-1 사이 값)
        var t = (normalizedTime - prevTime) / (nextTime - prevTime);

        // 보간 타입에 따라 계수 조정
        t = InterpolateByType(t, prevKeyframe.interpolationType);

        // 위치 보간 - 로컬 좌표계 기준
        var localPrevOffset = prevKeyframe.position;
        var localNextOffset = nextKeyframe.position;
        var interpolatedLocalOffset = Vector3.Lerp(localPrevOffset, localNextOffset, t);

        // 회전 보간 - 로컬 좌표계 기준
        var localPrevRotation = Quaternion.Euler(prevKeyframe.rotation);
        var localNextRotation = Quaternion.Euler(nextKeyframe.rotation);
        var interpolatedLocalRotation = Quaternion.Slerp(localPrevRotation, localNextRotation, t);

        // 최종 위치 계산
        var contoller = _targetModel.GetComponent<ModelController>();
        var interpolatedPosition = contoller.InitialPosition + interpolatedLocalOffset;

        // 최종 회전 계산
        var interpolatedRotation = contoller.InitialRotation * interpolatedLocalRotation;

        // TODO: 여기는 원래 Rb를 사용해서 처리했어야했는데, 불가능했어서 이렇게 바꿈
        _targetModel.transform.position = interpolatedPosition;
        _targetModel.transform.rotation = interpolatedRotation;

    }

// 보간 타입별 보간 함수 구현
    private float InterpolateByType(float t, InterpolationType type, AnimationCurve customCurve = null)
    {
        switch (type)
        {
            case InterpolationType.Linear:
                return t;

            case InterpolationType.EaseIn:
                return t * t; // 2차 이징 함수

            case InterpolationType.EaseOut:
                return 1f - (1f - t) * (1f - t); // 2차 이징 아웃 함수

            case InterpolationType.EaseInOut:
                // 조합된 이징: t < 0.5일 때 EaseIn, t >= 0.5일 때 EaseOut
                return t < 0.5f ? 2f * t * t : 1f - Mathf.Pow(-2f * t + 2f, 2f) / 2f;

            case InterpolationType.CustomCurve:
                // 커스텀 커브가 제공된 경우 사용
                if (customCurve != null)
                    return customCurve.Evaluate(t);
                return t; // 커브가 없으면 선형 보간

            default:
                return t;
        }
    }

    // 스크러버 위치 업데이트
    public void UpdateScrubberPosition(float position)
    {
        _currentScrubberPosition = position;
    }

    // RootMotionEditorManager 클래스의 UpdateAnimation 메소드 수정
    public void UpdateAnimation(float normalizedTime)
    {
        // 이 메서드는 AnimationControlTab에서 호출되어야 함
        _currentScrubberPosition = normalizedTime;

        // 편집 모드가 활성화되어 있고 키프레임이 있을 때만 보간 적용
        if (IsEditModeActive && _keyframeManager.KeyframeCount > 0)
        {
            // 키프레임 사이 보간 적용
            InterpolateMotionBetweenKeyframes(normalizedTime);

            // 씬 뷰 갱신 강제 요청
            if (_targetModel != null) EditorUtility.SetDirty(_targetModel);
        }
    }

    // 선택된 키프레임 정보 표시
    public void DrawSelectedKeyframeInfo(AnimationClip clip)
    {
        if (clip != null && _keyframeManager.HasSelectedKeyframe)
        {
            var selectedIndex = _keyframeManager.SelectedKeyframeIndex;
            var keyTime = _keyframeManager.KeyframeTimes[selectedIndex];
            var keyTimeAbsolute = keyTime * clip.length;
            var keyFrame = Mathf.FloorToInt(keyTimeAbsolute * clip.frameRate);

            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
            EditorGUILayout.LabelField($"선택된 키프레임: {selectedIndex + 1}/{_keyframeManager.KeyframeCount}");
            EditorGUILayout.LabelField($"시간: {keyTimeAbsolute:F2}초 (프레임: {keyFrame})");
            EditorGUILayout.EndHorizontal();

            // 키프레임 데이터 편집 UI
            DrawKeyframeEditControls(selectedIndex, clip);
        }
    }

    // 키프레임 편집 컨트롤 표시
    private void DrawKeyframeEditControls(int keyframeIndex, AnimationClip clip)
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("키프레임 데이터", EditorStyles.boldLabel);

        // 키프레임 시간 편집 (정규화된 0-1 사이 값)
        EditorGUI.BeginChangeCheck();
        var keyTime = _keyframeManager.KeyframeTimes[keyframeIndex];
        var newTime = EditorGUILayout.Slider("시간", keyTime, 0f, 1f);

        if (EditorGUI.EndChangeCheck())
        {
            // 캡처된 프레임 딕셔너리에서도 업데이트
            if (_capturedFrames.TryGetValue(keyTime, out var keyframe))
            {
                _capturedFrames.Remove(keyTime);
                keyframe.normalizedTime = newTime;
                _capturedFrames[newTime] = keyframe;
            }

            _keyframeManager.UpdateKeyframeTime(keyframeIndex, newTime);
        }

        // 캡처된 프레임 정보 표시
        if (_capturedFrames.TryGetValue(newTime, out var frame))
        {
            EditorGUILayout.Vector3Field("상대적 위치", frame.position);

            var rotationEuler = frame.rotation;
            EditorGUILayout.Vector3Field("상대적 회전", rotationEuler);

            frame.interpolationType = (InterpolationType)EditorGUILayout.EnumPopup(
                "보간 방식",
                frame.interpolationType
            );
        }

        EditorGUILayout.EndVertical();
    }

    // 현재 프레임 캡처
    private void CaptureKeyframe(float normalizedTime)
    {
        if (_targetModel == null) return;

        // 현재 위치와 회전
        var currentPosition = _targetModel.transform.position;
        var currentRotation = _targetModel.transform.rotation;
        MotionKeyframe keyframe;

        // 첫 번째 프레임이거나 키프레임 캡처 시마다 기준점 재설정
        if (_capturedFrames.Count == 0)
        {
            // 첫 프레임은 0,0,0 위치, 기본 회전으로 저장
            keyframe = new MotionKeyframe();
            keyframe.normalizedTime = normalizedTime;
            keyframe.position = Vector3.zero;
            keyframe.rotation = Vector3.zero;
            keyframe.interpolationType = InterpolationType.Linear;

            _capturedFrames[normalizedTime] = keyframe;
            _keyframeManager.AddKeyframe(normalizedTime);
            return;
        }

        var controller = _targetModel.GetComponent<ModelController>();
        var localPositionDelta = currentPosition - controller.InitialPosition;

        // 회전 차이를 로컬 회전으로 변환
        var rotationDelta = controller.InitialRotation * currentRotation;
        var localRotationDelta = rotationDelta.eulerAngles;

        // 새 키프레임 생성
        keyframe = new MotionKeyframe();
        keyframe.normalizedTime = normalizedTime;
        keyframe.position = localPositionDelta;
        keyframe.rotation = localRotationDelta;
        keyframe.interpolationType = InterpolationType.Linear;

        // 키프레임 추가
        _capturedFrames[normalizedTime] = keyframe;
        _keyframeManager.AddKeyframe(normalizedTime);
    }

    // 캡처된 키프레임 저장
    private void SaveCapturedKeyframes()
    {
        if (_assetManager.SelectedAsset == null || _targetModel == null) return;

        var asset = _assetManager.SelectedAsset;
        var motionData = asset.GetOrCreateMotionData(_animationClipName);

        // 기존 키프레임 클리어
        motionData.keyframes.Clear();

        // 캡처된 키프레임 추가
        foreach (var pair in _capturedFrames) motionData.keyframes.Add(pair.Value);

        // 키프레임 정렬
        motionData.SortKeyframes();

        // 변경사항 저장
        _assetManager.SaveKeyframesToAsset(_keyframeManager.KeyframeTimes);
    }

    // 캡처된 키프레임 로드
    private void LoadCapturedKeyframes()
    {
        if (_assetManager.SelectedAsset == null) return;

        var asset = _assetManager.SelectedAsset;
        var motionData = asset.GetMotionData(_animationClipName);

        // 기존 캡처 데이터 클리어
        _capturedFrames.Clear();
        _keyframeManager.ClearKeyframes();

        if (motionData != null)
            // 키프레임 로드
            foreach (var keyframe in motionData.keyframes)
            {
                _capturedFrames[keyframe.normalizedTime] = keyframe;
                _keyframeManager.AddKeyframe(keyframe.normalizedTime);
            }
    }
}

public class MotionDataAssetFinder : EditorWindow
{
    private readonly List<MotionDataAsset> searchResults = new();
    private bool focusSearchField = true;
    private Vector2 scrollPosition;
    private string searchQuery = "";
    private int selectedIndex;

    private void OnEnable()
    {
        PerformSearch();
    }

    private void OnGUI()
    {
        // 키보드 입력 처리
        HandleKeyboardInput();

        EditorGUILayout.BeginVertical();
        EditorGUILayout.LabelField("MotionDataAsset 검색", EditorStyles.boldLabel);

        GUI.SetNextControlName("SearchField");
        var newSearchQuery = EditorGUILayout.TextField(searchQuery);

        if (newSearchQuery != searchQuery)
        {
            searchQuery = newSearchQuery;
            PerformSearch();
            selectedIndex = searchResults.Count > 0 ? 0 : -1;
        }

        if (focusSearchField)
        {
            EditorGUI.FocusTextInControl("SearchField");
            focusSearchField = false;
        }

        EditorGUILayout.Space();

        scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);
        DrawSearchResults();
        EditorGUILayout.EndScrollView();

        EditorGUILayout.EndVertical();

        // UI 변경사항이 있으면 윈도우 갱신
        if (GUI.changed) Repaint();
    }

    public static void ShowWindow()
    {
        var window = GetWindow<MotionDataAssetFinder>("MotionDataAsset 검색");
        window.minSize = new Vector2(300, 400);
        window.Focus();
    }

    private void PerformSearch()
    {
        searchResults.Clear();

        string[] guids;
        if (string.IsNullOrEmpty(searchQuery))
            // 빈 검색어면 모든 MotionDataAsset 가져오기
            guids = AssetDatabase.FindAssets("t:MotionDataAsset", new[] { "Assets" });
        else
            // 검색어로 필터링
            guids = AssetDatabase.FindAssets($"{searchQuery} t:MotionDataAsset", new[] { "Assets" });

        foreach (var guid in guids)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var asset = AssetDatabase.LoadAssetAtPath<MotionDataAsset>(path);
            if (asset != null) searchResults.Add(asset);
        }
    }

    private void DrawSearchResults()
    {
        var buttonStyle = new GUIStyle(GUI.skin.button);
        var selectedButtonStyle = new GUIStyle(GUI.skin.button);
        selectedButtonStyle.normal.textColor = Color.red;
        selectedButtonStyle.hover.textColor = Color.red;

        EditorGUILayout.LabelField($"검색 결과: {searchResults.Count}개", EditorStyles.boldLabel);

        for (var i = 0; i < searchResults.Count; i++)
        {
            var asset = searchResults[i];
            var isSelected = i == selectedIndex;

            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);

            if (GUILayout.Button(asset.name, isSelected ? selectedButtonStyle : buttonStyle))
            {
                selectedIndex = i;
                SelectAsset();
            }

            EditorGUILayout.EndHorizontal();
        }
    }

    private void HandleKeyboardInput()
    {
        var e = Event.current;

        if (e.type == EventType.KeyDown)
            switch (e.keyCode)
            {
                case KeyCode.UpArrow:
                    if (searchResults.Count > 0)
                    {
                        selectedIndex = (selectedIndex - 1 + searchResults.Count) % searchResults.Count;
                        AdjustScrollPosition();
                        e.Use();
                    }

                    break;

                case KeyCode.DownArrow:
                    if (searchResults.Count > 0)
                    {
                        selectedIndex = (selectedIndex + 1) % searchResults.Count;
                        AdjustScrollPosition();
                        e.Use();
                    }

                    break;

                case KeyCode.Return:
                case KeyCode.KeypadEnter:
                    if (selectedIndex >= 0 && selectedIndex < searchResults.Count)
                    {
                        SelectAsset();
                        e.Use();
                    }

                    break;

                case KeyCode.Escape:
                    Close();
                    e.Use();
                    break;
            }
    }

    private void AdjustScrollPosition()
    {
        if (selectedIndex >= 0)
        {
            var buttonHeight = EditorGUIUtility.singleLineHeight * 2 + EditorGUIUtility.standardVerticalSpacing;
            var targetY = selectedIndex * buttonHeight;

            var visibleTop = scrollPosition.y;
            var visibleBottom = scrollPosition.y + position.height - EditorGUIUtility.singleLineHeight * 5;

            if (targetY < visibleTop)
                scrollPosition.y = targetY;
            else if (targetY > visibleBottom)
                scrollPosition.y = targetY - position.height + buttonHeight + EditorGUIUtility.singleLineHeight * 5;
        }
    }

    private void SelectAsset()
    {
        if (selectedIndex >= 0 && selectedIndex < searchResults.Count)
        {
            var selectedAsset = searchResults[selectedIndex];
            RootMotionEditorManager.Instance.SetMotionDataAsset(selectedAsset);
            Close();
        }
    }
}