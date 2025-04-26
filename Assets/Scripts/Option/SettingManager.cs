// 기본 타입만 지원하는 간소화된 저장 시스템 인터페이스

using UnityEngine;

public interface ISettingsStorage
{
    float GetFloat(string key, float defaultValue);
    int GetInt(string key, int defaultValue);
    string GetString(string key, string defaultValue);
    bool GetBool(string key, bool defaultValue);
    
    void SetFloat(string key, float value);
    void SetInt(string key, int value);
    void SetString(string key, string value);
    void SetBool(string key, bool value);
    
    bool HasKey(string key);
    void DeleteKey(string key);
    void Save();
}

// PlayerPrefs 기반 저장 구현
public class PlayerPrefsStorage : ISettingsStorage
{
    public float GetFloat(string key, float defaultValue) => PlayerPrefs.GetFloat(key, defaultValue);
    public int GetInt(string key, int defaultValue) => PlayerPrefs.GetInt(key, defaultValue);
    public string GetString(string key, string defaultValue) => PlayerPrefs.GetString(key, defaultValue);
    public bool GetBool(string key, bool defaultValue) => PlayerPrefs.GetInt(key, defaultValue ? 1 : 0) != 0;
    
    public void SetFloat(string key, float value) => PlayerPrefs.SetFloat(key, value);
    public void SetInt(string key, int value) => PlayerPrefs.SetInt(key, value);
    public void SetString(string key, string value) => PlayerPrefs.SetString(key, value);
    public void SetBool(string key, bool value) => PlayerPrefs.SetInt(key, value ? 1 : 0);
    
    public bool HasKey(string key) => PlayerPrefs.HasKey(key);
    public void DeleteKey(string key) => PlayerPrefs.DeleteKey(key);
    public void Save() => PlayerPrefs.Save();
}

// 설정 헬퍼 클래스 - 각 타입별로 구체적인 클래스 제공
public static class SettingsHelper
{
    // 타입별 변경 이벤트 핸들러
    public delegate void FloatChangedHandler(float value);
    public delegate void IntChangedHandler(int value);
    public delegate void StringChangedHandler(string value);
    public delegate void BoolChangedHandler(bool value);
    
    // float 타입 설정
    public class FloatSetting
    {
        private string _key;
        private float _value;
        private float _defaultValue;
        private ISettingsStorage _storage;
        
        public event FloatChangedHandler OnChanged;
        
        public float Value
        {
            get => _value;
            set
            {
                if (_value != value)
                {
                    _value = value;
                    Save();
                    OnChanged?.Invoke(_value);
                }
            }
        }
        
        public FloatSetting(string key, float defaultValue, ISettingsStorage storage)
        {
            _key = key;
            _defaultValue = defaultValue;
            _storage = storage;
            Load();
        }
        
        public void Load()
        {
            _value = _storage.GetFloat(_key, _defaultValue);
        }
        
        public void Save()
        {
            _storage.SetFloat(_key, _value);
            _storage.Save();
        }
        
        public void Reset()
        {
            Value = _defaultValue;
        }
    }
    
    // int 타입 설정
    public class IntSetting
    {
        private string _key;
        private int _value;
        private int _defaultValue;
        private ISettingsStorage _storage;
        
        public event IntChangedHandler OnChanged;
        
        public int Value
        {
            get => _value;
            set
            {
                if (_value != value)
                {
                    _value = value;
                    Save();
                    OnChanged?.Invoke(_value);
                }
            }
        }
        
        public IntSetting(string key, int defaultValue, ISettingsStorage storage)
        {
            _key = key;
            _defaultValue = defaultValue;
            _storage = storage;
            Load();
        }
        
        public void Load()
        {
            _value = _storage.GetInt(_key, _defaultValue);
        }
        
        public void Save()
        {
            _storage.SetInt(_key, _value);
            _storage.Save();
        }
        
        public void Reset()
        {
            Value = _defaultValue;
        }
    }
    
    // bool 타입 설정
    public class BoolSetting
    {
        private string _key;
        private bool _value;
        private bool _defaultValue;
        private ISettingsStorage _storage;
        
