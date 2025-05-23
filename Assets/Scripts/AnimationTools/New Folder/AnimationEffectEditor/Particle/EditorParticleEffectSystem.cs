using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

#if UNITY_EDITOR
public class EditorParticleEffectSystem : IParticleEffectSystem
{
    private Dictionary<string, List<ParticleEffectInfo>> _particleEffects = new Dictionary<string, List<ParticleEffectInfo>>();
    private Dictionary<GameObject, ParticleEffectAsset> _particleAssets = new Dictionary<GameObject, ParticleEffectAsset>();
    
    private List<ParticleEffectPreset> _presets = new List<ParticleEffectPreset>();
    
    // 프리셋 관련 메서드 구현
    public List<ParticleEffectPreset> GetPresets()
    {
        // 저장된 프리셋 불러오기
        LoadPresetsFromEditorPrefs();
        return _presets;
    }

    public void SavePreset(ParticleEffectPreset preset)
    {
        // 기존 프리셋과 이름이 같은 경우 덮어쓰기
        for (int i = 0; i < _presets.Count; i++)
        {
            if (_presets[i].Name == preset.Name)
            {
                _presets[i] = preset;
                SavePresetsToEditorPrefs();
                return;
            }
        }
        
        // 새 프리셋 추가
        _presets.Add(preset);
        SavePresetsToEditorPrefs();
    }

    public void UpdateParticleTime(GameObject model, string clipName, int index, float normalizedTime)
    {
        var key = GetKey(model, clipName);
        if (!_particleEffects.ContainsKey(key) || index < 0 || index >= _particleEffects[key].Count)
            return;
        
        var effect = _particleEffects[key][index];
        effect.NormalizedTime = normalizedTime;
        _particleEffects[key][index] = effect;
    }

    public void DeletePreset(string presetName)
    {
        _presets.RemoveAll(p => p.Name == presetName);
        SavePresetsToEditorPrefs();
    }
    
    private void LoadPresetsFromEditorPrefs()
    {
        _presets.Clear();
        
        int count = EditorPrefs.GetInt("ParticlePresetCount", 0);
        for (int i = 0; i < count; i++)
        {
            string presetJson = EditorPrefs.GetString($"ParticlePreset_{i}", "");
            if (!string.IsNullOrEmpty(presetJson))
            {
                ParticleEffectPreset preset = JsonUtility.FromJson<ParticleEffectPreset>(presetJson);
                _presets.Add(preset);
            }
        }
    }
// EditorParticleEffectSystem.cs에 메서드 구현
    public void UpdateParticleTransform(GameObject model, string clipName, ParticleEffectInfo effect)
    {
        var key = GetKey(model, clipName);
        if (!_particleEffects.ContainsKey(key))
            return;
        
        int index = _particleEffects[key].IndexOf(effect);
        if (index < 0)
            return;
        
        // 에셋에 저장
        SaveParticleEffectToAsset(model, clipName, effect, index);
    }
    private void SavePresetsToEditorPrefs()
    {
        EditorPrefs.SetInt("ParticlePresetCount", _presets.Count);
        
        for (int i = 0; i < _presets.Count; i++)
        {
            string presetJson = JsonUtility.ToJson(_presets[i]);
            EditorPrefs.SetString($"ParticlePreset_{i}", presetJson);
        }
    }
    
    // 에셋 로드 또는 생성 (저장 경로 변경)
    private ParticleEffectAsset GetOrCreateParticleAsset(GameObject model)
    {
        if (_particleAssets.ContainsKey(model))
            return _particleAssets[model];
            
        // 에셋 폴더 경로 (변경됨)
        string assetFolder = "Assets/Resources/SO/Effect/ParticleEffectInfo";
        if (!System.IO.Directory.Exists(Application.dataPath + "/Resources/SO/Effect/ParticleEffectInfo"))
        {
            // 경로가 없으면 생성
            System.IO.Directory.CreateDirectory(Application.dataPath + "/Resources/SO");
            System.IO.Directory.CreateDirectory(Application.dataPath + "/Resources/SO/Effect");
            System.IO.Directory.CreateDirectory(Application.dataPath + "/Resources/SO/Effect/ParticleEffectInfo");
        }
        
        // 에셋 파일 경로
        string assetPath = $"{assetFolder}/ParticleEffects_{model.name}.asset";
        
        // 기존 에셋 로드 또는 새로 생성
        ParticleEffectAsset asset = UnityEditor.AssetDatabase.LoadAssetAtPath<ParticleEffectAsset>(assetPath);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<ParticleEffectAsset>();
            asset.ModelName = model.name;
            
            UnityEditor.AssetDatabase.CreateAsset(asset, assetPath);
            UnityEditor.AssetDatabase.SaveAssets();
        }
        
