#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using LogSystem;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// 애니메이션 에디터의 애니메이션 제어 탭
public class AnimationControlTab : IEditorTab
{
    // 코어 상태 관련 필드
    private bool _isInitialized;
    private bool _autoRefresh = true;
    private float _lastUpdateTime;
    private GameObject _lastEditModel;
    private string _lastEditClip;
    
    // UI 상태 관련 필드
    private Vector2 _scrollPosition;
    private Vector2 _activeAnimsScrollPos;
    
    // 에디터 업데이트 호출 빈도
    private float _updateInterval = 0.005f; 

    // 애니메이션 상태 관련 필드
    private string[] _availableClips = new string[0];
    private string _selectedClip;
    private float _scrubberPosition;
    private bool _isPaused;
    private float _playbackSpeed = 1.0f;
    private WrapMode _selectedWrapMode = WrapMode.Default;
    
    // 파티클 드래그 관련 필드
    private int _draggedParticleIndex = -1;
    private Vector2 _dragStartPosition;
    // UI 렌더링 관리자들
    private AnimationListRenderer _animListRenderer;
    private ModelInfoRenderer _modelInfoRenderer;
    private ClipSelectorRenderer _clipSelectorRenderer;
    private AnimationControlsRenderer _controlsRenderer;
    private TimelineRenderer _timelineRenderer;
    private AnimationPropertiesRenderer _propertiesRenderer;
    private AnimationEventsRenderer _eventsRenderer;
    
    public void Initialize()
    {
        if (!_isInitialized)
        {
            InitializeRenderers();
            EditorApplication.update += HandleEditorUpdate;
            _isInitialized = true;
        }
    }
    
    private void InitializeRenderers()
    {
        _animListRenderer = new AnimationListRenderer();
        _modelInfoRenderer = new ModelInfoRenderer();
        _clipSelectorRenderer = new ClipSelectorRenderer();
        _controlsRenderer = new AnimationControlsRenderer();
        _timelineRenderer = new TimelineRenderer();
        _propertiesRenderer = new AnimationPropertiesRenderer();
        _eventsRenderer = new AnimationEventsRenderer();
    }

    public void OnTabUnselected()
    {
        _lastEditModel = AnimationEditorManager.Instance.SelectedModel;
        _lastEditClip = _selectedClip;
    }

    public void OnTabSelected()
    {
        var model = AnimationEditorManager.Instance.SelectedModel;
        if (RootMotionEditorManager.Instance.IsEditModeActive)
            if (model != _lastEditModel || _selectedClip != _lastEditClip)
            {
                RootMotionEditorManager.Instance.ToggleEditMode(null, null);
                Debug.Log("탭이 다시 선택되었고 모델/클립이 변경되어 편집 모드가 종료되었습니다.");
            }
    }

    public void OnTabChanged()
    {
        if (RootMotionEditorManager.Instance.IsEditModeActive)
        {
            var model = AnimationEditorManager.Instance.SelectedModel;
            if (model != _lastEditModel || _selectedClip != _lastEditClip)
            {
                RootMotionEditorManager.Instance.ToggleEditMode(null, null);
                Debug.Log("탭 변경 후 돌아왔고 모델/클립이 변경되어 편집 모드가 종료되었습니다.");
            }
        }
    }

    public void Cleanup()
    {
        if (_isInitialized)
        {
            EditorApplication.update -= HandleEditorUpdate;
            _isInitialized = false;
        }

        if (RootMotionEditorManager.Instance.IsEditModeActive)
            RootMotionEditorManager.Instance.ToggleEditMode(null, null);
    }

    public void OnGUI()
    {
        DrawActiveAnimationsList();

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
            if (GUILayout.Button("애니메이션 컴포넌트 추가")) AddAnimationComponent(selectedModel);
            EditorGUILayout.EndScrollView();
            return;
        }

        _modelInfoRenderer.Draw(selectedModel);
        _clipSelectorRenderer.Draw(selectedModel, ref _availableClips, ref _selectedClip, ref _scrubberPosition);
        _controlsRenderer.Draw(selectedModel, _availableClips, _selectedClip, ref _isPaused, ref _scrubberPosition);
        _timelineRenderer.Draw(selectedModel, _availableClips, _selectedClip, ref _scrubberPosition, 
            ref _lastEditModel, ref _lastEditClip, ref _draggedParticleIndex, 
            ref _dragStartPosition, _autoRefresh);
        _propertiesRenderer.DrawUpdateIntervalField(ref _updateInterval);
        _propertiesRenderer.Draw(selectedModel, _availableClips, _selectedClip, ref _playbackSpeed, ref _selectedWrapMode);
        _eventsRenderer.Draw(selectedModel, _availableClips, _selectedClip);

