// 오디오 관리 인터페이스 정의

using UnityEngine;
using UnityEngine.Audio;

public interface IAudioManager
{
    void SetMasterVolume(float volume);
    void SetMusicVolume(float volume);
    void SetSFXVolume(float volume);
    float GetMasterVolume();
    float GetMusicVolume();
    float GetSFXVolume();
}

// 오디오 매니저 팩토리 클래스
public static class AudioManagerFactory
{
    private static IAudioManager _instance;
    
    public static IAudioManager GetAudioManager()
    {
        if (_instance == null)
        {
            // 기본적으로 AudioMixerManager를 사용하지만,
            // 필요에 따라 여기서 다른 구현체를 반환할 수 있음
            _instance = AudioMixerManager.Instance;
        }
        
        return _instance;
    }
    
    // 테스트용이나 특수 상황을 위한 오디오 매니저 설정 메서드
    public static void SetAudioManager(IAudioManager audioManager)
    {
        _instance = audioManager;
    }
}

public class AudioMixerManager : MonoBehaviourSingleton<AudioMixerManager>, IAudioManager
{
    [SerializeField] private AudioMixer audioMixer;
    
    // 오디오 믹서 파라미터 이름
    private const string MIXER_MASTER = "MasterVolume";
    private const string MIXER_MUSIC = "MusicVolume";
    private const string MIXER_SFX = "SFXVolume";
    
    public override void Init()
    {
        // 설정 매니저 이벤트 구독
        SettingsManager settingsManager = SettingsManager.Instance;
        settingsManager.MasterVolume.OnChanged += SetMasterVolume;
        settingsManager.MusicVolume.OnChanged += SetMusicVolume;
        settingsManager.SFXVolume.OnChanged += SetSFXVolume;
        
        // 초기 볼륨 적용
        SetMasterVolume(settingsManager.MasterVolume.Value);
        SetMusicVolume(settingsManager.MusicVolume.Value);
        SetSFXVolume(settingsManager.SFXVolume.Value);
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
        audioMixer.SetFloat(MIXER_MASTER, LinearToDecibel(volume));
    }
    
    public void SetMusicVolume(float volume)
    {
        audioMixer.SetFloat(MIXER_MUSIC, LinearToDecibel(volume));
    }
    
    public void SetSFXVolume(float volume)
    {
        audioMixer.SetFloat(MIXER_SFX, LinearToDecibel(volume));
    }
    
    public float GetMasterVolume()
    {
        float dbValue;
        audioMixer.GetFloat(MIXER_MASTER, out dbValue);
        return DecibelToLinear(dbValue);
    }
    
    public float GetMusicVolume()
    {
        float dbValue;
        audioMixer.GetFloat(MIXER_MUSIC, out dbValue);
        return DecibelToLinear(dbValue);
    }
    
    public float GetSFXVolume()
    {
        float dbValue;
        audioMixer.GetFloat(MIXER_SFX, out dbValue);
        return DecibelToLinear(dbValue);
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
    
    // 효과음 재생 헬퍼 메소드 (선택적)
    public void PlaySFX(AudioClip clip, float volumeScale = 1.0f)
    {
        if (clip == null) return;
        
        GameObject sfxObj = new GameObject("OneShot_SFX");
        AudioSource source = sfxObj.AddComponent<AudioSource>();
        source.outputAudioMixerGroup = audioMixer.FindMatchingGroups("SFX")[0]; // SFX 그룹에 연결
        source.clip = clip;
        source.volume = volumeScale;
        source.Play();
        
        // 사운드 재생 후 오브젝트 삭제
        Destroy(sfxObj, clip.length + 0.1f);
    }
    
    // 오디오 소스에 믹서 그룹 적용 헬퍼 메소드 (선택적)
    public void SetSourceToMusicGroup(AudioSource source)
    {
        if (source != null)
        {
            source.outputAudioMixerGroup = audioMixer.FindMatchingGroups("Music")[0];
        }
    }
    
    public void SetSourceToSFXGroup(AudioSource source)
    {
        if (source != null)
        {
            source.outputAudioMixerGroup = audioMixer.FindMatchingGroups("SFX")[0];
        }
    }
}