        _particleAssets[model] = asset;
        return asset;
    }
    
    // ParticleEffectInfo를 에셋에 저장 가능한 형태로 변환 (참조 방식 변경)
    private ParticleEffectAsset.SerializableParticleInfo ConvertToSerializable(ParticleEffectInfo info)
    {
        var serInfo = new ParticleEffectAsset.SerializableParticleInfo
        {
            PrefabPath = info.PrefabPath,
            NormalizedTime = info.NormalizedTime,
            LocalPosition = info.LocalPosition,
            LocalRotation = info.LocalRotation.eulerAngles,
            LocalScale = info.LocalScale, // 스케일 추가
            Delay = info.Delay,
            IsWorldSpace = info.IsWorldSpace,
            ParentName = "", // 기본값
            Loop = info.Loop // 루프 설정 추가
        };
    
        // 부모 이름 저장 (월드 공간이 아닐 경우)
        if (!info.IsWorldSpace && info.Parent != null)
        {
            serInfo.ParentName = info.Parent.name;
        }
    
        return serInfo;
    }
    
    // 이름으로 트랜스폼 찾기 (로드용) - 변경됨
    private Transform FindTransformByName(string name, GameObject model)
    {
        if (string.IsNullOrEmpty(name))
            return model.transform;
            
        // 모델 내에서 해당 이름의 모든 트랜스폼 찾기
        Transform[] allTransforms = model.GetComponentsInChildren<Transform>(true);
        
        foreach (var transform in allTransforms)
        {
            if (transform.name == name)
                return transform;
        }
        
        return null; // 찾지 못한 경우
    }
    
    private void LoadParticleEffectsFromAsset(GameObject model, string clipName)
    {
        string key = GetKey(model, clipName);
    
        if (_particleEffects.ContainsKey(key))
            return; // 이미 로드됨
        
        var asset = GetOrCreateParticleAsset(model);
        var animData = asset.GetAnimationData(clipName);
    
        List<ParticleEffectInfo> effects = new List<ParticleEffectInfo>();
    
        foreach (var serInfo in animData.ParticleEffects)
        {
            var info = new ParticleEffectInfo
            {
                PrefabPath = serInfo.PrefabPath,
                NormalizedTime = serInfo.NormalizedTime,
                LocalPosition = serInfo.LocalPosition,
                LocalRotation = Quaternion.Euler(serInfo.LocalRotation),
                LocalScale = serInfo.LocalScale, // 스케일 로드
                Delay = serInfo.Delay,
                IsWorldSpace = serInfo.IsWorldSpace,
                ParticleInstance = null,
                ParentName = serInfo.ParentName,
                Loop = serInfo.Loop // 루프 설정 로드
            };
        
            // 부모 설정 (이름 기반으로 변경)
            if (!serInfo.IsWorldSpace && !string.IsNullOrEmpty(serInfo.ParentName))
            {
                info.Parent = FindTransformByName(serInfo.ParentName, model);
            }
        
            effects.Add(info);
        }
    
        _particleEffects[key] = effects;
    }
    
    // 파티클 효과 정보 에셋에 저장
    private void SaveParticleEffectToAsset(GameObject model, string clipName, ParticleEffectInfo info, int index)
    {
        var asset = GetOrCreateParticleAsset(model);
        var serInfo = ConvertToSerializable(info);
        
        if (index < 0) // 새 효과 추가
        {
            asset.AddParticleEffect(clipName, serInfo);
        }
        else // 기존 효과 업데이트
        {
            asset.UpdateParticleEffect(clipName, index, serInfo);
        }
        
        // 저장
        UnityEditor.EditorUtility.SetDirty(asset);
        UnityEditor.AssetDatabase.SaveAssets();
    }
    
    // 키 생성 (Dictionary용)
    private string GetKey(GameObject target, string animationClip)
    {
        return $"{target.GetInstanceID()}_{animationClip}";
    }
    
    // 인터페이스 구현 메서드들 시작 //
    
    // 파티클 효과 추가 (확장된 버전)
    public int AttachParticle(GameObject target, string animationClip, string particlePrefabPath, 
        float normalizedTime, Vector3 localPosition, Quaternion localRotation, float delay = 0f, 
        Transform parent = null, bool isWorldSpace = false)
    {
        string key = GetKey(target, animationClip);
        
        // 필요하면 에셋에서 로드
        LoadParticleEffectsFromAsset(target, animationClip);
        
        if (!_particleEffects.ContainsKey(key))
        {
            _particleEffects[key] = new List<ParticleEffectInfo>();
        }
        
        var newEffect = new ParticleEffectInfo
        {
            PrefabPath = particlePrefabPath,
            NormalizedTime = normalizedTime,
            LocalPosition = localPosition,
            LocalRotation = localRotation,
            Delay = delay,
            ParticleInstance = null,
            Parent = parent,
            IsWorldSpace = isWorldSpace,
            ParentName = parent != null ? parent.name : ""
        };
        
        _particleEffects[key].Add(newEffect);
        
        // 에셋에 저장
        SaveParticleEffectToAsset(target, animationClip, newEffect, -1);
        
        // 인덱스 반환
        return _particleEffects[key].Count - 1;
    }
    
    // 파티클 효과 제거
    public void RemoveParticle(GameObject target, string animationClip, int particleIndex)
    {
        string key = GetKey(target, animationClip);
        
        if (!_particleEffects.ContainsKey(key) || 
            particleIndex < 0 || 
            particleIndex >= _particleEffects[key].Count)
            return;
            
        var effect = _particleEffects[key][particleIndex];
        
        // 파티클 인스턴스가 있으면 제거
        if (effect.ParticleInstance != null)
        {
            Object.DestroyImmediate(effect.ParticleInstance);
        }
        
        // 목록에서 제거
        _particleEffects[key].RemoveAt(particleIndex);
        
        // 에셋에서도 제거
        var asset = GetOrCreateParticleAsset(target);
        asset.RemoveParticleEffect(animationClip, particleIndex);
    }
    
    // 파티클 효과 목록 가져오기
    public List<ParticleEffectInfo> GetParticleEffects(GameObject target, string animationClip)
    {
        string key = GetKey(target, animationClip);
        
        // 필요하면 에셋에서 로드
        LoadParticleEffectsFromAsset(target, animationClip);
        
        if (_particleEffects.ContainsKey(key))
        {
            return _particleEffects[key];
        }
        
        return new List<ParticleEffectInfo>();
    }
    
    // 특정 시간에 파티클 재생
    public void PlayParticleAtTime(GameObject target, string animationClip, float normalizedTime)
    {
        string key = GetKey(target, animationClip);
        
        if (!_particleEffects.ContainsKey(key))
        {
            // 필요하면 에셋에서 로드
            LoadParticleEffectsFromAsset(target, animationClip);
            
            if (!_particleEffects.ContainsKey(key))
                return;
        }
        
        foreach (var effect in _particleEffects[key])
        {
            // 현재 시간이 파티클 효과 실행 시간보다 이전이라면 파티클 인스턴스 정리
            if (normalizedTime < effect.NormalizedTime && effect.ParticleInstance != null)
            {
                Object.DestroyImmediate(effect.ParticleInstance);
                effect.ParticleInstance = null;
                continue;
            }
            
            // 타이밍이 맞으면 파티클 인스턴스화
            if (Mathf.Abs(normalizedTime - effect.NormalizedTime) < 0.01f && effect.ParticleInstance == null)
            {
                PlayParticleEffect(target, effect);
            }
        }
    }
    
    private void PlayParticleEffect(GameObject target, ParticleEffectInfo effect)
    {
        // 파티클 프리팹 로드
        GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(effect.PrefabPath);
        if (prefab == null) return;
    
        // 부모 선택
        Transform parent = effect.IsWorldSpace ? target.transform : effect.Parent;
        if (parent == null) parent = target.transform;
    
        // 인스턴스화
        GameObject instance = Object.Instantiate(prefab, parent);
        instance.transform.localPosition = effect.LocalPosition;
        instance.transform.localRotation = effect.LocalRotation;
        instance.transform.localScale = effect.LocalScale; // 스케일 적용
    
        // 월드 공간인 경우 처리
        if (effect.IsWorldSpace)
        {
            // 부모를 일시적으로 설정하여 로컬 좌표 사용, 그 후 월드 좌표로 설정
            Vector3 worldPos = instance.transform.position;
            Quaternion worldRot = instance.transform.rotation;
        
            instance.transform.SetParent(null);
            instance.transform.position = worldPos;
            instance.transform.rotation = worldRot;
        }
    
        // 인스턴스 참조 저장
        effect.ParticleInstance = instance;
    
        // 파티클 시스템 참조 가져오기
        ParticleSystem ps = instance.GetComponent<ParticleSystem>();
        if (ps != null)
        {
            // 딜레이 및 루프 설정
            var main = ps.main;
            main.startDelay = effect.Delay;
            main.loop = effect.Loop; // 루프 설정 적용
        
            // 재생
            ps.Play();
        }
    }
    
    // 편집 가능한 파티클 인스턴스 생성
