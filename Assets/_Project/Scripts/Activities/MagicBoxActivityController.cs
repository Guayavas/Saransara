using System.Collections.Generic;
using HablaConmigo.Audio;
using HablaConmigo.Characters;
using HablaConmigo.Core;
using HablaConmigo.Data;
using HablaConmigo.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HablaConmigo.Activities
{
    public class MagicBoxActivityController : MonoBehaviour
    {
        public const int SurprisesPerRound = 5;

        private static readonly Color SuccessGreen = new Color(0.361f, 0.769f, 0.537f, 1f); // #5CC489
        private static readonly Color RewardAmber = new Color(0.965f, 0.722f, 0.298f, 1f); // #F6B84C
        private static readonly Color ProgressEmptyColor = new Color(0.173f, 0.227f, 0.278f, 0.26f);

        [Header("Top Bar")]
        [SerializeField] private CooldownButton backButton;
        [SerializeField] private StarIndicatorView starIndicator;
        [SerializeField] private TextMeshProUGUI levelLabel;
        [SerializeField] private Image[] progressIndicators;
        [SerializeField] private Sprite progressFilledSprite;
        [SerializeField] private Sprite progressEmptySprite;
        [SerializeField] private CooldownButton repeatHintButton;
        [SerializeField] private TextMeshProUGUI repeatHintLabel;

        [Header("Stage & 3D Box")]
        [SerializeField] private AmbientSceneryController ambientScenery;
        [SerializeField] private CharacterPresenter characterPresenter;
        [SerializeField] private CharacterDefinitionSO[] availableCharacters;
        [SerializeField] private MagicBoxPropView magicBoxProp;
        [SerializeField] private TextMeshProUGUI speechBubbleText;

        [Header("Gameplay UI")]
        [SerializeField] private CooldownButton boxTapButton;
        [SerializeField] private GameObject openPromptRoot;
        [SerializeField] private TextMeshProUGUI openPromptLabel;
        [SerializeField] private GameObject optionsPanelRoot;
        [SerializeField] private GridLayoutGroup optionsGrid;
        [SerializeField] private WordCardButtonView[] optionSlots;

        [Header("Reveal Panel")]
        [SerializeField] private GameObject revealPanelRoot;
        [SerializeField] private Image revealCardImage;
        [SerializeField] private TextMeshProUGUI revealWordText;
        [SerializeField] private CooldownButton revealSpeakButton;
        [SerializeField] private CooldownButton nextSurpriseButton;
        [SerializeField] private TextMeshProUGUI nextSurpriseButtonLabel;

        [Header("Round Completion Panel (no score/error counter shown to child)")]
        [SerializeField] private GameObject completionPanelRoot;
        [SerializeField] private LevelCelebrationOverlay celebrationOverlay;
        [SerializeField] private CooldownButton playAgainButton;
        [SerializeField] private CooldownButton returnHubButton;

        [Header("Data")]
        [SerializeField] private WordCardCatalogSO cardCatalog;
        [SerializeField] private SensoryPresetsSO fallbackSensoryPresets;

        private LocalStorageService _storage;
        private ActivitySessionLogger _logger;
        private ChildProfileData _activeProfile;
        private SensoryPreset _activePreset;
        private WordCardSO _targetCard;
        private string _lastTargetId = string.Empty;
        private bool _roundOpened;
        private int _openedInRound;
        private int _activeOptionCount;
        private Vector2 _lastOptionsGridSize = Vector2.zero;
        private readonly HashSet<string> _usedTargetsInRound = new HashSet<string>();
        private readonly List<WordCardSO> _customCards = new List<WordCardSO>();
        private HashSet<string> _replacedBaseCardIds = new HashSet<string>();

        public static int GetOptionCountForLevel(StarLevel level) => level switch
        {
            StarLevel.TwoStars => 3,
            StarLevel.ThreeStars => 4,
            _ => 0
        };

        public static List<WordCardSO> FilterEligibleMagicBoxTargets(List<WordCardSO> allCards, StarLevel level)
        {
            var result = new List<WordCardSO>();
            if (allCards == null) return result;

            bool requireQuizClue = level != StarLevel.OneStar;
            for (int i = 0; i < allCards.Count; i++)
            {
                WordCardSO card = allCards[i];
                if (card == null) continue;
                if (!requireQuizClue || card.IsEligibleForMagicBoxQuiz())
                {
                    result.Add(card);
                }
            }
            return result;
        }

        private void Start()
        {
            _storage = ActivityProfileHelper.ResolveStorage();
            _logger = new ActivitySessionLogger(_storage);
            _activeProfile = ActivityProfileHelper.ResolveActiveProfile(_storage);
            _activePreset = ActivityProfileHelper.ResolveSensoryPreset(_activeProfile.sensoryMode, fallbackSensoryPresets);
            _customCards.AddRange(MediaFileManager.LoadCustomWordCards(_storage, _activeProfile.id, out _replacedBaseCardIds));

            AudioManager.EnsureInstance().ApplySensoryPreset(_activePreset);

            if (ambientScenery != null) ambientScenery.ApplySensoryPreset(_activePreset);
            if (magicBoxProp != null) magicBoxProp.ApplySensoryPreset(_activePreset);

            bool allowMotion = _activePreset.mode != SensoryMode.CalmaTotal;
            if (optionSlots != null)
            {
                for (int i = 0; i < optionSlots.Length; i++)
                {
                    if (optionSlots[i] != null) optionSlots[i].SetAllowMotion(allowMotion);
                }
            }

            SetupCharacter();
            BindControls();

            if (starIndicator != null) starIndicator.SetLevel(_activeProfile.starLevel);
            if (levelLabel != null) levelLabel.text = ProfileCardView.FormatStarLabel(_activeProfile.starLevel);

            RestartRound();
        }

        private void OnDestroy()
        {
            MediaFileManager.DestroyRuntimeWordCards(_customCards);
        }

        private void LateUpdate()
        {
            if (_activeOptionCount <= 0 || optionsPanelRoot == null || !optionsPanelRoot.activeInHierarchy || optionsGrid == null) return;
            var gridRt = optionsGrid.transform as RectTransform;
            if (gridRt == null) return;
            Vector2 currentSize = gridRt.rect.size;
            if ((currentSize - _lastOptionsGridSize).sqrMagnitude > 1f)
            {
                UpdateOptionsGridLayout(_activeOptionCount, false);
            }
        }

        private void UpdateOptionsGridLayout(int optionCount, bool forceCanvasUpdate)
        {
            if (optionsGrid == null || optionCount <= 0) return;
            var gridRt = optionsGrid.transform as RectTransform;
            if (gridRt == null) return;

            if (forceCanvasUpdate)
            {
                Canvas.ForceUpdateCanvases();
            }

            Vector2 size = gridRt.rect.size;
            if (size.x < 10f || size.y < 10f) return;

            _lastOptionsGridSize = size;
            Vector2 spacing = optionsGrid.spacing;
            int cols = (optionCount == 3 && size.x >= 660f) ? 3 : 2;
            int rows = Mathf.CeilToInt((float)optionCount / cols);

            float maxCellW = (size.x - spacing.x * (cols - 1)) / cols;
            float maxCellH = (size.y - spacing.y * (rows - 1)) / rows;
            float cellW = Mathf.Min(maxCellW, maxCellH * 1.15f);
            float cellH = Mathf.Min(maxCellH, cellW * 1.25f);

            optionsGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            optionsGrid.constraintCount = cols;
            optionsGrid.cellSize = new Vector2(Mathf.Max(80f, cellW), Mathf.Max(80f, cellH));
        }

        private void SetupCharacter()
        {
            if (characterPresenter == null) return;
            characterPresenter.ApplySensoryPreset(_activePreset);
            CharacterDefinitionSO def = ActivityProfileHelper.ResolveCharacter(availableCharacters, _activeProfile.selectedCharacterId);
            if (def != null)
            {
                characterPresenter.SetCharacter(def, FaceExpression.Feliz);
            }
        }

        private void BindControls()
        {
            if (backButton != null)
            {
                backButton.onClick.RemoveAllListeners();
                backButton.onClick.AddListener(() =>
                {
                    AudioManager.Instance?.StopVoice();
                    SceneRouter.GoToKidHub();
                });
            }

            if (boxTapButton != null)
            {
                boxTapButton.onClick.RemoveAllListeners();
                boxTapButton.onClick.AddListener(HandleBoxTapped);
            }

            if (repeatHintButton != null)
            {
                repeatHintButton.onClick.RemoveAllListeners();
                repeatHintButton.onClick.AddListener(SpeakCurrentHint);
            }

            if (revealSpeakButton != null)
            {
                revealSpeakButton.onClick.RemoveAllListeners();
                revealSpeakButton.onClick.AddListener(() =>
                {
                    if (_targetCard == null) return;
                    AudioManager.EnsureInstance().PlayTap();
                    AudioManager.EnsureInstance().SpeakCard(_targetCard);
                    ReactCharacter(CharacterAction.Talk, 1.3f, FaceExpression.Feliz);
                });
            }

            if (nextSurpriseButton != null)
            {
                nextSurpriseButton.onClick.RemoveAllListeners();
                nextSurpriseButton.onClick.AddListener(() =>
                {
                    AudioManager.EnsureInstance().PlayTap();
                    if (_openedInRound >= SurprisesPerRound)
                    {
                        ShowRoundCompletion();
                    }
                    else
                    {
                        StartNextSurprise();
                    }
                });
            }

            if (playAgainButton != null)
            {
                playAgainButton.onClick.RemoveAllListeners();
                playAgainButton.onClick.AddListener(() =>
                {
                    AudioManager.EnsureInstance().PlayTap();
                    RestartRound();
                });
            }

            if (returnHubButton != null)
            {
                returnHubButton.onClick.RemoveAllListeners();
                returnHubButton.onClick.AddListener(() =>
                {
                    AudioManager.Instance?.StopVoice();
                    SceneRouter.GoToKidHub();
                });
            }
        }

        private void RestartRound()
        {
            _openedInRound = 0;
            _usedTargetsInRound.Clear();
            if (completionPanelRoot != null) completionPanelRoot.SetActive(false);
            if (celebrationOverlay != null) celebrationOverlay.Hide();
            if (magicBoxProp != null) magicBoxProp.gameObject.SetActive(true);
            if (boxTapButton != null) boxTapButton.gameObject.SetActive(true);
            if (repeatHintButton != null) repeatHintButton.interactable = true;
            UpdateProgressIndicators();
            StartNextSurprise();
        }

        private void UpdateProgressIndicators()
        {
            if (progressIndicators == null) return;
            for (int i = 0; i < progressIndicators.Length; i++)
            {
                Image img = progressIndicators[i];
                if (img == null) continue;
                bool filled = i < _openedInRound;
                if (filled && progressFilledSprite != null) img.sprite = progressFilledSprite;
                else if (!filled && progressEmptySprite != null) img.sprite = progressEmptySprite;
                img.color = filled ? RewardAmber : ProgressEmptyColor;
            }
        }

        private void ShowRoundCompletion()
        {
            if (revealPanelRoot != null) revealPanelRoot.SetActive(false);
            if (optionsPanelRoot != null) optionsPanelRoot.SetActive(false);
            if (openPromptRoot != null) openPromptRoot.SetActive(false);
            if (nextSurpriseButton != null) nextSurpriseButton.gameObject.SetActive(false);
            if (boxTapButton != null) boxTapButton.gameObject.SetActive(false);
            if (magicBoxProp != null) magicBoxProp.gameObject.SetActive(false);
            if (repeatHintButton != null) repeatHintButton.interactable = false;
            if (completionPanelRoot != null) completionPanelRoot.SetActive(true);

            SetSpeech("¡Excelente trabajo! Abriste las 5 sorpresas.");
            if (celebrationOverlay != null)
            {
                celebrationOverlay.Play(_activePreset, "¡Excelente trabajo!", characterPresenter);
            }
            else
            {
                AudioManager.EnsureInstance().PlaySuccess();
                ReactCharacter(CharacterAction.Celebrate, 2.2f, FaceExpression.Feliz);
            }
        }

        private void StartNextSurprise()
        {
            _roundOpened = false;

            if (completionPanelRoot != null) completionPanelRoot.SetActive(false);
            if (revealPanelRoot != null) revealPanelRoot.SetActive(false);
            if (nextSurpriseButton != null) nextSurpriseButton.gameObject.SetActive(false);
            if (magicBoxProp != null)
            {
                magicBoxProp.gameObject.SetActive(true);
                magicBoxProp.ResetClosed();
                magicBoxProp.StartHintWiggle();
            }

            List<WordCardSO> baseAll = cardCatalog != null ? cardCatalog.GetAllValid() : null;
            List<WordCardSO> allCards = MediaFileManager.MergeWithBaseCards(baseAll, _customCards, _replacedBaseCardIds);
            if (allCards.Count == 0)
            {
                if (optionsPanelRoot != null) optionsPanelRoot.SetActive(false);
                if (openPromptRoot != null) openPromptRoot.SetActive(false);
                if (repeatHintButton != null) repeatHintButton.interactable = false;
                SetSpeech("Usa el menú Sprint 3 para cargar las tarjetas.");
                return;
            }

            StarLevel level = _activeProfile.starLevel;
            List<WordCardSO> eligibleTargets = FilterEligibleMagicBoxTargets(allCards, level);
            if (eligibleTargets.Count == 0)
            {
                if (optionsPanelRoot != null) optionsPanelRoot.SetActive(false);
                if (openPromptRoot != null) openPromptRoot.SetActive(false);
                if (boxTapButton != null) boxTapButton.gameObject.SetActive(false);
                if (repeatHintButton != null) repeatHintButton.interactable = false;
                SetSpeech("Aún no hay audios de pista en Audio/Clues para este nivel.");
                ReactCharacter(CharacterAction.Encourage, 1.5f, FaceExpression.Pensando);
                return;
            }

            if (boxTapButton != null) boxTapButton.gameObject.SetActive(true);
            if (repeatHintButton != null) repeatHintButton.interactable = true;

            _targetCard = PickNextTarget(eligibleTargets);
            _lastTargetId = _targetCard.id;
            _usedTargetsInRound.Add(_targetCard.id);

            int optionCount = GetOptionCountForLevel(level);
            bool isOneStar = optionCount == 0;

            if (optionsPanelRoot != null) optionsPanelRoot.SetActive(!isOneStar);
            if (openPromptRoot != null) openPromptRoot.SetActive(isOneStar);
            if (openPromptLabel != null)
            {
                openPromptLabel.gameObject.SetActive(isOneStar);
                openPromptLabel.text = "¡Toca la caja!";
            }

            if (repeatHintLabel != null)
            {
                repeatHintLabel.text = isOneStar ? "Escuchar pista" : "Repetir pista";
            }

            if (isOneStar)
            {
                SetSpeech("Algo se esconde en la caja. Tócala para abrirla.");
                ReactCharacter(CharacterAction.Surprised, 1.3f, FaceExpression.Sorpresa);
                SpeakCurrentHint();
                return;
            }

            List<WordCardSO> choices = BuildChoices(_targetCard, eligibleTargets, allCards, optionCount);
            _activeOptionCount = optionCount;
            UpdateOptionsGridLayout(optionCount, true);

            if (optionSlots != null)
            {
                for (int i = 0; i < optionSlots.Length; i++)
                {
                    if (optionSlots[i] == null) continue;
                    if (i < choices.Count)
                    {
                        optionSlots[i].Bind(choices[i], true, true, RewardAmber, HandleOptionClicked);
                    }
                    else
                    {
                        optionSlots[i].Bind(null, false, false, RewardAmber, null);
                    }
                }
            }

            SetSpeech(level == StarLevel.ThreeStars
                ? "Escucha la pista detallada y descubre la sorpresa."
                : "Escucha la pista y elige qué hay dentro.");
            ReactCharacter(CharacterAction.Talk, 1.5f, FaceExpression.Pensando);
            SpeakCurrentHint();
        }

        private void HandleBoxTapped()
        {
            if (_roundOpened || _targetCard == null) return;

            if (_activeProfile.starLevel == StarLevel.OneStar)
            {
                OpenAndReveal(true);
            }
            else
            {
                // On 2-star / 3-star, tapping the closed box kindly replays the hint.
                AudioManager.EnsureInstance().PlayTap();
                SpeakCurrentHint();
                ReactCharacter(CharacterAction.Talk, 1.2f, FaceExpression.Pensando);
            }
        }

        private void HandleOptionClicked(WordCardSO chosenCard, WordCardButtonView view)
        {
            if (_roundOpened || chosenCard == null || _targetCard == null) return;

            bool isCorrect = chosenCard.id == _targetCard.id;
            if (isCorrect)
            {
                if (view != null) view.SetHighlighted(true, SuccessGreen, true);
                OpenAndReveal(true);
                return;
            }

            _logger.RecordAttempt(
                _activeProfile.id,
                ActivityModuleId.CajaMagica,
                _targetCard.category,
                _targetCard.id,
                _activeProfile.starLevel,
                false);

            // Gentle error rule: dim softly, no harsh sound or red X.
            if (view != null) view.SetGentleDimmed(true);
            SetSpeech("Intenta con otra opción. Puedes repetir la pista cuando quieras.");
            ReactCharacter(CharacterAction.Encourage, 1.6f, FaceExpression.Animo);
        }

        private void OpenAndReveal(bool recordHit)
        {
            _roundOpened = true;
            _openedInRound = Mathf.Min(SurprisesPerRound, _openedInRound + 1);
            UpdateProgressIndicators();

            if (recordHit && _targetCard != null)
            {
                _logger.RecordAttempt(
                    _activeProfile.id,
                    ActivityModuleId.CajaMagica,
                    _targetCard.category,
                    _targetCard.id,
                    _activeProfile.starLevel,
                    true);
            }

            if (optionSlots != null)
            {
                for (int i = 0; i < optionSlots.Length; i++)
                {
                    if (optionSlots[i] != null) optionSlots[i].SetInteractable(false);
                }
            }

            if (openPromptRoot != null) openPromptRoot.SetActive(false);
            if (openPromptLabel != null) openPromptLabel.gameObject.SetActive(false);
            if (optionsPanelRoot != null) optionsPanelRoot.SetActive(false);
            if (magicBoxProp != null) magicBoxProp.OpenBox();

            if (revealPanelRoot != null) revealPanelRoot.SetActive(true);
            if (revealCardImage != null && _targetCard != null)
            {
                revealCardImage.sprite = _targetCard.image;
                revealCardImage.enabled = _targetCard.image != null;
            }
            if (revealWordText != null && _targetCard != null)
            {
                revealWordText.text = _targetCard.displayWord;
            }
            if (nextSurpriseButton != null) nextSurpriseButton.gameObject.SetActive(true);
            if (nextSurpriseButtonLabel != null)
            {
                nextSurpriseButtonLabel.text = _openedInRound >= SurprisesPerRound ? "Ver final" : "Siguiente sorpresa";
            }

            AudioManager audio = AudioManager.EnsureInstance();
            audio.PlayOpen();
            audio.PlaySuccess();
            if (_targetCard != null)
            {
                audio.SpeakCard(_targetCard);
            }

            SetSpeech(_targetCard != null ? $"¡Sorpresa! Es {_targetCard.displayWord}." : "¡Qué buena sorpresa!");
            ReactCharacter(CharacterAction.Celebrate, 1.8f, FaceExpression.Feliz);
        }

        private void SpeakCurrentHint()
        {
            if (_targetCard == null) return;

            if (_roundOpened)
            {
                AudioManager.EnsureInstance().SpeakCard(_targetCard);
                return;
            }

            AudioClip clueClip = _targetCard.GetMagicBoxClueClip();
            if (clueClip != null)
            {
                AudioManager.EnsureInstance().PlayClueClip(clueClip);
                return;
            }

            if (_activeProfile.starLevel == StarLevel.OneStar)
            {
                AudioManager.EnsureInstance().SpeakText("Escucha con calma. Toca la caja para descubrir qué es.", null);
                return;
            }

            // Temporary spoken hint fallback for curated base cards that do not yet have a <id>_clue audio clip.
            string fallbackHint = _activeProfile.starLevel == StarLevel.ThreeStars
                ? _targetCard.GetDetailedHint()
                : _targetCard.GetAudioHint();
            AudioManager.EnsureInstance().SpeakText(fallbackHint, null);
        }

        private WordCardSO PickNextTarget(List<WordCardSO> pool)
        {
            if (pool.Count == 1) return pool[0];

            var unused = new List<WordCardSO>();
            for (int i = 0; i < pool.Count; i++)
            {
                WordCardSO c = pool[i];
                if (c != null && !_usedTargetsInRound.Contains(c.id))
                {
                    unused.Add(c);
                }
            }

            List<WordCardSO> source = unused.Count > 0 ? unused : pool;
            for (int attempt = 0; attempt < 8; attempt++)
            {
                WordCardSO candidate = source[Random.Range(0, source.Count)];
                if (candidate != null && candidate.id != _lastTargetId)
                {
                    return candidate;
                }
            }

            return source[0];
        }

        private static List<WordCardSO> BuildChoices(WordCardSO target, List<WordCardSO> preferredPool, List<WordCardSO> fallbackPool, int count)
        {
            var result = new List<WordCardSO>();
            var usedIds = new HashSet<string>();

            if (target != null)
            {
                result.Add(target);
                usedIds.Add(target.id);
            }

            AddShuffledDistractors(result, usedIds, preferredPool, count);
            if (result.Count < count)
            {
                AddShuffledDistractors(result, usedIds, fallbackPool, count);
            }

            for (int i = result.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (result[i], result[j]) = (result[j], result[i]);
            }

            return result;
        }

        private static void AddShuffledDistractors(List<WordCardSO> result, HashSet<string> usedIds, List<WordCardSO> pool, int targetCount)
        {
            if (pool == null) return;
            var shuffled = new List<WordCardSO>(pool);
            for (int i = shuffled.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (shuffled[i], shuffled[j]) = (shuffled[j], shuffled[i]);
            }

            for (int i = 0; i < shuffled.Count && result.Count < targetCount; i++)
            {
                WordCardSO c = shuffled[i];
                if (c != null && !usedIds.Contains(c.id))
                {
                    result.Add(c);
                    usedIds.Add(c.id);
                }
            }
        }

        private void SetSpeech(string message)
        {
            if (speechBubbleText != null) speechBubbleText.text = message;
        }

        private void ReactCharacter(CharacterAction action, float duration, FaceExpression expression)
        {
            if (characterPresenter != null)
            {
                characterPresenter.PlayAction(action, duration, expression);
            }
        }
    }
}
