using System;
using System.Collections.Generic;
using FMOD.Studio;
using FMODUnity;
using FMODPlus;
using UnityEngine;
using AudioType = FMODPlus.AudioType;

public static class NewAudioManagerFactory
{
    private static IAudioManager _instance;

    public static IAudioManager GetAudioManager()
    {
        if (_instance == null)
        {
            _instance = NewFMODManager.Instance;
        }

        return _instance;
    }

    public static void SetAudioManager(IAudioManager audioManager)
    {
        _instance = audioManager;
    }
}

public class NewFMODManager : MonoBehaviourSingleton<FMODManager>, IAudioManager
{
    #region Public

    public List<EventReference> AMBEvents = new List<EventReference>();
    public List<EventReference> BGMEvents = new List<EventReference>();
    public List<EventReference> SFXEvents = new List<EventReference>();

    public string[] Buses;

    #endregion

    #region Private

    private Bus _masterBus;
    private Bus _ambBus;
    private Bus _bgmBus;
    private Bus _sfxBus;
    
    private readonly Dictionary<AudioType, EventInstance> _activeInstances = new Dictionary<AudioType, EventInstance>();

    #endregion

    public override void Init()
    {
        _masterBus = RuntimeManager.GetBus(Buses[0]);
        _ambBus = RuntimeManager.GetBus(Buses[1]);
        _bgmBus = RuntimeManager.GetBus(Buses[2]);
        _sfxBus = RuntimeManager.GetBus(Buses[3]);
        LoadAudioEventsFromBanks();
        SettingsManager settingsManager = SettingsManager.Instance;
        settingsManager.MasterVolume.OnChanged += SetMasterVolume;
        settingsManager.MusicVolume.OnChanged += SetMusicVolume;
        settingsManager.SFXVolume.OnChanged += SetSFXVolume;

        SetMasterVolume(settingsManager.MasterVolume.Value);
        SetMusicVolume(settingsManager.MusicVolume.Value);
        SetSFXVolume(settingsManager.SFXVolume.Value);
    }
    private void LoadAudioEventsFromBanks()
    {
        AMBEvents.Clear();
        BGMEvents.Clear();
        SFXEvents.Clear();
    
        FMODUnity.RuntimeManager.StudioSystem.getBankList(out FMOD.Studio.Bank[] loadedBanks);
    
        foreach (FMOD.Studio.Bank bank in loadedBanks)
        {
            bank.getEventList(out FMOD.Studio.EventDescription[] eventDescriptions);
        
            foreach (FMOD.Studio.EventDescription eventDesc in eventDescriptions)
            {
                eventDesc.getPath(out string eventPath);
            
                if (eventPath.StartsWith("event:/Master/AMB/"))
                {
                    EventReference eventRef = new EventReference 
                    { 
                        Path = eventPath,
                        Guid = RuntimeManager.PathToGUID(eventPath)
                    };
                    AMBEvents.Add(eventRef);
                }
                else if (eventPath.StartsWith("event:/Master/BGM/"))
                {
                    EventReference eventRef = new EventReference 
                    { 
                        Path = eventPath,
                        Guid = RuntimeManager.PathToGUID(eventPath)
                    };
                    BGMEvents.Add(eventRef);
                }
                else if (eventPath.StartsWith("event:/Master/SFX/"))
                {
                    EventReference eventRef = new EventReference 
                    { 
                        Path = eventPath,
                        Guid = RuntimeManager.PathToGUID(eventPath)
                    };
                    SFXEvents.Add(eventRef);
                }
            }
        }
    }
    
    public void Play(AudioType audioType, int eventIndex)
    {
       List<EventReference> targetEventsList = GetEventsList(audioType);
       
       if (targetEventsList.Count == 0)
       {
           throw new ArgumentException($"No events found for audio type: {audioType}");
       }
       
       if (eventIndex < 0 || eventIndex >= targetEventsList.Count)
       {
           throw new ArgumentOutOfRangeException(nameof(eventIndex), eventIndex, $"Event index out of range for {audioType}. Available events: {targetEventsList.Count}");
       }
    
       if (_activeInstances.ContainsKey(audioType))
       {
           _activeInstances[audioType].stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
           _activeInstances[audioType].release();
       }
    
       EventInstance instance = RuntimeManager.CreateInstance(targetEventsList[eventIndex]);
       instance.start();
       _activeInstances[audioType] = instance;
    }
    
