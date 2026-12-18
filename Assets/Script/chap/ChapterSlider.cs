using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class ChapterSlider : MonoBehaviour
{
    [Header("Kéo các object vào đây")]
    [SerializeField] private RectTransform viewport;
    [SerializeField] private RectTransform[] panels;
    [SerializeField] private GameObject btnNext;
    [SerializeField] private GameObject btnBack;

    [Header("Tốc độ trượt (giây)")]
    [SerializeField] private float slideDuration = 0.35f;

    private RectTransform _content;
    private ScrollRect _scrollRect;
    private Coroutine _slideRoutine;
    private int _currentIndex = 0;

    private void Awake()
    {
        _content = GetComponent<RectTransform>();
        _scrollRect = GetComponentInParent<ScrollRect>();
    }

    private void Start()
    {
        UpdateButtons();
        Canvas.ForceUpdateCanvases();
        if (panels.Length > 0 && viewport != null)
            _content.anchoredPosition = GetTargetPos(panels[0]);
    }

    public void NextChapter()
    {
        if (_currentIndex < panels.Length - 1)
            GoToIndex(_currentIndex + 1);
    }

    public void PrevChapter()
    {
        if (_currentIndex > 0)
            GoToIndex(_currentIndex - 1);
    }

    private void GoToIndex(int index)
    {
        _currentIndex = Mathf.Clamp(index, 0, panels.Length - 1);
        UpdateButtons();

        if (_scrollRect != null)
            _scrollRect.StopMovement();

        if (_slideRoutine != null)
            StopCoroutine(_slideRoutine);

        _slideRoutine = StartCoroutine(SlideRoutine(panels[_currentIndex]));
    }

    private Vector2 GetTargetPos(RectTransform targetPanel)
    {
        Vector3 panelCenter = viewport.InverseTransformPoint(targetPanel.TransformPoint(targetPanel.rect.center));
        Vector3 viewCenter = viewport.InverseTransformPoint(viewport.TransformPoint(viewport.rect.center));
        return _content.anchoredPosition - new Vector2(panelCenter.x - viewCenter.x, 0f);
    }

    private IEnumerator SlideRoutine(RectTransform targetPanel)
    {
        Vector2 startPos = _content.anchoredPosition;
        Vector2 endPos = GetTargetPos(targetPanel);
        float elapsed = 0f;

        while (elapsed < slideDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / slideDuration));
            _content.anchoredPosition = Vector2.Lerp(startPos, endPos, t);
            yield return null;
        }

        _content.anchoredPosition = endPos;
        _slideRoutine = null;
    }

    private void UpdateButtons()
    {
        if (btnBack != null) btnBack.SetActive(_currentIndex > 0);
        if (btnNext != null) btnNext.SetActive(_currentIndex < panels.Length - 1);
    }
}