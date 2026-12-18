using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class WinStarBurst : MonoBehaviour
{
    [SerializeField] private Sprite pawSprite;
    [SerializeField] private Color pawTint = Color.white;

    [SerializeField] private int smallPawCount = 12;   
    [SerializeField] private int bigPawCount = 5;   
    [SerializeField] private float effectDuration = 1.35f;  
    [SerializeField] private float burstRadius = 360f;  
    [SerializeField] private bool pointOutward = true;  

    private readonly List<GameObject> _activePaws = new List<GameObject>();
    private Coroutine _burstCoroutine;
    private Sprite _fallbackPawSprite;

    private void Awake()
    {
        EnsureSprite();
    }

    private void EnsureSprite()
    {
        if (pawSprite == null)
        {
            if (_fallbackPawSprite == null)
                _fallbackPawSprite = CreateFallbackPawSprite();
            pawSprite = _fallbackPawSprite;
        }
    }

    public void PlayBurst(Vector3 worldOrigin)
    {
        EnsureSprite();
        ClearStars();

        if (_burstCoroutine != null)
            StopCoroutine(_burstCoroutine);

        _burstCoroutine = StartCoroutine(BurstRoutine(worldOrigin));
    }

    public void ClearStars()
    {
        for (int i = _activePaws.Count - 1; i >= 0; i--)
        {
            if (_activePaws[i] != null)
                Destroy(_activePaws[i]);
        }
        _activePaws.Clear();
    }

    private IEnumerator BurstRoutine(Vector3 worldOrigin)
    {
        List<PawParticle> particles = new List<PawParticle>();

        for (int i = 0; i < bigPawCount; i++)
        {
            float angle = (360f / Mathf.Max(1, bigPawCount)) * i + Random.Range(-25f, 25f);
            float rad = angle * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));

            float startRot = pointOutward ? (angle - 90f + Random.Range(-15f, 15f)) : Random.Range(-30f, 30f);

            particles.Add(SpawnPaw(
                worldOrigin,
                new Color(pawTint.r, pawTint.g, pawTint.b, pawTint.a * 0.65f),
                startSize: Random.Range(75f, 110f),
                endSize: Random.Range(210f, 290f),
                moveOffset: dir * Random.Range(70f, 190f),
                startRot: startRot,
                rotDelta: Random.Range(-25f, 25f),
                delay: i * 0.04f
            ));
        }

        for (int i = 0; i < smallPawCount; i++)
        {
            float angle = (360f / Mathf.Max(1, smallPawCount)) * i + Random.Range(-18f, 18f);
            float rad = angle * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));

            float startRot = pointOutward ? (angle - 90f + Random.Range(-20f, 20f)) : Random.Range(0f, 360f);

            particles.Add(SpawnPaw(
                worldOrigin,
                pawTint,
                startSize: Random.Range(32f, 52f),
                endSize: Random.Range(56f, 84f),
                moveOffset: dir * Random.Range(burstRadius * 0.45f, burstRadius),
                startRot: startRot,
                rotDelta: Random.Range(-45f, 45f),
                delay: Random.Range(0f, 0.12f)
            ));
        }

        float elapsed = 0f;
        while (elapsed < effectDuration)
        {
            elapsed += Time.deltaTime;

            for (int i = 0; i < particles.Count; i++)
            {
                PawParticle p = particles[i];
                if (p.rect == null) continue;

                float localTime = elapsed - p.delay;
                if (localTime <= 0f)
                {
                    p.image.color = new Color(p.baseColor.r, p.baseColor.g, p.baseColor.b, 0f);
                    continue;
                }

                float life = Mathf.Max(0.1f, effectDuration - p.delay);
                float t = Mathf.Clamp01(localTime / life);
                float easeOut = 1f - Mathf.Pow(1f - t, 3f);

                p.rect.anchoredPosition = p.startAnchoredPos + p.moveOffset * easeOut;
                float size = Mathf.Lerp(p.startSize, p.endSize, easeOut);
                p.rect.sizeDelta = new Vector2(size, size);
                p.rect.localEulerAngles = new Vector3(0f, 0f, p.startRot + p.rotDelta * easeOut);

                float alpha = t < 0.45f
                    ? Mathf.Clamp01(t / 0.12f)
                    : 1f - Mathf.Clamp01((t - 0.45f) / 0.55f);

                p.image.color = new Color(p.baseColor.r, p.baseColor.g, p.baseColor.b, p.baseColor.a * alpha);
            }

            yield return null;
        }

        ClearStars();
        _burstCoroutine = null;
    }

    private PawParticle SpawnPaw(
        Vector3 worldOrigin,
        Color color,
        float startSize,
        float endSize,
        Vector2 moveOffset,
        float startRot,
        float rotDelta,
        float delay)
    {
        GameObject go = new GameObject("WinPaw", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(transform, false);
        _activePaws.Add(go);

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.position = worldOrigin;
        rect.sizeDelta = new Vector2(startSize, startSize);
        rect.localEulerAngles = new Vector3(0f, 0f, startRot);

        Image img = go.GetComponent<Image>();
        img.sprite = pawSprite;
        img.preserveAspect = true;
        img.raycastTarget = false;
        img.color = new Color(color.r, color.g, color.b, 0f);

        return new PawParticle
        {
            rect = rect,
            image = img,
            baseColor = color,
            startAnchoredPos = rect.anchoredPosition,
            moveOffset = moveOffset,
            startSize = startSize,
            endSize = endSize,
            startRot = startRot,
            rotDelta = rotDelta,
            delay = delay
        };
    }
    private Sprite CreateFallbackPawSprite()
    {
        const int res = 128;
        Texture2D tex = new Texture2D(res, res, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[res * res];

        Vector2 mainPad = new Vector2(0.5f, 0.37f);
        Vector2[] toes =
        {
            new Vector2(0.27f, 0.58f),
            new Vector2(0.42f, 0.71f),
            new Vector2(0.58f, 0.71f),
            new Vector2(0.73f, 0.58f)
        };

        for (int y = 0; y < res; y++)
        {
            for (int x = 0; x < res; x++)
            {
                Vector2 uv = new Vector2((x + 0.5f) / res, (y + 0.5f) / res);
                float dMain = Vector2.Distance(new Vector2(uv.x, uv.y * 1.15f), new Vector2(mainPad.x, mainPad.y * 1.15f)) - 0.17f;
                float dMin = dMain;

                for (int i = 0; i < toes.Length; i++)
                {
                    float dToe = Vector2.Distance(uv, toes[i]) - 0.075f;
                    if (dToe < dMin) dMin = dToe;
                }

                float alpha = Mathf.Clamp01(0.5f - dMin * 45f);
                pixels[y * res + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, res, res), new Vector2(0.5f, 0.5f));
    }

    private struct PawParticle
    {
        public RectTransform rect;
        public Image image;
        public Color baseColor;
        public Vector2 startAnchoredPos;
        public Vector2 moveOffset;
        public float startSize;
        public float endSize;
        public float startRot;
        public float rotDelta;
        public float delay;
    }
}