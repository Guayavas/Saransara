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
    public class BuildActionActivityController : MonoBehaviour
    {
        public const int PhrasesPerRound = 5;
        private const float AutoActDelaySeconds = 0.35f;

        private static readonly Color CalmBlue = new Color(0.290f, 0.565f, 0.886f, 1f); // #4A90E2
        private static readonly Color SuccessGreen = new Color(0.361f, 0.769f, 0.537f, 1f); // #5CC489
        private static readonly Color RewardAmber = new Color(0.965f, 0.722f, 0.298f, 1f); // #F6B84C
        private static readonly Color SoftCoral = new Color(0.949f, 0.549f, 0.490f, 1f); // #F28C7D
        private static readonly Color ProgressEmptyColor = new Color(0.173f, 0.227f, 0.278f, 0.26f);

        [Header("Top Bar")]
        [SerializeField] private CooldownButton backButton;
        [SerializeField] private StarIndicatorView starIndicator;
        [SerializeField] private TextMeshProUGUI levelLabel;
        [SerializeField] private Image[] progressIndicators;
        [SerializeField] private Sprite progressFilledSprite;
        [SerializeField] private Sprite progressEmptySprite;

        [Header("2.5D Theater Stage")]
        [SerializeField] private AmbientSceneryController ambientScenery;
        [SerializeField] private CharacterPresenter characterPresenter;
        [SerializeField] private CharacterDefinitionSO[] availableCharacters;
        [SerializeField] private ParticleSystem celebrationParticles;
        [SerializeField] private TextMeshProUGUI speechBubbleText;
        [SerializeField] private GameObject propBadgeRoot;
        [SerializeField] private Image propBadgeImage;
        [SerializeField] private GameObject extraBadgeRoot;
        [SerializeField] private Image extraBadgeImage;

        [Header("Sentence Slots & Tile Tray")]
        [SerializeField] private ActionSlot[] slots;
        [SerializeField] private TextMeshProUGUI trayPromptLabel;
        [SerializeField] private DragOrTapTile[] trayTiles;
        [SerializeField] private GameObject interactionRoot;

        [Header("Action Controls")]
        [SerializeField] private CooldownButton actButton;
        [SerializeField] private CooldownButton repeatSentenceButton;
        [SerializeField] private CooldownButton newPhraseButton;
        [SerializeField] private TextMeshProUGUI newPhraseButtonLabel;

        [Header("Warm Round Completion (no score/error counters)")]
        [SerializeField] private GameObject completionPanelRoot;
        [SerializeField] private LevelCelebrationOverlay celebrationOverlay;
        [SerializeField] private CooldownButton playAgainButton;
        [SerializeField] private CooldownButton returnHubButton;

        [Header("Data")]
        [SerializeField] private BuildActionCatalogSO actionCatalog;
        [SerializeField] private SensoryPresetsSO fallbackSensoryPresets;

        private readonly BuildActionTileEntry[] _placedEntries = new BuildActionTileEntry[4];
        private readonly List<BuildActionTileEntry> _currentTrayEntries = new List<BuildActionTileEntry>();
        private LocalStorageService _storage;
        private ActivitySessionLogger _logger;
        private ChildProfileData _activeProfile;
        private SensoryPreset _activePreset;
        private int _activeSlotCount = 2;
        private int _focusedSlotIndex;
        private int _phrasesCompleted;
        private string _lastLoggedPhraseKey = string.Empty;
        private string _lastSentence = string.Empty;
        private DragOrTapTile _selectedTile;
        private Coroutine _autoActCoroutine;

        public static int GetSlotCountForLevel(StarLevel level) => level switch
        {
            StarLevel.TwoStars => 3,
            StarLevel.ThreeStars => 4,
            _ => 2
        };

        public static int GetTrayOptionCountForLevel(StarLevel level) => level switch
        {
            StarLevel.TwoStars => 4,
            StarLevel.ThreeStars => 4,
            _ => 3
        };

        public static bool IsFunnyCombination(BuildActionTileEntry action, BuildActionTileEntry obj)
        {
            if (action == null || obj == null) return false;
            if (action.sensibleObjectIds == null || action.sensibleObjectIds.Length == 0) return false;
            return !action.IsSensibleObject(obj.id);
        }

        public static string ComposeSentence(
            BuildActionTileEntry who,
            BuildActionTileEntry action,
            BuildActionTileEntry obj,
            BuildActionTileEntry extra,
            out bool isFunny)
        {
            isFunny = IsFunnyCombination(action, obj);
            bool feminine = who != null && who.isFeminineSubject;
            string w = who != null ? who.GetSpokenPhrase() : "El personaje";
            string verb = action != null ? action.GetCleanVerbPhrase() : "juega";

            string sentence;
            if (obj != null)
            {
                string connector = action != null ? action.GetEffectiveObjectConnector() : string.Empty;
                string objPhrase = obj.GetSpokenPhrase(feminine);
                sentence = string.IsNullOrEmpty(connector)
                    ? $"{w} {verb} {objPhrase}"
                    : $"{w} {verb} {connector} {objPhrase}";
            }
            else
            {
                sentence = $"{w} {verb}";
            }

            if (extra != null)
            {
                sentence = $"{sentence} {extra.GetSpokenPhrase(feminine)}";
            }

            sentence = sentence.Trim();
            if (!sentence.EndsWith("."))
            {
                sentence += ".";
            }
            return sentence;
        }

        public static List<BuildActionTileEntry> FilterCompatibleEntries(
            BuildActionCatalogSO catalog,
            BuildActionSlotRole role,
            BuildActionTileEntry chosenAction)
        {
            var result = new List<BuildActionTileEntry>();
            if (catalog == null) return result;

            List<BuildActionTileEntry> pool = catalog.GetByRole(role);
            if (role == BuildActionSlotRole.Object && chosenAction != null)
            {
                for (int i = 0; i < pool.Count; i++)
                {
                    if (chosenAction.IsCompatibleObject(pool[i].id))
                    {
                        result.Add(pool[i]);
                    }
                }
                if (result.Count > 0) return result;
            }
            else if (role == BuildActionSlotRole.PlaceOrEmotion)
            {
                for (int i = 0; i < pool.Count; i++)
                {
                    bool valid = chosenAction != null
                        ? chosenAction.IsCompatibleExtra(pool[i].id)
                        : !BuildActionTileEntry.IsNegativeExtraId(pool[i].id);
                    if (valid)
                    {
                        result.Add(pool[i]);
                    }
                }
                if (result.Count > 0) return result;

                for (int i = 0; i < pool.Count; i++)
                {
                    if (!BuildActionTileEntry.IsNegativeExtraId(pool[i].id))
                    {
                        result.Add(pool[i]);
                    }
                }
                if (result.Count > 0) return result;
            }

            return pool;
        }

        private void Start()
        {
            _storage = ActivityProfileHelper.ResolveStorage();
            _logger = new ActivitySessionLogger(_storage);
            _activeProfile = ActivityProfileHelper.ResolveActiveProfile(_storage);
            _activePreset = ActivityProfileHelper.ResolveSensoryPreset(_activeProfile.sensoryMode, fallbackSensoryPresets);
            _activeSlotCount = GetSlotCountForLevel(_activeProfile.starLevel);

            AudioManager.EnsureInstance().ApplySensoryPreset(_activePreset);

            bool allowMotion = _activePreset.mode != SensoryMode.CalmaTotal;
            if (ambientScenery != null) ambientScenery.ApplySensoryPreset(_activePreset);
            if (celebrationParticles != null)
            {
                celebrationParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }

            if (slots != null)
            {
                for (int i = 0; i < slots.Length; i++)
                {
                    if (slots[i] != null) slots[i].SetAllowMotion(allowMotion);
                }
            }
            if (trayTiles != null)
            {
                for (int i = 0; i < trayTiles.Length; i++)
                {
                    if (trayTiles[i] != null) trayTiles[i].SetAllowMotion(allowMotion);
                }
            }

            SetupInitialCharacter();
            BindControls();

            if (starIndicator != null) starIndicator.SetLevel(_activeProfile.starLevel);
            if (levelLabel != null) levelLabel.text = ProfileCardView.FormatStarLabel(_activeProfile.starLevel);

            RestartRound();
        }

        private void OnDisable()
        {
            CancelAutoAct();
        }

        private void SetupInitialCharacter()
        {
            if (characterPresenter == null) return;
            characterPresenter.ApplySensoryPreset(_activePreset);
            CharacterDefinitionSO def = ActivityProfileHelper.ResolveCharacter(availableCharacters, _activeProfile.selectedCharacterId);
            if (def != null)
            {
                characterPresenter.SetCharacter(def, FaceExpression.Feliz);
                characterPresenter.PlayAction(CharacterAction.Talk, 1.3f, FaceExpression.Feliz);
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

            if (actButton != null)
            {
                actButton.onClick.RemoveAllListeners();
                actButton.onClick.AddListener(() =>
                {
                    CancelAutoAct();
                    PerformSentence();
                });
            }

            if (repeatSentenceButton != null)
            {
                repeatSentenceButton.onClick.RemoveAllListeners();
                repeatSentenceButton.onClick.AddListener(() =>
                {
                    if (string.IsNullOrWhiteSpace(_lastSentence)) return;
                    AudioManager.EnsureInstance().PlayTap();
                    AudioManager.EnsureInstance().SpeakText(_lastSentence, null);
                    ReplayCurrentCharacterPerformance(false);
                });
            }

            if (newPhraseButton != null)
            {
                newPhraseButton.onClick.RemoveAllListeners();
                newPhraseButton.onClick.AddListener(() =>
                {
                    AudioManager.EnsureInstance().PlayTap();
                    if (_phrasesCompleted >= PhrasesPerRound)
                    {
                        ShowCompletion();
                    }
                    else
                    {
                        BeginNewPhrase();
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
            _phrasesCompleted = 0;
            if (completionPanelRoot != null) completionPanelRoot.SetActive(false);
            if (celebrationOverlay != null) celebrationOverlay.Hide();
            if (interactionRoot != null) interactionRoot.SetActive(true);
            UpdateProgressIndicators();
            BeginNewPhrase();
        }

        private void BeginNewPhrase()
        {
            CancelAutoAct();
            _selectedTile = null;
            _lastLoggedPhraseKey = string.Empty;
            _lastSentence = string.Empty;

            for (int i = 0; i < _placedEntries.Length; i++)
            {
                _placedEntries[i] = null;
            }

            if (propBadgeRoot != null) propBadgeRoot.SetActive(false);
            if (extraBadgeRoot != null) extraBadgeRoot.SetActive(false);
            if (repeatSentenceButton != null) repeatSentenceButton.gameObject.SetActive(false);
            if (newPhraseButton != null) newPhraseButton.gameObject.SetActive(false);
            if (actButton != null) actButton.interactable = false;

            string[] headers = { "Quién", "Qué hace", "Qué / Con qué", "Dónde / Emoción" };
            Color[] colors = { RewardAmber, CalmBlue, SuccessGreen, SoftCoral };

            if (slots != null)
            {
                for (int i = 0; i < slots.Length; i++)
                {
                    ActionSlot slot = slots[i];
                    if (slot == null) continue;
                    bool active = i < _activeSlotCount;
                    slot.gameObject.SetActive(active);
                    if (active)
                    {
                        slot.Configure(i, headers[i], colors[i], HandleSlotClicked, i);
                    }
                }
            }

            FocusSlot(0);
            SetSpeech("Elige o arrastra una ficha para armar tu frase.");
        }

        private void FocusSlot(int slotIndex)
        {
            _focusedSlotIndex = Mathf.Clamp(slotIndex, 0, Mathf.Max(0, _activeSlotCount - 1));
            _selectedTile = null;

            if (slots != null)
            {
                Color[] colors = { RewardAmber, CalmBlue, SuccessGreen, SoftCoral };
                for (int i = 0; i < _activeSlotCount && i < slots.Length; i++)
                {
                    if (slots[i] == null) continue;
                    slots[i].SetTargetGlow(i == _focusedSlotIndex, colors[i]);
                }
            }

            BuildActionSlotRole role = (BuildActionSlotRole)_focusedSlotIndex;
            if (trayPromptLabel != null)
            {
                BuildActionTileEntry chosenAction = _placedEntries[(int)BuildActionSlotRole.Action];
                bool usesConnector = chosenAction != null && !string.IsNullOrEmpty(chosenAction.GetEffectiveObjectConnector());
                trayPromptLabel.text = role switch
                {
                    BuildActionSlotRole.Who => "Toca o arrastra: ¿Quién?",
                    BuildActionSlotRole.Action => "Toca o arrastra: ¿Qué hace?",
                    BuildActionSlotRole.Object => usesConnector ? "Toca o arrastra: ¿Con qué?" : "Toca o arrastra: ¿Qué?",
                    _ => "Toca o arrastra: ¿Dónde o cómo se siente?"
                };
            }

            PopulateTrayForRole(role);
        }

        private void PopulateTrayForRole(BuildActionSlotRole role)
        {
            _currentTrayEntries.Clear();
            if (actionCatalog == null || trayTiles == null) return;

            List<BuildActionTileEntry> pool = FilterCompatibleEntries(
                actionCatalog,
                role,
                _placedEntries[(int)BuildActionSlotRole.Action]);
            int maxOptions = Mathf.Min(
                role == BuildActionSlotRole.Who ? 3 : GetTrayOptionCountForLevel(_activeProfile.starLevel),
                trayTiles.Length);

            if (role == BuildActionSlotRole.Who)
            {
                for (int i = 0; i < pool.Count && _currentTrayEntries.Count < maxOptions; i++)
                {
                    _currentTrayEntries.Add(pool[i]);
                }
            }
            else
            {
                var shuffled = new List<BuildActionTileEntry>(pool);
                Shuffle(shuffled);
                for (int i = 0; i < shuffled.Count && _currentTrayEntries.Count < maxOptions; i++)
                {
                    _currentTrayEntries.Add(shuffled[i]);
                }
            }

            for (int i = 0; i < trayTiles.Length; i++)
            {
                DragOrTapTile tile = trayTiles[i];
                if (tile == null) continue;

                if (i < _currentTrayEntries.Count)
                {
                    BuildActionTileEntry entry = _currentTrayEntries[i];
                    var visual = new ActionTileVisual
                    {
                        id = entry.id,
                        displayWord = entry.displayWord,
                        spokenWord = entry.displayWord,
                        sprite = entry.icon,
                        accentColor = entry.accentColor,
                        slotRoleIndex = (int)entry.role
                    };
                    tile.Bind(visual, slots, HandleTileTapped, HandleTileDropped);
                }
                else
                {
                    tile.Bind(default, slots, null, null);
                }
            }
        }

        private void HandleTileTapped(DragOrTapTile tile)
        {
            if (tile == null) return;

            AudioManager audio = AudioManager.EnsureInstance();
            audio.PlayTap();

            // Plan B: tapping an already-selected tile places it directly into the focused/next free slot.
            if (_selectedTile == tile)
            {
                PlaceTileInSlot(tile.Data, _focusedSlotIndex);
                return;
            }

            if (_selectedTile != null)
            {
                _selectedTile.SetSelected(false);
            }
            _selectedTile = tile;
            _selectedTile.SetSelected(true);
            audio.SpeakText(tile.Data.displayWord, null);

            SetSpeech($"Elegiste {tile.Data.displayWord}. Toca la casilla o tócala otra vez.");
        }

        private void HandleTileDropped(DragOrTapTile tile, ActionSlot targetSlot)
        {
            if (tile == null || targetSlot == null) return;
            if (targetSlot.SlotIndex >= _activeSlotCount) return;

            AudioManager.EnsureInstance().PlayTap();
            PlaceTileInSlot(tile.Data, targetSlot.SlotIndex);
        }

        private void HandleSlotClicked(ActionSlot slot)
        {
            if (slot == null || slot.SlotIndex >= _activeSlotCount) return;

            if (_selectedTile != null && slot.AcceptsRole(_selectedTile.Data.slotRoleIndex))
            {
                AudioManager.EnsureInstance().PlayTap();
                PlaceTileInSlot(_selectedTile.Data, slot.SlotIndex);
                return;
            }

            if (slot.IsFilled)
            {
                AudioManager.EnsureInstance().PlayTap();
                _placedEntries[slot.SlotIndex] = null;
                slot.ClearTile();
                _lastLoggedPhraseKey = string.Empty;
                UpdateBadgesFromSlots();
                if (actButton != null) actButton.interactable = false;
                if (repeatSentenceButton != null) repeatSentenceButton.gameObject.SetActive(false);
                if (newPhraseButton != null) newPhraseButton.gameObject.SetActive(false);
            }

            FocusSlot(slot.SlotIndex);
        }

        private void PlaceTileInSlot(ActionTileVisual visual, int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= _activeSlotCount || actionCatalog == null) return;

            BuildActionTileEntry entry = actionCatalog.FindById(visual.id);
            if (entry == null) return;

            _placedEntries[slotIndex] = entry;
            if (slots != null && slotIndex < slots.Length && slots[slotIndex] != null)
            {
                slots[slotIndex].SetTile(visual, true);
            }

            if (_selectedTile != null)
            {
                _selectedTile.SetSelected(false);
                _selectedTile = null;
            }

            bool clearedIncompatible = false;
            if (entry.role == BuildActionSlotRole.Action)
            {
                int objIdx = (int)BuildActionSlotRole.Object;
                if (_activeSlotCount >= 3 && _placedEntries[objIdx] != null && !entry.IsCompatibleObject(_placedEntries[objIdx].id))
                {
                    _placedEntries[objIdx] = null;
                    if (slots != null && objIdx < slots.Length && slots[objIdx] != null) slots[objIdx].ClearTile();
                    clearedIncompatible = true;
                }

                int extraIdx = (int)BuildActionSlotRole.PlaceOrEmotion;
                if (_activeSlotCount >= 4 && _placedEntries[extraIdx] != null && !entry.IsCompatibleExtra(_placedEntries[extraIdx].id))
                {
                    _placedEntries[extraIdx] = null;
                    if (slots != null && extraIdx < slots.Length && slots[extraIdx] != null) slots[extraIdx].ClearTile();
                    clearedIncompatible = true;
                }

                if (clearedIncompatible)
                {
                    _lastLoggedPhraseKey = string.Empty;
                    if (repeatSentenceButton != null) repeatSentenceButton.gameObject.SetActive(false);
                    if (newPhraseButton != null) newPhraseButton.gameObject.SetActive(false);
                    SetSpeech($"Ahora elige una ficha que combine con {entry.displayWord.ToLowerInvariant()}.");
                }
            }

            if (entry.role == BuildActionSlotRole.Who && !string.IsNullOrEmpty(entry.characterId))
            {
                SwitchStageCharacter(entry.characterId);
            }

            UpdateBadgesFromSlots();

            int nextEmpty = FindFirstEmptySlot();
            bool complete = nextEmpty < 0;
            if (actButton != null) actButton.interactable = complete;

            if (complete)
            {
                CancelAutoAct();
                _autoActCoroutine = StartCoroutine(AutoActRoutine());
            }
            else
            {
                FocusSlot(nextEmpty);
            }
        }

        private void SwitchStageCharacter(string characterId)
        {
            if (characterPresenter == null) return;
            CharacterDefinitionSO def = ActivityProfileHelper.ResolveCharacter(availableCharacters, characterId);
            if (def == null) return;

            if (characterPresenter.CurrentCharacter != def)
            {
                characterPresenter.SetCharacter(def, FaceExpression.Feliz);
            }
            characterPresenter.PlayAction(CharacterAction.Encourage, 0.9f, FaceExpression.Feliz);
        }

        private void UpdateBadgesFromSlots()
        {
            BuildActionTileEntry obj = _placedEntries[(int)BuildActionSlotRole.Object];
            BuildActionTileEntry extra = _placedEntries[(int)BuildActionSlotRole.PlaceOrEmotion];

            if (propBadgeRoot != null)
            {
                bool showObj = obj != null && obj.icon != null;
                propBadgeRoot.SetActive(showObj);
                if (showObj && propBadgeImage != null) propBadgeImage.sprite = obj.icon;
            }

            if (extraBadgeRoot != null)
            {
                bool showExtra = extra != null && extra.icon != null;
                extraBadgeRoot.SetActive(showExtra);
                if (showExtra && extraBadgeImage != null) extraBadgeImage.sprite = extra.icon;
            }
        }

        private int FindFirstEmptySlot()
        {
            for (int i = 0; i < _activeSlotCount; i++)
            {
                if (_placedEntries[i] == null) return i;
            }
            return -1;
        }

        private IEnumerator AutoActRoutine()
        {
            yield return new WaitForSeconds(AutoActDelaySeconds);
            _autoActCoroutine = null;
            if (FindFirstEmptySlot() < 0)
            {
                PerformSentence();
            }
        }

        private void CancelAutoAct()
        {
            if (_autoActCoroutine != null)
            {
                StopCoroutine(_autoActCoroutine);
                _autoActCoroutine = null;
            }
        }

        private void PerformSentence()
        {
            if (FindFirstEmptySlot() >= 0) return;

            BuildActionTileEntry who = _placedEntries[(int)BuildActionSlotRole.Who];
            BuildActionTileEntry action = _placedEntries[(int)BuildActionSlotRole.Action];
            BuildActionTileEntry obj = _activeSlotCount >= 3 ? _placedEntries[(int)BuildActionSlotRole.Object] : null;
            BuildActionTileEntry extra = _activeSlotCount >= 4 ? _placedEntries[(int)BuildActionSlotRole.PlaceOrEmotion] : null;

            string sentence = ComposeSentence(who, action, obj, extra, out bool isFunny);
            _lastSentence = sentence;

            string phraseKey = $"{who?.id}_{action?.id}_{obj?.id ?? "none"}_{extra?.id ?? "none"}";
            bool isNewPhrase = phraseKey != _lastLoggedPhraseKey;
            if (isNewPhrase)
            {
                _lastLoggedPhraseKey = phraseKey;
                _phrasesCompleted = Mathf.Min(PhrasesPerRound, _phrasesCompleted + 1);
                UpdateProgressIndicators();
                _logger.RecordAttempt(
                    _activeProfile.id,
                    ActivityModuleId.ArmaLaAccion,
                    WordCategory.Acciones,
                    phraseKey,
                    _activeProfile.starLevel,
                    true);
            }

            AudioManager audio = AudioManager.EnsureInstance();
            audio.PlaySuccess();
            audio.SpeakText(sentence, null);

            SetSpeech(isFunny ? $"{sentence} ¡Qué idea tan divertida!" : sentence);
            ReplayCurrentCharacterPerformance(true);

            if (repeatSentenceButton != null) repeatSentenceButton.gameObject.SetActive(true);
            if (newPhraseButton != null) newPhraseButton.gameObject.SetActive(true);
            if (newPhraseButtonLabel != null)
            {
                newPhraseButtonLabel.text = _phrasesCompleted >= PhrasesPerRound ? "Ver final" : "Nueva frase";
            }
        }

        private void ReplayCurrentCharacterPerformance(bool triggerParticles)
        {
            if (characterPresenter == null) return;

            BuildActionTileEntry action = _placedEntries[(int)BuildActionSlotRole.Action];
            BuildActionTileEntry obj = _activeSlotCount >= 3 ? _placedEntries[(int)BuildActionSlotRole.Object] : null;
            BuildActionTileEntry extra = _activeSlotCount >= 4 ? _placedEntries[(int)BuildActionSlotRole.PlaceOrEmotion] : null;

            bool isFunny = IsFunnyCombination(action, obj);
            CharacterAction chosenAnim = action != null ? action.characterAction : CharacterAction.Talk;
            FaceExpression chosenFace = action != null ? action.expression : FaceExpression.Feliz;

            if (extra != null && extra.isEmotionModifier)
            {
                chosenFace = extra.expression;
                if (extra.characterAction != CharacterAction.Idle)
                {
                    chosenAnim = extra.characterAction;
                }
            }

            if (isFunny)
            {
                characterPresenter.PlayActionSequence(
                    CharacterAction.Surprised, 1.0f, FaceExpression.Sorpresa,
                    CharacterAction.Celebrate, 1.8f, FaceExpression.Feliz);
            }
            else
            {
                characterPresenter.PlayAction(chosenAnim, 2.2f, chosenFace);
            }

            if (triggerParticles && _activePreset.enableParticles && celebrationParticles != null)
            {
                celebrationParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                celebrationParticles.Play();
            }
        }

        private void ShowCompletion()
        {
            CancelAutoAct();
            if (interactionRoot != null) interactionRoot.SetActive(false);
            if (repeatSentenceButton != null) repeatSentenceButton.gameObject.SetActive(false);
            if (newPhraseButton != null) newPhraseButton.gameObject.SetActive(false);
            if (completionPanelRoot != null) completionPanelRoot.SetActive(true);

            SetSpeech("¡Qué buenas historias inventamos hoy!");
            if (celebrationOverlay != null)
            {
                celebrationOverlay.Play(_activePreset, "¡Qué buenas historias!", characterPresenter);
            }
            else
            {
                AudioManager.EnsureInstance().PlaySuccess();
                if (characterPresenter != null)
                {
                    characterPresenter.PlayAction(CharacterAction.Celebrate, 2.4f, FaceExpression.Feliz);
                }
            }
        }

        private void UpdateProgressIndicators()
        {
            if (progressIndicators == null) return;
            for (int i = 0; i < progressIndicators.Length; i++)
            {
                Image img = progressIndicators[i];
                if (img == null) continue;
                bool filled = i < _phrasesCompleted;
                if (filled && progressFilledSprite != null) img.sprite = progressFilledSprite;
                else if (!filled && progressEmptySprite != null) img.sprite = progressEmptySprite;
                img.color = filled ? RewardAmber : ProgressEmptyColor;
            }
        }

        private void SetSpeech(string message)
        {
            if (speechBubbleText != null) speechBubbleText.text = message;
        }

        private static void Shuffle<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