    private List<EventReference> GetEventsList(AudioType audioType)
    {
       switch (audioType)
       {
           case AudioType.AMB:
               return AMBEvents;
           case AudioType.BGM:
               return BGMEvents;
           case AudioType.SFX:
               return SFXEvents;
           default:
               throw new ArgumentOutOfRangeException(nameof(audioType), audioType, null);
       }
    }

    /// <summary>
    /// Returns whether the background music is paused.
    /// </summary>
    /// <param name="audioType"></param>
    /// <returns></returns>
    public bool IsPlaying(AudioType audioType)
    {
        if (!_activeInstances.ContainsKey(audioType))
            return false;

        _activeInstances[audioType].getPlaybackState(out FMOD.Studio.PLAYBACK_STATE state);
        return state == FMOD.Studio.PLAYBACK_STATE.PLAYING;
    }

    /// <summary>
    /// Stop the sound.
    /// </summary>
    /// <param name="audioType"></param>
    /// <param name="fadeOut">true이면 페이드를 합니다.</param>
    public void Stop(AudioType audioType, bool fadeOut = false)
    {
        if (!_activeInstances.ContainsKey(audioType))
            return;

        FMOD.Studio.STOP_MODE stopMode = fadeOut ? FMOD.Studio.STOP_MODE.ALLOWFADEOUT : FMOD.Studio.STOP_MODE.IMMEDIATE;
        _activeInstances[audioType].stop(stopMode);
        _activeInstances[audioType].release();
        _activeInstances.Remove(audioType);
    }

    /// <summary>
    /// Pause or resume playing the sound.
    /// </summary>
    /// <param name="audioType"></param>
    /// <param name="pause">true면 정지하고, false면 다시 재생합니다.</param>
    public void SetPause(AudioType audioType, bool pause)
    {
        if (!_activeInstances.ContainsKey(audioType))
            return;

        _activeInstances[audioType].setPaused(pause);
    }

    /// <summary>
    /// Call Key Off when using Sustain Key Point.
    /// </summary>
    public void KeyOff()
    {
        if (_activeInstances.ContainsKey(AudioType.BGM))
        {
            _activeInstances[AudioType.BGM].keyOff();
        }
    }

    /// <summary>
    /// Call Key Off when using Sustain Key Point.
    /// </summary>
    public void TriggerCue()
    {
        KeyOff();
    }

    /// <summary>
    /// Create an instance in-place, play a sound effect, and destroy it immediately.
    /// </summary>
    /// <param name="path">재생할 효과음 경로</param>
    /// <param name="position">해당 위치에서 소리를 재생합니다.</param>
    public void PlayOneShot(EventReference path, Vector3 position = default)
    {
        RuntimeManager.PlayOneShot(path, position);
    }

    /// <summary>
    /// 파라미터를 호환하고 인스턴스를 내부에서 만들어서 효과음을 재생하고, 즉시 파괴합니다.
    /// </summary>
    /// <param name="path"></param>
    /// <param name="parameterName"></param>
    /// <param name="parameterValue"></param>
    /// <param name="position"></param>
    public void PlayOneShot(EventReference path, string parameterName, float parameterValue,
        Vector3 position = new Vector3())
    {
        try
        {
            PlayOneShot(path.Guid, parameterName, parameterValue, position);
        }
        catch (EventNotFoundException)
        {
            RuntimeUtils.DebugLogWarning("[FMOD] Event not found: " + path);
        }
    }

    /// <summary>
    /// Parameter compatible, create instance internally, play sound effect, destroy immediately.
    /// </summary>
    /// <param name="path"></param>
    /// <param name="parameterName"></param>
    /// <param name="parameterValue"></param>
    /// <param name="position"></param>
    public void PlayOneShot(string path, string parameterName, float parameterValue,
        Vector3 position = new Vector3())
    {
        try
        {
            PlayOneShot(RuntimeManager.PathToGUID(path), parameterName, parameterValue, position);
        }
        catch (EventNotFoundException)
        {
            RuntimeUtils.DebugLogWarning("[FMOD] Event not found: " + path);
        }
    }

