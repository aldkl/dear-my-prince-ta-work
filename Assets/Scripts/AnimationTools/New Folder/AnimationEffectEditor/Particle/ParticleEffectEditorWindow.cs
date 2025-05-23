// ParticleEffectEditorWindow.cs
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public class ParticleEffectEditorWindow : EditorWindow
{
    private GameObject _targetModel;
    private string _animationClip;
    private int _particleIndex;
    private ParticleEffectInfo _effectInfo;
    private Editor _particleEditor;
    private bool _previewVisible = true;
    
    private float _normalizedTime;
    private float _delay;
    private bool _isWorldSpace;
    private Transform _selectedParent;
    private Vector2 _scrollPos;
    private bool _loopEnabled = true;
    
    public static void ShowWindow(GameObject model, string animationClip, int particleIndex)
    {
        var window = GetWindow<ParticleEffectEditorWindow>(true, "파티클 효과 편집", true);
        window.position = new Rect(Screen.width/2 - 200, Screen.height/2 - 150, 400, 300);
        window._targetModel = model;
        window._animationClip = animationClip;
        window._particleIndex = particleIndex;
        window.LoadParticleInfo();
        window.Show();
    }
    
    private void LoadParticleInfo()
    {
        var effects = ParticleEffectSystem.Instance.GetParticleEffects(_targetModel, _animationClip);
        if (_particleIndex >= 0 && _particleIndex < effects.Count)
        {
            _effectInfo = effects[_particleIndex];
            _normalizedTime = _effectInfo.NormalizedTime;
            _delay = _effectInfo.Delay;
            _isWorldSpace = _effectInfo.IsWorldSpace;
            _selectedParent = _effectInfo.Parent;
        
            // 루프 설정 로드 (ParticleEffectInfo에 Loop 속성이 있다고 가정)
            _loopEnabled = _effectInfo.Loop; 
        }
    }
    
    private void OnGUI()
    {
        if (_effectInfo == null)
        {
            EditorGUILayout.HelpBox("파티클 효과 정보를 불러올 수 없습니다.", MessageType.Error);
            return;
        }
        
        EditorGUILayout.BeginVertical();
        
        EditorGUILayout.LabelField("파티클 효과 편집", EditorStyles.boldLabel);
        EditorGUILayout.LabelField($"모델: {_targetModel.name}");
        EditorGUILayout.LabelField($"애니메이션: {_animationClip}");
        
        string prefabName = System.IO.Path.GetFileNameWithoutExtension(_effectInfo.PrefabPath);
        EditorGUILayout.LabelField($"파티클 프리팹: {prefabName}");
        
        EditorGUILayout.Space();
        
        // 타이밍 편집
        EditorGUILayout.LabelField("타이밍", EditorStyles.boldLabel);
    
        EditorGUI.BeginChangeCheck();
        _normalizedTime = EditorGUILayout.Slider("실행 시간", _normalizedTime, 0f, 1f);
        _delay = EditorGUILayout.FloatField("딜레이 (초)", _delay);
        _loopEnabled = EditorGUILayout.Toggle("루프 사용", _loopEnabled); // 루프 토글 추가
        if (EditorGUI.EndChangeCheck())
        {
            UpdateParticleTiming();
        }
        
        EditorGUILayout.Space();
        
        // 위치 및 회전 편집 - 직접 입력 필드 제거
        EditorGUILayout.LabelField("위치 및 회전", EditorStyles.boldLabel);
        
        // 현재 위치/회전/스케일 정보 표시 (읽기 전용)
        EditorGUI.BeginDisabledGroup(true);
        
        if (_effectInfo.ParticleInstance != null)
        {
            if (_effectInfo.IsWorldSpace || _effectInfo.ParticleInstance.transform.parent == null)
            {
                EditorGUILayout.Vector3Field("위치", _effectInfo.ParticleInstance.transform.position);
                EditorGUILayout.Vector3Field("회전", _effectInfo.ParticleInstance.transform.rotation.eulerAngles);
                EditorGUILayout.Vector3Field("스케일", _effectInfo.ParticleInstance.transform.localScale);
            }
            else
            {
                EditorGUILayout.Vector3Field("로컬 위치", _effectInfo.ParticleInstance.transform.localPosition);
                EditorGUILayout.Vector3Field("로컬 회전", _effectInfo.ParticleInstance.transform.localRotation.eulerAngles);
                EditorGUILayout.Vector3Field("로컬 스케일", _effectInfo.ParticleInstance.transform.localScale);
            }
        }
        else
        {
            EditorGUILayout.Vector3Field("위치", Vector3.zero);
            EditorGUILayout.Vector3Field("회전", Vector3.zero);
            EditorGUILayout.Vector3Field("스케일", Vector3.one);
        }
        
        EditorGUI.EndDisabledGroup();
        
        // 사용자 가이드 메시지
        EditorGUILayout.HelpBox(
            "파티클의 위치, 회전, 스케일은 씬 뷰에서 직접 조절해주세요.\n" +
            "유니티의 트랜스폼 도구를 사용하여 변경하면 자동으로 저장됩니다.", 
            MessageType.Info
        );
        
        // 씬 뷰에서 선택 버튼
        if (GUILayout.Button("씬 뷰에서 선택", GUILayout.Height(30)))
        {
            if (_effectInfo.ParticleInstance != null)
            {
                Selection.activeGameObject = _effectInfo.ParticleInstance;
                SceneView.lastActiveSceneView.FrameSelected();
            }
        }
    
        EditorGUILayout.Space();
        
        // 프리셋으로 저장 버튼
        if (GUILayout.Button("프리셋으로 저장", GUILayout.Height(30)))
        {
            SaveAsPreset();
        }
        
        EditorGUILayout.Space();
        
        // 확인 및 취소 버튼
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("취소", GUILayout.Height(30)))
        {
            Close();
        }
        
        if (GUILayout.Button("적용", GUILayout.Height(30)))
        {
            ApplyChanges();
            Close();
        }
        EditorGUILayout.EndHorizontal();
        
        EditorGUILayout.EndVertical();
    }
    
    private void ShowParentSelectionMenu()
    {
        GenericMenu menu = new GenericMenu();
        
        // '없음' 옵션 (루트)
        menu.AddItem(new GUIContent("없음 (루트)"), _selectedParent == _targetModel.transform, () => {
            _selectedParent = _targetModel.transform;
            UpdateParticleParent();
        });
        
        // 모든 트랜스폼 목록
        Transform[] allTransforms = _targetModel.GetComponentsInChildren<Transform>(true);
        foreach (var t in allTransforms)
        {
            // 모델 자신은 제외
            if (t == _targetModel.transform) continue;
            
            string path = GetHierarchyPath(t);
            menu.AddItem(new GUIContent(path), _selectedParent == t, () => {
                _selectedParent = t;
                UpdateParticleParent();
            });
        }
        
        menu.ShowAsContext();
    }
    
    private string GetHierarchyPath(Transform t)
    {
        if (t == null) return "";
        if (t.parent == null) return t.name;
        
        return GetHierarchyPath(t.parent) + "/" + t.name;
    }
    
    private void UpdateParticleTiming()
    {
        if (_effectInfo == null) return;
    
        _effectInfo.NormalizedTime = _normalizedTime;
        _effectInfo.Delay = _delay;
        _effectInfo.Loop = _loopEnabled;
    
        // 파티클 인스턴스가 있으면 루프 설정 적용
        if (_effectInfo.ParticleInstance != null)
        {
            // 파티클 시스템 컴포넌트의 루프 설정 업데이트
            ParticleSystem ps = _effectInfo.ParticleInstance.GetComponent<ParticleSystem>();
            if (ps != null)
            {
                var main = ps.main;
                main.loop = _loopEnabled;
            }
        
            // ParticleEffectEditor 컴포넌트가 있으면 루프 설정 업데이트
            ParticleEffectEditor editor = _effectInfo.ParticleInstance.GetComponent<ParticleEffectEditor>();
            if (editor != null)
            {
                editor.UpdateLoopSetting(_loopEnabled);
            }
        }
    }
    
    private void UpdateParticleTransform()
    {
        if (_effectInfo == null) return;
        
        _effectInfo.LocalPosition = _targetModel.transform.localPosition;
        _effectInfo.LocalRotation = _targetModel.transform.localRotation;
    }
    
    private void UpdateParticleSpaceType()
    {
        if (_effectInfo == null) return;
        
        _effectInfo.IsWorldSpace = _isWorldSpace;
        
        // 변경사항 저장 (실제 적용은 ApplyChanges에서)
    }
    
    private void UpdateParticleParent()
    {
        if (_effectInfo == null) return;
        
        _effectInfo.Parent = _selectedParent;
        _effectInfo.ParentName = _selectedParent != null ? _selectedParent.name : "";
        
        // 변경사항 저장 (실제 적용은 ApplyChanges에서)
    }
    
    private void ApplyChanges()
    {
        if (_effectInfo == null || _targetModel == null || string.IsNullOrEmpty(_animationClip)) return;
    
        // 타이밍 정보 업데이트
        _effectInfo.NormalizedTime = _normalizedTime;
        _effectInfo.Delay = _delay;
        _effectInfo.Loop = _loopEnabled; // 루프 설정 저장
    
        // 파티클 인스턴스가 존재하면 트랜스폼 정보 적용
        if (_effectInfo.ParticleInstance != null)
        {
            Transform particleTransform = _effectInfo.ParticleInstance.transform;
        
            if (_isWorldSpace || particleTransform.parent == null)
            {
                _effectInfo.LocalPosition = particleTransform.position;
                _effectInfo.LocalRotation = particleTransform.rotation;
                _effectInfo.LocalScale = particleTransform.localScale; // 스케일 정보 저장
            }
            else
            {
                _effectInfo.LocalPosition = particleTransform.localPosition;
                _effectInfo.LocalRotation = particleTransform.localRotation;
                _effectInfo.LocalScale = particleTransform.localScale; // 스케일 정보 저장
            }
        
            // 파티클 시스템 컴포넌트에 루프 설정 적용
            ParticleSystem ps = _effectInfo.ParticleInstance.GetComponent<ParticleSystem>();
            if (ps != null)
            {
                var main = ps.main;
                main.loop = _loopEnabled;
            }
        }
    
        // 부모 설정 업데이트
        ParticleEffectSystem.Instance.SetParticleParent(
            _targetModel, 
            _animationClip, 
            _effectInfo, 
            _isWorldSpace ? null : _selectedParent, 
            _isWorldSpace
        );
    
        // 트랜스폼 정보 업데이트
        ParticleEffectSystem.Instance.UpdateParticleTransform(
            _targetModel, 
            _animationClip, 
            _effectInfo
        );
    
        // 씬 뷰 갱신
        SceneView.RepaintAll();
    }
    
    private void SaveAsPreset()
    {
        if (_effectInfo == null) return;
        
        string presetName = EditorUtility.SaveFilePanel("프리셋 이름 설정", "", "New Particle Preset", "");
        if (string.IsNullOrEmpty(presetName)) return;
        
        // 파일 이름만 추출
        presetName = System.IO.Path.GetFileNameWithoutExtension(presetName);
        
        var preset = new ParticleEffectPreset
        {
            Name = presetName,
            PrefabPath = _effectInfo.PrefabPath,
            LocalPosition = _effectInfo.LocalPosition,
            LocalRotation = _effectInfo.LocalRotation,
            Delay = _effectInfo.Delay,
            IsWorldSpace = _effectInfo.IsWorldSpace,
            ParentName = _effectInfo.ParentName
        };
        
        ParticleEffectSystem.Instance.SavePreset(preset);
        
        EditorUtility.DisplayDialog("프리셋 저장", $"파티클 프리셋 '{presetName}'이(가) 저장되었습니다.", "확인");
    }
    
    private void OnDestroy()
    {
        if (_particleEditor != null)
        {
            DestroyImmediate(_particleEditor);
            _particleEditor = null;
        }
    }
}
#endif