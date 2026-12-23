using System;
using System.IO;
using HablaConmigo.Activities;
using HablaConmigo.Audio;
using HablaConmigo.Core;
using HablaConmigo.Data;
using HablaConmigo.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace HablaConmigo.Editor
{
    public static class SprintQA3AudioAndScenesSetup
    {
        private const int SampleRate = 22050;
        private const string MusicDir = "Assets/_Project/Art/Audio/Music";
        private const string SfxDir = "Assets/_Project/Art/Audio/SFX";
        private const string ResourcesDir = "Assets/_Project/Resources";
        private const string PaletteAssetPath = ResourcesDir + "/AudioPalette.asset";

        private const string HubMusicPath = MusicDir + "/Music_Hub.wav";
        private const string CardsMusicPath = MusicDir + "/Music_Cards.wav";
        private const string MagicBoxMusicPath = MusicDir + "/Music_MagicBox.wav";
        private const string BuildActionMusicPath = MusicDir + "/Music_BuildAction.wav";
        private const string StoriesMusicPath = MusicDir + "/Music_Stories.wav";

        private const string ButtonClickPath = SfxDir + "/SFX_ButtonClick.wav";
        private const string SuccessSfxPath = SfxDir + "/SFX_Success.wav";
        private const string BoxOpenSfxPath = SfxDir + "/SFX_BoxOpen.wav";
        private const string FanfareSfxPath = SfxDir + "/SFX_CelebrationFanfare.wav";

        private const string CardsScenePath = Sprint1SceneSetup.ScenesDir + "/03_Activity_Cards.unity";
        private const string MagicBoxScenePath = Sprint1SceneSetup.ScenesDir + "/04_Activity_MagicBox.unity";
        private const string BuildActionScenePath = Sprint1SceneSetup.ScenesDir + "/05_Activity_BuildAction.unity";
        private const string StoriesScenePath = Sprint1SceneSetup.ScenesDir + "/06_Activity_Stories.unity";

        private static readonly Color ProgressEmptyColor = new Color(0.173f, 0.227f, 0.278f, 0.24f);

        [MenuItem("HablaConmigo/Sprint QA-3/Generar Audio y Configurar Escenas")]
        public static void GenerateAudioAndConfigureScenes()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            Sprint1SceneSetup.EnsureFolder(MusicDir);
            Sprint1SceneSetup.EnsureFolder(SfxDir);
            Sprint1SceneSetup.EnsureFolder(ResourcesDir);

            GenerateSoftAudioFiles();
            AssetDatabase.Refresh();

            CreateOrUpdateAudioPalette();
            AssetDatabase.SaveAssets();
            Sprint2ArtGenerator.EnsureStarSprites(out Sprite starFilled, out Sprite starEmpty);
            Sprite roundedCard = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/UI_RoundedCard.png");

            ConfigureCardsScene(starFilled, starEmpty, roundedCard);
            ConfigureActivityCelebration(MagicBoxScenePath, "MagicBoxCanvas", typeof(MagicBoxActivityController), starFilled, roundedCard);
            ConfigureActivityCelebration(BuildActionScenePath, "BuildActionCanvas", typeof(BuildActionActivityController), starFilled, roundedCard);
            ConfigureActivityCelebration(StoriesScenePath, "StoriesCanvas", typeof(StoriesActivityController), starFilled, roundedCard);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            RunQa3SelfCheck();

            EditorUtility.DisplayDialog(
                "Habla Conmigo - Sprint QA-3",
                "Música diferenciada, SFX suaves y AudioPalette creados en Resources/AudioPalette.asset.\n\n" +
                "Tarjetas Vivas actualizada con límite de 8 tarjetas, indicador de progreso y panel de cierre.\n" +
                "Celebración reutilizable conectada en las 4 actividades.\n\n" +
                "Auto-verificación QA-3 completada sin errores.",
                "Listo");
        }

        [MenuItem("HablaConmigo/Sprint QA-3/Ejecutar Auto-Verificación")]
        public static void RunQa3SelfCheck()
        {
            // MEJ-01: Music & SFX clips exist and AudioPalette loads from Resources.
            string[] requiredClips =
            {
                HubMusicPath, CardsMusicPath, MagicBoxMusicPath, BuildActionMusicPath, StoriesMusicPath,
                ButtonClickPath, SuccessSfxPath, BoxOpenSfxPath, FanfareSfxPath
            };
            foreach (string path in requiredClips)
            {
                AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                Assert(clip != null, $"Falta clip de audio generado: '{path}'.");
            }

            AudioPaletteSO palette = Resources.Load<AudioPaletteSO>(AudioManager.DefaultPaletteResourcePath);
            Assert(palette != null, "AudioPalette.asset debe existir en Assets/_Project/Resources/.");
            Assert(palette.GetMusicForScene(SceneNames.ProfileSelect) != null, "Falta música de ProfileSelect.");
            Assert(palette.GetMusicForScene(SceneNames.KidHub) != null, "Falta música de KidHub.");
            Assert(palette.GetMusicForScene(SceneNames.ActivityCards) != null, "Falta música de Tarjetas Vivas.");
            Assert(palette.GetMusicForScene(SceneNames.ActivityMagicBox) != null, "Falta música de Caja Mágica.");
            Assert(palette.GetMusicForScene(SceneNames.ActivityBuildAction) != null, "Falta música de Arma la Acción.");
            Assert(palette.GetMusicForScene(SceneNames.ActivityStories) != null, "Falta música de Cuentos.");
            Assert(palette.buttonClickClip != null && palette.celebrationFanfareClip != null, "Faltan SFX en AudioPalette.");

            // Sensory volume invariants.
            Assert(Mathf.Approximately(AudioManager.ComputeMusicVolume(SensoryMode.Dinamico, 0.22f), 0.22f), "Volumen Dinámico incorrecto.");
            Assert(Mathf.Approximately(AudioManager.ComputeMusicVolume(SensoryMode.Equilibrado, 0.22f), 0.22f * 0.48f), "Volumen Equilibrado incorrecto.");
            Assert(Mathf.Approximately(AudioManager.ComputeMusicVolume(SensoryMode.CalmaTotal, 0.22f), 0f), "Calma Total debe silenciar la música.");
            Assert(Mathf.Approximately(AudioManager.ComputeButtonSfxVolume(SensoryMode.CalmaTotal), 0f), "Calma Total debe silenciar el clic de botones.");

            // MEJ-02: Cards session limit helpers.
            Assert(CardsActivityController.ClampCardsPerSession(0) == 1, "Límite mínimo debe ser 1.");
            Assert(CardsActivityController.ClampCardsPerSession(8) == 8, "Límite por defecto 8 debe mantenerse.");
            Assert(CardsActivityController.ClampCardsPerSession(99) == 20, "Límite máximo debe ser 20.");
            Assert(!CardsActivityController.IsSessionComplete(7, 8), "7/8 no debe completar sesión.");
            Assert(CardsActivityController.IsSessionComplete(8, 8), "8/8 debe completar sesión.");

            // MEJ-03: Celebration sensory rules.
            Assert(LevelCelebrationOverlay.ShouldAnimateStars(SensoryMode.Dinamico), "Dinámico debe animar estrellas.");
            Assert(LevelCelebrationOverlay.ShouldAnimateStars(SensoryMode.Equilibrado), "Equilibrado debe animar estrellas suaves.");
            Assert(!LevelCelebrationOverlay.ShouldAnimateStars(SensoryMode.CalmaTotal), "Calma Total no debe mostrar estrellas animadas.");
            Assert(Mathf.Approximately(LevelCelebrationOverlay.GetAnimationIntensity(SensoryMode.CalmaTotal), 0f), "Intensidad Calma Total debe ser 0.");

            Debug.Log("[HablaConmigo] Auto-verificación Sprint QA-3 OK.");
        }

        private static void GenerateSoftAudioFiles()
        {
            // Gentle, warm music-box/pad loops (pentatonic / major 7th, low harmonics, seamless loop).
            WriteMusicLoop(HubMusicPath, new[] { 261.63f, 293.66f, 329.63f, 392.00f, 329.63f, 293.66f, 261.63f, 329.63f }, 0.90f, 0.20f, 0.08f);
            WriteMusicLoop(CardsMusicPath, new[] { 293.66f, 329.63f, 392.00f, 440.00f, 392.00f, 329.63f, 293.66f, 392.00f }, 0.85f, 0.19f, 0.07f);
            WriteMusicLoop(MagicBoxMusicPath, new[] { 329.63f, 392.00f, 440.00f, 523.25f, 440.00f, 392.00f, 329.63f, 293.66f }, 0.80f, 0.18f, 0.07f);
            WriteMusicLoop(BuildActionMusicPath, new[] { 261.63f, 329.63f, 392.00f, 329.63f, 293.66f, 392.00f, 349.23f, 329.63f }, 0.82f, 0.19f, 0.08f);
            WriteMusicLoop(StoriesMusicPath, new[] { 220.00f, 261.63f, 329.63f, 293.66f, 261.63f, 220.00f, 293.66f, 261.63f }, 1.05f, 0.17f, 0.09f);

            // Soft tactile & positive SFX clips (no harsh highs).
            WriteToneSequence(ButtonClickPath, new[] { 466.16f }, 0.075f, 0.28f, true);
            WriteToneSequence(SuccessSfxPath, new[] { 523.25f, 659.25f, 783.99f }, 0.42f, 0.34f, false);
            WriteToneSequence(BoxOpenSfxPath, new[] { 392.00f, 523.25f, 659.25f }, 0.46f, 0.32f, false);
            WriteToneSequence(FanfareSfxPath, new[] { 392.00f, 493.88f, 587.33f, 783.99f }, 0.85f, 0.32f, false);
        }

        private static AudioPaletteSO CreateOrUpdateAudioPalette()
        {
            AudioPaletteSO palette = Sprint1SceneSetup.GetOrCreateAsset<AudioPaletteSO>(PaletteAssetPath);
            palette.hubMusic = AssetDatabase.LoadAssetAtPath<AudioClip>(HubMusicPath);
            palette.cardsMusic = AssetDatabase.LoadAssetAtPath<AudioClip>(CardsMusicPath);
            palette.magicBoxMusic = AssetDatabase.LoadAssetAtPath<AudioClip>(MagicBoxMusicPath);
            palette.buildActionMusic = AssetDatabase.LoadAssetAtPath<AudioClip>(BuildActionMusicPath);
            palette.storiesMusic = AssetDatabase.LoadAssetAtPath<AudioClip>(StoriesMusicPath);
            palette.buttonClickClip = AssetDatabase.LoadAssetAtPath<AudioClip>(ButtonClickPath);
            palette.successClip = AssetDatabase.LoadAssetAtPath<AudioClip>(SuccessSfxPath);
            palette.openClip = AssetDatabase.LoadAssetAtPath<AudioClip>(BoxOpenSfxPath);
            palette.celebrationFanfareClip = AssetDatabase.LoadAssetAtPath<AudioClip>(FanfareSfxPath);
            palette.baseMusicVolume = 0.22f;
            palette.duckedMusicMultiplier = 0.28f;
            palette.crossfadeSeconds = 0.85f;
            EditorUtility.SetDirty(palette);
            return palette;
        }

        private static void WriteMusicLoop(string assetPath, float[] notes, float noteSeconds, float melodyGain, float padGain)
        {
            int noteSamples = Mathf.Max(1, Mathf.RoundToInt(noteSeconds * SampleRate));
            int totalSamples = notes.Length * noteSamples;
            var samples = new float[totalSamples];

            float rootFreq = notes[0] * 0.5f;
            for (int n = 0; n < notes.Length; n++)
            {
                float freq = notes[n];
                int start = n * noteSamples;
                for (int i = 0; i < noteSamples; i++)
                {
                    int idx = start + i;
                    float tGlobal = (float)idx / SampleRate;
                    float tLocal = (float)i / SampleRate;
                    float p = (float)i / noteSamples;

                    float attack = Mathf.Clamp01(p / 0.12f);
                    float release = Mathf.Clamp01((1f - p) / 0.55f);
                    float env = attack * release * release;

                    float melody = (Mathf.Sin(2f * Mathf.PI * freq * tLocal) * 0.85f
                        + Mathf.Sin(4f * Mathf.PI * freq * tLocal) * 0.10f) * env * melodyGain;

                    float pad = (Mathf.Sin(2f * Mathf.PI * rootFreq * tGlobal) * 0.70f
                        + Mathf.Sin(2f * Mathf.PI * (rootFreq * 1.5f) * tGlobal) * 0.30f) * padGain;

                    samples[idx] = Mathf.Clamp(melody + pad, -0.85f, 0.85f);
                }
            }

            // Tiny edge taper so loop seam never clicks.
            int fadeLen = Mathf.Min(256, totalSamples / 16);
            for (int i = 0; i < fadeLen; i++)
            {
                float f = (float)i / fadeLen;
                samples[i] *= f;
                samples[totalSamples - 1 - i] *= f;
            }

            WriteWavFile(assetPath, samples);
        }

        private static void WriteToneSequence(string assetPath, float[] freqs, float totalDuration, float gain, bool softClick)
        {
            int totalSamples = Mathf.Max(1, Mathf.RoundToInt(SampleRate * totalDuration));
            var samples = new float[totalSamples];
            int count = freqs.Length;
            float noteDur = totalDuration / count;

            for (int n = 0; n < count; n++)
            {
                float f = freqs[n];
                int start = Mathf.RoundToInt(n * noteDur * SampleRate);
                int end = n == count - 1 ? totalSamples : Mathf.Min(totalSamples, Mathf.RoundToInt((n + 1) * noteDur * SampleRate));
                int len = Mathf.Max(1, end - start);

                for (int i = 0; i < len; i++)
                {
                    float t = (float)i / SampleRate;
                    float p = (float)i / len;
                    float attack = Mathf.Clamp01(p / (softClick ? 0.06f : 0.10f));
                    float release = Mathf.Clamp01((1f - p) / (softClick ? 0.70f : 0.50f));
                    float env = attack * release * release;
                    float wave = Mathf.Sin(2f * Mathf.PI * f * t) * 0.88f + Mathf.Sin(4f * Mathf.PI * f * t) * 0.12f;
                    samples[start + i] = Mathf.Clamp(wave * env * gain, -0.85f, 0.85f);
                }
            }

            WriteWavFile(assetPath, samples);
        }

        private static void WriteWavFile(string assetPath, float[] monoSamples)
        {
            string fullPath = Path.Combine(Directory.GetCurrentDirectory(), assetPath);
            string dir = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
            byte[] wav = MediaFileManager.EncodeWavMono16Bit(monoSamples, SampleRate);
            File.WriteAllBytes(fullPath, wav);
        }

        private static void ConfigureCardsScene(Sprite starFilled, Sprite starEmpty, Sprite roundedCard)
        {
            if (!File.Exists(Path.Combine(Directory.GetCurrentDirectory(), CardsScenePath))) return;

            EditorSceneManager.OpenScene(CardsScenePath, OpenSceneMode.Single);
            var controller = UnityEngine.Object.FindObjectOfType<CardsActivityController>();
            var canvasGo = GameObject.Find("CardsActivityCanvas");
            if (controller == null || canvasGo == null) return;

            Transform topBar = canvasGo.transform.Find("TopBar");
            TextMeshProUGUI roundProgressText = null;
            UnityEngine.Object[] progressDots = null;

            if (topBar != null)
            {
                DestroyChildIfExists(topBar, "CardsProgressPill");
                var pill = Sprint1SceneSetup.CreatePanel("CardsProgressPill", topBar, new Color(0.984f, 0.976f, 0.957f, 0.92f), roundedCard);
                var pillRt = pill.GetComponent<RectTransform>();
                pillRt.anchorMin = new Vector2(0.5f, 0.5f);
                pillRt.anchorMax = new Vector2(0.5f, 0.5f);
                pillRt.pivot = new Vector2(0.5f, 0.5f);
                pillRt.anchoredPosition = new Vector2(150f, 0f);
                pillRt.sizeDelta = new Vector2(360f, 64f);

                roundProgressText = Sprint1SceneSetup.CreateTmpText(
                    "RoundProgressText",
                    pill.transform,
                    "0 / 8",
                    24f,
                    FontStyles.Bold,
                    Sprint1SceneSetup.TextMain,
                    TextAlignmentOptions.MidlineLeft);
                Sprint1SceneSetup.SetRect(roundProgressText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(56f, 0f), new Vector2(88f, 40f));

                var dotsRow = new GameObject("ProgressDotsRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
                dotsRow.transform.SetParent(pill.transform, false);
                var drRt = dotsRow.GetComponent<RectTransform>();
                drRt.anchorMin = new Vector2(0f, 0.5f);
                drRt.anchorMax = new Vector2(1f, 0.5f);
                drRt.offsetMin = new Vector2(114f, -14f);
                drRt.offsetMax = new Vector2(-18f, 14f);
                var hlg = dotsRow.GetComponent<HorizontalLayoutGroup>();
                hlg.spacing = 6f;
                hlg.childControlWidth = true;
                hlg.childControlHeight = true;
                hlg.childForceExpandWidth = true;
                hlg.childForceExpandHeight = true;

                progressDots = new UnityEngine.Object[8];
                for (int i = 0; i < 8; i++)
                {
                    var dotGo = new GameObject($"Dot_{i}", typeof(RectTransform), typeof(Image));
                    dotGo.transform.SetParent(dotsRow.transform, false);
                    var img = dotGo.GetComponent<Image>();
                    img.sprite = starEmpty != null ? starEmpty : roundedCard;
                    img.preserveAspect = true;
                    img.color = ProgressEmptyColor;
                    img.raycastTarget = false;
                    progressDots[i] = img;
                }
            }

            // Completion Panel (warm closure with 2 big CooldownButtons)
            DestroyChildIfExists(canvasGo.transform, "CompletionPanel");
            var completionPanel = Sprint1SceneSetup.CreatePanel("CompletionPanel", canvasGo.transform, new Color(0.984f, 0.976f, 0.957f, 0.96f), roundedCard);
            var cpRt = completionPanel.GetComponent<RectTransform>();
            cpRt.anchorMin = new Vector2(0.5f, 0.5f);
            cpRt.anchorMax = new Vector2(0.5f, 0.5f);
            cpRt.anchoredPosition = new Vector2(150f, -40f);
            cpRt.sizeDelta = new Vector2(960f, 520f);
            var compGroup = completionPanel.AddComponent<CanvasGroup>();

            var compTitle = Sprint1SceneSetup.CreateTmpText("CompletionTitle", completionPanel.transform, "¡Muy bien hecho!", 52f, FontStyles.Bold, Sprint1SceneSetup.TextMain, TextAlignmentOptions.Center);
            Sprint1SceneSetup.SetRect(compTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(840f, 84f));

            var compSub = Sprint1SceneSetup.CreateTmpText("CompletionSubtitle", completionPanel.transform, "¡Completaste esta ronda con calma!", 30f, FontStyles.Normal, Sprint1SceneSetup.TextMuted, TextAlignmentOptions.Center);
            Sprint1SceneSetup.SetRect(compSub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -206f), new Vector2(820f, 72f));

            var playAgainBtn = Sprint1SceneSetup.CreateCooldownButton("PlayAgainButton", completionPanel.transform, "Jugar otra vez", Sprint1SceneSetup.SuccessGreen, Sprint1SceneSetup.TextLight, 30f, roundedCard);
            Sprint1SceneSetup.SetRect(playAgainBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-190f, 118f), new Vector2(330f, 92f));

            var returnHubBtn = Sprint1SceneSetup.CreateCooldownButton("ReturnHubButton", completionPanel.transform, "Volver al Hub", Sprint1SceneSetup.CalmBlue, Sprint1SceneSetup.TextLight, 30f, roundedCard);
            Sprint1SceneSetup.SetRect(returnHubBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(190f, 118f), new Vector2(330f, 92f));
            completionPanel.SetActive(false);

            LevelCelebrationOverlay overlay = BuildCelebrationOverlay(canvasGo.transform, starFilled, roundedCard, compGroup);

            var so = new SerializedObject(controller);
            Sprint1SceneSetup.SetObj(so, "roundProgressText", roundProgressText);
            if (progressDots != null) Sprint1SceneSetup.SetObjArray(so, "progressIndicators", progressDots);
            Sprint1SceneSetup.SetObj(so, "progressFilledSprite", starFilled);
            Sprint1SceneSetup.SetObj(so, "progressEmptySprite", starEmpty);
            Sprint1SceneSetup.SetObj(so, "completionPanelRoot", completionPanel);
            Sprint1SceneSetup.SetObj(so, "completionSubtitleText", compSub);
            Sprint1SceneSetup.SetObj(so, "playAgainButton", playAgainBtn);
            Sprint1SceneSetup.SetObj(so, "returnHubButton", returnHubBtn);
            Sprint1SceneSetup.SetObj(so, "celebrationOverlay", overlay);
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        }

        private static void ConfigureActivityCelebration(
            string scenePath,
            string canvasName,
            Type controllerType,
            Sprite starFilled,
            Sprite roundedCard)
        {
            if (!File.Exists(Path.Combine(Directory.GetCurrentDirectory(), scenePath))) return;

            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            var controller = UnityEngine.Object.FindObjectOfType(controllerType) as Component;
            var canvasGo = GameObject.Find(canvasName);
            if (controller == null || canvasGo == null) return;

            Transform completionTf = canvasGo.transform.Find("CompletionPanel");
            CanvasGroup compGroup = null;
            if (completionTf != null)
            {
                compGroup = completionTf.GetComponent<CanvasGroup>();
                if (compGroup == null) compGroup = completionTf.gameObject.AddComponent<CanvasGroup>();
            }

            LevelCelebrationOverlay overlay = BuildCelebrationOverlay(canvasGo.transform, starFilled, roundedCard, compGroup);

            var so = new SerializedObject(controller);
            Sprint1SceneSetup.SetObj(so, "celebrationOverlay", overlay);
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        }

        private static LevelCelebrationOverlay BuildCelebrationOverlay(
            Transform canvasTransform,
            Sprite starFilled,
            Sprite roundedCard,
            CanvasGroup linkedCompletionPanelGroup)
        {
            DestroyChildIfExists(canvasTransform, "LevelCelebrationOverlay");

            var root = new GameObject("LevelCelebrationOverlay", typeof(RectTransform), typeof(CanvasGroup), typeof(LevelCelebrationOverlay));
            root.transform.SetParent(canvasTransform, false);
            Sprint1SceneSetup.Stretch(root.GetComponent<RectTransform>());
            var group = root.GetComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;

            // Soft pastel halo behind the completion card.
            var glowGo = new GameObject("SoftPastelGlow", typeof(RectTransform), typeof(Image));
            glowGo.transform.SetParent(root.transform, false);
            var glowImg = glowGo.GetComponent<Image>();
            glowImg.sprite = roundedCard;
            glowImg.type = roundedCard != null ? Image.Type.Sliced : Image.Type.Simple;
            glowImg.color = new Color(0.965f, 0.722f, 0.298f, 0.16f);
            glowImg.raycastTarget = false;
            Sprint1SceneSetup.SetRect(glowGo.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1260f, 760f));

            // 8 pastel floating stars around the edges (non-flashing, disabled in Calma Total).
            var starsRoot = new GameObject("PastelStars", typeof(RectTransform));
            starsRoot.transform.SetParent(root.transform, false);
            Sprint1SceneSetup.Stretch(starsRoot.GetComponent<RectTransform>());

            Vector2[] positions =
            {
                new Vector2(-640f, 250f),
                new Vector2(-520f, -220f),
                new Vector2(-320f, 340f),
                new Vector2(-740f, 20f),
                new Vector2(640f, 240f),
                new Vector2(540f, -210f),
                new Vector2(340f, 340f),
                new Vector2(730f, -10f)
            };
            float[] sizes = { 76f, 64f, 58f, 52f, 78f, 62f, 60f, 54f };
            Color[] colors =
            {
                new Color(0.965f, 0.722f, 0.298f, 0.90f), // amber
                new Color(0.949f, 0.549f, 0.490f, 0.85f), // soft coral
                new Color(0.290f, 0.565f, 0.886f, 0.82f), // calm blue
                new Color(0.361f, 0.769f, 0.537f, 0.85f)  // success green
            };

            var starRects = new UnityEngine.Object[positions.Length];
            var starImages = new UnityEngine.Object[positions.Length];
            for (int i = 0; i < positions.Length; i++)
            {
                var sGo = new GameObject($"Star_{i}", typeof(RectTransform), typeof(Image));
                sGo.transform.SetParent(starsRoot.transform, false);
                var sRt = sGo.GetComponent<RectTransform>();
                Sprint1SceneSetup.SetRect(sRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), positions[i], new Vector2(sizes[i], sizes[i]));

                var sImg = sGo.GetComponent<Image>();
                sImg.sprite = starFilled != null ? starFilled : roundedCard;
                sImg.preserveAspect = true;
                sImg.color = colors[i % colors.Length];
                sImg.raycastTarget = false;

                starRects[i] = sRt;
                starImages[i] = sImg;
            }

            if (linkedCompletionPanelGroup != null)
            {
                root.transform.SetSiblingIndex(Mathf.Max(0, linkedCompletionPanelGroup.transform.GetSiblingIndex()));
            }

            var overlay = root.GetComponent<LevelCelebrationOverlay>();
            var so = new SerializedObject(overlay);
            Sprint1SceneSetup.SetObj(so, "overlayCanvasGroup", group);
            Sprint1SceneSetup.SetObj(so, "linkedCompletionPanelGroup", linkedCompletionPanelGroup);
            Sprint1SceneSetup.SetObj(so, "starsRoot", starsRoot);
            Sprint1SceneSetup.SetObjArray(so, "starRects", starRects);
            Sprint1SceneSetup.SetObjArray(so, "starImages", starImages);
            Sprint1SceneSetup.SetObj(so, "softGlowImage", glowImg);
            so.ApplyModifiedPropertiesWithoutUndo();

            root.SetActive(false);
            return overlay;
        }

        private static void DestroyChildIfExists(Transform parent, string childName)
        {
            Transform existing = parent.Find(childName);
            if (existing != null)
            {
                UnityEngine.Object.DestroyImmediate(existing.gameObject);
            }
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException("[SprintQA3 SelfCheck] " + message);
            }
        }
    }
}
