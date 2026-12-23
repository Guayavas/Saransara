using System;
using HablaConmigo.Core;
using TMPro;
using UnityEngine;

namespace HablaConmigo.UI
{
    [Serializable]
    public class GuidedTourStep
    {
        public string title;
        [TextArea(2, 4)]
        public string description;
        public RectTransform targetRect;
        [Tooltip("Opcional: pestaña de Zona Cuidador a activar antes de enfocar este paso (-1 = no cambiar).")]
        public int caregiverTabIndex = -1;
    }

    public class GuidedTourController : MonoBehaviour
    {
        [Header("Overlay & Cutout Dimmer")]
        [SerializeField] private RectTransform overlayRoot;
        [SerializeField] private CanvasGroup overlayCanvasGroup;
        [SerializeField] private RectTransform dimTop;
        [SerializeField] private RectTransform dimBottom;
        [SerializeField] private RectTransform dimLeft;
        [SerializeField] private RectTransform dimRight;
        [SerializeField] private RectTransform highlightFrame;

        [Header("Tooltip Card")]
        [SerializeField] private RectTransform tooltipCard;
        [SerializeField] private TextMeshProUGUI stepCounterText;
        [SerializeField] private TextMeshProUGUI tooltipTitleText;
        [SerializeField] private TextMeshProUGUI tooltipBodyText;
        [SerializeField] private CooldownButton prevButton;
        [SerializeField] private CooldownButton nextButton;
        [SerializeField] private TextMeshProUGUI nextButtonLabel;
        [SerializeField] private CooldownButton skipButton;

        [Header("Tour Steps")]
        [SerializeField] private GuidedTourStep[] steps;

        private readonly Vector3[] _worldCorners = new Vector3[4];
        private Action _onCompletedOrSkipped;
        private Func<int, RectTransform> _dynamicTargetResolver;
        private Action<int> _onBeforeStepTabSwitch;
        private SensoryMode _sensoryMode = SensoryMode.Dinamico;
        private RectTransform _currentTarget;
        private Vector2 _lastOverlaySize;
        private int _stepIndex;
        private bool _isActive;
        private bool _listenersBound;
        private float _fadeElapsed;

        public bool IsActive => _isActive;

        public static bool ShouldPulseHighlight(SensoryMode mode) => mode != SensoryMode.CalmaTotal;

        public static Vector2 ComputeTooltipPosition(
            Rect containerRect,
            Rect targetRect,
            Vector2 cardSize,
            float gap = 24f,
            float margin = 24f)
        {
            float halfW = cardSize.x * 0.5f;
            float halfH = cardSize.y * 0.5f;

            float minX = containerRect.xMin + margin + halfW;
            float maxX = containerRect.xMax - margin - halfW;
            float minY = containerRect.yMin + margin + halfH;
            float maxY = containerRect.yMax - margin - halfH;

            if (minX > maxX) { minX = maxX = containerRect.center.x; }
            if (minY > maxY) { minY = maxY = containerRect.center.y; }

            // Candidate centers: below, above, right, left of the target.
            Vector2 below = new Vector2(targetRect.center.x, targetRect.yMin - gap - halfH);
            Vector2 above = new Vector2(targetRect.center.x, targetRect.yMax + gap + halfH);
            Vector2 right = new Vector2(targetRect.xMax + gap + halfW, targetRect.center.y);
            Vector2 left = new Vector2(targetRect.xMin - gap - halfW, targetRect.center.y);

            Vector2[] candidates = { below, above, right, left };
            Vector2 best = new Vector2(containerRect.center.x, containerRect.center.y);
            float bestScore = float.NegativeInfinity;

            for (int i = 0; i < candidates.Length; i++)
            {
                Vector2 clamped = new Vector2(
                    Mathf.Clamp(candidates[i].x, minX, maxX),
                    Mathf.Clamp(candidates[i].y, minY, maxY));

                Rect cardBounds = new Rect(clamped.x - halfW, clamped.y - halfH, cardSize.x, cardSize.y);
                bool overlapsTarget = cardBounds.Overlaps(targetRect);
                float shiftPenalty = Vector2.Distance(candidates[i], clamped);
                float score = (overlapsTarget ? -10000f : 0f) - shiftPenalty - i * 0.5f;

                if (score > bestScore)
                {
                    bestScore = score;
                    best = clamped;
                }
            }

            return best;
        }