    /// <summary>
    /// Parameter compatible, create instance internally, play sound effect, destroy immediately.
    /// </summary>
    /// <param name="eventReference"></param>
    /// <param name="parameters"></param>
    /// <param name="volumeScale"></param>
    /// <param name="position"></param>
    public void PlayOneShot(EventReference eventReference, IReadOnlyList<ParamRef> parameters,
        float volumeScale = 1.0f, Vector3 position = new())
    {
        try
        {
            PlayOneShot(eventReference.Guid, parameters, volumeScale, position);
        }
        catch (EventNotFoundException)
        {
            RuntimeUtils.DebugLogWarning("[FMOD] Event not found: " + eventReference);
        }
    }

    /// <summary>
    /// Parameter compatible, create instance internally, play sound effect, destroy immediately.
    /// </summary>
    /// <param name="path"></param>
    /// <param name="parameters"></param>
    /// <param name="volumeScale"></param>
    /// <param name="position"></param>
    public void PlayOneShot(string path, IReadOnlyList<ParamRef> parameters,
        float volumeScale = 1.0f, Vector3 position = new())
    {
        try
        {
            PlayOneShot(RuntimeManager.PathToGUID(path), parameters, volumeScale, position);
        }
        catch (EventNotFoundException)
        {
            RuntimeUtils.DebugLogWarning("[FMOD] Event not found: " + path);
        }
    }

    private void PlayOneShot(FMOD.GUID guid, string parameterName, float parameterValue,
        Vector3 position = new Vector3())
    {
        var instance = RuntimeManager.CreateInstance(guid);
        instance.set3DAttributes(position.To3DAttributes());
        instance.setParameterByName(parameterName, parameterValue);
        instance.start();
        instance.release();
    }

    private void PlayOneShot(FMOD.GUID guid, IReadOnlyList<ParamRef> parameters,
        float volumeScale = 1.0f, Vector3 position = new())
    {
        EventInstance instance = RuntimeManager.CreateInstance(guid);
        instance.set3DAttributes(position.To3DAttributes());

        int count = parameters.Count;

        for (int i = 0; i < count; i++)
            instance.setParameterByName(parameters[i].Name, parameters[i].Value);

        instance.setVolume(volumeScale);
        instance.start();
        instance.release();
    }

    private float LinearToDecibel(float linear)
    {
        return linear > 0.001f ? 20f * Mathf.Log10(linear) : -80f;
    }

    private float DecibelToLinear(float decibel)
    {
        return Mathf.Pow(10f, decibel / 20f);
    }

    public void SetMasterVolume(float volume)
    {
        _masterBus.setVolume(volume);
    }

    public void SetMusicVolume(float volume)
    {
        _bgmBus.setVolume(volume);
    }

    public void SetSFXVolume(float volume)
    {
        _sfxBus.setVolume(volume);
    }

    public void SetAMBVolume(float volume)
    {
        _ambBus.setVolume(volume);
    }

    public float GetMasterVolume()
    {
        _masterBus.getVolume(out var dbValue);
        return DecibelToLinear(dbValue);
    }

    public float GetMusicVolume()
    {
        _bgmBus.getVolume(out var dbValue);
        return DecibelToLinear(dbValue);
    }

    public float GetSFXVolume()
    {
        _sfxBus.getVolume(out var dbValue);
        return DecibelToLinear(dbValue);
    }

    public float GetAMBVolume()
    {
        _ambBus.getVolume(out var dbValue);
        return DecibelToLinear(dbValue);
    }

    private void OnDestroy()
    {
        foreach (var instance in _activeInstances.Values)
        {
            instance.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
            instance.release();
        }
        _activeInstances.Clear();

        if (SettingsManager.Instance != null)
        {
            SettingsManager settingsManager = SettingsManager.Instance;
            settingsManager.MasterVolume.OnChanged -= SetMasterVolume;
            settingsManager.MusicVolume.OnChanged -= SetMusicVolume;
            settingsManager.SFXVolume.OnChanged -= SetSFXVolume;
        }
    }
}