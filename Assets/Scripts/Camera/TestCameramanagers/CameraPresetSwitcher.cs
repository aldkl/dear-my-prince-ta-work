using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

[System.Serializable]
public class CameraPresetEvent : UnityEvent<CameraSettings> { }

public class CameraPresetSwitcher : MonoBehaviour
{
    [System.Serializable]
    public class CameraPresetMapping
    {
        public string presetName;
        public CameraSettings preset;
        [Range(0, 5)] public float transitionDuration = -1;
    }
    
    [SerializeField] private List<CameraPresetMapping> presets = new List<CameraPresetMapping>();
    [SerializeField] private string defaultPresetName;
    
    public CameraPresetEvent onPresetChanged = new CameraPresetEvent();
    
    private CameraManager cameraManager;
    private string currentPresetName;
    
    private void Start()
    {
        cameraManager = CameraManager.Instance;
        if (!string.IsNullOrEmpty(defaultPresetName))
        {
            ApplyPreset(defaultPresetName);
        }
    }
    
    public void ApplyPreset(string presetName)
    {
        CameraPresetMapping presetMapping = presets.Find(p => p.presetName == presetName);
        if (presetMapping == null || presetMapping.preset == null)
        {
            Debug.LogWarning($"Camera preset '{presetName}' not found!");
            return;
        }
        
        currentPresetName = presetName;
        cameraManager.ApplySettings(presetMapping.preset, presetMapping.transitionDuration);
        onPresetChanged.Invoke(presetMapping.preset);
    }
    
    public string GetCurrentPresetName()
    {
        return currentPresetName;
    }
    
    public CameraSettings GetPreset(string presetName)
    {
        CameraPresetMapping presetMapping = presets.Find(p => p.presetName == presetName);
        return presetMapping?.preset;
    }
    
    public List<string> GetAllPresetNames()
    {
        List<string> presetNames = new List<string>();
        foreach (var preset in presets)
        {
            presetNames.Add(preset.presetName);
        }
        return presetNames;
    }
    
    public void AddPreset(string presetName, float transitionDuration = -1)
    {
        if (presets.Exists(p => p.presetName == presetName))
        {
            Debug.LogWarning($"Camera preset '{presetName}' already exists!");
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
    
    public void RemovePreset(string presetName)
    {
        presets.RemoveAll(p => p.presetName == presetName);
    }
}