        public void StartTour(
            SensoryMode sensoryMode,
            Action onCompletedOrSkipped = null,
            Func<int, RectTransform> dynamicTargetResolver = null,
            Action<int> onBeforeStepTabSwitch = null)
        {
            if (steps == null || steps.Length == 0 || overlayRoot == null)
            {
                onCompletedOrSkipped?.Invoke();
                return;
            }

            BindListenersOnce();
            _sensoryMode = sensoryMode;
            _onCompletedOrSkipped = onCompletedOrSkipped;
            _dynamicTargetResolver = dynamicTargetResolver;
            _onBeforeStepTabSwitch = onBeforeStepTabSwitch;
            _stepIndex = 0;
            _isActive = true;
            _fadeElapsed = 0f;

            overlayRoot.gameObject.SetActive(true);
            overlayRoot.SetAsLastSibling();
            if (overlayCanvasGroup != null) overlayCanvasGroup.alpha = 0f;

            ShowStep(_stepIndex);
        }

        public void CloseTour(bool invokeCallback = true)
        {
            _isActive = false;
            _currentTarget = null;

            if (highlightFrame != null) highlightFrame.localScale = Vector3.one;
            if (overlayRoot != null) overlayRoot.gameObject.SetActive(false);

            Action cb = _onCompletedOrSkipped;
            _onCompletedOrSkipped = null;
            _dynamicTargetResolver = null;
            _onBeforeStepTabSwitch = null;

            if (invokeCallback)
            {
                cb?.Invoke();
            }
        }

        private void LateUpdate()
        {
            if (!_isActive || overlayRoot == null) return;

            if (overlayCanvasGroup != null && overlayCanvasGroup.alpha < 1f)
            {
                float fadeDuration = ShouldPulseHighlight(_sensoryMode) ? 0.22f : 0.35f;
                _fadeElapsed += Time.unscaledDeltaTime;
                overlayCanvasGroup.alpha = Mathf.Clamp01(_fadeElapsed / fadeDuration);
            }

            if (highlightFrame != null)
            {
                if (ShouldPulseHighlight(_sensoryMode))
                {
                    float pulse = 1f + 0.025f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3.2f));
                    highlightFrame.localScale = new Vector3(pulse, pulse, 1f);
                }
                else
                {
                    highlightFrame.localScale = Vector3.one;
                }
            }

