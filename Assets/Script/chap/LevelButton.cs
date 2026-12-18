using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class LevelButton : MonoBehaviour
{
    public int levelNumber = 1;
    public bool isUnlocked = false;
    public bool isCompleted = false;
    public string gameplaySceneName = "gameplay";

    public GameObject bgBeige;
    public TMP_Text levelText;
    public GameObject starIcon;
    public GameObject lockIcon;

#if UNITY_EDITOR
    private void OnValidate()
    {
        UnityEditor.EditorApplication.delayCall += () =>
        {
            if (this != null) RefreshUI();
        };
    }
#endif

    private void Start()
    {
        if (levelNumber == 1 || PlayerPrefs.GetInt("LevelUnlocked_" + levelNumber, 0) == 1)
            isUnlocked = true;

        if (PlayerPrefs.GetInt("LevelCompleted_" + levelNumber, 0) == 1)
            isCompleted = true;

        RefreshUI();
        GetComponent<Button>().onClick.AddListener(OpenLevel);
    }

    public void RefreshUI()
    {
        if (levelText != null) levelText.text = levelNumber.ToString();
        if (bgBeige != null) bgBeige.SetActive(isUnlocked);
        if (levelText != null) levelText.gameObject.SetActive(isUnlocked);
        if (starIcon != null) starIcon.SetActive(isUnlocked && isCompleted);
        if (lockIcon != null) lockIcon.SetActive(!isUnlocked);

        var btn = GetComponent<Button>();
        if (btn != null) btn.interactable = isUnlocked;
    }

    private void OpenLevel()
    {
        PlayerPrefs.SetInt("SelectedLevel", levelNumber - 1);
        PlayerPrefs.Save();
        SceneManager.LoadScene(gameplaySceneName);
    }
}