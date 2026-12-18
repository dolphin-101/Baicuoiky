using UnityEngine;

public class UISoundRelay : MonoBehaviour
{
    public void PlayButtonClick()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlayButtonClick();
    }

    public void PlaySelectChapter()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySelectChapter();
    }

    public void PlaySelectLevel()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySelectLevel();
    }
}