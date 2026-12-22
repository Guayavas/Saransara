using HablaConmigo.Audio;
using HablaConmigo.Caregiver;
using HablaConmigo.Data;
using HablaConmigo.UI;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HablaConmigo.Core
{
    public class SessionTimer : MonoBehaviour
    {
        public static readonly int[] AllowedLimitMinutes = { 0, 10, 15, 20, 30 };

        public static SessionTimer Instance { get; private set; }

        [Header("Warm Rest Overlay (configured in 00_Boot)")]
        [SerializeField] private GameObject overlayRoot;
        [SerializeField] private TextMeshProUGUI headlineText;
        [SerializeField] private TextMeshProUGUI subtitleText;
        [SerializeField] private CooldownButton unlockExtendButton;
        [SerializeField] private CooldownButton backToProfilesButton;
        [SerializeField] private GameObject extendPanelRoot;
        [SerializeField] private CooldownButton extend10Button;
        [SerializeField] private CooldownButton extend15Button;
        [SerializeField] private CooldownButton disableTodayButton;
        [SerializeField] private CooldownButton goCaregiverButton;
        [SerializeField] private ParentalGateController parentalGate;

        private string _activeProfileId = string.Empty;
        private float _limitSeconds;
        private float _elapsedSeconds;
        private bool _isExpired;
        private bool _isGameplayActive;
        private bool _listenersBound;

        public bool IsExpired => _isExpired;
        public float ElapsedSeconds => _elapsedSeconds;
        public float LimitSeconds => _limitSeconds;
        public float RemainingSeconds => _limitSeconds > 0f ? Mathf.Max(0f, _limitSeconds - _elapsedSeconds) : -1f;

        public static SessionTimer EnsureInstance()
        {
            if (Instance != null) return Instance;

            var existing = FindObjectOfType<SessionTimer>(true);
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            var go = new GameObject("SessionTimer");
            return go.AddComponent<SessionTimer>();
        }

        public static bool IsGameplayScene(string sceneName)
        {
            return sceneName == SceneNames.KidHub
                || sceneName == SceneNames.ActivityCards
                || sceneName == SceneNames.ActivityMagicBox
                || sceneName == SceneNames.ActivityBuildAction
                || sceneName == SceneNames.ActivityStories;
        }

        public static string FormatLimitLabel(int minutes) =>
            minutes <= 0 ? "Desactivado" : $"{minutes} min";

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            BindButtonsOnce();
            HideOverlay();

            SceneManager.sceneLoaded += HandleSceneLoaded;
            _isGameplayActive = IsGameplayScene(SceneManager.GetActiveScene().name);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                SceneManager.sceneLoaded -= HandleSceneLoaded;
                Instance = null;
            }
        }

        private void Update()
        {
            if (!_isGameplayActive || _isExpired) return;
            Tick(Time.unscaledDeltaTime);
        }

        public void ConfigureForProfile(ChildProfileData profile, bool resetElapsed = false)
        {
            if (profile == null)
            {
                _activeProfileId = string.Empty;
                _limitSeconds = 0f;
                _elapsedSeconds = 0f;
                _isExpired = false;
                HideOverlay();
                return;
            }

            bool profileChanged = _activeProfileId != profile.id;
            _activeProfileId = profile.id ?? string.Empty;
            _limitSeconds = Mathf.Max(0, profile.sessionLimitMinutes) * 60f;

            if (profileChanged || resetElapsed)
            {
                _elapsedSeconds = 0f;
                _isExpired = false;
                HideOverlay();
            }
            else if (_limitSeconds <= 0f || _elapsedSeconds < _limitSeconds)
            {
                _isExpired = false;
                HideOverlay();
            }
        }

        public void Tick(float deltaSeconds)
        {
            if (_limitSeconds <= 0f || _isExpired || deltaSeconds <= 0f) return;

            _elapsedSeconds += deltaSeconds;
            if (_elapsedSeconds >= _limitSeconds)
            {
                _elapsedSeconds = _limitSeconds;
                TriggerRestOverlay();
            }
        }

        public void ExtendMinutes(int extraMinutes)
        {
            if (extraMinutes <= 0) return;
            _limitSeconds = _elapsedSeconds + extraMinutes * 60f;
            _isExpired = false;
            HideOverlay();
        }

        public void DisableForCurrentSession()
        {
            _limitSeconds = 0f;
            _isExpired = false;
            HideOverlay();
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _isGameplayActive = IsGameplayScene(scene.name);

            if (!_isGameplayActive)
            {
                // Pause counting and hide rest overlay outside child gameplay scenes.
                HideOverlay();
                return;
            }

            if (AppBootstrap.Instance != null && AppBootstrap.Instance.ActiveProfile != null)
            {
                ConfigureForProfile(AppBootstrap.Instance.ActiveProfile, false);
            }

            if (_isExpired)
            {
                ShowRestOverlay();
            }
        }

        private void TriggerRestOverlay()
        {
            _isExpired = true;
            // Warm predictable pause: stop active voice immediately, zero harsh sounds.
            AudioManager.Instance?.StopVoice();
            ShowRestOverlay();
        }

        private void ShowRestOverlay()
        {
            if (overlayRoot == null)
            {
                if (Application.isPlaying)
                {
                    Debug.LogWarning("[SessionTimer] Tiempo completado, pero no hay overlay asignado. Ejecuta HablaConmigo/Sprint 5/Crear y Configurar Escenas.");
                }
                return;
            }

            if (headlineText != null) headlineText.text = "¡Muy bien por hoy!";
            if (subtitleText != null) subtitleText.text = "Hora de descansar. Jugaste muy bien.";
            if (extendPanelRoot != null) extendPanelRoot.SetActive(false);
            if (unlockExtendButton != null) unlockExtendButton.gameObject.SetActive(true);
            overlayRoot.SetActive(true);
        }

        private void HideOverlay()
        {
            if (extendPanelRoot != null) extendPanelRoot.SetActive(false);
            if (parentalGate != null) parentalGate.Close();
            if (overlayRoot != null) overlayRoot.SetActive(false);
        }

        private void BindButtonsOnce()
        {
            if (_listenersBound) return;
            _listenersBound = true;

            if (unlockExtendButton != null) unlockExtendButton.onClick.AddListener(HandleRequestUnlock);
            if (backToProfilesButton != null) backToProfilesButton.onClick.AddListener(HandleBackToProfiles);
            if (extend10Button != null) extend10Button.onClick.AddListener(() => ExtendMinutes(10));
            if (extend15Button != null) extend15Button.onClick.AddListener(() => ExtendMinutes(15));
            if (disableTodayButton != null) disableTodayButton.onClick.AddListener(DisableForCurrentSession);
            if (goCaregiverButton != null) goCaregiverButton.onClick.AddListener(HandleGoCaregiver);
        }

        private void HandleRequestUnlock()
        {
            ParentalGateController gate = parentalGate != null ? parentalGate : FindObjectOfType<ParentalGateController>(true);
            if (gate == null)
            {
                Debug.LogWarning("[SessionTimer] No hay ParentalGateController disponible para desbloquear.");
                return;
            }

            LocalStorageService storage = AppBootstrap.Instance != null && AppBootstrap.Instance.Storage != null
                ? AppBootstrap.Instance.Storage
                : new LocalStorageService();

            gate.Initialize(storage, null);
            gate.OpenForAction(ShowExtendPanel);
        }

        private void ShowExtendPanel()
        {
            if (unlockExtendButton != null) unlockExtendButton.gameObject.SetActive(false);
            if (extendPanelRoot != null) extendPanelRoot.SetActive(true);
        }

        private void HandleBackToProfiles()
        {
            HideOverlay();
            SceneRouter.GoToProfileSelect();
        }

        private void HandleGoCaregiver()
        {
            HideOverlay();
            SceneRouter.GoToCaregiverPanel(SceneNames.ProfileSelect);
        }
    }
}
