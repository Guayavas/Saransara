using HablaConmigo.Data;
using HablaConmigo.Sync;
using UnityEngine;

namespace HablaConmigo.Core
{
    public class AppBootstrap : MonoBehaviour
    {
        public static AppBootstrap Instance { get; private set; }

        [SerializeField] private QualityProfilesSO qualityProfiles;
        [SerializeField] private SensoryPresetsSO sensoryPresets;

        public IProgressSyncService SyncService { get; private set; }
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
            SyncService = new NoOpSyncService();
            ApplyQuality(QualityProfilesSO.DetectDefaultTier(SystemInfo.systemMemorySize));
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
            // shortcut: URP renderScale and soft shadow toggle are not applied yet, wire UniversalRenderPipelineAsset once URP Mobile is installed.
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
