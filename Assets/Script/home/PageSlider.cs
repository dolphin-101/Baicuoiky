using System.Collections;
using UnityEngine;

public class PageSlider : MonoBehaviour
{
    [SerializeField] private RectTransform chapPage;

    [SerializeField] private float slideDuration = 0.45f;
    [SerializeField] private AnimationCurve easeCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    private RectTransform _container;
    private Coroutine _slideCoroutine;

    private void Awake()
    {
        _container = GetComponent<RectTransform>();
    }

    private void Start()
    {
        Time.timeScale = 1f;

        if (PlayerPrefs.GetInt("OpenChap", 0) == 1 && chapPage != null)
        {
            PlayerPrefs.SetInt("OpenChap", 0);
            PlayerPrefs.Save();
            SnapToPage(chapPage);
        }
    }

    public void GoToPage(RectTransform targetPage)
    {
        if (targetPage == null || _container == null) return;

        Vector2 destMin = new Vector2(-targetPage.anchorMin.x, -targetPage.anchorMin.y);
        Vector2 destMax = new Vector2(1f - targetPage.anchorMin.x, 1f - targetPage.anchorMin.y);

        if (_slideCoroutine != null)
            StopCoroutine(_slideCoroutine);

        _slideCoroutine = StartCoroutine(SlideRoutine(destMin, destMax));
    }
    public void SnapToPage(RectTransform targetPage)
    {
        if (targetPage == null || _container == null) return;

        if (_slideCoroutine != null)
        {
            StopCoroutine(_slideCoroutine);
            _slideCoroutine = null;
        }

        _container.anchorMin = new Vector2(-targetPage.anchorMin.x, -targetPage.anchorMin.y);
        _container.anchorMax = new Vector2(1f - targetPage.anchorMin.x, 1f - targetPage.anchorMin.y);
    }

    public void QuitGame()
    {
        Application.Quit();
    }

    private IEnumerator SlideRoutine(Vector2 destMin, Vector2 destMax)
    {
        Vector2 startMin = _container.anchorMin;
        Vector2 startMax = _container.anchorMax;
        float elapsed = 0f;

        while (elapsed < slideDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = easeCurve.Evaluate(Mathf.Clamp01(elapsed / slideDuration));

            _container.anchorMin = Vector2.LerpUnclamped(startMin, destMin, t);
            _container.anchorMax = Vector2.LerpUnclamped(startMax, destMax, t);
            yield return null;
        }

        _container.anchorMin = destMin;
        _container.anchorMax = destMax;
        _slideCoroutine = null;
    }
}