        public event BoolChangedHandler OnChanged;
        
        public bool Value
        {
            get => _value;
            set
            {
                if (_value != value)
                {
                    _value = value;
                    Save();
                    OnChanged?.Invoke(_value);
                }
            }
        }
        
        public BoolSetting(string key, bool defaultValue, ISettingsStorage storage)
        {
            _key = key;
            _defaultValue = defaultValue;
            _storage = storage;
            Load();
        }
        
        public void Load()
        {
            _value = _storage.GetBool(_key, _defaultValue);
        }
        
        public void Save()
        {
            _storage.SetBool(_key, _value);
            _storage.Save();
        }
        
        public void Reset()
        {
            Value = _defaultValue;
        }
    }
    
    // string 타입 설정
    public class StringSetting
    {
        private string _key;
        private string _value;
        private string _defaultValue;
        private ISettingsStorage _storage;
        
        public event StringChangedHandler OnChanged;
        
        public string Value
        {
            get => _value;
            set
            {
                if (_value != value)
                {
                    _value = value;
                    Save();
                    OnChanged?.Invoke(_value);
                }
            }
        }
        
        public StringSetting(string key, string defaultValue, ISettingsStorage storage)
        {
            _key = key;
            _defaultValue = defaultValue;
            _storage = storage;
            Load();
        }
        
        public void Load()
        {
            _value = _storage.GetString(_key, _defaultValue);
        }
        
        public void Save()
        {
            _storage.SetString(_key, _value);
            _storage.Save();
        }
        
        public void Reset()
        {
            Value = _defaultValue;
        }
    }
}

// 간소화된 SettingsManager
public class SettingsManager : Singleton<SettingsManager>
{
    private ISettingsStorage _storage;
    
    // 설정 항목들
    public SettingsHelper.FloatSetting MasterVolume { get; private set; }
    public SettingsHelper.FloatSetting MusicVolume { get; private set; }
    public SettingsHelper.FloatSetting SFXVolume { get; private set; }
    public SettingsHelper.FloatSetting AMBVolume { get; private set; }
    public SettingsHelper.IntSetting QualityLevel { get; private set; }
    public SettingsHelper.BoolSetting Fullscreen { get; private set; }
    public SettingsHelper.StringSetting Language { get; private set; }
    
    // 기본값
    private const float DEFAULT_MASTER_VOLUME = 1.0f;
    private const float DEFAULT_MUSIC_VOLUME = 1.0f;
    private const float DEFAULT_SFX_VOLUME = 1.0f;
    private const float DEFAULT_AMB_VOLUME = 1.0f;
    
    public override void Init()
    {
        _storage = new PlayerPrefsStorage();
        InitSettings();
    }
    
    private void InitSettings()
    {
        MasterVolume = new SettingsHelper.FloatSetting("MasterVolume", DEFAULT_MASTER_VOLUME, _storage);
        MusicVolume = new SettingsHelper.FloatSetting("MusicVolume", DEFAULT_MUSIC_VOLUME, _storage);
        SFXVolume = new SettingsHelper.FloatSetting("SFXVolume", DEFAULT_SFX_VOLUME, _storage);
        AMBVolume = new SettingsHelper.FloatSetting("AMBVolume", DEFAULT_AMB_VOLUME, _storage);
        QualityLevel = new SettingsHelper.IntSetting("QualityLevel", QualitySettings.GetQualityLevel(), _storage);
        Fullscreen = new SettingsHelper.BoolSetting("Fullscreen", Screen.fullScreen, _storage);
        Language = new SettingsHelper.StringSetting("Language", "en", _storage);
    }
    
    // 테스트용 또는 다른 저장소 사용을 위한 메서드
    public void SetStorage(ISettingsStorage storage)
    {
        _storage = storage;
        InitSettings(); // 새 저장소로 설정 다시 초기화
    }
    
    // 모든 설정 기본값으로 초기화
    public void ResetToDefaults()
    {
        MasterVolume.Reset();
        MusicVolume.Reset();
        SFXVolume.Reset();
        AMBVolume.Reset();
        QualityLevel.Reset();
        Fullscreen.Reset();
        Language.Reset();
    }
}