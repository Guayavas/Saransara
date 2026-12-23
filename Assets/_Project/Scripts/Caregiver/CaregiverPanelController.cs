using System;
using System.Collections.Generic;
using HablaConmigo.Activities;
using HablaConmigo.Audio;
using HablaConmigo.Core;
using HablaConmigo.Data;
using HablaConmigo.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HablaConmigo.Caregiver
{
    public class CaregiverPanelController : MonoBehaviour
    {
        private const float ToastDurationSeconds = 2.6f;
        private const int MaxNoteLength = 240;

        private static readonly Color SurfaceWarm = new Color(0.937f, 0.918f, 0.875f, 1f); // #EFEADF
        private static readonly Color CalmBlue = new Color(0.290f, 0.565f, 0.886f, 1f); // #4A90E2
        private static readonly Color SuccessGreen = new Color(0.361f, 0.769f, 0.537f, 1f); // #5CC489
        private static readonly Color RewardAmber = new Color(0.965f, 0.722f, 0.298f, 1f); // #F6B84C
        private static readonly Color SoftCoral = new Color(0.949f, 0.549f, 0.490f, 1f); // #F28C7D
        private static readonly Color TextMain = new Color(0.173f, 0.227f, 0.278f, 1f); // #2C3A47
        private static readonly Color TextLight = new Color(0.969f, 0.957f, 0.925f, 1f);

        [Header("Top Bar & Profile Switcher")]
        [SerializeField] private CooldownButton backButton;
        [SerializeField] private CooldownButton prevProfileButton;
        [SerializeField] private CooldownButton nextProfileButton;
        [SerializeField] private TextMeshProUGUI activeProfileNameText;
        [SerializeField] private StarIndicatorView activeProfileStars;

        [Header("Quick Guide & Guided Tour (QA-4)")]
        [SerializeField] private CooldownButton quickGuideButton;
        [SerializeField] private QuickGuideController quickGuideController;
        [SerializeField] private GuidedTourController guidedTourController;

        [Header("Tabs")]
        [SerializeField] private CooldownButton tabCardsButton;
        [SerializeField] private TextMeshProUGUI tabCardsLabel;
        [SerializeField] private CooldownButton tabProgressButton;
        [SerializeField] private TextMeshProUGUI tabProgressLabel;
        [SerializeField] private CooldownButton tabSettingsButton;
        [SerializeField] private TextMeshProUGUI tabSettingsLabel;
        [SerializeField] private GameObject tabCardsPanel;
        [SerializeField] private GameObject tabProgressPanel;
        [SerializeField] private GameObject tabSettingsPanel;

        [Header("Tab 1: Custom Cards")]
        [SerializeField] private CustomCardCreator customCardCreator;

        [Header("Tab 2: Progress & Notes")]
        [SerializeField] private TextMeshProUGUI totalSessionsValueText;
        [SerializeField] private TextMeshProUGUI approxMinutesValueText;
        [SerializeField] private TextMeshProUGUI lastSessionValueText;
        [SerializeField] private TextMeshProUGUI[] activityStatTitleTexts;
        [SerializeField] private TextMeshProUGUI[] activityStatDetailTexts;
        [SerializeField] private Image[] activityStatDots;
        [SerializeField] private CooldownButton copySummaryButton;
        [SerializeField] private TMP_InputField noteInput;
        [SerializeField] private CooldownButton saveNoteButton;
        [SerializeField] private TextMeshProUGUI noteFeedbackText;
        [SerializeField] private Transform notesListContainer;
        [SerializeField] private GameObject noteRowTemplate;
        [SerializeField] private TextMeshProUGUI emptyNotesText;

        [Header("Tab 3: Profile, Quality & SessionTimer Settings")]
        [SerializeField] private CooldownButton[] starButtons;
        [SerializeField] private CooldownButton[] sensoryButtons;
        [SerializeField] private TextMeshProUGUI[] sensoryLabels;
        [SerializeField] private CooldownButton[] qualityButtons;
        [SerializeField] private TextMeshProUGUI[] qualityLabels;
        [SerializeField] private CooldownButton[] timerButtons;
        [SerializeField] private TextMeshProUGUI[] timerLabels;
        [SerializeField] private TextMeshProUGUI settingsStatusText;

        [Header("Tab 3: Change PIN")]
        [SerializeField] private TMP_InputField currentPinInput;
        [SerializeField] private TMP_InputField newPinInput;
        [SerializeField] private TMP_InputField confirmNewPinInput;
        [SerializeField] private CooldownButton changePinButton;
        [SerializeField] private TextMeshProUGUI pinFeedbackText;

        [Header("Toast")]
        [SerializeField] private GameObject toastRoot;
        [SerializeField] private TextMeshProUGUI toastText;

        [Header("Config Fallback")]
        [SerializeField] private QualityProfilesSO fallbackQualityProfiles;
        [SerializeField] private SensoryPresetsSO fallbackSensoryPresets;

        private readonly List<GameObject> _spawnedNoteRows = new List<GameObject>();
        private LocalStorageService _storage;
        private MediaFileManager _media;
        private ProfilesStoreData _profilesStore;
        private ParentalConfigData _parentalConfig;
        private CaregiverNotesStoreData _notesStore;
        private ProfileProgressSummary _currentSummary;
        private int _activeProfileIndex = -1;
        private int _activeTabIndex;
        private float _toastTimer;

        private void Start()
        {
            _storage = AppBootstrap.Instance != null && AppBootstrap.Instance.Storage != null
                ? AppBootstrap.Instance.Storage
                : new LocalStorageService();
            _media = new MediaFileManager(_storage.DataDirectory);

            _profilesStore = _storage.LoadProfiles();
            _parentalConfig = _storage.LoadParentalConfig();

            if (noteRowTemplate != null) noteRowTemplate.SetActive(false);
            if (toastRoot != null) toastRoot.SetActive(false);

            ResolveInitialProfileIndex();
            BindControls();
            SelectTab(0);
            RefreshActiveProfileView();

            if (quickGuideController != null)
            {
                quickGuideController.Configure(StartCaregiverTour);
            }

            if (!_parentalConfig.hasCompletedCaregiverTour && guidedTourController != null)
            {
                StartCaregiverTour();
            }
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

        private ChildProfileData ActiveProfile =>
            _profilesStore?.profiles != null && _activeProfileIndex >= 0 && _activeProfileIndex < _profilesStore.profiles.Count
                ? _profilesStore.profiles[_activeProfileIndex]
                : null;

        private void ResolveInitialProfileIndex()
        {
            if (_profilesStore?.profiles == null || _profilesStore.profiles.Count == 0)
            {
                _activeProfileIndex = -1;
                return;
            }

            string preferredId = AppBootstrap.Instance != null && AppBootstrap.Instance.ActiveProfile != null
                ? AppBootstrap.Instance.ActiveProfile.id
                : _profilesStore.lastSelectedProfileId;

            if (!string.IsNullOrEmpty(preferredId))
            {
                for (int i = 0; i < _profilesStore.profiles.Count; i++)
                {
                    if (_profilesStore.profiles[i].id == preferredId)
                    {
                        _activeProfileIndex = i;
                        return;
                    }
                }
            }

            _activeProfileIndex = 0;
        }

        private void BindControls()
        {
            if (backButton != null)
            {
                backButton.onClick.RemoveAllListeners();
                backButton.onClick.AddListener(() =>
                {
                    AudioManager.Instance?.StopVoice();
                    SceneRouter.ReturnFromCaregiverPanel();
                });
            }

            if (prevProfileButton != null) prevProfileButton.onClick.AddListener(() => CycleProfile(-1));
            if (nextProfileButton != null) nextProfileButton.onClick.AddListener(() => CycleProfile(1));
            if (quickGuideButton != null) quickGuideButton.onClick.AddListener(() => quickGuideController?.Open(3));

            if (tabCardsButton != null) tabCardsButton.onClick.AddListener(() => SelectTab(0));
            if (tabProgressButton != null) tabProgressButton.onClick.AddListener(() => SelectTab(1));
            if (tabSettingsButton != null) tabSettingsButton.onClick.AddListener(() => SelectTab(2));

            if (copySummaryButton != null) copySummaryButton.onClick.AddListener(HandleCopySummary);
            if (saveNoteButton != null) saveNoteButton.onClick.AddListener(HandleSaveNote);

            BindArrayButtons(starButtons, i => SetStarLevel((StarLevel)(i + 1)));
            BindArrayButtons(sensoryButtons, i => SetSensoryMode((SensoryMode)i));
            BindArrayButtons(qualityButtons, i => SetQualityTier((GraphicQualityTier)i));
            BindArrayButtons(timerButtons, i =>
            {
                if (i >= 0 && i < SessionTimer.AllowedLimitMinutes.Length)
                {
                    SetSessionLimit(SessionTimer.AllowedLimitMinutes[i]);
                }
            });

            if (changePinButton != null) changePinButton.onClick.AddListener(HandleChangePin);
        }

        private static void BindArrayButtons(CooldownButton[] buttons, Action<int> onIndexClicked)
        {
            if (buttons == null) return;
            for (int i = 0; i < buttons.Length; i++)
            {
                int idx = i;
                if (buttons[i] != null)
                {
                    buttons[i].onClick.AddListener(() => onIndexClicked?.Invoke(idx));
                }
            }
        }

        private void CycleProfile(int delta)
        {
            if (_profilesStore?.profiles == null || _profilesStore.profiles.Count <= 1) return;
            int count = _profilesStore.profiles.Count;
            _activeProfileIndex = (_activeProfileIndex + delta + count) % count;

            ChildProfileData profile = ActiveProfile;
            if (profile != null)
            {
                _profilesStore.lastSelectedProfileId = profile.id;
                _storage.SaveProfiles(_profilesStore);
                AppBootstrap.Instance?.SetActiveProfile(profile);
            }

            RefreshActiveProfileView();
        }

        private void SelectTab(int index)
        {
            _activeTabIndex = Mathf.Clamp(index, 0, 2);

            if (tabCardsPanel != null) tabCardsPanel.SetActive(_activeTabIndex == 0);
            if (tabProgressPanel != null) tabProgressPanel.SetActive(_activeTabIndex == 1);
            if (tabSettingsPanel != null) tabSettingsPanel.SetActive(_activeTabIndex == 2);

            SetTabButtonStyle(tabCardsButton, tabCardsLabel, _activeTabIndex == 0);
            SetTabButtonStyle(tabProgressButton, tabProgressLabel, _activeTabIndex == 1);
            SetTabButtonStyle(tabSettingsButton, tabSettingsLabel, _activeTabIndex == 2);

            if (_activeTabIndex == 1)
            {
                RefreshProgressAndNotes();
            }
            else if (_activeTabIndex == 2)
            {
                RefreshSettingsTab();
            }
        }

        private void RefreshActiveProfileView()
        {
            ChildProfileData profile = ActiveProfile;
            bool hasMultiple = _profilesStore?.profiles != null && _profilesStore.profiles.Count > 1;
            if (prevProfileButton != null) prevProfileButton.interactable = hasMultiple;
            if (nextProfileButton != null) nextProfileButton.interactable = hasMultiple;

            if (activeProfileNameText != null)
            {
                activeProfileNameText.text = profile != null ? profile.displayName : "Sin perfiles";
            }
            if (activeProfileStars != null)
            {
                activeProfileStars.SetLevel(profile != null ? profile.starLevel : StarLevel.OneStar);
            }

            if (customCardCreator != null)
            {
                customCardCreator.SetProfile(profile, _storage, _media, ShowToast);
            }

            RefreshProgressAndNotes();
            RefreshSettingsTab();
        }

        #region Tab 2: Progress & Notes

        private void RefreshProgressAndNotes()
        {
            ChildProfileData profile = ActiveProfile;
            ActivityProgressStoreData progressStore = _storage.LoadActivityProgress();
            _currentSummary = ProgressAggregator.Aggregate(progressStore, profile != null ? profile.id : string.Empty);

            if (totalSessionsValueText != null) totalSessionsValueText.text = _currentSummary.totalSessions.ToString();
            if (approxMinutesValueText != null) approxMinutesValueText.text = $"{_currentSummary.approximateMinutes} min";
            if (lastSessionValueText != null) lastSessionValueText.text = _currentSummary.lastSessionDisplay;

            for (int i = 0; i < _currentSummary.activities.Length; i++)
            {
                ActivityProgressStat stat = _currentSummary.activities[i];
                if (activityStatTitleTexts != null && i < activityStatTitleTexts.Length && activityStatTitleTexts[i] != null)
                {
                    activityStatTitleTexts[i].text = stat.label;
                }
                if (activityStatDetailTexts != null && i < activityStatDetailTexts.Length && activityStatDetailTexts[i] != null)
                {
                    activityStatDetailTexts[i].text = stat.totalAttempts > 0
                        ? $"{stat.correctAttempts}/{stat.totalAttempts} aciertos - {stat.statusLabel}"
                        : "Sin registros aún - Iniciando";
                }
                if (activityStatDots != null && i < activityStatDots.Length && activityStatDots[i] != null)
                {
                    activityStatDots[i].color = stat.statusTier switch
                    {
                        2 => SuccessGreen,
                        1 => RewardAmber,
                        _ => CalmBlue
                    };
                }
            }

            _notesStore = profile != null ? _storage.LoadCaregiverNotes(profile.id) : new CaregiverNotesStoreData();
            bool hasProfile = profile != null;
            if (saveNoteButton != null) saveNoteButton.interactable = hasProfile;
            RefreshNotesList();
        }

        private void HandleSaveNote()
        {
            ChildProfileData profile = ActiveProfile;
            if (profile == null)
            {
                SetText(noteFeedbackText, "Crea un perfil antes de guardar notas.", SoftCoral);
                return;
            }

            string text = noteInput != null ? noteInput.text.Trim() : string.Empty;
            if (text.Length == 0)
            {
                SetText(noteFeedbackText, "Escribe una observación breve.", SoftCoral);
                return;
            }
            if (text.Length > MaxNoteLength)
            {
                text = text.Substring(0, MaxNoteLength).Trim();
            }

            _notesStore.notes.Add(new CaregiverNoteEntry
            {
                id = Guid.NewGuid().ToString("N"),
                profileId = profile.id,
                text = text,
                createdAtUtc = DateTime.UtcNow.ToString("o")
            });
            _storage.SaveCaregiverNotes(profile.id, _notesStore);

            if (noteInput != null) noteInput.text = string.Empty;
            SetText(noteFeedbackText, "Observación guardada localmente.", SuccessGreen);
            RefreshNotesList();
            ShowToast("Nota guardada.");
        }

        private void HandleDeleteNote(string noteId)
        {
            ChildProfileData profile = ActiveProfile;
            if (profile == null || _notesStore?.notes == null) return;

            int removed = _notesStore.notes.RemoveAll(n => n != null && n.id == noteId);
            if (removed > 0)
            {
                _storage.SaveCaregiverNotes(profile.id, _notesStore);
                RefreshNotesList();
                ShowToast("Nota eliminada.");
            }
        }

        private void RefreshNotesList()
        {
            for (int i = 0; i < _spawnedNoteRows.Count; i++)
            {
                if (_spawnedNoteRows[i] != null) Destroy(_spawnedNoteRows[i]);
            }
            _spawnedNoteRows.Clear();

            bool hasNotes = _notesStore?.notes != null && _notesStore.notes.Count > 0;
            if (emptyNotesText != null) emptyNotesText.gameObject.SetActive(!hasNotes);
            if (!hasNotes || noteRowTemplate == null || notesListContainer == null) return;

            // Show newest observations first.
            for (int i = _notesStore.notes.Count - 1; i >= 0; i--)
            {
                CaregiverNoteEntry entry = _notesStore.notes[i];
                if (entry == null) continue;

                GameObject row = Instantiate(noteRowTemplate, notesListContainer);
                row.SetActive(true);
                _spawnedNoteRows.Add(row);

                var dateText = row.transform.Find("DateText")?.GetComponent<TextMeshProUGUI>();
                if (dateText != null) dateText.text = ProgressAggregator.FormatLocalDate(entry.createdAtUtc);

                var bodyText = row.transform.Find("BodyText")?.GetComponent<TextMeshProUGUI>();
                if (bodyText != null) bodyText.text = entry.text;

                var delBtn = row.transform.Find("DeleteNoteButton")?.GetComponent<CooldownButton>();
                if (delBtn != null)
                {
                    string id = entry.id;
                    delBtn.onClick.RemoveAllListeners();
                    delBtn.onClick.AddListener(() => HandleDeleteNote(id));
                }
            }
        }

        private void HandleCopySummary()
        {
            string summaryText = ProgressAggregator.BuildPlainTextSummary(ActiveProfile, _currentSummary, _notesStore?.notes);
            GUIUtility.systemCopyBuffer = summaryText;
            ShowToast("Resumen copiado al portapapeles.");
        }

        #endregion

        #region Tab 3: Settings & PIN

        private void RefreshSettingsTab()
        {
            ChildProfileData profile = ActiveProfile;
            bool hasProfile = profile != null;

            StarLevel level = hasProfile ? profile.starLevel : StarLevel.OneStar;
            SensoryMode sensory = hasProfile ? profile.sensoryMode : SensoryMode.Dinamico;
            int limitMinutes = hasProfile ? profile.sessionLimitMinutes : 0;

            _parentalConfig = _storage.LoadParentalConfig();
            GraphicQualityTier qualityTier = AppBootstrap.Instance != null
                ? AppBootstrap.Instance.CurrentQualityTier
                : (_parentalConfig.hasQualityOverride
                    ? _parentalConfig.qualityTier
                    : QualityProfilesSO.DetectDefaultTier(SystemInfo.systemMemorySize));

            HighlightIndexedButtons(starButtons, null, (int)level - 1, RewardAmber, hasProfile);
            HighlightIndexedButtons(sensoryButtons, sensoryLabels, (int)sensory, CalmBlue, hasProfile);
            HighlightIndexedButtons(qualityButtons, qualityLabels, (int)qualityTier, SuccessGreen, true);

            int timerIdx = 0;
            for (int i = 0; i < SessionTimer.AllowedLimitMinutes.Length; i++)
            {
                if (SessionTimer.AllowedLimitMinutes[i] == limitMinutes)
                {
                    timerIdx = i;
                    break;
                }
            }
            HighlightIndexedButtons(timerButtons, timerLabels, timerIdx, RewardAmber, hasProfile);

            if (hasProfile)
            {
                SetText(settingsStatusText,
                    $"Perfil: {profile.displayName}  |  {ProfileCardView.FormatStarLabel(level)}  |  Límite: {SessionTimer.FormatLimitLabel(limitMinutes)}");
            }
            else
            {
                SetText(settingsStatusText, "Crea un perfil en la pantalla inicial para ajustar sus preferencias.");
            }
        }

        private void SetStarLevel(StarLevel level)
        {
            ChildProfileData profile = ActiveProfile;
            if (profile == null) return;

            profile.starLevel = level;
            PersistActiveProfile();
            if (activeProfileStars != null) activeProfileStars.SetLevel(level);
            RefreshSettingsTab();
            ShowToast($"Nivel actualizado: {ProfileCardView.FormatStarLabel(level)}");
        }

        private void SetSensoryMode(SensoryMode mode)
        {
            ChildProfileData profile = ActiveProfile;
            if (profile == null) return;

            profile.sensoryMode = mode;
            PersistActiveProfile();

            SensoryPreset preset = ActivityProfileHelper.ResolveSensoryPreset(mode, fallbackSensoryPresets);
            AudioManager.EnsureInstance().ApplySensoryPreset(preset);
            RefreshSettingsTab();
            ShowToast($"Modo sensorial: {FormatSensory(mode)}");
        }

        private void SetQualityTier(GraphicQualityTier tier)
        {
            if (AppBootstrap.Instance != null)
            {
                AppBootstrap.Instance.SaveAndApplyQuality(tier);
            }
            else
            {
                QualityProfile qp = fallbackQualityProfiles != null
                    ? fallbackQualityProfiles.GetProfile(tier)
                    : QualityProfilesSO.GetDefaultProfile(tier);
                Application.targetFrameRate = qp.targetFrameRate;
                QualitySettings.antiAliasing = qp.msaaSamples;
                QualitySettings.shadows = qp.enableSoftShadows ? ShadowQuality.All : ShadowQuality.Disable;

                _parentalConfig = _storage.LoadParentalConfig();
                _parentalConfig.hasQualityOverride = true;
                _parentalConfig.qualityTier = tier;
                _storage.SaveParentalConfig(_parentalConfig);
            }

            RefreshSettingsTab();
            ShowToast($"Calidad gráfica: {tier}");
        }

        private void SetSessionLimit(int minutes)
        {
            ChildProfileData profile = ActiveProfile;
            if (profile == null) return;

            profile.sessionLimitMinutes = minutes;
            PersistActiveProfile();
            SessionTimer.EnsureInstance().ConfigureForProfile(profile, true);
            RefreshSettingsTab();
            ShowToast($"Límite de sesión: {SessionTimer.FormatLimitLabel(minutes)}");
        }

        private void PersistActiveProfile()
        {
            ChildProfileData profile = ActiveProfile;
            if (profile == null || _storage == null) return;

            _storage.SaveProfiles(_profilesStore);
            AppBootstrap.Instance?.SetActiveProfile(profile);
        }

        private void HandleChangePin()
        {
            _parentalConfig = _storage.LoadParentalConfig();
            if (!_parentalConfig.hasPinConfigured || string.IsNullOrEmpty(_parentalConfig.salt))
            {
                SetText(pinFeedbackText, "Aún no hay un PIN configurado. Configúralo desde Zona Cuidador.", SoftCoral);
                return;
            }

            string current = currentPinInput != null ? currentPinInput.text.Trim() : string.Empty;
            string next = newPinInput != null ? newPinInput.text.Trim() : string.Empty;
            string confirm = confirmNewPinInput != null ? confirmNewPinInput.text.Trim() : string.Empty;

            if (!ParentalSecurity.VerifyHash(_parentalConfig.salt, current, _parentalConfig.pinHash))
            {
                SetText(pinFeedbackText, "El PIN actual no coincide.", SoftCoral);
                return;
            }
            if (!ParentalSecurity.IsValidPin(next))
            {
                SetText(pinFeedbackText, "El nuevo PIN debe tener exactamente 4 números.", SoftCoral);
                return;
            }
            if (next != confirm)
            {
                SetText(pinFeedbackText, "Los dos PIN nuevos no coinciden.", SoftCoral);
                return;
            }

            // Preserve existing salt so offline security question hashes remain valid.
            _parentalConfig.pinHash = ParentalSecurity.ComputeHash(_parentalConfig.salt, next);
            _storage.SaveParentalConfig(_parentalConfig);

            if (currentPinInput != null) currentPinInput.text = string.Empty;
            if (newPinInput != null) newPinInput.text = string.Empty;
            if (confirmNewPinInput != null) confirmNewPinInput.text = string.Empty;

            SetText(pinFeedbackText, "PIN actualizado correctamente.", SuccessGreen);
            ShowToast("PIN parental actualizado.");
        }

        #endregion

        private void StartCaregiverTour()
        {
            if (guidedTourController == null) return;
            SensoryMode mode = ActiveProfile != null ? ActiveProfile.sensoryMode : SensoryMode.Dinamico;
            guidedTourController.StartTour(
                mode,
                () =>
                {
                    _parentalConfig = _storage.LoadParentalConfig();
                    _parentalConfig.hasCompletedCaregiverTour = true;
                    _storage.SaveParentalConfig(_parentalConfig);
                },
                null,
                tabIdx =>
                {
                    if (tabIdx >= 0) SelectTab(tabIdx);
                });
        }

        private void ShowToast(string message)
        {
            if (toastRoot == null || toastText == null) return;
            toastText.text = message;
            toastRoot.SetActive(true);
            _toastTimer = ToastDurationSeconds;
        }

        private static void SetTabButtonStyle(CooldownButton btn, TextMeshProUGUI lbl, bool active)
        {
            if (btn != null && btn.targetGraphic != null)
            {
                btn.targetGraphic.color = active ? CalmBlue : SurfaceWarm;
            }
            if (lbl != null)
            {
                lbl.color = active ? TextLight : TextMain;
            }
        }

        private static void HighlightIndexedButtons(
            CooldownButton[] buttons,
            TextMeshProUGUI[] labels,
            int activeIndex,
            Color activeColor,
            bool interactable)
        {
            if (buttons == null) return;
            for (int i = 0; i < buttons.Length; i++)
            {
                bool active = i == activeIndex;
                if (buttons[i] != null)
                {
                    buttons[i].interactable = interactable;
                    if (buttons[i].targetGraphic != null)
                    {
                        buttons[i].targetGraphic.color = active ? activeColor : SurfaceWarm;
                    }
                }
                if (labels != null && i < labels.Length && labels[i] != null)
                {
                    labels[i].color = active ? (activeColor == RewardAmber ? TextMain : TextLight) : TextMain;
                }
            }
        }

        private static void SetText(TextMeshProUGUI label, string value, Color? color = null)
        {
            if (label == null) return;
            label.text = value;
            if (color.HasValue) label.color = color.Value;
        }

        private static string FormatSensory(SensoryMode mode) => mode switch
        {
            SensoryMode.Dinamico => "Dinámico",
            SensoryMode.Equilibrado => "Equilibrado",
            SensoryMode.CalmaTotal => "Calma Total",
            _ => "Dinámico"
        };
    }
}
