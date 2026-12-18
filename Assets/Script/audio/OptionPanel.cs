using UnityEngine;
using UnityEngine.UI;

public class OptionPanel : MonoBehaviour
{
    [SerializeField] private float volumeStep = 0.2f;

    [SerializeField] private Button musicMinusButton;
    [SerializeField] private Button musicPlusButton;
    [SerializeField] private Image musicFillImage;

    [SerializeField] private Button soundMinusButton;
    [SerializeField] private Button soundPlusButton;
    [SerializeField] private Image soundFillImage;

    [SerializeField] private Button musicToggleButton;
    [SerializeField] private Button soundToggleButton;
    [SerializeField] private Sprite catOnSprite; 
    [SerializeField] private Sprite catOffSprite;

    private Image _musicToggleImage;
    private Image _soundToggleImage;

    private void Awake()
    {
        if (musicMinusButton != null)
            musicMinusButton.onClick.AddListener(() => AdjustMusic(-volumeStep));

        if (musicPlusButton != null)
            musicPlusButton.onClick.AddListener(() => AdjustMusic(volumeStep));

        if (soundMinusButton != null)
            soundMinusButton.onClick.AddListener(() => AdjustSound(-volumeStep));

        if (soundPlusButton != null)
            soundPlusButton.onClick.AddListener(() => AdjustSound(volumeStep));

        if (musicToggleButton != null)
        {
            _musicToggleImage = musicToggleButton.GetComponent<Image>();
            musicToggleButton.onClick.AddListener(OnMusicToggleClicked);
        }

        if (soundToggleButton != null)
        {
            _soundToggleImage = soundToggleButton.GetComponent<Image>();
            soundToggleButton.onClick.AddListener(OnSoundToggleClicked);
        }
    }

    private void OnEnable()
    {
        RefreshUI();
    }

    public void OnOpenOptions()
    {
        RefreshUI();
        if (AudioManager.Instance != null)
            AudioManager.Instance.SetOptionLowpass(true);
    }

    public void OnCloseOptions()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.SetOptionLowpass(false);
    }

    private void AdjustMusic(float delta)
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.ChangeMusicVolume(delta);
            AudioManager.Instance.PlayButtonClick();
        }

        RefreshUI();
    }

    private void AdjustSound(float delta)
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.ChangeSoundVolume(delta);
            AudioManager.Instance.PlayButtonClick();
        }

        RefreshUI();
    }

    private void OnMusicToggleClicked()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.ToggleMusicMute();
            AudioManager.Instance.PlayButtonClick();
        }

        RefreshUI();
    }

    private void OnSoundToggleClicked()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.ToggleSoundMute();
            AudioManager.Instance.PlayButtonClick();
        }

        RefreshUI();
    }

    private void RefreshUI()
    {
        float musicVol = AudioManager.Instance != null ? AudioManager.Instance.MusicVolume : 1f;
        float soundVol = AudioManager.Instance != null ? AudioManager.Instance.SoundVolume : 1f;

        if (musicFillImage != null)
            musicFillImage.fillAmount = musicVol;

        if (soundFillImage != null)
            soundFillImage.fillAmount = soundVol;

        if (_musicToggleImage != null && catOnSprite != null && catOffSprite != null)
            _musicToggleImage.sprite = (musicVol > 0.001f) ? catOnSprite : catOffSprite;

        if (_soundToggleImage != null && catOnSprite != null && catOffSprite != null)
            _soundToggleImage.sprite = (soundVol > 0.001f) ? catOnSprite : catOffSprite;
    }
}