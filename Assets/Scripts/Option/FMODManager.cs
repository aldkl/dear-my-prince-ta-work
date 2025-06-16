using System;
using System.Collections.Generic;
using FMOD.Studio;
using FMODUnity;
using FMODPlus;
using UnityEngine;
using AudioType = FMODPlus.AudioType;


public static class AudioManagerFactory
{
    private static IAudioManager _instance;

    public static IAudioManager GetAudioManager()
    {
        if (_instance == null)
        {
            // 기본적으로 FMODManager 사용하지만,
            // 필요에 따라 여기서 다른 구현체를 반환할 수 있음
            _instance = FMODManager.Instance;
        }

        return _instance;
    }

    // 테스트용이나 특수 상황을 위한 오디오 매니저 설정 메서드
    public static void SetAudioManager(IAudioManager audioManager)
    {
        _instance = audioManager;
    }
}

public interface IAudioManager
{
    void SetMasterVolume(float volume);
    void SetMusicVolume(float volume);
    void SetSFXVolume(float volume);
    void SetAMBVolume(float volume);
    float GetMasterVolume();
    float GetMusicVolume();
    float GetSFXVolume();
    float GetAMBVolume();
}


public class UISound
{
    
    
    
}



public class FMODManager : MonoBehaviourSingleton<FMODManager>, IAudioManager
{
    #region Public

    public FMODAudioSource AMBAudioSource;

    public List<FMODAudioSource> BGMAudioSource;

    public FMODAudioSource SFXAudioSource;

    public string[] Buses;

    public int CurrentBGM = 0;
    #endregion

    #region Private

    private Bus _masterBus;
    private Bus _ambBus;
    private Bus _bgmBus;
    private Bus _sfxBus;

    #endregion

    public override void Init()
    {
        // Get the Bus for the volume.
        _masterBus = RuntimeManager.GetBus(Buses[0]);
        _ambBus = RuntimeManager.GetBus(Buses[1]);
        _bgmBus = RuntimeManager.GetBus(Buses[2]);
        _sfxBus = RuntimeManager.GetBus(Buses[3]);

        SettingsManager settingsManager = SettingsManager.Instance;
        settingsManager.MasterVolume.OnChanged += SetMasterVolume;
        settingsManager.MusicVolume.OnChanged += SetMusicVolume;
        settingsManager.SFXVolume.OnChanged += SetSFXVolume;

        // 초기 볼륨 적용
        SetMasterVolume(settingsManager.MasterVolume.Value);
        SetMusicVolume(settingsManager.MusicVolume.Value);
        SetSFXVolume(settingsManager.SFXVolume.Value);
        SetSFXVolume(settingsManager.SFXVolume.Value);
        
        
        
    }

    /// <summary>
    /// Let the sound play.
    /// </summary>
    public void Play(AudioType audioType)
    {
        switch (audioType)
        {
            case AudioType.AMB:
                AMBAudioSource.Play();
                break;
            case AudioType.BGM:
                BGMAudioSource[CurrentBGM].Play();
                break;
            case AudioType.SFX:
                SFXAudioSource.Play();
                break;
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
        switch (audioType)
        {
            case AudioType.AMB:
                return AMBAudioSource.isPlaying;
            case AudioType.BGM:
                return BGMAudioSource[CurrentBGM].isPlaying;
            case AudioType.SFX:
                return SFXAudioSource.isPlaying;
            default:
                throw new ArgumentOutOfRangeException(nameof(audioType), audioType, null);
        }
    }

    /// <summary>
    /// Stop the sound.
    /// </summary>
    /// <param name="audioType"></param>
    /// <param name="fadeOut">true이면 페이드를 합니다.</param>
    public void Stop(AudioType audioType, bool fadeOut = false)
    {
        switch (audioType)
        {
            case AudioType.AMB:
                AMBAudioSource.AllowFadeout = fadeOut;
                AMBAudioSource.Stop();
                break;
            case AudioType.BGM:
                BGMAudioSource[CurrentBGM].AllowFadeout = fadeOut;
                BGMAudioSource[CurrentBGM].Stop();
                break;
            case AudioType.SFX:
                SFXAudioSource.AllowFadeout = fadeOut;
                SFXAudioSource.Stop();
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(audioType), audioType, null);
        }
    }

