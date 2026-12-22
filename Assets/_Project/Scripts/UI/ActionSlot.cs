using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HablaConmigo.UI
{
    [Serializable]
    public struct ActionTileVisual
    {
        public string id;
        public string displayWord;
        public string spokenWord;
        public Sprite sprite;
        public Color accentColor;
        public int slotRoleIndex;

        public bool IsValid => !string.IsNullOrEmpty(id);
        public string GetSpokenText() => string.IsNullOrWhiteSpace(spokenWord) ? displayWord : spokenWord;
    }

    public class ActionSlot : MonoBehaviour, IPointerClickHandler
    {
        private static readonly Color EmptySurface = new Color(0.937f, 0.918f, 0.875f, 1f); // #EFEADF
        private static readonly Color FilledSurface = new Color(0.984f, 0.976f, 0.957f, 1f); // #FBF9F4
        private const float PulseDuration = 0.28f;

        [SerializeField] private int slotIndex;
        [SerializeField] private int slotRoleTag = -1;
        [SerializeField] private Image backgroundImage;
        [SerializeField] private Image highlightFrame;
        [SerializeField] private Image emptyIconImage;
        [SerializeField] private Image placedIconImage;
        [SerializeField] private TextMeshProUGUI roleHeaderLabel;
        [SerializeField] private TextMeshProUGUI wordLabel;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private float cooldownSeconds = 0.35f;

        private Action<ActionSlot> _onClicked;
        private ActionTileVisual _placedTile;
        private Color _accentColor = new Color(0.290f, 0.565f, 0.886f, 1f);
        private Vector3 _baseScale = Vector3.one;
        private float _lastClickTime = float.NegativeInfinity;
        private float _pulseTimer;
        private bool _allowMotion = true;
        private bool _isLocked;
        private bool _cached;

        public int SlotIndex => slotIndex;
        public int SlotRoleTag => slotRoleTag;
        public ActionTileVisual PlacedTile => _placedTile;
        public bool IsFilled => _placedTile.IsValid;
        public bool IsLocked => _isLocked;

        private void Awake()
        {
            CacheDefaults();
        }

        private void CacheDefaults()
        {
            if (_cached) return;
            _baseScale = transform.localScale;
            _cached = true;
        }

        public void Configure(int index, string roleTitle, Color accentColor, Action<ActionSlot> onClicked, int roleTag = -1)
        {
            CacheDefaults();
            slotIndex = index;
            slotRoleTag = roleTag;
            _accentColor = accentColor;
            _onClicked = onClicked;

            if (roleHeaderLabel != null)
            {
                roleHeaderLabel.text = roleTitle ?? string.Empty;
            }

            ClearTile();
        }

        public void SetAllowMotion(bool allowMotion)
        {
            _allowMotion = allowMotion;
            if (!_allowMotion)
            {
                _pulseTimer = 0f;
                transform.localScale = _baseScale;
            }
        }

        public void SetLocked(bool locked)
        {
            _isLocked = locked;
            if (canvasGroup != null)
            {
                canvasGroup.alpha = locked ? 0.88f : 1f;
            }
        }

        public bool AcceptsRole(int tileRoleIndex)
        {
            return slotRoleTag < 0 || tileRoleIndex < 0 || slotRoleTag == tileRoleIndex;
        }

        public void SetTile(ActionTileVisual tile, bool playFeedback = true)
        {
            CacheDefaults();
            _placedTile = tile;

            if (!tile.IsValid)
            {
                ClearTile();
                return;
            }

            Color surfaceTint = tile.accentColor.a > 0.01f ? tile.accentColor : _accentColor;
            if (backgroundImage != null)
            {
                backgroundImage.color = Color.Lerp(FilledSurface, surfaceTint, 0.14f);
            }
            if (emptyIconImage != null)
            {
                emptyIconImage.enabled = false;
            }
            if (placedIconImage != null)
            {
                placedIconImage.sprite = tile.sprite;
                placedIconImage.enabled = tile.sprite != null;
            }
            if (wordLabel != null)
            {
                wordLabel.text = tile.displayWord;
                wordLabel.enabled = true;
            }

            if (playFeedback)
            {
                SetTargetGlow(true, surfaceTint);
                if (_allowMotion)
                {
                    _pulseTimer = PulseDuration;
                }
            }
        }

        public void ClearTile()
        {
            CacheDefaults();
            _placedTile = default;

            if (backgroundImage != null)
            {
                backgroundImage.color = EmptySurface;
            }
            if (emptyIconImage != null)
            {
                emptyIconImage.enabled = true;
            }
            if (placedIconImage != null)
            {
                placedIconImage.sprite = null;
                placedIconImage.enabled = false;
            }
            if (wordLabel != null)
            {
                wordLabel.text = string.Empty;
                wordLabel.enabled = false;
            }
            SetTargetGlow(false, _accentColor);
        }

        public void SetTargetGlow(bool active, Color glowColor)
        {
            if (highlightFrame == null) return;
            highlightFrame.color = active
                ? new Color(glowColor.r, glowColor.g, glowColor.b, 0.95f)
                : new Color(glowColor.r, glowColor.g, glowColor.b, 0f);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (_isLocked || !isActiveAndEnabled) return;
            float now = Time.unscaledTime;
            if (now - _lastClickTime < cooldownSeconds) return;
            _lastClickTime = now;
            _onClicked?.Invoke(this);
        }

        public bool ContainsScreenPointWithMargin(Vector2 screenPoint, Camera uiCamera, float extraMarginUnits)
        {
            RectTransform rt = transform as RectTransform;
            if (rt == null || !isActiveAndEnabled) return false;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, screenPoint, uiCamera, out Vector2 localPoint))
            {
                return false;
            }

            Rect rect = rt.rect;
            rect.xMin -= extraMarginUnits;
            rect.xMax += extraMarginUnits;
            rect.yMin -= extraMarginUnits;
            rect.yMax += extraMarginUnits;
            return rect.Contains(localPoint);
        }

        public float DistanceToScreenPoint(Vector2 screenPoint, Camera uiCamera)
        {
            RectTransform rt = transform as RectTransform;
            if (rt == null) return float.MaxValue;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, screenPoint, uiCamera, out Vector2 localPoint))
            {
                return float.MaxValue;
            }
            return Vector2.Distance(localPoint, rt.rect.center);
        }

        private void Update()
        {
            if (_pulseTimer <= 0f) return;
            _pulseTimer = Mathf.Max(0f, _pulseTimer - Time.deltaTime);
            float t = 1f - (_pulseTimer / PulseDuration);
            float bump = Mathf.Sin(t * Mathf.PI) * 0.065f;
            transform.localScale = _baseScale * (1f + bump);
        }
    }
}
