/*using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 카메라 프리셋이 변경될 때 업데이트된 카메라 설정을 전달하는 유니티 이벤트
/// </summary>
[System.Serializable]
public class CameraPresetEvent : UnityEvent<CameraSettings> { }

/// <summary>
/// 카메라 프리셋을 관리하고 서로 다른 사전 정의된 카메라 구성 간의 전환을 처리하는 컴포넌트
/// </summary>
public class CameraPresetSwitcher : MonoBehaviour
{
    /// <summary>
    /// 프리셋 이름을 카메라 설정 및 전환 시간에 매핑하는 클래스
    /// </summary>
    [System.Serializable]
    public class CameraPresetMapping
    {
        public string presetName;                     // 프리셋의 이름 식별자
        public CameraSettings preset;                 // 카메라 설정 구성
        [Range(0, 5)] public float transitionDuration = -1;  // 이 프리셋으로 전환하는 시간 (-1은 기본값 사용)
    }
    
    [SerializeField] private List<CameraPresetMapping> presets = new List<CameraPresetMapping>();  // 사용 가능한 카메라 프리셋 목록
    [SerializeField] private string defaultPresetName;  // 컴포넌트 시작 시 적용할 프리셋
    
    public CameraPresetEvent onPresetChanged = new CameraPresetEvent();  // 프리셋이 변경될 때 트리거되는 이벤트
    
    private CameraManager cameraManager;  // 카메라 매니저 싱글톤에 대한 참조
    private string currentPresetName;     // 현재 활성화된 프리셋 이름 추적
    
    /// <summary>
    /// 컴포넌트를 초기화하고 지정된 경우 기본 프리셋을 적용
    /// </summary>
    private void Start()
    {
        cameraManager = CameraManager.Instance;
        if (!string.IsNullOrEmpty(defaultPresetName))
        {
            ApplyPreset(defaultPresetName);
        }
    }
    
    /// <summary>
    /// 지정된 이름으로 카메라 프리셋 적용
    /// </summary>
    /// <param name="presetName">적용할 프리셋의 이름</param>
    public void ApplyPreset(string presetName)
    {
        CameraPresetMapping presetMapping = presets.Find(p => p.presetName == presetName);
        if (presetMapping == null || presetMapping.preset == null)
        {
            Debug.LogWarning($"카메라 프리셋 '{presetName}'을(를) 찾을 수 없습니다!");
            return;
        }
        
        currentPresetName = presetName;
        cameraManager.ApplySettings(presetMapping.preset, presetMapping.transitionDuration);
        onPresetChanged.Invoke(presetMapping.preset);
    }
    
    /// <summary>
    /// 현재 활성화된 프리셋의 이름 반환
    /// </summary>
    /// <returns>현재 프리셋 이름</returns>
    public string GetCurrentPresetName()
    {
        return currentPresetName;
    }
    
    /// <summary>
    /// 지정된 이름의 프리셋 설정 가져오기
    /// </summary>
    /// <param name="presetName">가져올 프리셋 이름</param>
    /// <returns>프리셋 카메라 설정</returns>
    public CameraSettings GetPreset(string presetName)
    {
        CameraPresetMapping presetMapping = presets.Find(p => p.presetName == presetName);
        return presetMapping?.preset;
    }
    
    /// <summary>
    /// 모든 프리셋 이름 목록 가져오기
    /// </summary>
    /// <returns>프리셋 이름 목록</returns>
    public List<string> GetAllPresetNames()
    {
        List<string> presetNames = new List<string>();
        foreach (var preset in presets)
        {
            presetNames.Add(preset.presetName);
        }
        return presetNames;
    }
    
    /// <summary>
    /// 현재 카메라 설정으로 새 프리셋 추가
    /// </summary>
    /// <param name="presetName">새 프리셋 이름</param>
    /// <param name="transitionDuration">전환 시간 (-1은 기본값 사용)</param>
    public void AddPreset(string presetName, float transitionDuration = -1)
    {
        if (presets.Exists(p => p.presetName == presetName))
        {
            Debug.LogWarning($"카메라 프리셋 '{presetName}'이(가) 이미 존재합니다!");
            return;
        }
        
        CameraSettings currentSettings = cameraManager.GetCurrentSettings();
        if (currentSettings == null) return;
        
        CameraPresetMapping newPreset = new CameraPresetMapping
        {
            presetName = presetName,
            preset = currentSettings,
            transitionDuration = transitionDuration
        };
        
        presets.Add(newPreset);
    }
    
    /// <summary>
    /// 현재 카메라 설정을 기존 프리셋에 저장
    /// </summary>
    /// <param name="presetName">업데이트할 프리셋 이름</param>
    public void SaveCurrentToPreset(string presetName)
    {
        CameraPresetMapping existingPreset = presets.Find(p => p.presetName == presetName);
        CameraSettings currentSettings = cameraManager.GetCurrentSettings();
        
        if (currentSettings == null) return;
        
        if (existingPreset != null)
        {
            existingPreset.preset = currentSettings;
        }
        else
        {
            AddPreset(presetName);
        }
    }
    
    /// <summary>
    /// 지정된 이름의 프리셋 제거
    /// </summary>
    /// <param name="presetName">제거할 프리셋 이름</param>
    public void RemovePreset(string presetName)
    {
        presets.RemoveAll(p => p.presetName == presetName);
    }
}*/