using System;
using HablaConmigo.Data;
using HablaConmigo.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HablaConmigo.Activities
{
    public class WordCardButtonView : MonoBehaviour
    {
        private static readonly Color DefaultSurface = new Color(0.984f, 0.976f, 0.957f, 1f); // #FBF9F4
        private static readonly Color DimmedTint = new Color(0.86f, 0.84f, 0.80f, 1f);

        [SerializeField] private CooldownButton button;
        [SerializeField] private Image cardBackground;
        [SerializeField] private Image highlightFrame;
        [SerializeField] private Image cardImage;
        [SerializeField] private TextMeshProUGUI wordLabel;
        [SerializeField] private CanvasGroup canvasGroup;

        private WordCardSO _boundCard;
        private Vector3 _baseScale = Vector3.one;
        private float _pulseTimer;
        private bool _allowMotion = true;
        private Color _baseFrameColor = new Color(0f, 0f, 0f, 0f);
        private bool _cached;

        public WordCardSO BoundCard => _boundCard;

        private void Awake()
        {
            CacheDefaults();
        }

        private void CacheDefaults()
        {
            if (_cached) return;
            _baseScale = transform.localScale;
            if (highlightFrame != null) _baseFrameColor = highlightFrame.color;
            _cached = true;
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

        public void Bind(
            WordCardSO card,
            bool showImage,
            bool showWord,
            Color accentColor,
            Action<WordCardSO, WordCardButtonView> onClick)
        {
            CacheDefaults();
            _boundCard = card;
            ResetVisualState();

            if (card == null)
            {
                gameObject.SetActive(false);
                return;
            }

            gameObject.SetActive(true);

            if (cardBackground != null)
            {
                cardBackground.color = DefaultSurface;
            }

            if (cardImage != null)
            {
                bool hasSprite = showImage && card.image != null;
                cardImage.gameObject.SetActive(hasSprite);
                if (hasSprite)
                {
                    cardImage.sprite = card.image;
                }

                // Expand image slightly when word label is hidden (e.g. 2-star / 3-star audio-to-image rounds).
                RectTransform imgRt = cardImage.rectTransform;
                if (!showWord)
                {
                    imgRt.anchorMin = new Vector2(0.08f, 0.08f);
                    imgRt.anchorMax = new Vector2(0.92f, 0.92f);
                }
                else
                {
                    imgRt.anchorMin = new Vector2(0.10f, 0.25f);
                    imgRt.anchorMax = new Vector2(0.90f, 0.94f);
                }
                imgRt.offsetMin = Vector2.zero;
                imgRt.offsetMax = Vector2.zero;
            }

            if (wordLabel != null)
            {
                wordLabel.gameObject.SetActive(showWord);
                if (showWord)
                {
                    wordLabel.text = card.displayWord;
                    RectTransform lblRt = wordLabel.rectTransform;
                    if (!showImage)
                    {
                        lblRt.anchorMin = new Vector2(0.06f, 0.12f);
                        lblRt.anchorMax = new Vector2(0.94f, 0.88f);
                        wordLabel.fontSizeMax = 44f;
                    }
                    else
                    {
                        lblRt.anchorMin = new Vector2(0.06f, 0.04f);
                        lblRt.anchorMax = new Vector2(0.94f, 0.24f);
                        wordLabel.fontSizeMax = 34f;
                    }
                    lblRt.offsetMin = Vector2.zero;
                    lblRt.offsetMax = Vector2.zero;
                }
            }

            if (highlightFrame != null)
            {
                highlightFrame.color = new Color(accentColor.r, accentColor.g, accentColor.b, 0f);
            }

            if (button != null)
            {
                button.interactable = true;
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() => onClick?.Invoke(_boundCard, this));
            }
        }

        public void SetHighlighted(bool active, Color highlightColor, bool pulse = true)
        {
            CacheDefaults();
            if (highlightFrame != null)
            {
                highlightFrame.color = active
                    ? new Color(highlightColor.r, highlightColor.g, highlightColor.b, 1f)
                    : new Color(_baseFrameColor.r, _baseFrameColor.g, _baseFrameColor.b, 0f);
            }

            if (cardBackground != null)
            {
                cardBackground.color = active
                    ? Color.Lerp(DefaultSurface, highlightColor, 0.14f)
                    : DefaultSurface;
            }

            if (active && pulse && _allowMotion)
            {
                _pulseTimer = 0.34f;
            }
        }

        public void SetGentleDimmed(bool dimmed)
        {
            CacheDefaults();
            if (canvasGroup != null)
            {
                canvasGroup.alpha = dimmed ? 0.42f : 1f;
            }
            if (cardBackground != null && dimmed)
            {
                cardBackground.color = DimmedTint;
            }
            if (button != null)
            {
                button.interactable = !dimmed;
            }
        }

        public void SetInteractable(bool interactable)
        {
            if (button != null)
            {
                button.interactable = interactable;
            }
        }

        public void ResetVisualState()
        {
            CacheDefaults();
            _pulseTimer = 0f;
            transform.localScale = _baseScale;
            if (canvasGroup != null) canvasGroup.alpha = 1f;
            if (cardBackground != null) cardBackground.color = DefaultSurface;
            if (highlightFrame != null) highlightFrame.color = new Color(_baseFrameColor.r, _baseFrameColor.g, _baseFrameColor.b, 0f);
            if (button != null) button.interactable = true;
        }

        private void Update()
        {
            if (_pulseTimer <= 0f) return;

            _pulseTimer = Mathf.Max(0f, _pulseTimer - Time.deltaTime);
            float t = 1f - (_pulseTimer / 0.34f);
            float bump = Mathf.Sin(t * Mathf.PI) * 0.06f;
            transform.localScale = _baseScale * (1f + bump);
        }
    }
}
