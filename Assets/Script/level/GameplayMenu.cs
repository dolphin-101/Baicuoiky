using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameplayMenu : MonoBehaviour
{
    [SerializeField] private string homeSceneName = "home";
    [SerializeField] private float sfxGraceDelay = 0.15f;

    private bool _isTransitioning;

    public void BackToChap()
    {
        StartReturnToHome(openChap: 1);
    }
    public void BackToMainHome()
    {
        StartReturnToHome(openChap: 0);
    }

    private void StartReturnToHome(int openChap)
    {
        if (_isTransitioning) return;
        _isTransitioning = true;

        PlayerPrefs.SetInt("OpenChap", openChap);
        PlayerPrefs.Save();

        Time.timeScale = 1f;

        if (AudioManager.Instance != null)
            AudioManager.Instance.SetOptionLowpass(false);

        StartCoroutine(LoadHomeSmoothRoutine());
    }

    private IEnumerator LoadHomeSmoothRoutine()
    {
        if (sfxGraceDelay > 0f)
            yield return new WaitForSecondsRealtime(sfxGraceDelay);

        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(homeSceneName);
        while (asyncLoad != null && !asyncLoad.isDone)
        {
            yield return null;
        }
    }
}