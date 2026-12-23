using System;
using System.Collections.Generic;
using HablaConmigo.Audio;
using HablaConmigo.Caregiver;
using HablaConmigo.Core;
using HablaConmigo.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HablaConmigo.UI
{
    public class ProfileSelectController : MonoBehaviour
    {
        private const int MaxProfileNameLength = 24;
        private static readonly Color ActiveStarColor = new Color(0.965f, 0.722f, 0.298f, 1f); // #F6B84C
        private static readonly Color InactiveStarColor = new Color(0.867f, 0.839f, 0.780f, 1f); // #DDD6C7

        [Header("Caregiver First-Time Guide")]
        [SerializeField] private GameObject guideModalRoot;
        [SerializeField] private CooldownButton guideConfirmButton;

        [Header("Quick Guide & Guided Tour (QA-4)")]
        [SerializeField] private CooldownButton quickGuideButton;
        [SerializeField] private QuickGuideController quickGuideController;
        [SerializeField] private GuidedTourController guidedTourController;

        [Header("Profiles List")]
        [SerializeField] private Transform profileListContainer;
        [SerializeField] private ProfileCardView profileCardTemplate;
        [SerializeField] private TextMeshProUGUI emptyStateText;
        [SerializeField] private TextMeshProUGUI statusBannerText;
        [SerializeField] private CooldownButton openCreateProfileButton;
        [SerializeField] private CooldownButton caregiverZoneButton;

        [Header("Create / Edit Profile Modal")]
        [SerializeField] private GameObject createModalRoot;
        [SerializeField] private TextMeshProUGUI createModalTitleText;
        [SerializeField] private TMP_InputField newProfileNameInput;
        [SerializeField] private CooldownButton newStar1Button;
        [SerializeField] private CooldownButton newStar2Button;
        [SerializeField] private CooldownButton newStar3Button;
        [SerializeField] private TextMeshProUGUI createFeedbackText;
        [SerializeField] private CooldownButton createConfirmButton;
        [SerializeField] private CooldownButton createCancelButton;

        [Header("Delete Profile Modal")]
        [SerializeField] private GameObject deleteModalRoot;
        [SerializeField] private TextMeshProUGUI deleteMessageText;
        [SerializeField] private CooldownButton deleteConfirmButton;
        [SerializeField] private CooldownButton deleteCancelButton;

        [Header("Parental Gate")]
        [SerializeField] private ParentalGateController parentalGate;

        private readonly List<ProfileCardView> _spawnedCards = new List<ProfileCardView>();
        private LocalStorageService _storage;
        private ProfilesStoreData _profilesStore;
        private ParentalConfigData _parentalConfig;
        private StarLevel _newProfileStarLevel = StarLevel.OneStar;
        private string _editingProfileId;
        private string _pendingDeleteProfileId;

        private void Start()
        {
            _storage = AppBootstrap.Instance != null && AppBootstrap.Instance.Storage != null
                ? AppBootstrap.Instance.Storage
                : new LocalStorageService();

            _profilesStore = _storage.LoadProfiles();
            _parentalConfig = _storage.LoadParentalConfig();

            if (profileCardTemplate != null) profileCardTemplate.gameObject.SetActive(false);
            if (createModalRoot != null) createModalRoot.SetActive(false);
            if (deleteModalRoot != null) deleteModalRoot.SetActive(false);

            BindButtons();

            if (parentalGate != null)
            {
                parentalGate.Initialize(_storage, ShowGuideModal);
            }

            if (quickGuideController != null)
            {
                quickGuideController.Configure(HandleStartTourFromGuide, HandleGuideConfirmed);
            }

            RefreshProfileList();

            SensoryMode initialMode = ResolveInitialSensoryMode();
            AudioManager.EnsureInstance().ApplySensoryMode(initialMode);

            if (!_parentalConfig.hasSeenCaregiverGuide)
            {
                if (quickGuideController != null)
                {
                    quickGuideController.Open(0);
                }
                else if (guideModalRoot != null)
                {
                    guideModalRoot.SetActive(true);
                }
            }
            else if (guideModalRoot != null)
            {
                guideModalRoot.SetActive(false);
            }

            if (_parentalConfig.hasSeenCaregiverGuide && !_parentalConfig.hasCompletedHomeTour && guidedTourController != null)
            {
                StartHomeTour();
            }
        }

        private void BindButtons()
        {
            if (guideConfirmButton != null) guideConfirmButton.onClick.AddListener(HandleGuideConfirmed);
            if (quickGuideButton != null) quickGuideButton.onClick.AddListener(() => ShowGuideModal());
            if (openCreateProfileButton != null) openCreateProfileButton.onClick.AddListener(OpenCreateModal);
            if (caregiverZoneButton != null) caregiverZoneButton.onClick.AddListener(OpenCaregiverZone);

            if (newStar1Button != null) newStar1Button.onClick.AddListener(() => SetNewProfileStarLevel(StarLevel.OneStar));
            if (newStar2Button != null) newStar2Button.onClick.AddListener(() => SetNewProfileStarLevel(StarLevel.TwoStars));
            if (newStar3Button != null) newStar3Button.onClick.AddListener(() => SetNewProfileStarLevel(StarLevel.ThreeStars));
            if (createConfirmButton != null) createConfirmButton.onClick.AddListener(HandleCreateProfile);
            if (createCancelButton != null) createCancelButton.onClick.AddListener(CloseCreateModal);
            if (deleteConfirmButton != null) deleteConfirmButton.onClick.AddListener(HandleConfirmDeleteProfile);
            if (deleteCancelButton != null) deleteCancelButton.onClick.AddListener(CloseDeleteModal);
        }

        private void ShowGuideModal()
        {
            if (quickGuideController != null)
            {
                quickGuideController.Open(0);
                return;
            }
            if (guideModalRoot != null) guideModalRoot.SetActive(true);
        }

        private void HandleGuideConfirmed()
        {
            _parentalConfig = _storage.LoadParentalConfig();
            _parentalConfig.hasSeenCaregiverGuide = true;
            _storage.SaveParentalConfig(_parentalConfig);
            if (guideModalRoot != null) guideModalRoot.SetActive(false);

            if (!_parentalConfig.hasCompletedHomeTour && guidedTourController != null && !guidedTourController.IsActive)
            {
                StartHomeTour();
            }
        }

        private void HandleStartTourFromGuide()
        {
            _parentalConfig = _storage.LoadParentalConfig();
            if (!_parentalConfig.hasSeenCaregiverGuide)
            {
                _parentalConfig.hasSeenCaregiverGuide = true;
                _storage.SaveParentalConfig(_parentalConfig);
            }
            StartHomeTour();
        }

        private void StartHomeTour()
        {
            if (guidedTourController == null) return;
            guidedTourController.StartTour(
                ResolveInitialSensoryMode(),
                () =>
                {
                    _parentalConfig = _storage.LoadParentalConfig();
                    _parentalConfig.hasCompletedHomeTour = true;
                    _storage.SaveParentalConfig(_parentalConfig);
                },
                stepIdx =>
                {
                    if (stepIdx == 1 && _spawnedCards.Count > 0 && _spawnedCards[0] != null)
                    {
                        var starView = _spawnedCards[0].GetComponentInChildren<StarIndicatorView>();
                        if (starView != null) return starView.GetComponent<RectTransform>();
                    }
                    return null;
                });
        }

        private SensoryMode ResolveInitialSensoryMode()
        {
            if (_profilesStore?.profiles != null && _profilesStore.profiles.Count > 0)
            {
                ChildProfileData last = _profilesStore.profiles.Find(p => p.id == _profilesStore.lastSelectedProfileId) ?? _profilesStore.profiles[0];
                if (last != null) return last.sensoryMode;
            }
            return SensoryMode.Dinamico;
        }

        private void OpenCaregiverZone()
        {
            if (parentalGate != null)
            {
                SceneRouter.SetCaregiverReturnScene(SceneNames.ProfileSelect);
                parentalGate.Open();
            }
        }

        private void OpenCreateModal()
        {
            _editingProfileId = null;
            if (createModalTitleText != null) createModalTitleText.text = "Nuevo perfil";
            if (newProfileNameInput != null) newProfileNameInput.text = string.Empty;
            if (createFeedbackText != null) createFeedbackText.text = string.Empty;
            SetNewProfileStarLevel(StarLevel.OneStar);
            if (createModalRoot != null) createModalRoot.SetActive(true);
        }

        private void OpenEditModal(string profileId)
        {
            ChildProfileData profile = FindProfile(profileId);
            if (profile == null) return;

            _editingProfileId = profile.id;
            if (createModalTitleText != null) createModalTitleText.text = "Editar perfil";
            if (newProfileNameInput != null) newProfileNameInput.text = profile.displayName;
            if (createFeedbackText != null) createFeedbackText.text = string.Empty;
            SetNewProfileStarLevel(profile.starLevel);
            if (createModalRoot != null) createModalRoot.SetActive(true);
        }

        private void CloseCreateModal()
        {
            _editingProfileId = null;
            if (createModalRoot != null) createModalRoot.SetActive(false);
        }

        private void OpenDeleteModal(string profileId)
        {
            ChildProfileData profile = FindProfile(profileId);
            if (profile == null) return;

            _pendingDeleteProfileId = profile.id;
            if (deleteMessageText != null)
            {
                deleteMessageText.text = $"¿Eliminar el perfil '{profile.displayName}'?\nEsta acción no se puede deshacer.";
            }
            if (deleteModalRoot != null) deleteModalRoot.SetActive(true);
        }

        private void CloseDeleteModal()
        {
            _pendingDeleteProfileId = null;
            if (deleteModalRoot != null) deleteModalRoot.SetActive(false);
        }

        private void HandleRequestEditProfile(string profileId)
        {
            if (FindProfile(profileId) == null) return;
            RequestCaregiverAuthorization(() => OpenEditModal(profileId));
        }

        private void HandleRequestDeleteProfile(string profileId)
        {
            if (FindProfile(profileId) == null) return;
            RequestCaregiverAuthorization(() => OpenDeleteModal(profileId));
        }

        private void RequestCaregiverAuthorization(Action onAuthorized)
        {
            if (parentalGate == null)
            {
                SetStatus("Zona Cuidador no disponible.");
                return;
            }

            parentalGate.OpenForAction(onAuthorized);
        }

        private void SetNewProfileStarLevel(StarLevel level)
        {
            _newProfileStarLevel = level;
            SetButtonColor(newStar1Button, level == StarLevel.OneStar ? ActiveStarColor : InactiveStarColor);
            SetButtonColor(newStar2Button, level == StarLevel.TwoStars ? ActiveStarColor : InactiveStarColor);
            SetButtonColor(newStar3Button, level == StarLevel.ThreeStars ? ActiveStarColor : InactiveStarColor);
        }

        private void HandleCreateProfile()
        {
            string trimmedName = newProfileNameInput != null ? newProfileNameInput.text.Trim() : string.Empty;
            if (trimmedName.Length == 0)
            {
                if (createFeedbackText != null) createFeedbackText.text = "Escribe un nombre corto para el perfil.";
                return;
            }
            if (trimmedName.Length > MaxProfileNameLength)
            {
                trimmedName = trimmedName.Substring(0, MaxProfileNameLength).Trim();
            }

            if (!string.IsNullOrEmpty(_editingProfileId))
            {
                ChildProfileData existing = FindProfile(_editingProfileId);
                if (existing != null)
                {
                    existing.displayName = trimmedName;
                    existing.starLevel = _newProfileStarLevel;
                    _storage.SaveProfiles(_profilesStore);
                    if (AppBootstrap.Instance != null && AppBootstrap.Instance.ActiveProfile != null && AppBootstrap.Instance.ActiveProfile.id == existing.id)
                    {
                        AppBootstrap.Instance.SetActiveProfile(existing);
                    }

                    CloseCreateModal();
                    RefreshProfileList();
                    SetStatus($"Perfil '{existing.displayName}' actualizado.");
                    return;
                }
            }

            var profile = new ChildProfileData
            {
                id = Guid.NewGuid().ToString("N"),
                displayName = trimmedName,
                starLevel = _newProfileStarLevel,
                sensoryMode = SensoryMode.Dinamico,
                createdAtUtc = DateTime.UtcNow.ToString("o")
            };

            _profilesStore.profiles.Add(profile);
            _profilesStore.lastSelectedProfileId = profile.id;
            _storage.SaveProfiles(_profilesStore);

            CloseCreateModal();
            RefreshProfileList();
            SetStatus($"Perfil '{profile.displayName}' creado ({ProfileCardView.FormatStarLabel(profile.starLevel)}).");
        }

        private void HandleConfirmDeleteProfile()
        {
            string deletedId = _pendingDeleteProfileId;
            ChildProfileData target = FindProfile(deletedId);
            if (target == null)
            {
                CloseDeleteModal();
                return;
            }

            string deletedName = target.displayName;
            _profilesStore.profiles.Remove(target);

            // Cleanly remove profile-scoped local photos, audio recordings, custom cards, notes and progress.
            new MediaFileManager(_storage.DataDirectory).DeleteProfileMedia(deletedId);
            _storage.DeleteProfileAssociatedData(deletedId);

            ChildProfileData nextProfile = _profilesStore.profiles.Count > 0 ? _profilesStore.profiles[0] : null;
            if (_profilesStore.lastSelectedProfileId == deletedId)
            {
                _profilesStore.lastSelectedProfileId = nextProfile != null ? nextProfile.id : string.Empty;
            }
            if (AppBootstrap.Instance != null && AppBootstrap.Instance.ActiveProfile != null && AppBootstrap.Instance.ActiveProfile.id == deletedId)
            {
                AppBootstrap.Instance.SetActiveProfile(nextProfile);
            }

            _storage.SaveProfiles(_profilesStore);
            CloseDeleteModal();
            RefreshProfileList();
            SetStatus($"Perfil '{deletedName}' eliminado.");
        }

        private void HandleSelectProfile(string profileId)
        {
            ChildProfileData profile = FindProfile(profileId);
            if (profile == null) return;

            _profilesStore.lastSelectedProfileId = profile.id;
            _storage.SaveProfiles(_profilesStore);
            AppBootstrap.Instance?.SetActiveProfile(profile);

            RefreshProfileList();

            if (SceneRouter.CanLoad(SceneNames.KidHub))
            {
                SceneRouter.GoToKidHub();
                return;
            }

            SetStatus($"¡Hola, {profile.displayName}! {ProfileCardView.FormatStarLabel(profile.starLevel)} listo. Agrega la escena 02_KidHub en Build Settings.");
        }

        private void HandleChangeStarLevel(string profileId, StarLevel newLevel)
        {
            ChildProfileData profile = FindProfile(profileId);
            if (profile == null || profile.starLevel == newLevel) return;

            profile.starLevel = newLevel;
            _storage.SaveProfiles(_profilesStore);
            RefreshProfileList();
            SetStatus($"Nivel de {profile.displayName} actualizado a {ProfileCardView.FormatStarLabel(newLevel)}.");
        }

        private void RefreshProfileList()
        {
            for (int i = 0; i < _spawnedCards.Count; i++)
            {
                if (_spawnedCards[i] != null)
                {
                    Destroy(_spawnedCards[i].gameObject);
                }
            }
            _spawnedCards.Clear();

            bool hasProfiles = _profilesStore.profiles != null && _profilesStore.profiles.Count > 0;
            if (emptyStateText != null) emptyStateText.gameObject.SetActive(!hasProfiles);
            if (!hasProfiles || profileCardTemplate == null || profileListContainer == null) return;

            for (int i = 0; i < _profilesStore.profiles.Count; i++)
            {
                ChildProfileData profile = _profilesStore.profiles[i];
                ProfileCardView card = Instantiate(profileCardTemplate, profileListContainer);
                card.gameObject.SetActive(true);
                bool isSelected = profile.id == _profilesStore.lastSelectedProfileId;
                card.Bind(profile, isSelected, HandleSelectProfile, HandleChangeStarLevel, HandleRequestEditProfile, HandleRequestDeleteProfile);
                _spawnedCards.Add(card);
            }
        }

        private ChildProfileData FindProfile(string profileId)
        {
            if (_profilesStore?.profiles == null) return null;
            for (int i = 0; i < _profilesStore.profiles.Count; i++)
            {
                if (_profilesStore.profiles[i].id == profileId) return _profilesStore.profiles[i];
            }
            return null;
        }

        private void SetStatus(string message)
        {
            if (statusBannerText != null) statusBannerText.text = message;
        }

        private static void SetButtonColor(Button button, Color color)
        {
            if (button != null && button.targetGraphic != null)
            {
                button.targetGraphic.color = color;
            }
        }
    }
}
