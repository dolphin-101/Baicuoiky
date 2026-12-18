using System;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
public class catwin : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 1050f;
    [SerializeField] private bool moveRightToLeft = false;
    [SerializeField] private bool loopAcrossScreen = false;

    [SerializeField] private float jumpHeight = 260f;
    [SerializeField] private float jumpDuration = 0.72f;
    [SerializeField] private float maxTiltAngle = 18f;

    [SerializeField] private Sprite crouchSprite;
    [SerializeField] private Sprite leapSprite;
    [SerializeField] private Sprite fallSprite;
    [SerializeField] private Sprite landSprite;

    [SerializeField] private RectTransform shadowRect;
    [SerializeField] private float shadowOffsetY = 230f;
    [SerializeField] private float landSquashDuration = 0.14f;

    public event Action OnPassCompleted;

    private RectTransform _rectTransform;
    private RectTransform _parentRect;
    private Image _image;
    private Animator _animator;

    private Vector3 _baseScale;
    private Vector3 _baseShadowScale;
    private float _baseY;
    private float _leftBound;
    private float _rightBound;

    private bool _isJumping;
    private bool _hasJumpedThisPass;
    private bool _hasCompletedPass;
    private float _jumpTimer;
    private float _squashTimer;

    private void Awake()
    {
        _rectTransform = GetComponent<RectTransform>();
        _parentRect = _rectTransform.parent as RectTransform;
        _image = GetComponent<Image>();
        _animator = GetComponent<Animator>();

        _rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        _rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        _baseY = _rectTransform.anchoredPosition.y;
        _baseScale = new Vector3(Mathf.Abs(_rectTransform.localScale.x), Mathf.Abs(_rectTransform.localScale.y), 1f);

        if (shadowRect != null)
            _baseShadowScale = shadowRect.localScale;
    }

    private void OnEnable()
    {
        Canvas.ForceUpdateCanvases();
        ApplyFacingDirection(1f, 1f);
        CalculateBounds();
        ResetPass();
    }

    private void ApplyFacingDirection(float squashX, float squashY)
    {
        float signX = moveRightToLeft ? 1f : -1f;
        _rectTransform.localScale = new Vector3(
            signX * _baseScale.x * squashX,
            _baseScale.y * squashY,
            1f
        );
    }

    private void CalculateBounds()
    {
        float parentWidth = _parentRect != null ? _parentRect.rect.width : Screen.width;
        float halfCatWidth = _rectTransform.rect.width * 0.5f;

        _leftBound = -(parentWidth * 0.5f) - halfCatWidth;
        _rightBound = (parentWidth * 0.5f) + halfCatWidth;
    }

    private void ResetPass()
    {
        _isJumping = false;
        _hasJumpedThisPass = false;
        _hasCompletedPass = false;
        _jumpTimer = 0f;
        _squashTimer = 0f;

        Vector2 pos = _rectTransform.anchoredPosition;
        pos.x = moveRightToLeft ? _rightBound : _leftBound;
        pos.y = _baseY;
        _rectTransform.anchoredPosition = pos;
        _rectTransform.localRotation = Quaternion.identity;
        ApplyFacingDirection(1f, 1f);
        UpdateShadow(pos.x, 0f);

        if (_animator != null) _animator.enabled = true;
    }

    private void Update()
    {
        if (_hasCompletedPass && !loopAcrossScreen) return;

        CalculateBounds();
        Vector2 pos = _rectTransform.anchoredPosition;

        float direction = moveRightToLeft ? -1f : 1f;
        pos.x += direction * moveSpeed * Time.deltaTime;

        float halfJumpDistance = moveSpeed * (jumpDuration * 0.5f);
        if (!_isJumping && !_hasJumpedThisPass)
        {
            bool reachedJumpPoint = moveRightToLeft
                ? pos.x <= halfJumpDistance
                : pos.x >= -halfJumpDistance;

            if (reachedJumpPoint)
            {
                StartJump();
            }
        }

        float heightRatio = 0f;

        if (_isJumping)
        {
            _jumpTimer += Time.deltaTime;
            float t = Mathf.Clamp01(_jumpTimer / jumpDuration);
            heightRatio = 4f * t * (1f - t);

            pos.y = _baseY + (jumpHeight * heightRatio);

            float tiltSign = moveRightToLeft ? -1f : 1f;
            float currentTilt = tiltSign * maxTiltAngle * (1f - 2f * t);
            _rectTransform.localRotation = Quaternion.Euler(0f, 0f, currentTilt);

            UpdateJumpPose(t);

            if (t >= 1f)
            {
                EndJump(ref pos);
            }
        }
        else if (_squashTimer > 0f)
        {
            _squashTimer -= Time.deltaTime;
            float s = Mathf.Clamp01(_squashTimer / landSquashDuration);
            float squashWave = Mathf.Sin(s * Mathf.PI);
            ApplyFacingDirection(1f + 0.14f * squashWave, 1f - 0.14f * squashWave);

            if (_squashTimer <= 0f)
            {
                ApplyFacingDirection(1f, 1f);
            }
        }

        _rectTransform.anchoredPosition = pos;
        UpdateShadow(pos.x, heightRatio);

        bool exitedScreen = moveRightToLeft ? pos.x < _leftBound : pos.x > _rightBound;
        if (exitedScreen)
        {
            if (loopAcrossScreen)
            {
                ResetPass();
            }
            else if (!_hasCompletedPass)
            {
                _hasCompletedPass = true;
                OnPassCompleted?.Invoke();
            }
        }
    }

    private void StartJump()
    {
        _isJumping = true;
        _hasJumpedThisPass = true;
        _jumpTimer = 0f;

        if (_animator != null && crouchSprite != null && leapSprite != null)
        {
            _animator.enabled = false;
        }
    }

    private void UpdateJumpPose(float t)
    {
        if (_image == null) return;

        if (t < 0.14f)
        {
            if (crouchSprite != null) _image.sprite = crouchSprite;
        }
        else if (t < 0.50f)
        {
            if (leapSprite != null) _image.sprite = leapSprite;
        }
        else if (t < 0.86f)
        {
            if (fallSprite != null) _image.sprite = fallSprite;
            else if (leapSprite != null) _image.sprite = leapSprite;
        }
        else
        {
            if (landSprite != null) _image.sprite = landSprite;
            else if (crouchSprite != null) _image.sprite = crouchSprite;
        }
    }

    private void EndJump(ref Vector2 pos)
    {
        _isJumping = false;
        pos.y = _baseY;
        _rectTransform.localRotation = Quaternion.identity;
        _squashTimer = landSquashDuration;

        if (_animator != null)
        {
            _animator.enabled = true;
        }
    }

    private void UpdateShadow(float catX, float heightRatio)
    {
        if (shadowRect == null) return;

        shadowRect.anchoredPosition = new Vector2(catX, _baseY - shadowOffsetY);
        float scaleFactor = Mathf.Lerp(1f, 0.42f, heightRatio);
        shadowRect.localScale = new Vector3(
            _baseShadowScale.x * scaleFactor,
            _baseShadowScale.y * scaleFactor,
            1f
        );
    }
}