        EditorGUILayout.EndScrollView();
    }

    private void DrawActiveAnimationsList()
    {
        _animListRenderer.Draw(ref _activeAnimsScrollPos);
    }

    public void UpdateUIForSelectedModel(GameObject model)
    {
        if (model == null) return;

        if (RootMotionEditorManager.Instance.IsEditModeActive &&
            (model != _lastEditModel || _selectedClip != GetCurrentSelectedClip(model)))
        {
            RootMotionEditorManager.Instance.ToggleEditMode(null, null);
            Debug.Log("모델이 변경되어 편집 모드가 종료되었습니다.");
        }

        _availableClips = AnimationControlSystem.Instance.GetAnimationClips(model);
        var currentClip = AnimationControlSystem.Instance.GetAssignedClipName(model);

        if (!string.IsNullOrEmpty(currentClip) && Array.IndexOf(_availableClips, currentClip) >= 0)
        {
            _selectedClip = currentClip;
        }
        else if (_availableClips.Length > 0)
        {
            _selectedClip = _availableClips[0];

            if (!IsModelAnimationPlaying(model))
                AnimationControlSystem.Instance.SetAnimationTime(model, 0f);
        }
        else
        {
            _selectedClip = "";
        }

        UpdateAnimationStateFromModel(model);
        UpdateUIFromModelState(model);
    }

    private string GetCurrentSelectedClip(GameObject model)
    {
        if (model == null) return "";
        return AnimationControlSystem.Instance.GetAssignedClipName(model);
    }

    private bool IsModelAnimationPlaying(GameObject model)
    {
        if (model == null) return false;

        var activeAnimations = AnimationControlSystem.Instance.GetActiveAnimations();
        foreach (var animInfo in activeAnimations)
            if (animInfo.Model == model && animInfo.IsPlaying)
                return true;

        return false;
    }

    private void UpdateAnimationStateFromModel(GameObject model)
    {
        var activeAnimations = AnimationControlSystem.Instance.GetActiveAnimations();
        AnimationStateInfo stateInfo = null;

        foreach (var animInfo in activeAnimations)
            if (animInfo.Model == model)
            {
                stateInfo = animInfo;
                break;
            }

        if (stateInfo != null)
        {
            _playbackSpeed = stateInfo.Speed;
            _isPaused = stateInfo.IsPaused;
            _scrubberPosition = stateInfo.NormalizedTime;
            _selectedWrapMode = stateInfo.WrapMode;
        }
        else
        {
            _playbackSpeed = 1.0f;
            _isPaused = false;
            _scrubberPosition = 0f;
            _selectedWrapMode = WrapMode.Default;
        }
    }

    public void UpdateUIFromModelState(GameObject model)
    {
        if (model == null) return;

        var controller = AnimationControlSystem.Instance;
        _availableClips = controller.GetAnimationClips(model);
        var stateInfo = controller.GetAnimationState(model);

        if (stateInfo != null && !string.IsNullOrEmpty(stateInfo.CurrentClip))
        {
            _selectedClip = stateInfo.CurrentClip;
            _playbackSpeed = stateInfo.Speed;
            _isPaused = stateInfo.IsPaused;
            _scrubberPosition = stateInfo.NormalizedTime;
            _selectedWrapMode = stateInfo.WrapMode;
        }
        else if (_availableClips.Length > 0)
        {
            _selectedClip = _availableClips[0];
            _playbackSpeed = 1.0f;
            _isPaused = false;
            _scrubberPosition = 0f;
            _selectedWrapMode = WrapMode.Default;
        }
        else
        {
            _selectedClip = "";
        }
    }

    private void AddAnimationComponent(GameObject model)
    {
        if (model == null) return;

        var menu = new GenericMenu();

        menu.AddItem(new GUIContent("Legacy Animation"), false, () =>
        {
            Undo.RecordObject(model, "Add Animation Component");
            model.AddComponent<Animation>();
        });

        menu.AddItem(new GUIContent("Mecanim Animator"), false, () =>
        {
            Undo.RecordObject(model, "Add Animator Component");
            model.AddComponent<Animator>();
        });

        menu.ShowAsContext();
    }

    private void HandleEditorUpdate()
    {
        if (_autoRefresh)
        {
            var currentTime = (float)EditorApplication.timeSinceStartup;
            if (currentTime - _lastUpdateTime > _updateInterval) // 하드코딩된 값 대신 변수 사용
            {
                _lastUpdateTime = currentTime;
                UpdateActiveAnimations();
                UpdateSelectedModelScrubberPosition();
            }
        }
    }
    private void UpdateActiveAnimations()
    {
        var activeAnimations = AnimationControlSystem.Instance.GetActiveAnimations();
        foreach (var animState in activeAnimations)
        {
            if (animState.Model != null && animState.IsPlaying && !animState.IsPaused)
            {
                var useMotionData = EditorPrefs.GetBool("UseMotionData_" + animState.Model.GetInstanceID(), true);
                
                if (useMotionData && !RootMotionEditorManager.Instance.IsEditModeActive)
                {
                    MotionDataUtils.LoadAndApplyMotionData(animState.Model, animState.CurrentClip, animState.NormalizedTime);
                }
                
                ParticleUpdater.UpdateParticlesAtTime(
                    animState.Model, 
                    animState.CurrentClip, 
                    animState.NormalizedTime
                );
            }
        }
    }
    
    private void UpdateSelectedModelScrubberPosition()
    {
        var selectedModel = AnimationEditorManager.Instance.SelectedModel;
        if (selectedModel != null && !string.IsNullOrEmpty(_selectedClip))
        {
            _scrubberPosition = AnimationControlSystem.Instance.GetNormalizedTime(selectedModel);
        }
    }

    public float GetScrubberPosition()
    {
        return _scrubberPosition;
    }

    private void Repaint()
    {
        EditorWindow.GetWindow<AnimationEditorToolWindow>().Repaint();
    }
}
#endif