            Vector2 size = overlayRoot.rect.size;
            if ((size - _lastOverlaySize).sqrMagnitude > 1f)
            {
                ApplyHighlightAndTooltip();
            }
        }

        private void BindListenersOnce()
        {
            if (_listenersBound) return;
            _listenersBound = true;

            if (prevButton != null) prevButton.onClick.AddListener(HandlePrev);
            if (nextButton != null) nextButton.onClick.AddListener(HandleNext);
            if (skipButton != null) skipButton.onClick.AddListener(() => CloseTour(true));
        }

        private void HandlePrev()
        {
            if (!_isActive || _stepIndex <= 0) return;
            _stepIndex--;
            ShowStep(_stepIndex);
        }

        private void HandleNext()
        {
            if (!_isActive || steps == null) return;
            if (_stepIndex >= steps.Length - 1)
            {
                CloseTour(true);
                return;
            }

            _stepIndex++;
            ShowStep(_stepIndex);
        }

        private void ShowStep(int index)
        {
            if (steps == null || index < 0 || index >= steps.Length) return;

            GuidedTourStep step = steps[index];
            if (step.caregiverTabIndex >= 0)
            {
                _onBeforeStepTabSwitch?.Invoke(step.caregiverTabIndex);
            }

            Canvas.ForceUpdateCanvases();

            RectTransform resolved = _dynamicTargetResolver != null ? _dynamicTargetResolver(index) : null;
            _currentTarget = resolved != null ? resolved : step.targetRect;

            if (stepCounterText != null) stepCounterText.text = $"Paso {index + 1} de {steps.Length}";
            if (tooltipTitleText != null) tooltipTitleText.text = step.title ?? string.Empty;
            if (tooltipBodyText != null) tooltipBodyText.text = step.description ?? string.Empty;
            if (prevButton != null) prevButton.interactable = index > 0;
            if (nextButtonLabel != null)
            {
                nextButtonLabel.text = index >= steps.Length - 1 ? "Terminar" : "Siguiente";
            }

            ApplyHighlightAndTooltip();
        }

        private void ApplyHighlightAndTooltip()
        {
            if (overlayRoot == null) return;

            Rect container = overlayRoot.rect;
            _lastOverlaySize = container.size;

            bool hasTarget = _currentTarget != null && _currentTarget.gameObject.activeInHierarchy;
            Rect targetLocal;
            if (hasTarget)
            {
                _currentTarget.GetWorldCorners(_worldCorners);
                Vector3 bl = overlayRoot.InverseTransformPoint(_worldCorners[0]);
                Vector3 tr = overlayRoot.InverseTransformPoint(_worldCorners[2]);
                const float pad = 10f;
                float xMin = Mathf.Max(container.xMin, Mathf.Min(bl.x, tr.x) - pad);
                float xMax = Mathf.Min(container.xMax, Mathf.Max(bl.x, tr.x) + pad);
                float yMin = Mathf.Max(container.yMin, Mathf.Min(bl.y, tr.y) - pad);
                float yMax = Mathf.Min(container.yMax, Mathf.Max(bl.y, tr.y) + pad);
                targetLocal = Rect.MinMaxRect(xMin, yMin, Mathf.Max(xMin + 8f, xMax), Mathf.Max(yMin + 8f, yMax));
            }
            else
            {
                targetLocal = new Rect(container.center.x, container.center.y, 0f, 0f);
            }

            SetRectBounds(dimTop, container.xMin, targetLocal.yMax, container.xMax, container.yMax);
            SetRectBounds(dimBottom, container.xMin, container.yMin, container.xMax, targetLocal.yMin);
            SetRectBounds(dimLeft, container.xMin, targetLocal.yMin, targetLocal.xMin, targetLocal.yMax);
            SetRectBounds(dimRight, targetLocal.xMax, targetLocal.yMin, container.xMax, targetLocal.yMax);

            if (highlightFrame != null)
            {
                highlightFrame.gameObject.SetActive(hasTarget);
                if (hasTarget)
                {
                    SetRectBounds(highlightFrame, targetLocal.xMin, targetLocal.yMin, targetLocal.xMax, targetLocal.yMax);
                }
            }

            if (tooltipCard != null)
            {
                Vector2 cardSize = tooltipCard.rect.size;
                if (cardSize.x < 100f || cardSize.y < 80f)
                {
                    cardSize = tooltipCard.sizeDelta;
                }
                Vector2 pos = hasTarget
                    ? ComputeTooltipPosition(container, targetLocal, cardSize)
                    : container.center;
                tooltipCard.anchorMin = new Vector2(0.5f, 0.5f);
                tooltipCard.anchorMax = new Vector2(0.5f, 0.5f);
                tooltipCard.pivot = new Vector2(0.5f, 0.5f);
                tooltipCard.anchoredPosition = pos - container.center;
            }
        }

        private static void SetRectBounds(RectTransform rt, float xMin, float yMin, float xMax, float yMax)
        {
            if (rt == null) return;
            Rect parentRect = (rt.parent as RectTransform)?.rect ?? Rect.zero;
            Vector2 center = parentRect.center;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            float w = Mathf.Max(0f, xMax - xMin);
            float h = Mathf.Max(0f, yMax - yMin);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2((xMin + xMax) * 0.5f - center.x, (yMin + yMax) * 0.5f - center.y);
        }
    }
}
