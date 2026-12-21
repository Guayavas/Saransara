using System;
using System.Collections.Generic;
using HablaConmigo.Caregiver;
using HablaConmigo.Core;
using HablaConmigo.Data;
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

        [Header("Profiles List")]
        [SerializeField] private Transform profileListContainer;
        [SerializeField] private ProfileCardView profileCardTemplate;
        [SerializeField] private Text emptyStateText;
        [SerializeField] private Text statusBannerText;
        [SerializeField] private CooldownButton openCreateProfileButton;
        [SerializeField] private CooldownButton caregiverZoneButton;

        [Header("Create Profile Modal")]
        [SerializeField] private GameObject createModalRoot;
        [SerializeField] private InputField newProfileNameInput;
        [SerializeField] private CooldownButton newStar1Button;
        [SerializeField] private CooldownButton newStar2Button;
        [SerializeField] private CooldownButton newStar3Button;
        [SerializeField] private Text createFeedbackText;
        [SerializeField] private CooldownButton createConfirmButton;
        [SerializeField] private CooldownButton createCancelButton;

        [Header("Parental Gate")]
        [SerializeField] private ParentalGateController parentalGate;

        private readonly List<ProfileCardView> _spawnedCards = new List<ProfileCardView>();
        private LocalStorageService _storage;
        private ProfilesStoreData _profilesStore;
        private ParentalConfigData _parentalConfig;
        private StarLevel _newProfileStarLevel = StarLevel.OneStar;

        private void Start()
        {
            _storage = AppBootstrap.Instance != null && AppBootstrap.Instance.Storage != null
                ? AppBootstrap.Instance.Storage
                : new LocalStorageService();

            _profilesStore = _storage.LoadProfiles();
            _parentalConfig = _storage.LoadParentalConfig();

            if (profileCardTemplate != null) profileCardTemplate.gameObject.SetActive(false);
            if (createModalRoot != null) createModalRoot.SetActive(false);

            BindButtons();

            if (parentalGate != null)
            {
                parentalGate.Initialize(_storage, ShowGuideModal);
            }

            if (guideModalRoot != null)
            {
                guideModalRoot.SetActive(!_parentalConfig.hasSeenCaregiverGuide);
            }

            RefreshProfileList();
        }

        private void BindButtons()
        {
            if (guideConfirmButton != null) guideConfirmButton.onClick.AddListener(HandleGuideConfirmed);
            if (openCreateProfileButton != null) openCreateProfileButton.onClick.AddListener(OpenCreateModal);
            if (caregiverZoneButton != null) caregiverZoneButton.onClick.AddListener(OpenCaregiverZone);

            if (newStar1Button != null) newStar1Button.onClick.AddListener(() => SetNewProfileStarLevel(StarLevel.OneStar));
            if (newStar2Button != null) newStar2Button.onClick.AddListener(() => SetNewProfileStarLevel(StarLevel.TwoStars));
            if (newStar3Button != null) newStar3Button.onClick.AddListener(() => SetNewProfileStarLevel(StarLevel.ThreeStars));
            if (createConfirmButton != null) createConfirmButton.onClick.AddListener(HandleCreateProfile);
            if (createCancelButton != null) createCancelButton.onClick.AddListener(CloseCreateModal);
        }

        private void ShowGuideModal()
        {
            if (guideModalRoot != null) guideModalRoot.SetActive(true);
        }

        private void HandleGuideConfirmed()
        {
            _parentalConfig = _storage.LoadParentalConfig();
            _parentalConfig.hasSeenCaregiverGuide = true;
            _storage.SaveParentalConfig(_parentalConfig);
            if (guideModalRoot != null) guideModalRoot.SetActive(false);
        }

        private void OpenCaregiverZone()
        {
            if (parentalGate != null)
            {
                parentalGate.Open();
            }
        }

        private void OpenCreateModal()
        {
            if (newProfileNameInput != null) newProfileNameInput.text = string.Empty;
            if (createFeedbackText != null) createFeedbackText.text = string.Empty;
            SetNewProfileStarLevel(StarLevel.OneStar);
            if (createModalRoot != null) createModalRoot.SetActive(true);
        }

        private void CloseCreateModal()
        {
            if (createModalRoot != null) createModalRoot.SetActive(false);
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

            SetStatus($"¡Hola, {profile.displayName}! Nivel {ProfileCardView.FormatStarLabel(profile.starLevel)} listo. (El Hub de juegos se agrega en Sprint 2)");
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
                card.Bind(profile, isSelected, HandleSelectProfile, HandleChangeStarLevel);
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
