using System.Collections;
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
    public class CardsActivityController : MonoBehaviour
    {
        private enum CardsMode
        {
            Explore,
            Play
        }

        private const int CardsPerPage = 8;
        private const float NextRoundDelaySeconds = 1.55f;

        private static readonly Color WarmCream = new Color(0.969f, 0.957f, 0.925f, 1f); // #F7F4EC
        private static readonly Color SoftCardSurface = new Color(0.937f, 0.918f, 0.875f, 1f); // #EFEADF
        private static readonly Color CalmBlue = new Color(0.290f, 0.565f, 0.886f, 1f); // #4A90E2
        private static readonly Color SuccessGreen = new Color(0.361f, 0.769f, 0.537f, 1f); // #5CC489
        private static readonly Color RewardAmber = new Color(0.965f, 0.722f, 0.298f, 1f); // #F6B84C
        private static readonly Color TextMain = new Color(0.173f, 0.227f, 0.278f, 1f); // #2C3A47
        private static readonly Color TextLight = new Color(0.969f, 0.957f, 0.925f, 1f);

        [Header("Top Bar")]
        [SerializeField] private CooldownButton backButton;
        [SerializeField] private CooldownButton exploreModeButton;
        [SerializeField] private TextMeshProUGUI exploreModeLabel;
        [SerializeField] private CooldownButton playModeButton;
        [SerializeField] private TextMeshProUGUI playModeLabel;
        [SerializeField] private CooldownButton[] categoryButtons;
        [SerializeField] private TextMeshProUGUI[] categoryLabels;
        [SerializeField] private StarIndicatorView starIndicator;
        [SerializeField] private TextMeshProUGUI modeSubtitleText;

        [Header("Stage & Character")]
        [SerializeField] private Image backgroundTintImage;
        [SerializeField] private CharacterPresenter characterPresenter;
        [SerializeField] private CharacterDefinitionSO[] availableCharacters;
        [SerializeField] private TextMeshProUGUI speechBubbleText;

        [Header("Explore Panel")]
        [SerializeField] private GameObject explorePanelRoot;
        [SerializeField] private WordCardButtonView[] exploreSlots;
        [SerializeField] private CooldownButton prevPageButton;
        [SerializeField] private CooldownButton nextPageButton;
        [SerializeField] private TextMeshProUGUI pageIndicatorText;

        [Header("Play Panel (Find Mode)")]
        [SerializeField] private GameObject playPanelRoot;
        [SerializeField] private CooldownButton repeatAudioButton;
        [SerializeField] private TextMeshProUGUI repeatAudioLabel;
        [SerializeField] private TextMeshProUGUI promptText;
        [SerializeField] private GameObject promptImageFrame;
        [SerializeField] private Image promptCardImage;
        [SerializeField] private GridLayoutGroup playOptionsGrid;
        [SerializeField] private WordCardButtonView[] playOptionSlots;
        [SerializeField] private CooldownButton nextRoundButton;

        [Header("Round Progress & Completion")]
        [SerializeField, Min(1)] private int cardsPerSession = 8;
        [SerializeField] private TextMeshProUGUI roundProgressText;
        [SerializeField] private Image[] progressIndicators;
        [SerializeField] private Sprite progressFilledSprite;
        [SerializeField] private Sprite progressEmptySprite;
        [SerializeField] private GameObject completionPanelRoot;
        [SerializeField] private TextMeshProUGUI completionSubtitleText;
        [SerializeField] private CooldownButton playAgainButton;
        [SerializeField] private CooldownButton returnHubButton;
        [SerializeField] private LevelCelebrationOverlay celebrationOverlay;

        [Header("Data")]
        [SerializeField] private WordCardCatalogSO cardCatalog;
        [SerializeField] private SensoryPresetsSO fallbackSensoryPresets;

        private static readonly Color ProgressEmptyColor = new Color(0.173f, 0.227f, 0.278f, 0.24f);

        private readonly List<WordCardSO> _categoryCards = new List<WordCardSO>();
        private readonly List<WordCardSO> _customCards = new List<WordCardSO>();
        private HashSet<string> _replacedBaseCardIds = new HashSet<string>();
        private LocalStorageService _storage;
        private ActivitySessionLogger _logger;
        private ChildProfileData _activeProfile;
        private SensoryPreset _activePreset;
        private CardsMode _mode = CardsMode.Explore;
        private WordCategory _activeCategory = WordCategory.Familia;
        private int _pageIndex;
        private WordCardButtonView _lastHighlightedExploreSlot;

        private WordCardSO _targetCard;
        private string _lastTargetId = string.Empty;
        private bool _roundResolved;
        private bool _inverseRound;
        private int _threeStarRoundCount;
        private int _completedCardsInSession;
        private bool _sessionCompleted;
        private readonly HashSet<string> _exploredCardIdsInSession = new HashSet<string>();
        private Coroutine _advanceCoroutine;
        private Coroutine _exploreCompleteCoroutine;

        public static int ClampCardsPerSession(int configured) => Mathf.Clamp(configured, 1, 20);

        public static bool IsSessionComplete(int completed, int limit) =>
            completed >= ClampCardsPerSession(limit);

        public static int GetChoiceCountForLevel(StarLevel level, bool inverseMode) => level switch
        {
            StarLevel.TwoStars => 3,
            StarLevel.ThreeStars => inverseMode ? 3 : 4,
            _ => 2
        };

        private void Start()
        {
            _storage = ActivityProfileHelper.ResolveStorage();
            _logger = new ActivitySessionLogger(_storage);
            _activeProfile = ActivityProfileHelper.ResolveActiveProfile(_storage);
            _activePreset = ActivityProfileHelper.ResolveSensoryPreset(_activeProfile.sensoryMode, fallbackSensoryPresets);
            _customCards.AddRange(MediaFileManager.LoadCustomWordCards(_storage, _activeProfile.id, out _replacedBaseCardIds));

            AudioManager audio = AudioManager.EnsureInstance();
            audio.ApplySensoryPreset(_activePreset);

            ApplySensoryVisuals();
            SetupCharacter();
            BindControls();

            if (starIndicator != null)
            {
                starIndicator.SetLevel(_activeProfile.starLevel);
            }

            cardsPerSession = ClampCardsPerSession(cardsPerSession);
            if (completionPanelRoot != null) completionPanelRoot.SetActive(false);
            if (celebrationOverlay != null) celebrationOverlay.Hide();
            UpdateSessionProgressUI();

            SetCategory(WordCategory.Familia, false);
            SetMode(CardsMode.Explore);
        }

        private void OnDisable()
        {
            CancelPendingRoundAdvance();
        }

        private void OnDestroy()
        {
            MediaFileManager.DestroyRuntimeWordCards(_customCards);
        }

        private void ApplySensoryVisuals()
        {
            bool allowMotion = _activePreset.mode != SensoryMode.CalmaTotal;
            if (backgroundTintImage != null)
            {
                backgroundTintImage.color = _activePreset.useSoftPalette
                    ? Color.Lerp(WarmCream, SoftCardSurface, 0.35f)
                    : WarmCream;
            }

            if (exploreSlots != null)
            {
                for (int i = 0; i < exploreSlots.Length; i++)
                {
                    if (exploreSlots[i] != null) exploreSlots[i].SetAllowMotion(allowMotion);
                }
            }

            if (playOptionSlots != null)
            {
                for (int i = 0; i < playOptionSlots.Length; i++)
                {
                    if (playOptionSlots[i] != null) playOptionSlots[i].SetAllowMotion(allowMotion);
                }
            }
        }

        private void SetupCharacter()
        {
            if (characterPresenter == null) return;
            characterPresenter.ApplySensoryPreset(_activePreset);
            CharacterDefinitionSO def = ActivityProfileHelper.ResolveCharacter(availableCharacters, _activeProfile.selectedCharacterId);
            if (def != null)
            {
                characterPresenter.SetCharacter(def, FaceExpression.Feliz);
                characterPresenter.PlayAction(CharacterAction.Talk, 1.5f, FaceExpression.Feliz);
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

            if (exploreModeButton != null)
            {
                exploreModeButton.onClick.RemoveAllListeners();
                exploreModeButton.onClick.AddListener(() => SetMode(CardsMode.Explore));
            }

            if (playModeButton != null)
            {
                playModeButton.onClick.RemoveAllListeners();
                playModeButton.onClick.AddListener(() => SetMode(CardsMode.Play));
            }

            if (categoryButtons != null)
            {
                int count = Mathf.Min(categoryButtons.Length, ActivityProfileHelper.AllCategories.Length);
                for (int i = 0; i < count; i++)
                {
                    WordCategory cat = ActivityProfileHelper.AllCategories[i];
                    if (categoryLabels != null && i < categoryLabels.Length && categoryLabels[i] != null)
                    {
                        categoryLabels[i].text = ActivityProfileHelper.FormatCategoryLabel(cat);
                    }

                    CooldownButton btn = categoryButtons[i];
                    if (btn == null) continue;
                    btn.onClick.RemoveAllListeners();
                    btn.onClick.AddListener(() => SetCategory(cat, true));
                }
            }

            if (prevPageButton != null)
            {
                prevPageButton.onClick.RemoveAllListeners();
                prevPageButton.onClick.AddListener(() => ChangePage(-1));
            }

            if (nextPageButton != null)
            {
                nextPageButton.onClick.RemoveAllListeners();
                nextPageButton.onClick.AddListener(() => ChangePage(1));
            }

            if (repeatAudioButton != null)
            {
                repeatAudioButton.onClick.RemoveAllListeners();
                repeatAudioButton.onClick.AddListener(() =>
                {
                    if (_targetCard == null) return;
                    AudioManager.EnsureInstance().PlayTap();
                    AudioManager.EnsureInstance().SpeakCard(_targetCard);
                    ReactCharacter(CharacterAction.Talk, 1.2f, FaceExpression.Neutral);
                });
            }

            if (nextRoundButton != null)
            {
                nextRoundButton.onClick.RemoveAllListeners();
                nextRoundButton.onClick.AddListener(() =>
                {
                    CancelPendingRoundAdvance();
                    if (IsSessionComplete(_completedCardsInSession, cardsPerSession))
                    {
                        ShowSessionCompletion();
                    }
                    else
                    {
                        StartNextPlayRound();
                    }
                });
            }

            if (playAgainButton != null)
            {
                playAgainButton.onClick.RemoveAllListeners();
                playAgainButton.onClick.AddListener(() =>
                {
                    AudioManager.EnsureInstance().PlayTap();
                    RestartSession();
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

        private void SetMode(CardsMode newMode)
        {
            if (_sessionCompleted) return;
            CancelPendingRoundAdvance();
            _mode = newMode;

            bool isExplore = _mode == CardsMode.Explore;
            if (explorePanelRoot != null) explorePanelRoot.SetActive(isExplore);
            if (playPanelRoot != null) playPanelRoot.SetActive(!isExplore);

            UpdateModeButtonsVisuals();

            if (isExplore)
            {
                if (modeSubtitleText != null)
                {
                    modeSubtitleText.text = "Modo Explorar";
                }
                RenderExplorePage();
                SetSpeech("Toca cualquier tarjeta para escuchar cómo se dice.");
                ReactCharacter(CharacterAction.Talk, 1.3f, FaceExpression.Feliz);
            }
            else
            {
                if (modeSubtitleText != null)
                {
                    modeSubtitleText.text = $"Modo Jugar - {ProfileCardView.FormatStarLabel(_activeProfile.starLevel)}";
                }
                StartNextPlayRound();
            }
        }

        private void SetCategory(WordCategory category, bool refreshActiveMode)
        {
            if (_sessionCompleted && refreshActiveMode) return;
            CancelPendingRoundAdvance();
            _activeCategory = category;
            _pageIndex = 0;
            _lastHighlightedExploreSlot = null;

            _categoryCards.Clear();
            List<WordCardSO> baseCat = cardCatalog != null ? cardCatalog.GetByCategory(category) : null;
            _categoryCards.AddRange(MediaFileManager.MergeWithBaseCards(baseCat, _customCards, _replacedBaseCardIds, category));

            UpdateCategoryButtonsVisuals();

            if (!refreshActiveMode) return;

            AudioManager.EnsureInstance().PlayTap();
            if (_mode == CardsMode.Explore)
            {
                RenderExplorePage();
                SetSpeech($"Categoría {ActivityProfileHelper.FormatCategoryLabel(category)}. Toca una tarjeta.");
            }
            else
            {
                StartNextPlayRound();
            }
        }

        private void UpdateModeButtonsVisuals()
        {
            bool exploreActive = _mode == CardsMode.Explore;
            if (exploreModeButton != null && exploreModeButton.targetGraphic != null)
            {
                exploreModeButton.targetGraphic.color = exploreActive ? CalmBlue : SoftCardSurface;
            }
            if (exploreModeLabel != null)
            {
                exploreModeLabel.color = exploreActive ? TextLight : TextMain;
            }

            if (playModeButton != null && playModeButton.targetGraphic != null)
            {
                playModeButton.targetGraphic.color = exploreActive ? SoftCardSurface : SuccessGreen;
            }
            if (playModeLabel != null)
            {
                playModeLabel.color = exploreActive ? TextMain : TextLight;
            }
        }

        private void UpdateCategoryButtonsVisuals()
        {
            if (categoryButtons == null) return;
            int count = Mathf.Min(categoryButtons.Length, ActivityProfileHelper.AllCategories.Length);
            for (int i = 0; i < count; i++)
            {
                WordCategory cat = ActivityProfileHelper.AllCategories[i];
                bool selected = cat == _activeCategory;
                Color catColor = ActivityProfileHelper.GetCategoryColor(cat);

                if (categoryButtons[i] != null && categoryButtons[i].targetGraphic != null)
                {
                    categoryButtons[i].targetGraphic.color = selected ? catColor : SoftCardSurface;
                }
                if (categoryLabels != null && i < categoryLabels.Length && categoryLabels[i] != null)
                {
                    categoryLabels[i].color = selected ? TextLight : TextMain;
                }
            }
        }

        private void ChangePage(int delta)
        {
            int totalPages = GetTotalPages();
            if (totalPages <= 1) return;

            int next = Mathf.Clamp(_pageIndex + delta, 0, totalPages - 1);
            if (next == _pageIndex) return;

            _pageIndex = next;
            _lastHighlightedExploreSlot = null;
            AudioManager.EnsureInstance().PlayTap();
            RenderExplorePage();
        }

        private int GetTotalPages()
        {
            if (_categoryCards.Count == 0) return 1;
            return Mathf.CeilToInt((float)_categoryCards.Count / CardsPerPage);
        }

        private void RenderExplorePage()
        {
            if (exploreSlots == null) return;

            int totalPages = GetTotalPages();
            _pageIndex = Mathf.Clamp(_pageIndex, 0, totalPages - 1);
            int startIndex = _pageIndex * CardsPerPage;
            Color catColor = ActivityProfileHelper.GetCategoryColor(_activeCategory);

            for (int i = 0; i < exploreSlots.Length; i++)
            {
                WordCardButtonView slot = exploreSlots[i];
                if (slot == null) continue;

                int dataIndex = startIndex + i;
                if (dataIndex < _categoryCards.Count)
                {
                    slot.Bind(_categoryCards[dataIndex], true, true, catColor, HandleExploreCardClicked);
                }
                else
                {
                    slot.Bind(null, false, false, catColor, null);
                }
            }

            if (pageIndicatorText != null)
            {
                pageIndicatorText.text = _categoryCards.Count == 0
                    ? "Sin tarjetas"
                    : $"Página {_pageIndex + 1} / {totalPages}";
            }

            if (prevPageButton != null) prevPageButton.interactable = _pageIndex > 0;
            if (nextPageButton != null) nextPageButton.interactable = _pageIndex < totalPages - 1;
        }

        private void HandleExploreCardClicked(WordCardSO card, WordCardButtonView view)
        {
            if (_sessionCompleted || card == null) return;

            if (_lastHighlightedExploreSlot != null && _lastHighlightedExploreSlot != view)
            {
                _lastHighlightedExploreSlot.SetHighlighted(false, Color.clear, false);
            }

            _lastHighlightedExploreSlot = view;
            Color catColor = ActivityProfileHelper.GetCategoryColor(card.category);
            if (view != null)
            {
                view.SetHighlighted(true, catColor, true);
            }

            AudioManager audio = AudioManager.EnsureInstance();
            audio.PlayTap();
            audio.SpeakCard(card);

            SetSpeech(card.displayWord);
            CharacterAction reaction = card.category == WordCategory.Emociones
                ? CharacterAction.Celebrate
                : CharacterAction.Talk;
            ReactCharacter(reaction, 1.35f, FaceExpression.Feliz);

            if (_exploredCardIdsInSession.Add(card.id))
            {
                _completedCardsInSession = Mathf.Min(ClampCardsPerSession(cardsPerSession), _completedCardsInSession + 1);
                _logger.RecordAttempt(
                    _activeProfile.id,
                    ActivityModuleId.TarjetasVivas,
                    card.category,
                    card.id,
                    _activeProfile.starLevel,
                    true);
                UpdateSessionProgressUI();

                if (IsSessionComplete(_completedCardsInSession, cardsPerSession))
                {
                    _exploreCompleteCoroutine = StartCoroutine(FinishExploreSessionAfterVoice());
                }
            }
        }

        private void StartNextPlayRound()
        {
            CancelPendingRoundAdvance();
            _roundResolved = false;

            if (nextRoundButton != null) nextRoundButton.gameObject.SetActive(false);

            List<WordCardSO> pool = _categoryCards.Count >= 2
                ? _categoryCards
                : GetAllCombinedCards();

            if (pool.Count == 0)
            {
                SetSpeech("Primero sincroniza las tarjetas desde el menú de Sprint 3.");
                if (promptText != null) promptText.text = "Aún no hay tarjetas cargadas.";
                if (promptImageFrame != null) promptImageFrame.SetActive(false);
                if (playOptionSlots != null)
                {
                    for (int i = 0; i < playOptionSlots.Length; i++)
                    {
                        if (playOptionSlots[i] != null) playOptionSlots[i].gameObject.SetActive(false);
                    }
                }
                return;
            }

            StarLevel level = _activeProfile.starLevel;
            if (level == StarLevel.ThreeStars)
            {
                _inverseRound = (_threeStarRoundCount % 2) == 1;
                _threeStarRoundCount++;
            }
            else
            {
                _inverseRound = false;
            }

            int choiceCount = Mathf.Min(GetChoiceCountForLevel(level, _inverseRound), playOptionSlots != null ? playOptionSlots.Length : 0);
            _targetCard = PickNextTarget(pool);
            _lastTargetId = _targetCard != null ? _targetCard.id : string.Empty;

            List<WordCardSO> choices = BuildChoices(_targetCard, pool, choiceCount);
            bool showImage = !_inverseRound;
            bool showWord = level == StarLevel.OneStar || _inverseRound;
            Color catColor = ActivityProfileHelper.GetCategoryColor(_activeCategory);

            if (promptImageFrame != null)
            {
                promptImageFrame.SetActive(_inverseRound && _targetCard != null && _targetCard.image != null);
            }
            if (promptCardImage != null && _inverseRound && _targetCard != null)
            {
                promptCardImage.sprite = _targetCard.image;
            }

            if (promptText != null)
            {
                promptText.text = _inverseRound
                    ? "¿Qué palabra corresponde a esta imagen?"
                    : "Escucha y toca la tarjeta correcta";
            }

            if (repeatAudioLabel != null)
            {
                repeatAudioLabel.text = _inverseRound ? "Escuchar apoyo" : "Escuchar otra vez";
            }

            if (playOptionsGrid != null)
            {
                playOptionsGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                playOptionsGrid.constraintCount = choiceCount <= 3 ? choiceCount : 2;
                playOptionsGrid.cellSize = choiceCount == 2
                    ? new Vector2(520f, 430f)
                    : (choiceCount == 3 ? new Vector2(390f, 390f) : new Vector2(460f, 290f));
            }

            if (playOptionSlots != null)
            {
                for (int i = 0; i < playOptionSlots.Length; i++)
                {
                    if (playOptionSlots[i] == null) continue;
                    if (i < choices.Count)
                    {
                        playOptionSlots[i].Bind(choices[i], showImage, showWord, catColor, HandlePlayOptionClicked);
                    }
                    else
                    {
                        playOptionSlots[i].Bind(null, false, false, catColor, null);
                    }
                }
            }

            SetSpeech(_inverseRound
                ? "Mira la imagen y elige su palabra."
                : "Escucha con calma y encuentra la palabra.");
            ReactCharacter(CharacterAction.Talk, 1.4f, FaceExpression.Neutral);

            if (_targetCard != null)
            {
                AudioManager.EnsureInstance().SpeakCard(_targetCard);
            }
        }

        private void HandlePlayOptionClicked(WordCardSO chosenCard, WordCardButtonView view)
        {
            if (_roundResolved || chosenCard == null || _targetCard == null) return;

            bool isCorrect = chosenCard.id == _targetCard.id;
            _logger.RecordAttempt(
                _activeProfile.id,
                ActivityModuleId.TarjetasVivas,
                _targetCard.category,
                _targetCard.id,
                _activeProfile.starLevel,
                isCorrect);

            if (isCorrect)
            {
                _roundResolved = true;
                _completedCardsInSession = Mathf.Min(ClampCardsPerSession(cardsPerSession), _completedCardsInSession + 1);
                UpdateSessionProgressUI();

                if (view != null) view.SetHighlighted(true, SuccessGreen, true);
                if (playOptionSlots != null)
                {
                    for (int i = 0; i < playOptionSlots.Length; i++)
                    {
                        if (playOptionSlots[i] != null) playOptionSlots[i].SetInteractable(false);
                    }
                }

                AudioManager.EnsureInstance().PlaySuccess();
                SetSpeech($"¡Muy bien! Encontraste {_targetCard.displayWord}.");
                ReactCharacter(CharacterAction.Celebrate, 1.5f, FaceExpression.Feliz);

                if (nextRoundButton != null)
                {
                    nextRoundButton.gameObject.SetActive(true);
                    var nextLbl = nextRoundButton.GetComponentInChildren<TextMeshProUGUI>();
                    if (nextLbl != null)
                    {
                        nextLbl.text = IsSessionComplete(_completedCardsInSession, cardsPerSession)
                            ? "Ver final"
                            : "Siguiente palabra >";
                    }
                }
                _advanceCoroutine = StartCoroutine(AdvanceRoundAfterDelay());
                return;
            }

            // Gentle error rule: no buzzer, no red X — softly dim option and encourage calmly.
            if (view != null) view.SetGentleDimmed(true);
            SetSpeech("Casi. Intenta con otra tarjeta, tú puedes.");
            ReactCharacter(CharacterAction.Encourage, 1.6f, FaceExpression.Animo);
        }

        private IEnumerator AdvanceRoundAfterDelay()
        {
            yield return new WaitForSeconds(NextRoundDelaySeconds);
            _advanceCoroutine = null;
            if (IsSessionComplete(_completedCardsInSession, cardsPerSession))
            {
                ShowSessionCompletion();
            }
            else if (_mode == CardsMode.Play)
            {
                StartNextPlayRound();
            }
        }

        private IEnumerator FinishExploreSessionAfterVoice()
        {
            yield return null;
            float waited = 0f;
            while (AudioManager.Instance != null && AudioManager.Instance.IsVoicePlaying && waited < 4f)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            yield return new WaitForSeconds(0.55f);
            _exploreCompleteCoroutine = null;
            ShowSessionCompletion();
        }

        private void ShowSessionCompletion()
        {
            if (_sessionCompleted) return;
            _sessionCompleted = true;
            CancelPendingRoundAdvance();

            if (explorePanelRoot != null) explorePanelRoot.SetActive(false);
            if (playPanelRoot != null) playPanelRoot.SetActive(false);
            if (nextRoundButton != null) nextRoundButton.gameObject.SetActive(false);
            if (completionPanelRoot != null) completionPanelRoot.SetActive(true);

            int limit = ClampCardsPerSession(cardsPerSession);
            if (completionSubtitleText != null)
            {
                completionSubtitleText.text = _mode == CardsMode.Explore
                    ? $"¡Exploraste {limit} tarjetas con mucha calma!"
                    : $"¡Completaste las {limit} tarjetas de esta partida!";
            }

            SetSpeech("¡Muy bien hecho! Terminaste esta ronda.");
            if (celebrationOverlay != null)
            {
                celebrationOverlay.Play(_activePreset, "¡Muy bien hecho!", characterPresenter);
            }
            else
            {
                AudioManager.EnsureInstance().PlaySuccess();
                ReactCharacter(CharacterAction.Celebrate, 2.2f, FaceExpression.Feliz);
            }
        }

        private void RestartSession()
        {
            CancelPendingRoundAdvance();
            _completedCardsInSession = 0;
            _exploredCardIdsInSession.Clear();
            _sessionCompleted = false;

            if (completionPanelRoot != null) completionPanelRoot.SetActive(false);
            if (celebrationOverlay != null) celebrationOverlay.Hide();

            UpdateSessionProgressUI();
            SetMode(_mode);
        }

        private void UpdateSessionProgressUI()
        {
            int limit = ClampCardsPerSession(cardsPerSession);
            if (roundProgressText != null)
            {
                roundProgressText.text = $"{_completedCardsInSession} / {limit}";
            }

            if (progressIndicators == null) return;
            for (int i = 0; i < progressIndicators.Length; i++)
            {
                Image img = progressIndicators[i];
                if (img == null) continue;
                img.gameObject.SetActive(i < limit);
                bool filled = i < _completedCardsInSession;
                if (filled && progressFilledSprite != null) img.sprite = progressFilledSprite;
                else if (!filled && progressEmptySprite != null) img.sprite = progressEmptySprite;
                img.color = filled ? RewardAmber : ProgressEmptyColor;
            }
        }

        private void CancelPendingRoundAdvance()
        {
            if (_advanceCoroutine != null)
            {
                StopCoroutine(_advanceCoroutine);
                _advanceCoroutine = null;
            }
            if (_exploreCompleteCoroutine != null)
            {
                StopCoroutine(_exploreCompleteCoroutine);
                _exploreCompleteCoroutine = null;
            }
        }

        private WordCardSO PickNextTarget(List<WordCardSO> pool)
        {
            if (pool.Count == 1) return pool[0];

            for (int attempt = 0; attempt < 8; attempt++)
            {
                WordCardSO candidate = pool[Random.Range(0, pool.Count)];
                if (candidate != null && candidate.id != _lastTargetId)
                {
                    return candidate;
                }
            }

            return pool[0];
        }

        private List<WordCardSO> BuildChoices(WordCardSO target, List<WordCardSO> primaryPool, int count)
        {
            var result = new List<WordCardSO>();
            var usedIds = new HashSet<string>();

            if (target != null)
            {
                result.Add(target);
                usedIds.Add(target.id);
            }

            AddDistractors(result, usedIds, primaryPool, count);
            if (result.Count < count)
            {
                AddDistractors(result, usedIds, GetAllCombinedCards(), count);
            }

            // Fisher-Yates shuffle.
            for (int i = result.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (result[i], result[j]) = (result[j], result[i]);
            }

            return result;
        }

        private static void AddDistractors(List<WordCardSO> result, HashSet<string> usedIds, List<WordCardSO> pool, int targetCount)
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

        private List<WordCardSO> GetAllCombinedCards()
        {
            List<WordCardSO> baseAll = cardCatalog != null ? cardCatalog.GetAllValid() : null;
            return MediaFileManager.MergeWithBaseCards(baseAll, _customCards, _replacedBaseCardIds);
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
