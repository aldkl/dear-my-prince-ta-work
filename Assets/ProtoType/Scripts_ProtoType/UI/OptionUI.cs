using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class OptionUI : Widget
{
    [SerializeField] Button saveBtn;
    [SerializeField] TextMeshProUGUI saveBtnText;
    [SerializeField] Button closeButton;
    
    [Header("Sound Settings")]
    [SerializeField] Slider masterVolumeSlider;
    [SerializeField] TextMeshProUGUI masterVolumeText;
    [SerializeField] TextMeshProUGUI masterVolumeTitle;
    [SerializeField] Slider musicVolumeSlider;
    [SerializeField] TextMeshProUGUI musicVolumeText;
    [SerializeField] TextMeshProUGUI musicVolumeTitle;
    [SerializeField] Slider sfxVolumeSlider;
    [SerializeField] TextMeshProUGUI sfxVolumeText;
    [SerializeField] TextMeshProUGUI sfxVolumeTitle;
    [SerializeField] Slider ambVolumeSlider;
    [SerializeField] TextMeshProUGUI ambVolumeText;
    [SerializeField] TextMeshProUGUI ambVolumeTitle;
    [SerializeField] Button resetButton;
    [SerializeField] TextMeshProUGUI resetButtonText;
    
    private SettingsManager settingsManager;
    
    private void Awake()
    {
        closeButton.AddEvent(OnCloseButtonClicked);
        saveBtn.AddEvent(OnSaveBtnClicked);
        saveBtnText.text = UILocalStringManager.Instance.FindById("Save");
        resetButtonText.text = UILocalStringManager.Instance.FindById("ResetVolume");
        masterVolumeText.text = UILocalStringManager.Instance.FindById("MasterVolume");
        masterVolumeTitle.text = UILocalStringManager.Instance.FindById("MasterVolumeTitle");
        musicVolumeText.text = UILocalStringManager.Instance.FindById("MusicVolume");
        musicVolumeTitle.text = UILocalStringManager.Instance.FindById("MusicVolumeTitle");
        sfxVolumeText.text = UILocalStringManager.Instance.FindById("SFXVolume");
        sfxVolumeTitle.text = UILocalStringManager.Instance.FindById("SFXVolumeTitle");
        ambVolumeText.text = UILocalStringManager.Instance.FindById("AMBVolume");
        ambVolumeTitle.text = UILocalStringManager.Instance.FindById("AMBVolumeTitle");
        settingsManager = SettingsManager.Instance;
        
        // 슬라이더 초기화
        InitSliders();
    }

    private void OnCloseButtonClicked()
    {
        Close();
    }

    private void OnEnable()
    {
        // UI가 활성화될 때마다 현재 설정 값으로 업데이트
        UpdateUI();
    }
    
    private void InitSliders()
    {
        // 마스터 볼륨
        masterVolumeSlider.onValueChanged.AddListener((value) => {
            settingsManager.MasterVolume.Value = value;
            AudioManagerFactory.GetAudioManager().SetMasterVolume(value);
            UpdateVolumeText(masterVolumeText, value);
        });
        
        // 음악 볼륨
        musicVolumeSlider.onValueChanged.AddListener((value) => {
            settingsManager.MusicVolume.Value = value;
            AudioManagerFactory.GetAudioManager().SetMusicVolume(value);
            UpdateVolumeText(musicVolumeText, value);
        });
        
        // 효과음 볼륨
        sfxVolumeSlider.onValueChanged.AddListener((value) => {
            settingsManager.SFXVolume.Value = value;
            AudioManagerFactory.GetAudioManager().SetSFXVolume(value);
            UpdateVolumeText(sfxVolumeText, value);
        });
        // 환경음 볼륨
        ambVolumeSlider.onValueChanged.AddListener((value) => {
            settingsManager.AMBVolume.Value = value;
            AudioManagerFactory.GetAudioManager().SetAMBVolume(value);
            UpdateVolumeText(ambVolumeText, value);
        });
        
        // 리셋 버튼
        if (resetButton != null)
        {
            resetButton.AddEvent(OnResetButtonClicked);
        }
    }
    
    private void UpdateUI()
    {
        // 슬라이더 값 업데이트
        masterVolumeSlider.value = settingsManager.MasterVolume.Value;
        musicVolumeSlider.value = settingsManager.MusicVolume.Value;
        sfxVolumeSlider.value = settingsManager.SFXVolume.Value;
        ambVolumeSlider.value = settingsManager.AMBVolume.Value;
        
        // 텍스트 업데이트
        UpdateVolumeText(masterVolumeText, settingsManager.MasterVolume.Value);
        UpdateVolumeText(musicVolumeText, settingsManager.MusicVolume.Value);
        UpdateVolumeText(sfxVolumeText, settingsManager.SFXVolume.Value);
        UpdateVolumeText(ambVolumeText, settingsManager.AMBVolume.Value);
    }
    
    private void UpdateVolumeText(TextMeshProUGUI text, float volume)
    {
        if (text != null)
        {
            int volumePercent = Mathf.RoundToInt(volume * 100);
            text.text = $"{volumePercent}%";
        }
    }
    
    private void OnResetButtonClicked()
    {
        settingsManager.ResetToDefaults();
        UpdateUI();
    }
    
    public void OnSaveBtnClicked()
    {
        //TODO 나중에 Save 기능을 추가해줘야함
        Close();
    }
}