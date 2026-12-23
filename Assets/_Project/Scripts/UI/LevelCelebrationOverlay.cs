using System.Collections;
using HablaConmigo.Audio;
using HablaConmigo.Characters;
using HablaConmigo.Core;
using HablaConmigo.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HablaConmigo.UI
{
    public class LevelCelebrationOverlay : MonoBehaviour
    {
        [Header("Fade & Linked Panel")]
        [SerializeField] private CanvasGroup overlayCanvasGroup;
        [SerializeField] private CanvasGroup linkedCompletionPanelGroup;

        [Header("Pastel Celebration Visuals (hidden in Calma Total)")]
        [SerializeField] private GameObject starsRoot;
        [SerializeField] private RectTransform[] starRects;
        [SerializeField] private Image[] starImages;
        [SerializeField] private Image softGlowImage;

        [Header("Optional Standalone Banner")]
        [SerializeField] private TextMeshProUGUI celebrationBannerText;

        private Vector2[] _baseStarPositions;
        private Coroutine _animCoroutine;

        public static bool ShouldAnimateStars(SensoryMode mode) => mode != SensoryMode.CalmaTotal;

        public static float GetAnimationIntensity(SensoryMode mode) => mode switch
        {
            SensoryMode.CalmaTotal => 0f,
            SensoryMode.Equilibrado => 0.6f,
            _ => 1f
        };

        private void Awake()
        {
            CacheBaseStarPositions();
            SetDecorativeRaycastFalse();
        }

        private void OnDisable()
        {
            StopAnimation();
        }

        public void Play(
            SensoryPreset preset,
            string headline = null,
            CharacterPresenter primaryActor = null,
            CharacterPresenter secondaryActor = null)
        {
            CacheBaseStarPositions();
            SetDecorativeRaycastFalse();

            SensoryMode mode = preset.mode;
            bool animateStars = ShouldAnimateStars(mode);
            float intensity = GetAnimationIntensity(mode);

            if (celebrationBannerText != null && !string.IsNullOrWhiteSpace(headline))
            {
                celebrationBannerText.text = headline;
            }

            if (starsRoot != null) starsRoot.SetActive(animateStars);
            if (softGlowImage != null) softGlowImage.gameObject.SetActive(animateStars);

            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            if (linkedCompletionPanelGroup != null)
            {
                linkedCompletionPanelGroup.transform.SetAsLastSibling();
            }

            if (animateStars)
            {
                AudioManager.EnsureInstance().PlayCelebrationFanfare();
                primaryActor?.PlayAction(CharacterAction.Celebrate, 2.2f, FaceExpression.Feliz);
                secondaryActor?.PlayAction(CharacterAction.Celebrate, 2.2f, FaceExpression.Feliz);
            }
            else
            {
                // Calma Total: zero particles, zero fanfare, calm 2D happy face only.
                primaryActor?.PlayAction(CharacterAction.Idle, 0f, FaceExpression.Feliz);
                secondaryActor?.PlayAction(CharacterAction.Idle, 0f, FaceExpression.Feliz);
            }

            StopAnimation();
            _animCoroutine = StartCoroutine(AnimateRoutine(animateStars, intensity));
        }

        public void Hide()
        {
            StopAnimation();
            if (overlayCanvasGroup != null) overlayCanvasGroup.alpha = 0f;
            if (linkedCompletionPanelGroup != null) linkedCompletionPanelGroup.alpha = 1f;
            if (starsRoot != null) starsRoot.SetActive(false);
            if (softGlowImage != null) softGlowImage.gameObject.SetActive(false);
            gameObject.SetActive(false);
        }

        private IEnumerator AnimateRoutine(bool animateStars, float intensity)
        {
            float fadeDuration = animateStars ? 0.35f : 0.55f;
            if (overlayCanvasGroup != null) overlayCanvasGroup.alpha = 0f;
            if (linkedCompletionPanelGroup != null) linkedCompletionPanelGroup.alpha = 0f;

            float elapsed = 0f;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / fadeDuration);
                float smooth = t * t * (3f - 2f * t);
                if (overlayCanvasGroup != null) overlayCanvasGroup.alpha = smooth;
                if (linkedCompletionPanelGroup != null) linkedCompletionPanelGroup.alpha = smooth;

                if (animateStars)
                {
                    UpdateStars(elapsed, intensity);
                }
                yield return null;
            }

            if (overlayCanvasGroup != null) overlayCanvasGroup.alpha = 1f;
            if (linkedCompletionPanelGroup != null) linkedCompletionPanelGroup.alpha = 1f;

            if (!animateStars)
            {
                _animCoroutine = null;
                yield break;
            }

            float loopTime = elapsed;
            while (gameObject.activeInHierarchy)
            {
                loopTime += Time.unscaledDeltaTime;
                UpdateStars(loopTime, intensity);
                yield return null;
            }
            _animCoroutine = null;
        }

        private void UpdateStars(float time, float intensity)
        {
            if (softGlowImage != null)
            {
                Color gc = softGlowImage.color;
                gc.a = (0.14f + 0.06f * Mathf.Sin(time * 1.4f)) * intensity;
                softGlowImage.color = gc;
                float glowScale = 1f + 0.05f * Mathf.Sin(time * 1.1f) * intensity;
                softGlowImage.rectTransform.localScale = new Vector3(glowScale, glowScale, 1f);
            }

            if (starRects == null || _baseStarPositions == null) return;
            for (int i = 0; i < starRects.Length; i++)
            {
                RectTransform rt = starRects[i];
                if (rt == null) continue;

                float phase = i * 0.85f;
                float floatY = Mathf.Sin(time * (1.25f + (i % 3) * 0.22f) + phase) * 18f * intensity;
                float driftX = Mathf.Cos(time * 0.7f + phase) * 10f * intensity;
                float pulse = 0.88f + 0.20f * (0.5f + 0.5f * Mathf.Sin(time * 1.8f + phase)) * intensity;
                float tilt = Mathf.Sin(time * 0.9f + phase) * 12f * intensity;

                rt.anchoredPosition = _baseStarPositions[i] + new Vector2(driftX, floatY);
                rt.localScale = new Vector3(pulse, pulse, 1f);
                rt.localEulerAngles = new Vector3(0f, 0f, tilt);
            }
        }

        private void CacheBaseStarPositions()
        {
            if (starRects == null || _baseStarPositions != null && _baseStarPositions.Length == starRects.Length) return;
            _baseStarPositions = new Vector2[starRects.Length];
            for (int i = 0; i < starRects.Length; i++)
            {
                _baseStarPositions[i] = starRects[i] != null ? starRects[i].anchoredPosition : Vector2.zero;
            }
        }

        private void SetDecorativeRaycastFalse()
        {
            if (softGlowImage != null) softGlowImage.raycastTarget = false;
            if (starImages != null)
            {
                for (int i = 0; i < starImages.Length; i++)
                {
                    if (starImages[i] != null) starImages[i].raycastTarget = false;
                }
            }
        }

        private void StopAnimation()
        {
            if (_animCoroutine != null)
            {
                StopCoroutine(_animCoroutine);
                _animCoroutine = null;
            }
        }
    }
}