public GameObject CreateEditableInstance(GameObject target, string animationClip, int index = -1)
{
    string key = GetKey(target, animationClip);
    
    if (!_particleEffects.ContainsKey(key) || _particleEffects[key].Count == 0)
        return null;
        
    // 특정 인덱스 지정되지 않은 경우 가장 최근 추가된 파티클 사용
    ParticleEffectInfo effectToEdit;
    if (index >= 0 && index < _particleEffects[key].Count)
    {
        effectToEdit = _particleEffects[key][index];
    }
    else
    {
        effectToEdit = _particleEffects[key][_particleEffects[key].Count - 1];
    }
    
    // 이미 인스턴스가 있다면 그것을 사용
    if (effectToEdit.ParticleInstance != null)
        return effectToEdit.ParticleInstance;
        
    // 없다면 새로 생성
    GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(effectToEdit.PrefabPath);
    if (prefab == null) return null;
    
    // 부모 선택
    Transform parent = effectToEdit.IsWorldSpace ? target.transform : effectToEdit.Parent;
    if (parent == null) parent = target.transform;
    
    // 인스턴스화
    GameObject instance = Object.Instantiate(prefab, parent);
    instance.transform.localPosition = effectToEdit.LocalPosition;
    instance.transform.localRotation = effectToEdit.LocalRotation;
    instance.transform.localScale = effectToEdit.LocalScale; // 스케일 적용
    
    // 월드 공간인 경우 처리
    if (effectToEdit.IsWorldSpace)
    {
        // 부모를 일시적으로 설정하여 로컬 좌표 사용, 그 후 월드 좌표로 설정
        Vector3 worldPos = instance.transform.position;
        Quaternion worldRot = instance.transform.rotation;
        
        instance.transform.SetParent(null);
        instance.transform.position = worldPos;
        instance.transform.rotation = worldRot;
    }
    
    // 파티클 시스템 컴포넌트에 루프 설정 적용
    ParticleSystem ps = instance.GetComponent<ParticleSystem>();
    if (ps != null)
    {
        var main = ps.main;
        main.loop = effectToEdit.Loop; // 루프 설정 적용
    }
    
    // 에디팅용 컴포넌트 추가
    ParticleEffectEditor editor = instance.AddComponent<ParticleEffectEditor>();
    editor.SetParticleInfo(effectToEdit);
    
    // 인스턴스 참조 저장
    effectToEdit.ParticleInstance = instance;
    
    return instance;
}
    
    // 파티클 부모 설정
    public void SetParticleParent(GameObject target, string animationClip, ParticleEffectInfo effect, 
        Transform parent, bool worldSpace)
    {
        string key = GetKey(target, animationClip);
        if (!_particleEffects.ContainsKey(key))
            return;
            
        int index = _particleEffects[key].IndexOf(effect);
        if (index < 0)
            return;
            
        effect.Parent = parent;
        effect.ParentName = parent != null ? parent.name : "";
        effect.IsWorldSpace = worldSpace;
        
        // 파티클 인스턴스가 있으면 설정 적용
        if (effect.ParticleInstance != null)
        {
            if (worldSpace)
            {
                // 현재 월드 위치/회전 유지
                Vector3 worldPos = effect.ParticleInstance.transform.position;
                Quaternion worldRot = effect.ParticleInstance.transform.rotation;
                
                effect.ParticleInstance.transform.SetParent(null);
                effect.ParticleInstance.transform.position = worldPos;
                effect.ParticleInstance.transform.rotation = worldRot;
            }
            else if (parent != null)
            {
                effect.ParticleInstance.transform.SetParent(parent);
                effect.ParticleInstance.transform.localPosition = effect.LocalPosition;
                effect.ParticleInstance.transform.localRotation = effect.LocalRotation;
            }
        }
        
        // 에셋에 저장
        SaveParticleEffectToAsset(target, animationClip, effect, index);
    }
    
    // 파티클 복제
    public int DuplicateParticle(GameObject target, string animationClip, int index)
    {
        string key = GetKey(target, animationClip);
        if (!_particleEffects.ContainsKey(key) || 
            index < 0 || 
            index >= _particleEffects[key].Count)
            return -1;
            
        // 원본 파티클 효과 정보
        ParticleEffectInfo original = _particleEffects[key][index];
        
        // 복제본 생성
        ParticleEffectInfo clone = new ParticleEffectInfo
        {
            PrefabPath = original.PrefabPath,
            NormalizedTime = original.NormalizedTime,
            LocalPosition = original.LocalPosition,
            LocalRotation = original.LocalRotation,
            Delay = original.Delay,
            IsWorldSpace = original.IsWorldSpace,
            Parent = original.Parent,
            ParentName = original.ParentName,
            ParticleInstance = null // 새 인스턴스는 필요시 생성
        };
        
        // 목록에 추가
        _particleEffects[key].Add(clone);
        
        // 에셋에 저장
        SaveParticleEffectToAsset(target, animationClip, clone, -1);
        
        // 새 인덱스 반환
        return _particleEffects[key].Count - 1;
    }
}

