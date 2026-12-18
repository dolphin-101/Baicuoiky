using UnityEngine;
using UnityEngine.SceneManagement;
using FMODUnity;
using FMOD.Studio;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [SerializeField] private string homeSceneName = "home";
    [SerializeField] private string gameplaySceneName = "gameplay";

    [SerializeField] private EventReference homeMusicEvent;
    [SerializeField] private EventReference gameplayMusicEvent;

    [SerializeField] private EventReference buttonClickEvent;
    [SerializeField] private EventReference selectChapterEvent;
    [SerializeField] private EventReference selectLevelEvent;

    [SerializeField] private EventReference catTouchEvent;
    [SerializeField] private EventReference catRotateEvent;
    [SerializeField] private EventReference catPlaceBoardEvent;
    [SerializeField] private EventReference levelWinEvent;

    [SerializeField] private string musicBusPath = "bus:/music";
    [SerializeField] private string sfxBusPath = "bus:/sfx";
    [SerializeField] private string optionLowpassSnapshotPath = "snapshot:/OptionLowpass";
    [SerializeField] private string pathProgressParamName = "PathProgress";
    [SerializeField] private float layerFadeSpeed = 1.8f;

    private const string MUSIC_VOL_KEY = "Settings_MusicVolume";
    private const string SOUND_VOL_KEY = "Settings_SoundVolume";

    private EventInstance _currentMusicInstance;
    private EventReference _currentMusicRef;
    private EventInstance _lowpassSnapshotInstance;
    private Bus _musicBus;
    private Bus _sfxBus;

    private float _savedMusicVolBeforeMute = 1f;
    private float _savedSoundVolBeforeMute = 1f;
    private float _currentPathProgress;
    private float _targetPathProgress;

    public float MusicVolume { get; private set; } = 1f;
    public float SoundVolume { get; private set; } = 1f;
    public bool IsMusicOn => MusicVolume > 0.001f;
    public bool IsSoundOn => SoundVolume > 0.001f;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);

        LoadSettings();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void Start()
    {
        ApplyBusVolumes();
        PlayMusicForScene(SceneManager.GetActiveScene().name);
    }

    private void Update()
    {
        if (!_currentMusicInstance.isValid()) return;

        if (!Mathf.Approximately(_currentPathProgress, _targetPathProgress))
        {
            _currentPathProgress = Mathf.MoveTowards(
                _currentPathProgress,
                _targetPathProgress,
                Time.unscaledDeltaTime * layerFadeSpeed
            );
            _currentMusicInstance.setParameterByName(pathProgressParamName, _currentPathProgress);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            SetOptionLowpass(false);
            StopCurrentMusic(immediate: true);
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        SetOptionLowpass(false);
        ResetGameplayPathProgress();
        PlayMusicForScene(scene.name);
    }

    private void LoadSettings()
    {
        MusicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MUSIC_VOL_KEY, 1f));
        SoundVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SOUND_VOL_KEY, 1f));

        if (MusicVolume > 0.001f) _savedMusicVolBeforeMute = MusicVolume;
        if (SoundVolume > 0.001f) _savedSoundVolBeforeMute = SoundVolume;
    }

    private void ApplyBusVolumes()
    {
        if (!_musicBus.isValid() && !string.IsNullOrEmpty(musicBusPath))
            _musicBus = RuntimeManager.GetBus(musicBusPath);

        if (!_sfxBus.isValid() && !string.IsNullOrEmpty(sfxBusPath))
            _sfxBus = RuntimeManager.GetBus(sfxBusPath);

        if (_musicBus.isValid())
            _musicBus.setVolume(MusicVolume);

        if (_sfxBus.isValid())
            _sfxBus.setVolume(SoundVolume);
    }

    public void PlayMusicForScene(string sceneName)
    {
        if (sceneName == gameplaySceneName)
            PlayGameplayMusic();
        else if (sceneName == homeSceneName)
            PlayHomeMusic();
    }

    public void PlayHomeMusic() => SwitchMusic(homeMusicEvent);
    public void PlayGameplayMusic() => SwitchMusic(gameplayMusicEvent);

    private void SwitchMusic(EventReference targetMusic)
    {
        if (targetMusic.IsNull) return;

        if (_currentMusicInstance.isValid() && _currentMusicRef.Guid == targetMusic.Guid)
        {
            _currentMusicInstance.getPlaybackState(out PLAYBACK_STATE state);
            if (state == PLAYBACK_STATE.PLAYING || state == PLAYBACK_STATE.STARTING)
                return;
        }

        StopCurrentMusic(immediate: false);

        _currentMusicRef = targetMusic;
        _currentMusicInstance = RuntimeManager.CreateInstance(targetMusic);
        _currentMusicInstance.setParameterByName(pathProgressParamName, _currentPathProgress);
        _currentMusicInstance.start();
    }

    private void StopCurrentMusic(bool immediate)
    {
        if (!_currentMusicInstance.isValid()) return;

        _currentMusicInstance.stop(immediate
            ? FMOD.Studio.STOP_MODE.IMMEDIATE
            : FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
        _currentMusicInstance.release();
        _currentMusicInstance.clearHandle();
    }

    public void SetOptionLowpass(bool enable)
    {
        if (string.IsNullOrEmpty(optionLowpassSnapshotPath)) return;

        if (enable)
        {
            if (!_lowpassSnapshotInstance.isValid())
            {
                _lowpassSnapshotInstance = RuntimeManager.CreateInstance(optionLowpassSnapshotPath);
                _lowpassSnapshotInstance.start();
            }
        }
        else if (_lowpassSnapshotInstance.isValid())
        {
            _lowpassSnapshotInstance.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
            _lowpassSnapshotInstance.release();
            _lowpassSnapshotInstance.clearHandle();
        }
    }

    public void SetGameplayPathProgress(float normalizedProgress)
    {
        _targetPathProgress = Mathf.Clamp01(normalizedProgress);
    }

    public void ResetGameplayPathProgress()
    {
        _currentPathProgress = 0f;
        _targetPathProgress = 0f;
        if (_currentMusicInstance.isValid())
            _currentMusicInstance.setParameterByName(pathProgressParamName, 0f);
    }

    public void ChangeMusicVolume(float delta) => SetMusicVolume(MusicVolume + delta);

    public void SetMusicVolume(float volume)
    {
        MusicVolume = Mathf.Clamp01(Mathf.Round(volume * 100f) / 100f);
        if (MusicVolume > 0.001f)
            _savedMusicVolBeforeMute = MusicVolume;

        PlayerPrefs.SetFloat(MUSIC_VOL_KEY, MusicVolume);
        PlayerPrefs.Save();
        ApplyBusVolumes();
    }

    public void ToggleMusicMute()
    {
        if (IsMusicOn)
        {
            _savedMusicVolBeforeMute = MusicVolume;
            SetMusicVolume(0f);
        }
        else
        {
            SetMusicVolume(_savedMusicVolBeforeMute > 0.001f ? _savedMusicVolBeforeMute : 1f);
        }
    }
    public void ChangeSoundVolume(float delta) => SetSoundVolume(SoundVolume + delta);
    public void SetSoundVolume(float volume)
    {
        SoundVolume = Mathf.Clamp01(Mathf.Round(volume * 100f) / 100f);
        if (SoundVolume > 0.001f)
            _savedSoundVolBeforeMute = SoundVolume;

        PlayerPrefs.SetFloat(SOUND_VOL_KEY, SoundVolume);
        PlayerPrefs.Save();
        ApplyBusVolumes();
    }
    public void ToggleSoundMute()
    {
        if (IsSoundOn)
        {
            _savedSoundVolBeforeMute = SoundVolume;
            SetSoundVolume(0f);
        }
        else
        {
            SetSoundVolume(_savedSoundVolBeforeMute > 0.001f ? _savedSoundVolBeforeMute : 1f);
        }
    }

    public void PlayOneShot(EventReference soundEvent)
    {
        if (!IsSoundOn || soundEvent.IsNull) return;
        RuntimeManager.PlayOneShot(soundEvent);
    }

    public void PlayButtonClick() => PlayOneShot(buttonClickEvent);
    public void PlaySelectChapter() => PlayOneShot(selectChapterEvent);
    public void PlaySelectLevel() => PlayOneShot(selectLevelEvent);
    public void PlayCatTouch() => PlayOneShot(catTouchEvent);
    public void PlayCatRotate() => PlayOneShot(catRotateEvent);
    public void PlayCatPlaceBoard() => PlayOneShot(catPlaceBoardEvent);
    public void PlayLevelWin() => PlayOneShot(levelWinEvent);
}