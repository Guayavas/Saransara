using HablaConmigo.Data;
using HablaConmigo.Sync;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HablaConmigo.Core
{
    public class AppBootstrap : MonoBehaviour
    {
        public static AppBootstrap Instance { get; private set; }

        [SerializeField] private QualityProfilesSO qualityProfiles;
        [SerializeField] private SensoryPresetsSO sensoryPresets;
        [SerializeField] private bool autoLoadProfileSelectOnBoot = true;

        public IProgressSyncService SyncService { get; private set; }
        public LocalStorageService Storage { get; private set; }
        public ChildProfileData ActiveProfile { get; private set; }
        public GraphicQualityTier CurrentQualityTier { get; private set; }
        public QualityProfile ActiveQualityProfile { get; private set; }
        public SensoryPresetsSO SensoryPresets => sensoryPresets;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            EnforceLandscape();
            Storage = new LocalStorageService();
            SyncService = new NoOpSyncService();

            ParentalConfigData cfg = Storage.LoadParentalConfig();
            GraphicQualityTier initialTier = cfg != null && cfg.hasQualityOverride
                ? cfg.qualityTier
                : QualityProfilesSO.DetectDefaultTier(SystemInfo.systemMemorySize);
            ApplyQuality(initialTier);
            SessionTimer.EnsureInstance();
        }

        private void Start()
        {
            if (autoLoadProfileSelectOnBoot && SceneManager.GetActiveScene().name == SceneNames.Boot)
            {
                SceneRouter.GoToProfileSelect();
            }
        }

        public void SetActiveProfile(ChildProfileData profile)
        {
            ActiveProfile = profile;
            if (profile != null && Storage != null)
            {
                var store = Storage.LoadProfiles();
                if (store.lastSelectedProfileId != profile.id)
                {
                    store.lastSelectedProfileId = profile.id;
                    Storage.SaveProfiles(store);
                }
            }
        }

        public void ApplyQuality(GraphicQualityTier tier)
        {
            var profile = qualityProfiles != null
                ? qualityProfiles.GetProfile(tier)
                : QualityProfilesSO.GetDefaultProfile(tier);

            CurrentQualityTier = profile.tier;
            ActiveQualityProfile = profile;
            Application.targetFrameRate = profile.targetFrameRate;
            QualitySettings.antiAliasing = profile.msaaSamples;
            QualitySettings.shadows = profile.enableSoftShadows ? ShadowQuality.All : ShadowQuality.Disable;
            // shortcut: URP renderScale toggle is not applied yet, wire UniversalRenderPipelineAsset once URP Mobile is installed.
        }

        public void SaveAndApplyQuality(GraphicQualityTier tier)
        {
            ApplyQuality(tier);
            if (Storage == null) return;
            ParentalConfigData cfg = Storage.LoadParentalConfig();
            cfg.hasQualityOverride = true;
            cfg.qualityTier = tier;
            Storage.SaveParentalConfig(cfg);
        }

        private static void EnforceLandscape()
        {
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.orientation = ScreenOrientation.AutoRotation;
        }
    }
}