    /// <summary>
    /// Pause or resume playing the sound.
    /// </summary>
    /// <param name="pause">true면 정지하고, false면 다시 재생합니다.</param>
    public void SetPause(AudioType audioType, bool pause)
    {
        if (pause)
        {
            switch (audioType)
            {
                case AudioType.AMB:
                    AMBAudioSource.Pause();
                    break;
                case AudioType.BGM:
                    BGMAudioSource[CurrentBGM].Pause();
                    break;
                case AudioType.SFX:
                    SFXAudioSource.Pause();
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(audioType), audioType, null);
            }
        }
        else
        {
            switch (audioType)
            {
                case AudioType.AMB:
                    AMBAudioSource.UnPause();
                    break;
                case AudioType.BGM:
                    BGMAudioSource[CurrentBGM].UnPause();
                    break;
                case AudioType.SFX:
                    SFXAudioSource.UnPause();
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(audioType), audioType, null);
            }
        }
    }


    /// <summary>
    /// Call Key Off when using Sustain Key Point.
    /// </summary>
    public void KeyOff()
    {
        BGMAudioSource[CurrentBGM].EventInstance.keyOff();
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
    /// AudioType에 따른 볼륨을 적용하여 효과음을 재생합니다.
    /// </summary>
    /// <param name="path">재생할 이벤트 레퍼런스</param>
    /// <param name="type">오디오 타입 (볼륨 설정용)</param>
    /// <param name="position">재생 위치</param>
    public void PlayOneShot(EventReference path, AudioType type, Vector3 position = default)
    {
        try
        {
            var instance = RuntimeManager.CreateInstance(path.Guid);
            instance.set3DAttributes(position.To3DAttributes());
        
            // AudioType에 따른 볼륨 적용
            float volume = GetVolumeByType(type);
            instance.setVolume(volume);
        
            instance.start();
            instance.release();
        }
        catch (EventNotFoundException)
        {
            RuntimeUtils.DebugLogWarning("[FMOD] Event not found: " + path);
        }
    }
    public void PlayOneShot(string path, AudioType type, Vector3 position = default)
    {
        try
        {
            var instance = RuntimeManager.CreateInstance(RuntimeManager.PathToEventReference(path).Guid);
            instance.set3DAttributes(position.To3DAttributes());
        
            // AudioType에 따른 볼륨 적용
            float volume = GetVolumeByType(type);
            instance.setVolume(volume);
        
            instance.start();
            instance.release();
        }
        catch (EventNotFoundException)
        {
            RuntimeUtils.DebugLogWarning("[FMOD] Event not found: " + path);
        }
    }
    /*public void PlayOneShot(string path, AudioType type, string parameterName, float parameterValue, Vector3 position = default)
    {
        try
        {
            var instance = RuntimeManager.CreateInstance(RuntimeManager.PathToEventReference(path).Guid);
            instance.set3DAttributes(position.To3DAttributes());
        
            // AudioType에 따른 볼륨 적용
            float volume = GetVolumeByType(type);
            instance.setVolume(volume);
            
            instance.setParameterByName(parameterName, parameterValue);
            instance.start();
            instance.release();
        }
        catch (EventNotFoundException)
        {
            RuntimeUtils.DebugLogWarning("[FMOD] Event not found: " + path);
        }
    }*/

    public EventInstance PlayOneShot(string path, AudioType type, string parameterName, float parameterValue, Vector3 position = default)
    {
        try
        {
            var instance = RuntimeManager.CreateInstance(RuntimeManager.PathToEventReference(path).Guid);
            instance.set3DAttributes(position.To3DAttributes());
        
            // AudioType에 따른 볼륨 적용
            float volume = GetVolumeByType(type);
            instance.setVolume(volume);
            
            instance.setParameterByName(parameterName, parameterValue);
            instance.start();
            instance.release();
            return instance;
        }
        catch (EventNotFoundException)
        {
            RuntimeUtils.DebugLogWarning("[FMOD] Event not found: " + path);
        }
        return new EventInstance();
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

    // 0~1 범위의 선형 볼륨 값을 데시벨로 변환 (-80dB ~ 0dB)
    private float LinearToDecibel(float linear)
    {
        return linear > 0.001f ? 20f * Mathf.Log10(linear) : -80f;
    }

    // 데시벨 값을 0~1 범위의 선형 볼륨으로 변환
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

    /// <summary>
    /// AudioType에 따른 현재 볼륨값을 반환합니다.
    /// </summary>
    /// <param name="type">오디오 타입</param>
    /// <returns>해당 타입의 현재 볼륨값</returns>
    private float GetVolumeByType(AudioType type)
    {
        switch (type)
        {
            case AudioType.AMB:
                return GetAMBVolume();
            case AudioType.BGM:
                return GetMusicVolume();
            case AudioType.SFX:
                return GetSFXVolume();
            default:
                return 1.0f;
        }
    }
    
    private void OnDestroy()
    {
        // 설정 매니저 이벤트 구독 해제
        if (SettingsManager.Instance != null)
        {
            SettingsManager settingsManager = SettingsManager.Instance;
            settingsManager.MasterVolume.OnChanged -= SetMasterVolume;
            settingsManager.MusicVolume.OnChanged -= SetMusicVolume;
            settingsManager.SFXVolume.OnChanged -= SetSFXVolume;
        }
    }
}