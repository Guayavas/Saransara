using System.Collections;
using HablaConmigo.Data;
using HablaConmigo.Sync;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HablaConmigo.Core
{
    public class AppBootstrap : MonoBehaviour
    {
        public static AppBootstrap Instance { get; private set; }

        [SerializeField] private QualityProfilesSO qualityProfiles;
        [SerializeField] private SensoryPresetsSO sensoryPresets;
        [SerializeField] private bool autoLoadProfileSelectOnBoot = true;
        [SerializeField] private Slider bootProgressSlider;
        [SerializeField] private TextMeshProUGUI bootProgressText;
        [SerializeField] private float minSplashDisplaySeconds = 1.6f;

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
                StartCoroutine(LoadProfileSelectWithProgress());
            }
        }

        public static float ComputeBootProgress(float asyncProgress, float elapsedSeconds, float minDurationSeconds)
        {
            float realProgress = Mathf.Clamp01(asyncProgress / 0.9f);
            float timeProgress = minDurationSeconds > 0f ? Mathf.Clamp01(elapsedSeconds / minDurationSeconds) : 1f;
            return Mathf.Min(realProgress, timeProgress);
        }

        private IEnumerator LoadProfileSelectWithProgress()
        {
            UpdateBootProgressUI(0f);

            if (!SceneRouter.CanLoad(SceneNames.ProfileSelect))
            {
                Debug.LogWarning($"[AppBootstrap] La escena '{SceneNames.ProfileSelect}' no está en Build Settings.");
                yield break;
            }

            AsyncOperation op = SceneManager.LoadSceneAsync(SceneNames.ProfileSelect);
            if (op == null)
            {
                SceneRouter.GoToProfileSelect();
                yield break;
            }

            op.allowSceneActivation = false;
            float elapsed = 0f;

            while (elapsed < minSplashDisplaySeconds || op.progress < 0.9f)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = ComputeBootProgress(op.progress, elapsed, minSplashDisplaySeconds);
                UpdateBootProgressUI(progress);
                yield return null;
            }

            UpdateBootProgressUI(1f);
            yield return new WaitForSecondsRealtime(0.12f);

            // Clear scene-local UI references before transitioning away from 00_Boot.
            bootProgressSlider = null;
            bootProgressText = null;
            op.allowSceneActivation = true;
        }

        private void UpdateBootProgressUI(float progress01)
        {
            float clamped = Mathf.Clamp01(progress01);
            if (bootProgressSlider != null)
            {
                bootProgressSlider.value = clamped;
            }
            if (bootProgressText != null)
            {
                bootProgressText.text = $"{Mathf.RoundToInt(clamped * 100f)}%";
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