// 파티클 효과 편집용 컴포넌트 (기즈모 표시용)
public class ParticleEffectEditor : MonoBehaviour
{
    private ParticleEffectInfo _particleInfo;
    private Vector3 _lastPosition;
    private Quaternion _lastRotation;
    private Vector3 _lastScale;
    
    public void SetParticleInfo(ParticleEffectInfo info)
    {
        _particleInfo = info;
        
        // 초기 트랜스폼 상태 저장
        if (transform.parent != null && !info.IsWorldSpace)
        {
            _lastPosition = transform.localPosition;
            _lastRotation = transform.localRotation;
            _lastScale = transform.localScale;
        }
        else
        {
            _lastPosition = transform.position;
            _lastRotation = transform.rotation;
            _lastScale = transform.localScale;
        }
    }
     private void Update()
    {
        if (_particleInfo == null) return;
        
        // 트랜스폼 변경 감지
        bool changed = false;
        
        if (_particleInfo.IsWorldSpace || transform.parent == null)
        {
            // 월드 공간에서 비교
            if (transform.position != _lastPosition || 
                transform.rotation != _lastRotation ||
                transform.localScale != _lastScale)
            {
                _particleInfo.LocalPosition = transform.position;
                _particleInfo.LocalRotation = transform.rotation;
                _particleInfo.LocalScale = transform.localScale;
                
                _lastPosition = transform.position;
                _lastRotation = transform.rotation;
                _lastScale = transform.localScale;
                
                changed = true;
            }
        }
        else
        {
            // 로컬 공간에서 비교
            if (transform.localPosition != _lastPosition || 
                transform.localRotation != _lastRotation ||
                transform.localScale != _lastScale)
            {
                _particleInfo.LocalPosition = transform.localPosition;
                _particleInfo.LocalRotation = transform.localRotation;
                _particleInfo.LocalScale = transform.localScale;
                
                _lastPosition = transform.localPosition;
                _lastRotation = transform.localRotation;
                _lastScale = transform.localScale;
                
                changed = true;
            }
        }
        
        // 변경사항이 있으면 에셋 저장
        if (changed)
        {
            // EditorParticleEffectSystem.SaveParticleEffectToAsset() 호출이 필요하지만
            // Update 메서드에서 직접 호출하는 것은 권장되지 않음
            // 대신 지연 호출(DelayedCall) 또는 이벤트 방식으로 처리
            
            #if UNITY_EDITOR
            UnityEditor.EditorApplication.delayCall += () => {
                var gameObj = FindAnimatedGameObject();
                if (gameObj != null)
                {
                    string clipName = FindAnimationClipName();
                    if (!string.IsNullOrEmpty(clipName))
                    {
                        ParticleEffectSystem.Instance.UpdateParticleTransform(
                            gameObj, 
                            clipName, 
                            _particleInfo
                        );
                    }
                }
            };
            #endif
        }
    }
    // 루프 설정 업데이트
    public void UpdateLoopSetting(bool loop)
    {
        if (_particleInfo == null) return;
    
        _particleInfo.Loop = loop;
    
        // 파티클 시스템에 설정 적용
        ParticleSystem ps = GetComponent<ParticleSystem>();
        if (ps != null)
        {
            var main = ps.main;
            main.loop = loop;
        }
    
        // 에셋 업데이트
#if UNITY_EDITOR
        UnityEditor.EditorApplication.delayCall += () => {
            var gameObj = FindAnimatedGameObject();
            if (gameObj != null)
            {
                string clipName = FindAnimationClipName();
                if (!string.IsNullOrEmpty(clipName))
                {
                    ParticleEffectSystem.Instance.UpdateParticleTransform(
                        gameObj, 
                        clipName, 
                        _particleInfo
                    );
                }
            }
        };
#endif
    }
    private GameObject FindAnimatedGameObject()
    {
        // 부모가 있고 로컬 공간이라면 루트 객체 찾기
        if (transform.parent != null && !_particleInfo.IsWorldSpace)
        {
            // 모델 컨트롤러나 애니메이션 컴포넌트를 가진 루트 객체 찾기
            Transform current = transform.parent;
            while (current.parent != null)
            {
                if (current.GetComponent<Animation>() != null || 
                    current.GetComponent<Animator>() != null)
                {
                    return current.gameObject;
                }
                current = current.parent;
            }
            return current.gameObject;
        }
        
        // 월드 공간이라면 씬에서 선택된 모델 찾기
        #if UNITY_EDITOR
        if (UnityEditor.Selection.activeGameObject != null)
        {
            return UnityEditor.Selection.activeGameObject;
        }
        #endif
        
        return null;
    }
    
    private string FindAnimationClipName()
    {
        #if UNITY_EDITOR
        // AnimationControlTab에서 현재 선택된 클립 이름 가져오기
        var window = UnityEditor.EditorWindow.GetWindow<AnimationEditorToolWindow>();
        if (window != null)
        {
            var field = window.GetType().GetField("_animationControlTab", 
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field != null)
            {
                var tab = field.GetValue(window) as AnimationControlTab;
                if (tab != null)
                {
                    var clipField = tab.GetType().GetField("_selectedClip", 
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    if (clipField != null)
                    {
                        return clipField.GetValue(tab) as string;
                    }
                }
            }
        }
        #endif
        
        return "";
    }
    
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, 0.1f);
        
        // 방향 표시
        Gizmos.color = Color.blue;
        Gizmos.DrawRay(transform.position, transform.forward * 0.5f);
    }
}

[System.Serializable]
public class ParticleEffectPreset
{
    public string Name;
    public string PrefabPath;
    public Vector3 LocalPosition;
    public Quaternion LocalRotation;
    public float Delay;
    public bool IsWorldSpace;
    public string ParentName; // 부모 트랜스폼 이름 (선택적)
}
#endif