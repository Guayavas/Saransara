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
    public class StoriesActivityController : MonoBehaviour
    {
        public const float PostNarrationPauseSeconds = 0.6f;
        private const float MaxNarrationWaitSeconds = 25f;

        private static readonly Color CalmBlue = new Color(0.290f, 0.565f, 0.886f, 1f); // #4A90E2
        private static readonly Color SuccessGreen = new Color(0.361f, 0.769f, 0.537f, 1f); // #5CC489
        private static readonly Color RewardAmber = new Color(0.965f, 0.722f, 0.298f, 1f); // #F6B84C
        private static readonly Color SoftCoral = new Color(0.949f, 0.549f, 0.490f, 1f); // #F28C7D
        private static readonly Color CardSurface = new Color(0.984f, 0.976f, 0.957f, 1f);
        private static readonly Color DimmedSurface = new Color(0.86f, 0.84f, 0.80f, 1f);
        private static readonly Color ProgressEmptyColor = new Color(0.173f, 0.227f, 0.278f, 0.26f);

        [Header("Top Bar")]
        [SerializeField] private CooldownButton backButton;
        [SerializeField] private TextMeshProUGUI backButtonLabel;
        [SerializeField] private TextMeshProUGUI headerTitleText;
        [SerializeField] private StarIndicatorView starIndicator;
        [SerializeField] private GameObject progressBarRoot;
        [SerializeField] private Image[] progressIndicators;
        [SerializeField] private Sprite progressFilledSprite;
        [SerializeField] private Sprite progressEmptySprite;

        [Header("2.5D Layered Stage")]
        [SerializeField] private AmbientSceneryController ambientScenery;
        [SerializeField] private SpriteRenderer skyLayer;
        [SerializeField] private SpriteRenderer midLayer;
        [SerializeField] private SpriteRenderer groundLayer;
        [SerializeField] private CharacterPresenter primaryActor;
        [SerializeField] private CharacterPresenter secondaryActor;
        [SerializeField] private CharacterDefinitionSO[] availableCharacters;
        [SerializeField] private StoryStagePropContainer propContainer;
        [SerializeField] private ParticleSystem celebrationParticles;

        [Header("Story Selection Screen")]
        [SerializeField] private GameObject storySelectPanelRoot;
        [SerializeField] private CooldownButton[] storySelectButtons;
        [SerializeField] private Image[] storyCoverImages;
        [SerializeField] private TextMeshProUGUI[] storyTitleLabels;
        [SerializeField] private TextMeshProUGUI[] storySubtitleLabels;

        [Header("Story Player Screen")]
        [SerializeField] private GameObject storyPlayerPanelRoot;
        [SerializeField] private TextMeshProUGUI subtitleText;
        [SerializeField] private CooldownButton repeatNarrationButton;
        [SerializeField] private TextMeshProUGUI challengePromptText;

        [Header("★ Hotspot Panel")]
        [SerializeField] private GameObject oneStarPanelRoot;
        [SerializeField] private CooldownButton oneStarStageHotspotButton;
        [SerializeField] private CooldownButton oneStarPillButton;
        [SerializeField] private Image oneStarPillIcon;
        [SerializeField] private TextMeshProUGUI oneStarPillLabel;

        [Header("★★ Choice Panel (3 options)")]
        [SerializeField] private GameObject twoStarPanelRoot;
        [SerializeField] private CooldownButton[] twoStarOptionButtons;
        [SerializeField] private Image[] twoStarOptionIcons;
        [SerializeField] private TextMeshProUGUI[] twoStarOptionLabels;
        [SerializeField] private CanvasGroup[] twoStarOptionGroups;

        [Header("★★★ Sequence / Phrase Panel (2 slots + Drag/Tap)")]
        [SerializeField] private GameObject threeStarPanelRoot;
        [SerializeField] private ActionSlot[] sequenceSlots;
        [SerializeField] private DragOrTapTile[] sequenceTrayTiles;

        [Header("Warm Completion Screen")]
        [SerializeField] private GameObject completionPanelRoot;
        [SerializeField] private LevelCelebrationOverlay celebrationOverlay;
        [SerializeField] private TextMeshProUGUI completionSubtitleText;
        [SerializeField] private CooldownButton backToStoriesButton;
        [SerializeField] private CooldownButton returnHubButton;

        [Header("Data")]
        [SerializeField] private StoryDataSO[] availableStories;
        [SerializeField] private SensoryPresetsSO fallbackSensoryPresets;

        private readonly StoryChoiceOption[] _placedSeqOptions = new StoryChoiceOption[2];
        private LocalStorageService _storage;
        private ActivitySessionLogger _logger;
        private ChildProfileData _activeProfile;
        private SensoryPreset _activePreset;
        private StoryDataSO _activeStory;
        private int _stepIndex;
        private bool _stepResolved;
        private DragOrTapTile _selectedSeqTile;
        private Coroutine _advanceCoroutine;
        private Coroutine _resetSeqCoroutine;
        private bool _allowMotion = true;

        public static bool ValidateSequence(string firstId, string secondId, string expectedFirstId, string expectedSecondId)
        {
            return !string.IsNullOrEmpty(firstId)
                && !string.IsNullOrEmpty(secondId)
                && firstId == expectedFirstId
                && secondId == expectedSecondId;
        }

        private void Start()
        {
            _storage = ActivityProfileHelper.ResolveStorage();
            _logger = new ActivitySessionLogger(_storage);
            _activeProfile = ActivityProfileHelper.ResolveActiveProfile(_storage);
            _activePreset = ActivityProfileHelper.ResolveSensoryPreset(_activeProfile.sensoryMode, fallbackSensoryPresets);
            _allowMotion = _activePreset.mode != SensoryMode.CalmaTotal;

            AudioManager.EnsureInstance().ApplySensoryPreset(_activePreset);

            if (ambientScenery != null) ambientScenery.ApplySensoryPreset(_activePreset);
            if (primaryActor != null) primaryActor.ApplySensoryPreset(_activePreset);
            if (secondaryActor != null) secondaryActor.ApplySensoryPreset(_activePreset);

            if (sequenceSlots != null)
            {
                for (int i = 0; i < sequenceSlots.Length; i++)
                {
                    if (sequenceSlots[i] != null) sequenceSlots[i].SetAllowMotion(_allowMotion);
                }
            }
            if (sequenceTrayTiles != null)
            {
                for (int i = 0; i < sequenceTrayTiles.Length; i++)
                {
                    if (sequenceTrayTiles[i] != null) sequenceTrayTiles[i].SetAllowMotion(_allowMotion);
                }
            }

            if (starIndicator != null) starIndicator.SetLevel(_activeProfile.starLevel);

            BindStaticControls();
            PopulateStorySelector();
            ShowStorySelect();
        }

        private void OnDisable()
        {
            CancelPendingAdvance();
        }

        private void BindStaticControls()
        {
            if (backButton != null)
            {
                backButton.onClick.RemoveAllListeners();
                backButton.onClick.AddListener(HandleBackButton);
            }

            if (repeatNarrationButton != null)
            {
                repeatNarrationButton.onClick.RemoveAllListeners();
                repeatNarrationButton.onClick.AddListener(() =>
                {
                    if (_stepResolved) return;
                    StoryStepData step = GetCurrentStep();
                    if (step == null) return;
                    AudioManager.EnsureInstance().PlayTap();
                    AudioManager.EnsureInstance().SpeakText(step.narrationText, step.narrationAudio);
                    primaryActor?.PlayAction(CharacterAction.Talk, 1.4f, step.primaryExpression);
                });
            }

            if (oneStarStageHotspotButton != null)
            {
                oneStarStageHotspotButton.onClick.RemoveAllListeners();
                oneStarStageHotspotButton.onClick.AddListener(HandleOneStarHotspotTapped);
            }

            if (oneStarPillButton != null)
            {
                oneStarPillButton.onClick.RemoveAllListeners();
                oneStarPillButton.onClick.AddListener(HandleOneStarHotspotTapped);
            }

            if (backToStoriesButton != null)
            {
                backToStoriesButton.onClick.RemoveAllListeners();
                backToStoriesButton.onClick.AddListener(() =>
                {
                    AudioManager.Instance?.StopVoice();
                    ShowStorySelect();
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

        private void HandleBackButton()
        {
            AudioManager.Instance?.StopVoice();
            if (storyPlayerPanelRoot != null && storyPlayerPanelRoot.activeSelf)
            {
                ShowStorySelect();
                return;
            }
            if (completionPanelRoot != null && completionPanelRoot.activeSelf)
            {
                ShowStorySelect();
                return;
            }
            SceneRouter.GoToKidHub();
        }

        private void PopulateStorySelector()
        {
            if (storySelectButtons == null) return;

            for (int i = 0; i < storySelectButtons.Length; i++)
            {
                CooldownButton btn = storySelectButtons[i];
                if (btn == null) continue;

                StoryDataSO story = (availableStories != null && i < availableStories.Length) ? availableStories[i] : null;
                btn.gameObject.SetActive(story != null);
                if (story == null) continue;

                if (storyCoverImages != null && i < storyCoverImages.Length && storyCoverImages[i] != null)
                {
                    storyCoverImages[i].sprite = story.coverSprite;
                    storyCoverImages[i].enabled = story.coverSprite != null;
                }
                if (storyTitleLabels != null && i < storyTitleLabels.Length && storyTitleLabels[i] != null)
                {
                    storyTitleLabels[i].text = story.title;
                }
                if (storySubtitleLabels != null && i < storySubtitleLabels.Length && storySubtitleLabels[i] != null)
                {
                    storySubtitleLabels[i].text = story.subtitle;
                }
                if (btn.targetGraphic != null)
                {
                    btn.targetGraphic.color = Color.Lerp(CardSurface, story.themeColor, 0.16f);
                }

                StoryDataSO captured = story;
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => StartStory(captured));
            }
        }

        private void ShowStorySelect()
        {
            CancelPendingAdvance();
            _activeStory = null;

            if (storySelectPanelRoot != null) storySelectPanelRoot.SetActive(true);
            if (storyPlayerPanelRoot != null) storyPlayerPanelRoot.SetActive(false);
            if (completionPanelRoot != null) completionPanelRoot.SetActive(false);
            if (celebrationOverlay != null) celebrationOverlay.Hide();
            if (progressBarRoot != null) progressBarRoot.SetActive(false);
            if (propContainer != null)
            {
                propContainer.SetHighlighted(false, _allowMotion);
                propContainer.gameObject.SetActive(false);
            }

            if (backButtonLabel != null) backButtonLabel.text = "< Hub";
            if (headerTitleText != null) headerTitleText.text = "Cuentos Cotidianos";

            // Warm idle cast preview behind the selection panel.
            ApplyActor(primaryActor, _activeProfile.selectedCharacterId, CharacterAction.Idle, FaceExpression.Feliz);
            ApplyActor(secondaryActor, _activeProfile.selectedCharacterId == "perrito" ? "nina" : "perrito", CharacterAction.Idle, FaceExpression.Feliz);
        }

        private void StartStory(StoryDataSO story)
        {
            if (story == null || story.steps == null || story.steps.Count == 0) return;

            AudioManager.EnsureInstance().PlayTap();
            _activeStory = story;
            _stepIndex = 0;

            if (storySelectPanelRoot != null) storySelectPanelRoot.SetActive(false);
            if (completionPanelRoot != null) completionPanelRoot.SetActive(false);
            if (celebrationOverlay != null) celebrationOverlay.Hide();
            if (storyPlayerPanelRoot != null) storyPlayerPanelRoot.SetActive(true);
            if (progressBarRoot != null) progressBarRoot.SetActive(true);
            if (propContainer != null) propContainer.gameObject.SetActive(true);

            if (backButtonLabel != null) backButtonLabel.text = "< Cuentos";
            if (headerTitleText != null) headerTitleText.text = story.title;

            ApplyStagePalette(story);
            LoadCurrentStep();
        }

        private void ApplyStagePalette(StoryDataSO story)
        {
            bool soften = _activePreset.useSoftPalette;
            Color cream = new Color(0.969f, 0.957f, 0.925f, 1f);
            if (skyLayer != null) skyLayer.color = soften ? Color.Lerp(story.skyTint, cream, 0.25f) : story.skyTint;
            if (midLayer != null) midLayer.color = soften ? Color.Lerp(story.midTint, cream, 0.25f) : story.midTint;
            if (groundLayer != null) groundLayer.color = soften ? Color.Lerp(story.groundTint, cream, 0.25f) : story.groundTint;
        }

        private void LoadCurrentStep()
        {
            CancelPendingAdvance();
            _stepResolved = false;
            _selectedSeqTile = null;
            _placedSeqOptions[0] = null;
            _placedSeqOptions[1] = null;

            StoryStepData step = GetCurrentStep();
            if (step == null)
            {
                ShowStoryCompletion();
                return;
            }

            UpdateProgressIndicators();

            ApplyActor(primaryActor, step.primaryCharacterId, step.primaryAction, step.primaryExpression);
            ApplyActor(secondaryActor, step.secondaryCharacterId, step.secondaryAction, step.secondaryExpression);

            if (propContainer != null)
            {
                propContainer.BindStepProp(step.optionalPropPrefab, step.propSprite, _activeStory.themeColor);
                propContainer.SetHighlighted(false, _allowMotion, RewardAmber);
            }

            if (subtitleText != null) subtitleText.text = step.narrationText;

            AudioManager.EnsureInstance().SpeakText(step.narrationText, step.narrationAudio);

            if (oneStarPanelRoot != null) oneStarPanelRoot.SetActive(false);
            if (twoStarPanelRoot != null) twoStarPanelRoot.SetActive(false);
            if (threeStarPanelRoot != null) threeStarPanelRoot.SetActive(false);

            switch (_activeProfile.starLevel)
            {
                case StarLevel.TwoStars:
                    SetupTwoStarChallenge(step);
                    break;
                case StarLevel.ThreeStars:
                    SetupThreeStarChallenge(step);
                    break;
                default:
                    SetupOneStarChallenge(step);
                    break;
            }
        }

        private void SetupOneStarChallenge(StoryStepData step)
        {
            if (oneStarPanelRoot != null) oneStarPanelRoot.SetActive(true);
            if (challengePromptText != null) challengePromptText.text = step.oneStarPrompt;
            if (oneStarPillLabel != null) oneStarPillLabel.text = string.IsNullOrWhiteSpace(step.oneStarPrompt) ? "Continuar" : step.oneStarPrompt;
            if (oneStarPillIcon != null)
            {
                Sprite icon = step.oneStarIcon != null ? step.oneStarIcon : step.propSprite;
                oneStarPillIcon.sprite = icon;
                oneStarPillIcon.enabled = icon != null;
            }

            PositionHotspotOverTarget(step.oneStarTarget);
            if (propContainer != null && step.oneStarTarget == StoryHotspotTarget.Prop)
            {
                propContainer.SetHighlighted(true, _allowMotion, RewardAmber);
            }
        }

        private void PositionHotspotOverTarget(StoryHotspotTarget target)
        {
            if (oneStarStageHotspotButton == null) return;
            RectTransform rt = oneStarStageHotspotButton.GetComponent<RectTransform>();
            if (rt == null) return;

            Vector2 anchor = target switch
            {
                StoryHotspotTarget.PrimaryCharacter => new Vector2(0.24f, 0.56f),
                StoryHotspotTarget.SecondaryCharacter => new Vector2(0.76f, 0.56f),
                _ => new Vector2(0.50f, 0.56f)
            };
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.anchoredPosition = Vector2.zero;
        }

        private void HandleOneStarHotspotTapped()
        {
            if (_stepResolved) return;
            StoryStepData step = GetCurrentStep();
            if (step == null) return;

            CompleteCurrentStep(step.stepId, step.GetPositiveFeedback("¡Muy bien!"), true);
        }

        private void SetupTwoStarChallenge(StoryStepData step)
        {
            if (twoStarPanelRoot != null) twoStarPanelRoot.SetActive(true);
            if (challengePromptText != null) challengePromptText.text = step.twoStarPrompt;

            if (twoStarOptionButtons == null) return;
            for (int i = 0; i < twoStarOptionButtons.Length; i++)
            {
                CooldownButton btn = twoStarOptionButtons[i];
                if (btn == null) continue;

                StoryChoiceOption opt = (step.twoStarOptions != null && i < step.twoStarOptions.Count) ? step.twoStarOptions[i] : null;
                btn.gameObject.SetActive(opt != null);
                if (opt == null) continue;

                btn.interactable = true;
                if (btn.targetGraphic != null) btn.targetGraphic.color = CardSurface;
                if (twoStarOptionGroups != null && i < twoStarOptionGroups.Length && twoStarOptionGroups[i] != null)
                {
                    twoStarOptionGroups[i].alpha = 1f;
                }
                if (twoStarOptionIcons != null && i < twoStarOptionIcons.Length && twoStarOptionIcons[i] != null)
                {
                    twoStarOptionIcons[i].sprite = opt.icon;
                    twoStarOptionIcons[i].enabled = opt.icon != null;
                }
                if (twoStarOptionLabels != null && i < twoStarOptionLabels.Length && twoStarOptionLabels[i] != null)
                {
                    twoStarOptionLabels[i].text = opt.displayWord;
                }

                int capturedIdx = i;
                StoryChoiceOption capturedOpt = opt;
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => HandleTwoStarOptionClicked(capturedIdx, capturedOpt));
            }
        }

        private void HandleTwoStarOptionClicked(int index, StoryChoiceOption option)
        {
            if (_stepResolved || option == null) return;
            StoryStepData step = GetCurrentStep();
            if (step == null) return;

            if (option.isCorrect)
            {
                if (twoStarOptionButtons != null && index < twoStarOptionButtons.Length && twoStarOptionButtons[index] != null)
                {
                    if (twoStarOptionButtons[index].targetGraphic != null)
                    {
                        twoStarOptionButtons[index].targetGraphic.color = Color.Lerp(CardSurface, SuccessGreen, 0.25f);
                    }
                    for (int i = 0; i < twoStarOptionButtons.Length; i++)
                    {
                        if (twoStarOptionButtons[i] != null) twoStarOptionButtons[i].interactable = false;
                    }
                }
                string praise = string.IsNullOrWhiteSpace(option.gentleFeedback)
                    ? step.GetPositiveFeedback("¡Muy bien!")
                    : option.gentleFeedback;
                CompleteCurrentStep(step.stepId, praise, true);
                return;
            }

            // Gentle error rule: dim softly + Encourage, never buzzer or red X.
            _logger.RecordAttempt(
                _activeProfile.id,
                ActivityModuleId.Cuentos,
                step.logCategory,
                step.stepId,
                _activeProfile.starLevel,
                false);

            if (twoStarOptionButtons != null && index < twoStarOptionButtons.Length && twoStarOptionButtons[index] != null)
            {
                twoStarOptionButtons[index].interactable = false;
                if (twoStarOptionButtons[index].targetGraphic != null)
                {
                    twoStarOptionButtons[index].targetGraphic.color = DimmedSurface;
                }
            }
            if (twoStarOptionGroups != null && index < twoStarOptionGroups.Length && twoStarOptionGroups[index] != null)
            {
                twoStarOptionGroups[index].alpha = 0.42f;
            }

            string feedback = string.IsNullOrWhiteSpace(option.gentleFeedback)
                ? "Casi. Intentemos con otra opción."
                : option.gentleFeedback;
            if (subtitleText != null) subtitleText.text = feedback;
            AudioManager.EnsureInstance().SpeakText(feedback, null);
            primaryActor?.PlayAction(CharacterAction.Encourage, 1.5f, FaceExpression.Animo);
        }

        private void SetupThreeStarChallenge(StoryStepData step)
        {
            if (threeStarPanelRoot != null) threeStarPanelRoot.SetActive(true);
            if (challengePromptText != null) challengePromptText.text = step.threeStarPrompt;

            string[] headers = { string.IsNullOrWhiteSpace(step.firstSlotLabel) ? "1º" : step.firstSlotLabel,
                                 string.IsNullOrWhiteSpace(step.secondSlotLabel) ? "2º" : step.secondSlotLabel };
            Color[] colors = { CalmBlue, SuccessGreen };

            if (sequenceSlots != null)
            {
                for (int i = 0; i < sequenceSlots.Length && i < 2; i++)
                {
                    if (sequenceSlots[i] == null) continue;
                    sequenceSlots[i].gameObject.SetActive(true);
                    sequenceSlots[i].SetLocked(false);
                    sequenceSlots[i].Configure(i, headers[i], colors[i], HandleSequenceSlotClicked, -1);
                }
            }

            if (sequenceTrayTiles != null)
            {
                for (int i = 0; i < sequenceTrayTiles.Length; i++)
                {
                    DragOrTapTile tile = sequenceTrayTiles[i];
                    if (tile == null) continue;

                    StoryChoiceOption opt = (step.threeStarOptions != null && i < step.threeStarOptions.Count) ? step.threeStarOptions[i] : null;
                    if (opt == null)
                    {
                        tile.Bind(default, sequenceSlots, null, null);
                        continue;
                    }

                    var visual = new ActionTileVisual
                    {
                        id = opt.id,
                        displayWord = opt.displayWord,
                        spokenWord = opt.displayWord,
                        sprite = opt.icon,
                        accentColor = SoftCoral,
                        slotRoleIndex = -1
                    };
                    tile.Bind(visual, sequenceSlots, HandleSeqTileTapped, HandleSeqTileDropped);
                }
            }
        }

        private void HandleSeqTileTapped(DragOrTapTile tile)
        {
            if (_stepResolved || tile == null) return;
            AudioManager audio = AudioManager.EnsureInstance();
            audio.PlayTap();

            if (_selectedSeqTile == tile)
            {
                int freeIdx = _placedSeqOptions[0] == null ? 0 : (_placedSeqOptions[1] == null ? 1 : -1);
                if (freeIdx >= 0) PlaceSeqTile(tile.Data, freeIdx);
                return;
            }

            if (_selectedSeqTile != null) _selectedSeqTile.SetSelected(false);
            _selectedSeqTile = tile;
            _selectedSeqTile.SetSelected(true);
            audio.SpeakText(tile.Data.displayWord, null);
        }

        private void HandleSeqTileDropped(DragOrTapTile tile, ActionSlot slot)
        {
            if (_stepResolved || tile == null || slot == null) return;
            AudioManager.EnsureInstance().PlayTap();
            PlaceSeqTile(tile.Data, slot.SlotIndex);
        }

        private void HandleSequenceSlotClicked(ActionSlot slot)
        {
            if (_stepResolved || slot == null) return;

            if (_selectedSeqTile != null)
            {
                AudioManager.EnsureInstance().PlayTap();
                PlaceSeqTile(_selectedSeqTile.Data, slot.SlotIndex);
                return;
            }

            if (slot.IsFilled)
            {
                AudioManager.EnsureInstance().PlayTap();
                _placedSeqOptions[slot.SlotIndex] = null;
                slot.ClearTile();
                RefreshSeqTrayAvailability();
            }
        }

        private void PlaceSeqTile(ActionTileVisual visual, int slotIndex)
        {
            StoryStepData step = GetCurrentStep();
            if (step == null || slotIndex < 0 || slotIndex > 1) return;

            StoryChoiceOption option = FindThreeStarOption(step, visual.id);
            if (option == null) return;

            _placedSeqOptions[slotIndex] = option;
            if (sequenceSlots != null && slotIndex < sequenceSlots.Length && sequenceSlots[slotIndex] != null)
            {
                sequenceSlots[slotIndex].SetTile(visual, true);
            }
            if (_selectedSeqTile != null)
            {
                _selectedSeqTile.SetSelected(false);
                _selectedSeqTile = null;
            }

            RefreshSeqTrayAvailability();

            if (_placedSeqOptions[0] != null && _placedSeqOptions[1] != null)
            {
                bool ok = ValidateSequence(
                    _placedSeqOptions[0].id,
                    _placedSeqOptions[1].id,
                    step.expectedFirstId,
                    step.expectedSecondId);

                if (ok)
                {
                    if (sequenceSlots != null)
                    {
                        for (int i = 0; i < sequenceSlots.Length; i++)
                        {
                            if (sequenceSlots[i] != null) sequenceSlots[i].SetLocked(true);
                        }
                    }
                    CompleteCurrentStep(step.stepId, step.GetPositiveFeedback("¡Excelente orden!"), true);
                }
                else
                {
                    _logger.RecordAttempt(
                        _activeProfile.id,
                        ActivityModuleId.Cuentos,
                        step.logCategory,
                        step.stepId,
                        _activeProfile.starLevel,
                        false);

                    string gentle = "Probemos en otro orden. Tú puedes.";
                    if (subtitleText != null) subtitleText.text = gentle;
                    AudioManager.EnsureInstance().SpeakText(gentle, null);
                    primaryActor?.PlayAction(CharacterAction.Encourage, 1.5f, FaceExpression.Animo);

                    if (_resetSeqCoroutine != null) StopCoroutine(_resetSeqCoroutine);
                    _resetSeqCoroutine = StartCoroutine(ResetWrongSequenceAfterDelay());
                }
            }
        }

        private IEnumerator ResetWrongSequenceAfterDelay()
        {
            yield return new WaitForSeconds(0.9f);
            _resetSeqCoroutine = null;
            if (_stepResolved) yield break;

            _placedSeqOptions[0] = null;
            _placedSeqOptions[1] = null;
            if (sequenceSlots != null)
            {
                for (int i = 0; i < sequenceSlots.Length && i < 2; i++)
                {
                    if (sequenceSlots[i] != null) sequenceSlots[i].ClearTile();
                }
            }
            RefreshSeqTrayAvailability();
        }

        private void RefreshSeqTrayAvailability()
        {
            if (sequenceTrayTiles == null) return;
            string id0 = _placedSeqOptions[0]?.id;
            string id1 = _placedSeqOptions[1]?.id;
            for (int i = 0; i < sequenceTrayTiles.Length; i++)
            {
                DragOrTapTile tile = sequenceTrayTiles[i];
                if (tile == null || !tile.gameObject.activeSelf) continue;
                bool alreadyPlaced = tile.Data.id == id0 || tile.Data.id == id1;
                tile.SetGentleDimmed(alreadyPlaced);
            }
        }

        private void CompleteCurrentStep(string stepId, string praise, bool celebrate)
        {
            _stepResolved = true;
            StoryStepData step = GetCurrentStep();
            _logger.RecordAttempt(
                _activeProfile.id,
                ActivityModuleId.Cuentos,
                step != null ? step.logCategory : WordCategory.Emociones,
                stepId,
                _activeProfile.starLevel,
                true);

            if (propContainer != null)
            {
                propContainer.SetHighlighted(false, _allowMotion);
            }

            if (celebrate)
            {
                AudioManager.EnsureInstance().PlaySuccess();
                if (!string.IsNullOrWhiteSpace(praise))
                {
                    if (subtitleText != null) subtitleText.text = praise;
                    AudioManager.EnsureInstance().SpeakText(praise, null);
                }
                primaryActor?.PlayAction(CharacterAction.Celebrate, 1.3f, FaceExpression.Feliz);
                secondaryActor?.PlayAction(CharacterAction.Celebrate, 1.3f, FaceExpression.Feliz);
                if (_activePreset.enableParticles && celebrationParticles != null)
                {
                    celebrationParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    celebrationParticles.Play();
                }
            }

            _advanceCoroutine = StartCoroutine(AdvanceStepAfterNarration());
        }

        private IEnumerator AdvanceStepAfterNarration()
        {
            // Allow AudioSource / NativeTTSBridge one frame to register active playback.
            yield return null;

            float waited = 0f;
            while (AudioManager.Instance != null && AudioManager.Instance.IsVoicePlaying && waited < MaxNarrationWaitSeconds)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }

            yield return new WaitForSeconds(PostNarrationPauseSeconds);
            _advanceCoroutine = null;
            _stepIndex++;
            if (_activeStory != null && _stepIndex < _activeStory.steps.Count)
            {
                LoadCurrentStep();
            }
            else
            {
                ShowStoryCompletion();
            }
        }

        private void ShowStoryCompletion()
        {
            CancelPendingAdvance();
            if (storyPlayerPanelRoot != null) storyPlayerPanelRoot.SetActive(false);
            if (completionPanelRoot != null) completionPanelRoot.SetActive(true);
            if (propContainer != null) propContainer.gameObject.SetActive(false);
            if (progressBarRoot != null) progressBarRoot.SetActive(false);

            if (completionSubtitleText != null)
            {
                completionSubtitleText.text = _activeStory != null
                    ? $"Terminaste \"{_activeStory.title}\"."
                    : "¡Gracias por leer juntos!";
            }

            AudioManager.EnsureInstance().SpeakText("Fin del cuento. Qué bien lo pasamos juntos.", null);
            if (celebrationOverlay != null)
            {
                celebrationOverlay.Play(_activePreset, "¡Fin del cuento!", primaryActor, secondaryActor);
            }
            else
            {
                AudioManager.EnsureInstance().PlaySuccess();
                primaryActor?.PlayAction(CharacterAction.Celebrate, 2.2f, FaceExpression.Feliz);
                secondaryActor?.PlayAction(CharacterAction.Celebrate, 2.2f, FaceExpression.Feliz);
            }
        }

        private void ApplyActor(CharacterPresenter presenter, string characterId, CharacterAction action, FaceExpression expression)
        {
            if (presenter == null) return;
            CharacterDefinitionSO def = ActivityProfileHelper.ResolveCharacter(availableCharacters, characterId);
            if (def != null && presenter.CurrentCharacter != def)
            {
                presenter.SetCharacter(def, expression);
            }
            presenter.PlayAction(action, 0f, expression);
        }

        private StoryStepData GetCurrentStep()
        {
            if (_activeStory == null || _activeStory.steps == null || _stepIndex < 0 || _stepIndex >= _activeStory.steps.Count)
            {
                return null;
            }
            return _activeStory.steps[_stepIndex];
        }

        private static StoryChoiceOption FindThreeStarOption(StoryStepData step, string id)
        {
            if (step?.threeStarOptions == null || string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < step.threeStarOptions.Count; i++)
            {
                if (step.threeStarOptions[i] != null && step.threeStarOptions[i].id == id)
                {
                    return step.threeStarOptions[i];
                }
            }
            return null;
        }

        private void UpdateProgressIndicators()
        {
            if (progressIndicators == null || _activeStory == null) return;
            int total = _activeStory.steps.Count;
            for (int i = 0; i < progressIndicators.Length; i++)
            {
                Image img = progressIndicators[i];
                if (img == null) continue;
                img.gameObject.SetActive(i < total);
                bool filled = i <= _stepIndex;
                if (filled && progressFilledSprite != null) img.sprite = progressFilledSprite;
                else if (!filled && progressEmptySprite != null) img.sprite = progressEmptySprite;
                img.color = filled ? RewardAmber : ProgressEmptyColor;
            }
        }

        private void CancelPendingAdvance()
        {
            if (_advanceCoroutine != null)
            {
                StopCoroutine(_advanceCoroutine);
                _advanceCoroutine = null;
            }
            if (_resetSeqCoroutine != null)
            {
                StopCoroutine(_resetSeqCoroutine);
                _resetSeqCoroutine = null;
            }
        }
    }
}
