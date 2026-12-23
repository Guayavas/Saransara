using System.Collections.Generic;
using HablaConmigo.Audio;
using HablaConmigo.Caregiver;
using HablaConmigo.Characters;
using HablaConmigo.Core;
using HablaConmigo.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HablaConmigo.UI
{
    public class KidHubController : MonoBehaviour
    {
        private const float ToastDurationSeconds = 2.6f;

        private static readonly Color InactiveCharacterColor = new Color(0.937f, 0.918f, 0.875f, 1f); // #EFEADF
        private static readonly Color TextMain = new Color(0.173f, 0.227f, 0.278f, 1f); // #2C3A47
        private static readonly Color TextLight = new Color(0.969f, 0.957f, 0.925f, 1f); // #F7F4EC

        [Header("Header")]
        [SerializeField] private CooldownButton backToProfilesButton;
        [SerializeField] private TextMeshProUGUI profileNameText;
        [SerializeField] private StarIndicatorView profileStarIndicator;
        [SerializeField] private TextMeshProUGUI profileLevelText;
        [SerializeField] private CooldownButton sensoryModeButton;
        [SerializeField] private TextMeshProUGUI sensoryModeButtonLabel;
        [SerializeField] private CooldownButton caregiverZoneButton;
        [SerializeField] private ParentalGateController parentalGate;
        [SerializeField] private CooldownButton quickGuideButton;
        [SerializeField] private QuickGuideController quickGuideController;
        [SerializeField] private GuidedTourController guidedTourController;

        [Header("Stage & Cast")]
        [SerializeField] private CharacterPresenter characterPresenter;
        [SerializeField] private AmbientSceneryController ambientScenery;
        [SerializeField] private CharacterDefinitionSO[] availableCharacters;
        [SerializeField] private CooldownButton[] characterSelectButtons;
        [SerializeField] private TextMeshProUGUI[] characterSelectLabels;
        [SerializeField] private TextMeshProUGUI speechBubbleText;

        [Header("Modular Activities")]
        [SerializeField] private HubModuleCatalogSO moduleCatalog;
        [SerializeField] private Transform activityGridContainer;
        [SerializeField] private ActivityTileView activityTileTemplate;

        [Header("Non-Intrusive Toast")]
        [SerializeField] private GameObject toastRoot;
        [SerializeField] private TextMeshProUGUI toastText;

        [Header("Config Fallback")]
        [SerializeField] private SensoryPresetsSO fallbackSensoryPresets;

        private readonly List<ActivityTileView> _spawnedTiles = new List<ActivityTileView>();
        private LocalStorageService _storage;
        private ProfilesStoreData _profilesStore;
        private ChildProfileData _activeProfile;
        private bool _isPersistedProfile;
        private int _selectedCharacterIndex;
        private int _greetingCounter;
        private float _toastTimer;

        private void Start()
        {
            _storage = AppBootstrap.Instance != null && AppBootstrap.Instance.Storage != null
                ? AppBootstrap.Instance.Storage
                : new LocalStorageService();

            _profilesStore = _storage.LoadProfiles();
            ResolveActiveProfile();

            if (activityTileTemplate != null) activityTileTemplate.gameObject.SetActive(false);
            if (toastRoot != null) toastRoot.SetActive(false);

            BindHeaderButtons();
            BindCharacterSelector();
            PopulateHeader();
            ApplyCurrentSensoryMode();
            SelectCharacterById(_activeProfile.selectedCharacterId, false);
            BuildActivityTiles();
            SessionTimer.EnsureInstance().ConfigureForProfile(_activeProfile, false);
        }

        private void Update()
        {
            if (_toastTimer <= 0f) return;

            _toastTimer -= Time.unscaledDeltaTime;
            if (_toastTimer <= 0f && toastRoot != null)
            {
                toastRoot.SetActive(false);
            }
        }

        private void ResolveActiveProfile()
        {
            ChildProfileData bootstrapProfile = AppBootstrap.Instance != null ? AppBootstrap.Instance.ActiveProfile : null;
            if (bootstrapProfile != null)
            {
                _activeProfile = bootstrapProfile;
                _isPersistedProfile = FindProfileIndex(bootstrapProfile.id) >= 0;
                return;
            }

            if (_profilesStore.profiles != null && _profilesStore.profiles.Count > 0)
            {
                int idx = FindProfileIndex(_profilesStore.lastSelectedProfileId);
                _activeProfile = idx >= 0 ? _profilesStore.profiles[idx] : _profilesStore.profiles[0];
                _isPersistedProfile = true;
                return;
            }

            // Allows opening 02_KidHub directly in PlayMode without losing safety or creating junk profiles.
            _activeProfile = new ChildProfileData
            {
                id = string.Empty,
                displayName = "Invitado",
                starLevel = StarLevel.OneStar,
                sensoryMode = SensoryMode.Dinamico,
                selectedCharacterId = "perrito"
            };
            _isPersistedProfile = false;
        }

        private void BindHeaderButtons()
        {
            if (backToProfilesButton != null)
            {
                backToProfilesButton.onClick.RemoveAllListeners();
                backToProfilesButton.onClick.AddListener(() => SceneRouter.GoToProfileSelect());
            }

            if (sensoryModeButton != null)
            {
                sensoryModeButton.onClick.RemoveAllListeners();
                sensoryModeButton.onClick.AddListener(CycleSensoryMode);
            }

            if (parentalGate != null)
            {
                parentalGate.Initialize(_storage, () => quickGuideController?.Open(3));
            }

            if (quickGuideController != null)
            {
                quickGuideController.Configure(() => guidedTourController?.StartTour(_activeProfile.sensoryMode));
            }

            if (quickGuideButton != null)
            {
                quickGuideButton.onClick.RemoveAllListeners();
                quickGuideButton.onClick.AddListener(() => quickGuideController?.Open(0));
            }

            if (caregiverZoneButton != null)
            {
                caregiverZoneButton.onClick.RemoveAllListeners();
                caregiverZoneButton.onClick.AddListener(OpenCaregiverZone);
            }
        }

        private void OpenCaregiverZone()
        {
            if (parentalGate == null)
            {
                ShowToast("Zona Cuidador no disponible.");
                return;
            }

            parentalGate.OpenForAction(() => SceneRouter.GoToCaregiverPanel(SceneNames.KidHub));
        }

        private void BindCharacterSelector()
        {
            if (characterSelectButtons == null || availableCharacters == null) return;

            int count = Mathf.Min(characterSelectButtons.Length, availableCharacters.Length);
            for (int i = 0; i < count; i++)
            {
                int index = i;
                CooldownButton btn = characterSelectButtons[i];
                if (btn == null) continue;

                if (characterSelectLabels != null && i < characterSelectLabels.Length && characterSelectLabels[i] != null && availableCharacters[i] != null)
                {
                    characterSelectLabels[i].text = availableCharacters[i].displayName;
                }

                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => SelectCharacter(index, true));
            }
        }

        private void PopulateHeader()
        {
            if (profileNameText != null)
            {
                profileNameText.text = string.IsNullOrWhiteSpace(_activeProfile.displayName) ? "Invitado" : _activeProfile.displayName;
            }
            if (profileStarIndicator != null)
            {
                profileStarIndicator.SetLevel(_activeProfile.starLevel);
            }
            if (profileLevelText != null)
            {
                profileLevelText.text = ProfileCardView.FormatStarLabel(_activeProfile.starLevel);
            }
        }

        private void ApplyCurrentSensoryMode()
        {
            SensoryPresetsSO presets = AppBootstrap.Instance != null && AppBootstrap.Instance.SensoryPresets != null
                ? AppBootstrap.Instance.SensoryPresets
                : fallbackSensoryPresets;

            SensoryPreset preset = presets != null
                ? presets.GetPreset(_activeProfile.sensoryMode)
                : new SensoryPreset { mode = _activeProfile.sensoryMode, animationSpeed = _activeProfile.sensoryMode == SensoryMode.CalmaTotal ? 0.5f : 1f };

            if (characterPresenter != null) characterPresenter.ApplySensoryPreset(preset);
            if (ambientScenery != null) ambientScenery.ApplySensoryPreset(preset);
            AudioManager.EnsureInstance().ApplySensoryPreset(preset);
            if (sensoryModeButtonLabel != null) sensoryModeButtonLabel.text = $"Modo: {FormatSensoryMode(_activeProfile.sensoryMode)}";
        }

        private void CycleSensoryMode()
        {
            _activeProfile.sensoryMode = _activeProfile.sensoryMode switch
            {
                SensoryMode.Dinamico => SensoryMode.Equilibrado,
                SensoryMode.Equilibrado => SensoryMode.CalmaTotal,
                _ => SensoryMode.Dinamico
            };

            PersistActiveProfileIfStored();
            ApplyCurrentSensoryMode();
            ShowToast($"Modo sensorial: {FormatSensoryMode(_activeProfile.sensoryMode)}");
        }

        private void SelectCharacterById(string characterId, bool saveSelection)
        {
            if (availableCharacters == null || availableCharacters.Length == 0) return;

            int matchedIndex = 0;
            for (int i = 0; i < availableCharacters.Length; i++)
            {
                if (availableCharacters[i] != null && availableCharacters[i].characterId == characterId)
                {
                    matchedIndex = i;
                    break;
                }
            }

            SelectCharacter(matchedIndex, saveSelection);
        }

        private void SelectCharacter(int index, bool saveSelection)
        {
            if (availableCharacters == null || index < 0 || index >= availableCharacters.Length) return;

            CharacterDefinitionSO definition = availableCharacters[index];
            if (definition == null) return;

            _selectedCharacterIndex = index;
            _activeProfile.selectedCharacterId = definition.characterId;

            if (saveSelection)
            {
                PersistActiveProfileIfStored();
            }

            if (characterPresenter != null)
            {
                characterPresenter.SetCharacter(definition, FaceExpression.Feliz);
                if (saveSelection)
                {
                    characterPresenter.PlayActionSequence(
                        CharacterAction.Encourage, 1.35f, FaceExpression.Feliz,
                        CharacterAction.Talk, 1.85f, FaceExpression.Feliz);
                }
                else
                {
                    characterPresenter.PlayAction(CharacterAction.Talk, 2.2f, FaceExpression.Feliz);
                }
            }

            if (speechBubbleText != null)
            {
                speechBubbleText.text = definition.FormatGreeting(_activeProfile.displayName, _greetingCounter++);
            }

            UpdateCharacterSelectorVisuals();
        }

        private void UpdateCharacterSelectorVisuals()
        {
            if (characterSelectButtons == null || availableCharacters == null) return;

            int count = Mathf.Min(characterSelectButtons.Length, availableCharacters.Length);
            for (int i = 0; i < count; i++)
            {
                bool active = i == _selectedCharacterIndex;
                CooldownButton btn = characterSelectButtons[i];
                if (btn != null && btn.targetGraphic != null)
                {
                    Color accent = availableCharacters[i] != null ? availableCharacters[i].accentColor : InactiveCharacterColor;
                    btn.targetGraphic.color = active ? accent : InactiveCharacterColor;
                }

                if (characterSelectLabels != null && i < characterSelectLabels.Length && characterSelectLabels[i] != null)
                {
                    characterSelectLabels[i].color = active ? TextLight : TextMain;
                }
            }
        }

        private void BuildActivityTiles()
        {
            for (int i = 0; i < _spawnedTiles.Count; i++)
            {
                if (_spawnedTiles[i] != null) Destroy(_spawnedTiles[i].gameObject);
            }
            _spawnedTiles.Clear();

            if (moduleCatalog == null || activityGridContainer == null || activityTileTemplate == null) return;

            List<HubModuleDefinition> enabledModules = moduleCatalog.GetEnabledModules();
            for (int i = 0; i < enabledModules.Count; i++)
            {
                ActivityTileView tile = Instantiate(activityTileTemplate, activityGridContainer);
                tile.gameObject.SetActive(true);
                tile.Bind(enabledModules[i], HandleActivityClicked);
                _spawnedTiles.Add(tile);
            }
        }

        private void HandleActivityClicked(HubModuleDefinition module)
        {
            if (module == null) return;

            if (module.isImplemented && SceneRouter.CanLoad(module.sceneName))
            {
                SceneRouter.TryLoad(module.sceneName);
                return;
            }

            if (characterPresenter != null)
            {
                characterPresenter.PlayAction(CharacterAction.Celebrate, 1.65f, FaceExpression.Feliz);
                if (speechBubbleText != null && characterPresenter.CurrentCharacter != null)
                {
                    speechBubbleText.text = characterPresenter.CurrentCharacter.FormatActivitySoon(module.title);
                }
            }

            ShowToast($"{module.title}: Disponible pronto");
        }

        private void ShowToast(string message)
        {
            if (toastRoot == null || toastText == null) return;
            toastText.text = message;
            toastRoot.SetActive(true);
            _toastTimer = ToastDurationSeconds;
        }

        private void PersistActiveProfileIfStored()
        {
            if (!_isPersistedProfile || _storage == null) return;

            int idx = FindProfileIndex(_activeProfile.id);
            if (idx < 0) return;

            _profilesStore.profiles[idx].sensoryMode = _activeProfile.sensoryMode;
            _profilesStore.profiles[idx].selectedCharacterId = _activeProfile.selectedCharacterId;
            _storage.SaveProfiles(_profilesStore);
            AppBootstrap.Instance?.SetActiveProfile(_profilesStore.profiles[idx]);
        }

        private int FindProfileIndex(string profileId)
        {
            if (string.IsNullOrEmpty(profileId) || _profilesStore?.profiles == null) return -1;
            for (int i = 0; i < _profilesStore.profiles.Count; i++)
            {
                if (_profilesStore.profiles[i].id == profileId) return i;
            }
            return -1;
        }

        private static string FormatSensoryMode(SensoryMode mode) => mode switch
        {
            SensoryMode.Dinamico => "Dinámico",
            SensoryMode.Equilibrado => "Equilibrado",
            SensoryMode.CalmaTotal => "Calma total",
            _ => "Dinámico"
        };
    }
}
