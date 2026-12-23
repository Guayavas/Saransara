using System;
using System.Collections.Generic;
using System.IO;
using HablaConmigo.Activities;
using HablaConmigo.Audio;
using HablaConmigo.Caregiver;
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
    public static class Sprint5SceneSetup
    {
        private const string BootScenePath = Sprint1SceneSetup.BootScenePath;
        private const string ProfileSelectScenePath = Sprint1SceneSetup.ProfileSelectScenePath;
        private const string KidHubScenePath = Sprint1SceneSetup.ScenesDir + "/02_KidHub.unity";
        private const string CardsScenePath = Sprint1SceneSetup.ScenesDir + "/03_Activity_Cards.unity";
        private const string MagicBoxScenePath = Sprint1SceneSetup.ScenesDir + "/04_Activity_MagicBox.unity";
        private const string BuildActionScenePath = Sprint1SceneSetup.ScenesDir + "/05_Activity_BuildAction.unity";
        private const string StoriesScenePath = Sprint1SceneSetup.ScenesDir + "/06_Activity_Stories.unity";
        private const string CaregiverScenePath = Sprint1SceneSetup.ScenesDir + "/07_CaregiverPanel.unity";
        private const string LegacyStoryScenePath = Sprint1SceneSetup.ScenesDir + "/06_Activity_Story.unity";

        [MenuItem("HablaConmigo/Sprint 5/Crear y Configurar Escenas")]
        public static void CreateAndConfigureScenes()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            Sprint1SceneSetup.EnsureFolder(Sprint1SceneSetup.ScenesDir);
            Sprint1SceneSetup.EnsureFolder(Sprint1SceneSetup.ConfigDir);

            QualityProfilesSO quality = Sprint1SceneSetup.GetOrCreateAsset<QualityProfilesSO>(Sprint1SceneSetup.QualityAssetPath);
            SensoryPresetsSO sensory = Sprint1SceneSetup.GetOrCreateAsset<SensoryPresetsSO>(Sprint1SceneSetup.SensoryAssetPath);
            WordCardCatalogSO baseCatalog = AssetDatabase.LoadAssetAtPath<WordCardCatalogSO>(WordCardCsvImporter.CardsCatalogPath);
            Sprint2ArtGenerator.EnsureStarSprites(out Sprite starFilled, out Sprite starEmpty);
            Sprite roundedCard = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/UI_RoundedCard.png");

            BuildCaregiverPanelScene(starFilled, starEmpty, roundedCard, quality, sensory, baseCatalog);
            Sprint1SceneSetup.BuildBootScene(quality, sensory);
            UpdateBootSceneWithSessionTimer(roundedCard);
            UpdateKidHubWithCaregiverAccess(roundedCard);
            UpdateBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorSceneManager.OpenScene(BootScenePath, OpenSceneMode.Single);
            RunSelfCheck();

            EditorUtility.DisplayDialog(
                "Habla Conmigo - Sprint 5",
                "Escena 07_CaregiverPanel creada (Tarjetas Familiares, Progreso y Notas, Ajustes), " +
                "SessionTimer persistente añadido a 00_Boot, acceso Cuidador protegido añadido a 02_KidHub y Build Settings actualizado.\n\n" +
                "Presiona Play desde 00_Boot para probar el flujo completo.",
                "Listo");
        }

        [MenuItem("HablaConmigo/Sprint QA-1/Actualizar Escena Zona Cuidador")]
        public static void UpdateCaregiverSceneForQa1()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            QualityProfilesSO quality = Sprint1SceneSetup.GetOrCreateAsset<QualityProfilesSO>(Sprint1SceneSetup.QualityAssetPath);
            SensoryPresetsSO sensory = Sprint1SceneSetup.GetOrCreateAsset<SensoryPresetsSO>(Sprint1SceneSetup.SensoryAssetPath);
            WordCardCatalogSO baseCatalog = AssetDatabase.LoadAssetAtPath<WordCardCatalogSO>(WordCardCsvImporter.CardsCatalogPath);
            Sprint2ArtGenerator.EnsureStarSprites(out Sprite starFilled, out Sprite starEmpty);
            Sprite roundedCard = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/UI_RoundedCard.png");

            BuildCaregiverPanelScene(starFilled, starEmpty, roundedCard, quality, sensory, baseCatalog);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            RunQa1SelfCheck();

            EditorUtility.DisplayDialog(
                "Habla Conmigo - Sprint QA-1",
                "Escena 07_CaregiverPanel actualizada con modal de cámara a pantalla completa y botones de confirmación (Usar foto / Repetir).\n\n" +
                "Auto-verificación QA-1 completada sin errores.",
                "Listo");
        }

        [MenuItem("HablaConmigo/Sprint 5/Ejecutar Auto-Verificación")]
        public static void RunSelfCheck()
        {
            Sprint1SceneSetup.RunSelfCheck();
            RunQa1SelfCheck();

            // 1. MediaFileManager: resize <= 512 preserving aspect ratio, WAV 22kHz round-trip, path safety, clean deletion.
            string tmpDir = Path.Combine(Path.GetTempPath(), "habla_conmigo_s5_" + Guid.NewGuid().ToString("N"));
            Texture2D bigTex = null;
            Texture2D resizedTex = null;
            AudioClip decodedClip = null;
            try
            {
                var storage = new LocalStorageService(tmpDir);
                var media = new MediaFileManager(tmpDir);

                Assert(media.ResolveSafeMediaPath("p1", "../secret.png") == null, "Debe rechazar path traversal '..'.");
                Assert(media.ResolveSafeMediaPath("p1", "sub/file.png") == null, "Debe rechazar subcarpetas en fileName.");
                string validPath = media.ResolveSafeMediaPath("p1", "foto.png");
                Assert(validPath != null && validPath.Contains(MediaFileManager.CustomMediaFolder), "Ruta válida debe vivir dentro de custom_media.");

                bigTex = new Texture2D(1024, 512, TextureFormat.RGBA32, false);
                resizedTex = MediaFileManager.ResizeTextureIfNeeded(bigTex, MediaFileManager.MaxImageDimension);
                Assert(resizedTex != null && resizedTex.width == 512 && resizedTex.height == 256,
                    $"Resize debía mantener proporción (512x256), obtuvo {resizedTex?.width}x{resizedTex?.height}");

                string imgFile = MediaFileManager.BuildImageFileName("c1");
                Assert(media.SaveImageFromTexture("p1", imgFile, bigTex, out string imgErr), $"Guardar imagen falló: {imgErr}");
                Assert(File.Exists(media.ResolveSafeMediaPath("p1", imgFile)), "Imagen local no fue escrita.");

                float[] samples = new float[2205]; // 0.1s @ 22050 Hz
                for (int i = 0; i < samples.Length; i++) samples[i] = Mathf.Sin(i * 0.12f) * 0.4f;
                string wavFile = MediaFileManager.BuildAudioFileName("c1", "clue");
                Assert(media.SaveMonoSamplesAsWav(samples, MediaFileManager.RecordingSampleRate, "p1", wavFile, out string wavErr),
                    $"Guardar WAV falló: {wavErr}");
                decodedClip = media.LoadAudioClip("p1", wavFile);
                Assert(decodedClip != null && decodedClip.channels == 1 && decodedClip.frequency == MediaFileManager.RecordingSampleRate,
                    "WAV round-trip debe preservar mono 22050 Hz.");

                // 2. Custom cards JSON + strict Magic Box eligibility rule.
                var customStore = storage.LoadCustomCards("p1");
                customStore.cards.Add(new CustomCardRecord
                {
                    id = "c_both",
                    profileId = "p1",
                    displayWord = "Tío Luis",
                    category = WordCategory.Familia,
                    imageFileName = imgFile,
                    clueAudioFileName = wavFile
                });
                customStore.cards.Add(new CustomCardRecord
                {
                    id = "c_photo_only",
                    profileId = "p1",
                    displayWord = "Abuela Ana",
                    category = WordCategory.Familia,
                    imageFileName = imgFile,
                    clueAudioFileName = string.Empty
                });
                customStore.cards.Add(new CustomCardRecord
                {
                    id = "c_clue_only",
                    profileId = "p1",
                    displayWord = "Primo Sol",
                    category = WordCategory.Familia,
                    imageFileName = string.Empty,
                    clueAudioFileName = wavFile
                });
                storage.SaveCustomCards("p1", customStore);

                List<WordCardSO> runtimeCards = MediaFileManager.LoadCustomWordCards(storage, "p1");
                try
                {
                    Assert(runtimeCards.Count == 3, $"Debían cargarse 3 tarjetas custom, llegaron {runtimeCards.Count}");
                    var eligibleTwoStars = MagicBoxActivityController.FilterEligibleMagicBoxTargets(runtimeCards, StarLevel.TwoStars);
                    var eligibleThreeStars = MagicBoxActivityController.FilterEligibleMagicBoxTargets(runtimeCards, StarLevel.ThreeStars);
                    Assert(eligibleTwoStars.Count == 1 && eligibleTwoStars[0].id == "c_both",
                        "Caja Mágica ★★ solo debe aceptar custom con foto + pista grabada.");
                    Assert(eligibleThreeStars.Count == 1 && eligibleThreeStars[0].id == "c_both",
                        "Caja Mágica ★★★ solo debe aceptar custom con foto + pista grabada.");

                    // Verify replacement + automatic accent-insensitive duplicate suppression.
                    var baseTio = ScriptableObject.CreateInstance<WordCardSO>();
                    baseTio.id = "fam_tio";
                    baseTio.displayWord = "Tío";
                    baseTio.category = WordCategory.Familia;
                    var baseMama = ScriptableObject.CreateInstance<WordCardSO>();
                    baseMama.id = "fam_mama";
                    baseMama.displayWord = "Mamá";
                    baseMama.category = WordCategory.Familia;
                    var basePato = ScriptableObject.CreateInstance<WordCardSO>();
                    basePato.id = "ani_pato";
                    basePato.displayWord = "Pato";
                    basePato.category = WordCategory.Animales;
                    var customTio = ScriptableObject.CreateInstance<WordCardSO>();
                    customTio.id = "custom_tio";
                    customTio.displayWord = "tio";
                    customTio.category = WordCategory.Familia;
                    customTio.isCustom = true;
                    try
                    {
                        var mergedAuto = MediaFileManager.MergeWithBaseCards(
                            new List<WordCardSO> { baseTio, baseMama, basePato },
                            new List<WordCardSO> { customTio },
                            new HashSet<string>(),
                            WordCategory.Familia);
                        Assert(mergedAuto.Count == 2 && mergedAuto[0].id == "custom_tio" && mergedAuto[1].id == "fam_mama",
                            "Merge debe deduplicar 'tio' vs 'Tío' en la misma categoría.");

                        var mergedExplicit = MediaFileManager.MergeWithBaseCards(
                            new List<WordCardSO> { baseTio, baseMama },
                            new List<WordCardSO> { customTio },
                            new HashSet<string> { "fam_mama" },
                            WordCategory.Familia);
                        Assert(mergedExplicit.Count == 1 && mergedExplicit[0].id == "custom_tio",
                            "Merge debe ocultar la tarjeta base reemplazada explícitamente.");
                    }
                    finally
                    {
                        UnityEngine.Object.DestroyImmediate(baseTio);
                        UnityEngine.Object.DestroyImmediate(baseMama);
                        UnityEngine.Object.DestroyImmediate(basePato);
                        UnityEngine.Object.DestroyImmediate(customTio);
                    }
                }
                finally
                {
                    MediaFileManager.DestroyRuntimeWordCards(runtimeCards);
                }

                // 3. Caregiver notes round-trip & progress aggregation (15-min session gap).
                var notes = storage.LoadCaregiverNotes("p1");
                notes.notes.Add(new CaregiverNoteEntry { id = "n1", profileId = "p1", text = "Dijo 'hola' con calma.", createdAtUtc = DateTime.UtcNow.ToString("o") });
                storage.SaveCaregiverNotes("p1", notes);
                Assert(storage.LoadCaregiverNotes("p1").notes.Count == 1, "Round-trip de notas falló.");

                var baseTime = new DateTime(2026, 1, 10, 15, 0, 0, DateTimeKind.Utc);
                var progressStore = new ActivityProgressStoreData
                {
                    attempts = new List<ActivityAttemptEntry>
                    {
                        new ActivityAttemptEntry { profileId = "p1", activity = ActivityModuleId.TarjetasVivas, isCorrect = true, timestampUtc = baseTime.ToString("o") },
                        new ActivityAttemptEntry { profileId = "p1", activity = ActivityModuleId.TarjetasVivas, isCorrect = true, timestampUtc = baseTime.AddMinutes(3).ToString("o") },
                        new ActivityAttemptEntry { profileId = "p1", activity = ActivityModuleId.CajaMagica, isCorrect = false, timestampUtc = baseTime.AddMinutes(40).ToString("o") },
                        new ActivityAttemptEntry { profileId = "p1", activity = ActivityModuleId.Cuentos, isCorrect = true, timestampUtc = baseTime.AddMinutes(42).ToString("o") },
                        new ActivityAttemptEntry { profileId = "other", activity = ActivityModuleId.ArmaLaAccion, isCorrect = true, timestampUtc = baseTime.AddMinutes(50).ToString("o") }
                    }
                };
                var summary = ProgressAggregator.Aggregate(progressStore, "p1");
                Assert(summary.totalSessions == 2, $"Se esperaban 2 sesiones (gap > 15 min), se obtuvieron {summary.totalSessions}");
                Assert(summary.totalAttempts == 4 && summary.totalCorrect == 3, "Conteo agregado por perfil incorrecto.");
                Assert(summary.approximateMinutes >= 6, $"Tiempo aproximado inesperado: {summary.approximateMinutes}");
                string plain = ProgressAggregator.BuildPlainTextSummary(new ChildProfileData { displayName = "Sofía", starLevel = StarLevel.TwoStars }, summary, notes.notes);
                Assert(plain.Contains("Sofía") && plain.Contains("Tarjetas Vivas") && plain.Contains("Dijo 'hola'"), "Resumen en texto incompleto.");

                // 4. Clean deletion of profile media and JSON records.
                storage.SaveActivityProgress(progressStore);
                media.DeleteProfileMedia("p1");
                storage.DeleteProfileAssociatedData("p1");
                Assert(!Directory.Exists(media.GetProfileMediaDirectory("p1")), "Carpeta custom_media/<profileId> debió borrarse.");
                Assert(storage.LoadCustomCards("p1").cards.Count == 0, "Tarjetas custom del perfil borrado deben desaparecer.");
                Assert(storage.LoadCaregiverNotes("p1").notes.Count == 0, "Notas del perfil borrado deben desaparecer.");
                Assert(storage.LoadActivityProgress().attempts.Count == 1, "Progreso del otro perfil debe conservarse intacto.");

                // 5. PIN change preserving salt keeps offline recovery valid.
                string salt = ParentalSecurity.GenerateSalt();
                string ansHash = ParentalSecurity.ComputeHash(salt, ParentalSecurity.NormalizeAnswer("Lulu"));
                string newPinHash = ParentalSecurity.ComputeHash(salt, "9876");
                Assert(ParentalSecurity.VerifyHash(salt, "9876", newPinHash) && ParentalSecurity.VerifyHash(salt, "lulu", ansHash),
                    "Cambio de PIN conservando salt debe preservar respuestas de seguridad.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(bigTex);
                UnityEngine.Object.DestroyImmediate(resizedTex);
                UnityEngine.Object.DestroyImmediate(decodedClip);
                if (Directory.Exists(tmpDir)) Directory.Delete(tmpDir, true);
            }

            // 6. SessionTimer logic check.
            var timerGo = new GameObject("S5TimerSelfCheck");
            try
            {
                var timer = timerGo.AddComponent<SessionTimer>();
                timer.ConfigureForProfile(new ChildProfileData { id = "t1", sessionLimitMinutes = 10 }, true);
                timer.Tick(599f);
                Assert(!timer.IsExpired, "SessionTimer no debe expirar antes del límite.");
                timer.Tick(2f);
                Assert(timer.IsExpired, "SessionTimer debe expirar al cumplir el límite.");
                timer.ExtendMinutes(10);
                Assert(!timer.IsExpired && timer.RemainingSeconds > 590f, "Extender 10 min debe desbloquear.");
                Assert(SessionTimer.IsGameplayScene(SceneNames.KidHub) && SessionTimer.IsGameplayScene(SceneNames.ActivityCards),
                    "Escenas infantiles deben contar tiempo.");
                Assert(!SessionTimer.IsGameplayScene(SceneNames.ProfileSelect) && !SessionTimer.IsGameplayScene(SceneNames.CaregiverPanel),
                    "Perfiles y Zona Cuidador no deben descontar tiempo infantil.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(timerGo);
            }

            // 7. Build Settings contains all 8 scenes (00..07).
            string[] requiredScenes =
            {
                BootScenePath, ProfileSelectScenePath, KidHubScenePath, CardsScenePath,
                MagicBoxScenePath, BuildActionScenePath, StoriesScenePath, CaregiverScenePath
            };
            var enabledPaths = new HashSet<string>();
            foreach (var s in EditorBuildSettings.scenes)
            {
                if (s.enabled) enabledPaths.Add(s.path);
            }
            foreach (var path in requiredScenes)
            {
                Assert(enabledPaths.Contains(path), $"Falta escena habilitada en Build Settings: {path}");
            }

            // 8. Boot splash asset & progress calculation check.
            Assert(Sprint1SceneSetup.EnsureBootSplashSprite() != null,
                $"Falta el sprite de pantalla de inicio en '{Sprint1SceneSetup.BootSplashAssetPath}'.");
            Assert(Mathf.Approximately(AppBootstrap.ComputeBootProgress(0.45f, 1.6f, 1.6f), 0.5f),
                "ComputeBootProgress debe limitar por progreso async real.");
            Assert(Mathf.Approximately(AppBootstrap.ComputeBootProgress(0.9f, 0.8f, 1.6f), 0.5f),
                "ComputeBootProgress debe avanzar suavemente según duración mínima.");
            Assert(Mathf.Approximately(AppBootstrap.ComputeBootProgress(0.9f, 1.6f, 1.6f), 1f),
                "ComputeBootProgress debe llegar a 1.0 al completar.");

            Debug.Log("[HablaConmigo] Auto-verificación Sprint 5 OK.");
        }

        private static void RunQa1SelfCheck()
        {
            // BUG-01: TTS estimate range & natural pause after narration.
            Assert(Mathf.Approximately(NativeTTSBridge.EstimateSpeechDurationSeconds(""), 0f),
                "EstimateSpeechDurationSeconds debe devolver 0 para texto vacío.");
            float shortDur = NativeTTSBridge.EstimateSpeechDurationSeconds("Hola");
            float longDur = NativeTTSBridge.EstimateSpeechDurationSeconds(new string('a', 500));
            Assert(shortDur >= 1f && longDur <= 18f && longDur > shortDur,
                $"Duración estimada TTS fuera de rango: short={shortDur}, long={longDur}");
            Assert(StoriesActivityController.PostNarrationPauseSeconds >= 0.5f
                && StoriesActivityController.PostNarrationPauseSeconds <= 0.7f,
                $"PostNarrationPauseSeconds fuera de rango esperado (~0.6s): {StoriesActivityController.PostNarrationPauseSeconds}");

            // BUG-03: JPEG EXIF orientation parser (little-endian "II" and big-endian "MM").
            Assert(MediaFileManager.ReadJpegExifOrientation(null) == 1, "EXIF null debe devolver 1.");
            Assert(MediaFileManager.ReadJpegExifOrientation(BuildSyntheticExifJpeg(3, true)) == 3, "EXIF II orientación 3 falló.");
            Assert(MediaFileManager.ReadJpegExifOrientation(BuildSyntheticExifJpeg(6, true)) == 6, "EXIF II orientación 6 falló.");
            Assert(MediaFileManager.ReadJpegExifOrientation(BuildSyntheticExifJpeg(8, false)) == 8, "EXIF MM orientación 8 falló.");
            Assert(MediaFileManager.ReadJpegExifOrientation(BuildSyntheticExifJpeg(1, false)) == 1, "EXIF MM orientación 1 falló.");

            // BUG-03: Pixel orientation transforms (2x2 corners: TL=R, TR=G, BL=B, BR=Y).
            Color32 r = new Color32(255, 0, 0, 255);
            Color32 g = new Color32(0, 255, 0, 255);
            Color32 b = new Color32(0, 0, 255, 255);
            Color32 y = new Color32(255, 255, 0, 255);
            // Unity row order: row 0 = bottom (BL, BR), row 1 = top (TL, TR).
            Color32[] src2x2 = { b, y, r, g };

            Color32[] rot180 = MediaFileManager.TransformPixels(src2x2, 2, 2, 180, false, false, out int w180, out int h180);
            Assert(w180 == 2 && h180 == 2 && ColorsEqual(rot180[2], y) && ColorsEqual(rot180[3], b),
                "TransformPixels 180° incorrecto.");

            Color32[] rot90 = MediaFileManager.TransformPixels(src2x2, 2, 2, 90, false, false, out int w90, out int h90);
            Assert(w90 == 2 && h90 == 2 && ColorsEqual(rot90[2], b) && ColorsEqual(rot90[3], r),
                "TransformPixels 90° CW incorrecto.");

            Color32[] rot270 = MediaFileManager.TransformPixels(src2x2, 2, 2, 270, false, false, out int w270, out int h270);
            Assert(w270 == 2 && h270 == 2 && ColorsEqual(rot270[2], g) && ColorsEqual(rot270[3], y),
                "TransformPixels 270° CW incorrecto.");

            Color32[] flipV = MediaFileManager.TransformPixels(src2x2, 2, 2, 0, true, false, out _, out _);
            Assert(ColorsEqual(flipV[0], r) && ColorsEqual(flipV[2], b), "TransformPixels flipV incorrecto.");

            Color32[] flipH = MediaFileManager.TransformPixels(src2x2, 2, 2, 0, false, true, out _, out _);
            Assert(ColorsEqual(flipH[2], g) && ColorsEqual(flipH[3], r), "TransformPixels flipH incorrecto.");

            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            Texture2D applied180 = null;
            try
            {
                tex.SetPixels32(src2x2);
                tex.Apply(false, false);
                applied180 = MediaFileManager.ApplyExifOrientation(tex, 3);
                Color32[] p = applied180.GetPixels32();
                Assert(ColorsEqual(p[2], y) && ColorsEqual(p[3], b), "ApplyExifOrientation(3) incorrecto.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tex);
                if (applied180 != null && applied180 != tex) UnityEngine.Object.DestroyImmediate(applied180);
            }

            Debug.Log("[HablaConmigo] Auto-verificación Sprint QA-1 OK.");
        }

        private static bool ColorsEqual(Color32 a, Color32 b)
        {
            return a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a;
        }

        private static byte[] BuildSyntheticExifJpeg(int orientation, bool littleEndian)
        {
            // Minimal JPEG with SOI + APP1(Exif, TIFF IFD0 tag 0x0112) + EOI.
            var bytes = new List<byte> { 0xFF, 0xD8, 0xFF, 0xE1, 0x00, 0x22 }; // length = 34 (2 + 6 + 8 + 2 + 12 + 4)
            bytes.AddRange(new byte[] { (byte)'E', (byte)'x', (byte)'i', (byte)'f', 0x00, 0x00 });
            if (littleEndian)
            {
                bytes.AddRange(new byte[] { (byte)'I', (byte)'I', 0x2A, 0x00, 0x08, 0x00, 0x00, 0x00 });
                bytes.AddRange(new byte[] { 0x01, 0x00 }); // 1 entry
                bytes.AddRange(new byte[] { 0x12, 0x01, 0x03, 0x00, 0x01, 0x00, 0x00, 0x00, (byte)orientation, 0x00, 0x00, 0x00 });
            }
            else
            {
                bytes.AddRange(new byte[] { (byte)'M', (byte)'M', 0x00, 0x2A, 0x00, 0x00, 0x00, 0x08 });
                bytes.AddRange(new byte[] { 0x00, 0x01 }); // 1 entry
                bytes.AddRange(new byte[] { 0x01, 0x12, 0x00, 0x03, 0x00, 0x00, 0x00, 0x01, 0x00, (byte)orientation, 0x00, 0x00 });
            }
            bytes.AddRange(new byte[] { 0x00, 0x00, 0x00, 0x00 }); // next IFD = 0
            bytes.AddRange(new byte[] { 0xFF, 0xD9 });
            return bytes.ToArray();
        }

        private static void BuildCaregiverPanelScene(
            Sprite starFilled,
            Sprite starEmpty,
            Sprite roundedCard,
            QualityProfilesSO quality,
            SensoryPresetsSO sensory,
            WordCardCatalogSO baseCardCatalog)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Sprint1SceneSetup.CreateCamera();
            Sprint1SceneSetup.CreateEventSystem();

            var canvas = Sprint1SceneSetup.CreateCanvas("CaregiverPanelCanvas");
            var bg = Sprint1SceneSetup.CreatePanel("Background", canvas.transform, Sprint1SceneSetup.BgCream);
            Sprint1SceneSetup.Stretch(bg.GetComponent<RectTransform>());

            var safeGo = new GameObject("SafeAreaRoot", typeof(RectTransform), typeof(SafeAreaFitter));
            safeGo.transform.SetParent(bg.transform, false);
            Sprint1SceneSetup.Stretch(safeGo.GetComponent<RectTransform>());

            // Top bar
            var topBar = Sprint1SceneSetup.CreatePanel("TopBar", safeGo.transform, Sprint1SceneSetup.SkyPastel);
            var tbRt = topBar.GetComponent<RectTransform>();
            tbRt.anchorMin = new Vector2(0f, 1f);
            tbRt.anchorMax = new Vector2(1f, 1f);
            tbRt.pivot = new Vector2(0.5f, 1f);
            tbRt.anchoredPosition = Vector2.zero;
            tbRt.sizeDelta = new Vector2(0f, 102f);

            var backBtn = Sprint1SceneSetup.CreateCooldownButton("BackButton", topBar.transform, "< Volver", Sprint1SceneSetup.CardSurface, Sprint1SceneSetup.TextMain, 24f, roundedCard);
            var backRt = backBtn.GetComponent<RectTransform>();
            backRt.anchorMin = new Vector2(0f, 0.5f);
            backRt.anchorMax = new Vector2(0f, 0.5f);
            backRt.pivot = new Vector2(0f, 0.5f);
            backRt.anchoredPosition = new Vector2(28f, 0f);
            backRt.sizeDelta = new Vector2(180f, 62f);

            var title = Sprint1SceneSetup.CreateTmpText("HeaderTitle", topBar.transform, "Zona Cuidador (100% local)", 32f, FontStyles.Bold, Sprint1SceneSetup.TextMain, TextAlignmentOptions.MidlineLeft);
            Sprint1SceneSetup.SetRect(title.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(468f, 0f), new Vector2(490f, 52f));

            // Profile switcher (right side of TopBar)
            var switcher = new GameObject("ProfileSwitcher", typeof(RectTransform));
            switcher.transform.SetParent(topBar.transform, false);
            var swRt = switcher.GetComponent<RectTransform>();
            swRt.anchorMin = new Vector2(1f, 0.5f);
            swRt.anchorMax = new Vector2(1f, 0.5f);
            swRt.pivot = new Vector2(1f, 0.5f);
            swRt.anchoredPosition = new Vector2(-28f, 0f);
            swRt.sizeDelta = new Vector2(560f, 68f);

            var prevProf = Sprint1SceneSetup.CreateCooldownButton("PrevProfileButton", switcher.transform, "<", Sprint1SceneSetup.CardSurface, Sprint1SceneSetup.TextMain, 26f, roundedCard);
            Sprint1SceneSetup.SetRect(prevProf.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(34f, 0f), new Vector2(58f, 58f));

            var profCard = Sprint1SceneSetup.CreatePanel("ActiveProfileBadge", switcher.transform, Sprint1SceneSetup.InputSurface, roundedCard);
            Sprint1SceneSetup.SetRect(profCard.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(420f, 60f));
            var profName = Sprint1SceneSetup.CreateTmpText("ActiveProfileNameText", profCard.transform, "Sin perfiles", 26f, FontStyles.Bold, Sprint1SceneSetup.TextMain, TextAlignmentOptions.MidlineLeft);
            Sprint1SceneSetup.SetRect(profName.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(138f, 0f), new Vector2(240f, 44f));
            var profStars = Sprint1SceneSetup.CreateStarIndicator("ActiveProfileStars", profCard.transform, starFilled, starEmpty, 1, 28f, 4f, false);
            Sprint1SceneSetup.SetRect(profStars.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-78f, 0f), new Vector2(124f, 36f));

            var nextProf = Sprint1SceneSetup.CreateCooldownButton("NextProfileButton", switcher.transform, ">", Sprint1SceneSetup.CardSurface, Sprint1SceneSetup.TextMain, 26f, roundedCard);
            Sprint1SceneSetup.SetRect(nextProf.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-34f, 0f), new Vector2(58f, 58f));

            // Tab bar
            var tabBar = new GameObject("TabBar", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            tabBar.transform.SetParent(safeGo.transform, false);
            var tabRt = tabBar.GetComponent<RectTransform>();
            tabRt.anchorMin = new Vector2(0f, 1f);
            tabRt.anchorMax = new Vector2(1f, 1f);
            tabRt.pivot = new Vector2(0.5f, 1f);
            tabRt.offsetMin = new Vector2(36f, -182f);
            tabRt.offsetMax = new Vector2(-36f, -114f);
            var tabHlg = tabBar.GetComponent<HorizontalLayoutGroup>();
            tabHlg.spacing = 20f;
            tabHlg.childControlWidth = true;
            tabHlg.childControlHeight = true;
            tabHlg.childForceExpandWidth = true;
            tabHlg.childForceExpandHeight = true;

            var tabCardsBtn = Sprint1SceneSetup.CreateCooldownButton("TabCardsButton", tabBar.transform, "Tarjetas", Sprint1SceneSetup.CalmBlue, Sprint1SceneSetup.TextLight, 26f, roundedCard);
            var tabProgressBtn = Sprint1SceneSetup.CreateCooldownButton("TabProgressButton", tabBar.transform, "Progreso y Notas", Sprint1SceneSetup.CardSurface, Sprint1SceneSetup.TextMain, 26f, roundedCard);
            var tabSettingsBtn = Sprint1SceneSetup.CreateCooldownButton("TabSettingsButton", tabBar.transform, "Ajustes", Sprint1SceneSetup.CardSurface, Sprint1SceneSetup.TextMain, 26f, roundedCard);

            // Content area
            var contentArea = new GameObject("ContentArea", typeof(RectTransform));
            contentArea.transform.SetParent(safeGo.transform, false);
            var caRt = contentArea.GetComponent<RectTransform>();
            caRt.anchorMin = Vector2.zero;
            caRt.anchorMax = Vector2.one;
            caRt.offsetMin = new Vector2(36f, 24f);
            caRt.offsetMax = new Vector2(-36f, -196f);

            GameObject tabCardsPanel = BuildCardsTab(contentArea.transform, canvas.transform, roundedCard, baseCardCatalog, out CustomCardCreator cardCreator);
            GameObject tabProgressPanel = BuildProgressTab(contentArea.transform, roundedCard, out var progressRefs);
            GameObject tabSettingsPanel = BuildSettingsTab(contentArea.transform, roundedCard, starFilled, starEmpty, out var settingsRefs);

            tabProgressPanel.SetActive(false);
            tabSettingsPanel.SetActive(false);

            // Toast
            var toast = Sprint1SceneSetup.CreatePanel("ToastBanner", safeGo.transform, new Color(0.173f, 0.227f, 0.278f, 0.90f), roundedCard);
            var toastRt = toast.GetComponent<RectTransform>();
            toastRt.anchorMin = new Vector2(0.5f, 0f);
            toastRt.anchorMax = new Vector2(0.5f, 0f);
            toastRt.pivot = new Vector2(0.5f, 0f);
            toastRt.anchoredPosition = new Vector2(0f, 34f);
            toastRt.sizeDelta = new Vector2(720f, 64f);
            var toastText = Sprint1SceneSetup.CreateTmpText("ToastText", toast.transform, string.Empty, 24f, FontStyles.Bold, Sprint1SceneSetup.TextLight, TextAlignmentOptions.Center);
            Sprint1SceneSetup.Stretch(toastText.rectTransform);
            toast.SetActive(false);

            // Wire CaregiverPanelController
            var controllerGo = new GameObject("CaregiverPanelController");
            var ctrl = controllerGo.AddComponent<CaregiverPanelController>();
            var so = new SerializedObject(ctrl);
            Sprint1SceneSetup.SetObj(so, "backButton", backBtn);
            Sprint1SceneSetup.SetObj(so, "prevProfileButton", prevProf);
            Sprint1SceneSetup.SetObj(so, "nextProfileButton", nextProf);
            Sprint1SceneSetup.SetObj(so, "activeProfileNameText", profName);
            Sprint1SceneSetup.SetObj(so, "activeProfileStars", profStars);
            Sprint1SceneSetup.SetObj(so, "tabCardsButton", tabCardsBtn);
            Sprint1SceneSetup.SetObj(so, "tabCardsLabel", tabCardsBtn.GetComponentInChildren<TextMeshProUGUI>());
            Sprint1SceneSetup.SetObj(so, "tabProgressButton", tabProgressBtn);
            Sprint1SceneSetup.SetObj(so, "tabProgressLabel", tabProgressBtn.GetComponentInChildren<TextMeshProUGUI>());
            Sprint1SceneSetup.SetObj(so, "tabSettingsButton", tabSettingsBtn);
            Sprint1SceneSetup.SetObj(so, "tabSettingsLabel", tabSettingsBtn.GetComponentInChildren<TextMeshProUGUI>());
            Sprint1SceneSetup.SetObj(so, "tabCardsPanel", tabCardsPanel);
            Sprint1SceneSetup.SetObj(so, "tabProgressPanel", tabProgressPanel);
            Sprint1SceneSetup.SetObj(so, "tabSettingsPanel", tabSettingsPanel);
            Sprint1SceneSetup.SetObj(so, "customCardCreator", cardCreator);

            Sprint1SceneSetup.SetObj(so, "totalSessionsValueText", progressRefs.totalSessions);
            Sprint1SceneSetup.SetObj(so, "approxMinutesValueText", progressRefs.approxMinutes);
            Sprint1SceneSetup.SetObj(so, "lastSessionValueText", progressRefs.lastSession);
            Sprint1SceneSetup.SetObjArray(so, "activityStatTitleTexts", progressRefs.statTitles);
            Sprint1SceneSetup.SetObjArray(so, "activityStatDetailTexts", progressRefs.statDetails);
            Sprint1SceneSetup.SetObjArray(so, "activityStatDots", progressRefs.statDots);
            Sprint1SceneSetup.SetObj(so, "copySummaryButton", progressRefs.copySummaryBtn);
            Sprint1SceneSetup.SetObj(so, "noteInput", progressRefs.noteInput);
            Sprint1SceneSetup.SetObj(so, "saveNoteButton", progressRefs.saveNoteBtn);
            Sprint1SceneSetup.SetObj(so, "noteFeedbackText", progressRefs.noteFeedback);
            Sprint1SceneSetup.SetObj(so, "notesListContainer", progressRefs.notesContainer);
            Sprint1SceneSetup.SetObj(so, "noteRowTemplate", progressRefs.noteRowTemplate);
            Sprint1SceneSetup.SetObj(so, "emptyNotesText", progressRefs.emptyNotesText);

            Sprint1SceneSetup.SetObjArray(so, "starButtons", settingsRefs.starButtons);
            Sprint1SceneSetup.SetObjArray(so, "sensoryButtons", settingsRefs.sensoryButtons);
            Sprint1SceneSetup.SetObjArray(so, "sensoryLabels", settingsRefs.sensoryLabels);
            Sprint1SceneSetup.SetObjArray(so, "qualityButtons", settingsRefs.qualityButtons);
            Sprint1SceneSetup.SetObjArray(so, "qualityLabels", settingsRefs.qualityLabels);
            Sprint1SceneSetup.SetObjArray(so, "timerButtons", settingsRefs.timerButtons);
            Sprint1SceneSetup.SetObjArray(so, "timerLabels", settingsRefs.timerLabels);
            Sprint1SceneSetup.SetObj(so, "settingsStatusText", settingsRefs.statusText);
            Sprint1SceneSetup.SetObj(so, "currentPinInput", settingsRefs.currentPin);
            Sprint1SceneSetup.SetObj(so, "newPinInput", settingsRefs.newPin);
            Sprint1SceneSetup.SetObj(so, "confirmNewPinInput", settingsRefs.confirmNewPin);
            Sprint1SceneSetup.SetObj(so, "changePinButton", settingsRefs.changePinBtn);
            Sprint1SceneSetup.SetObj(so, "pinFeedbackText", settingsRefs.pinFeedback);

            Sprint1SceneSetup.SetObj(so, "toastRoot", toast);
            Sprint1SceneSetup.SetObj(so, "toastText", toastText);
            Sprint1SceneSetup.SetObj(so, "fallbackQualityProfiles", quality);
            Sprint1SceneSetup.SetObj(so, "fallbackSensoryPresets", sensory);
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, CaregiverScenePath);
        }

        private static GameObject BuildCardsTab(Transform parent, Transform overlayParent, Sprite roundedCard, WordCardCatalogSO baseCardCatalog, out CustomCardCreator creator)
        {
            var root = new GameObject("TabCardsPanel", typeof(RectTransform));
            root.transform.SetParent(parent, false);
            Sprint1SceneSetup.Stretch(root.GetComponent<RectTransform>());

            // Left column: saved custom cards list
            var left = Sprint1SceneSetup.CreatePanel("CardListPanel", root.transform, Sprint1SceneSetup.CardSurface, roundedCard);
            var lRt = left.GetComponent<RectTransform>();
            lRt.anchorMin = new Vector2(0f, 0f);
            lRt.anchorMax = new Vector2(0f, 1f);
            lRt.pivot = new Vector2(0f, 0.5f);
            lRt.offsetMin = Vector2.zero;
            lRt.offsetMax = new Vector2(540f, 0f);

            var listTitle = Sprint1SceneSetup.CreateTmpText("ListTitle", left.transform, "Mis tarjetas personalizadas", 24f, FontStyles.Bold, Sprint1SceneSetup.TextMain, TextAlignmentOptions.MidlineLeft);
            Sprint1SceneSetup.SetRect(listTitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -38f), new Vector2(-40f, 44f));

            var newBtn = Sprint1SceneSetup.CreateCooldownButton("NewCardButton", left.transform, "+ Nueva tarjeta", Sprint1SceneSetup.SuccessGreen, Sprint1SceneSetup.TextLight, 24f, roundedCard);
            Sprint1SceneSetup.SetRect(newBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -104f), new Vector2(492f, 60f));

            var scrollContent = CreateVerticalScrollView("CardsScrollView", left.transform, new Vector2(20f, 20f), new Vector2(-20f, -150f), 12f, roundedCard, false);
            var rowTemplate = Sprint1SceneSetup.CreatePanel("CardRowTemplate", scrollContent, Sprint1SceneSetup.InputSurface, roundedCard);
            var rowBtn = rowTemplate.AddComponent<CooldownButton>();
            rowBtn.targetGraphic = rowTemplate.GetComponent<Image>();
            rowTemplate.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 88f);
            var rowLe = rowTemplate.AddComponent<LayoutElement>();
            rowLe.preferredHeight = 88f;

            var thumbGo = new GameObject("Thumb", typeof(RectTransform), typeof(Image));
            thumbGo.transform.SetParent(rowTemplate.transform, false);
            var thumbImg = thumbGo.GetComponent<Image>();
            thumbImg.preserveAspect = true;
            thumbImg.color = Sprint1SceneSetup.CardSurface;
            Sprint1SceneSetup.SetRect(thumbGo.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(48f, 0f), new Vector2(68f, 68f));

            var rTitle = Sprint1SceneSetup.CreateTmpText("Title", rowTemplate.transform, "Palabra", 24f, FontStyles.Bold, Sprint1SceneSetup.TextMain, TextAlignmentOptions.MidlineLeft);
            Sprint1SceneSetup.SetRect(rTitle.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(46f, 16f), new Vector2(-120f, 32f));

            var rMeta = Sprint1SceneSetup.CreateTmpText("Meta", rowTemplate.transform, "Familia - Solo Tarjetas", 18f, FontStyles.Normal, Sprint1SceneSetup.TextMuted, TextAlignmentOptions.MidlineLeft);
            Sprint1SceneSetup.SetRect(rMeta.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(46f, -18f), new Vector2(-120f, 28f));
            rowTemplate.SetActive(false);

            var emptyListText = Sprint1SceneSetup.CreateTmpText("EmptyListText", left.transform, "Aún no hay tarjetas personalizadas.\nCrea la primera a la derecha.", 22f, FontStyles.Italic, Sprint1SceneSetup.TextMuted, TextAlignmentOptions.Center);
            Sprint1SceneSetup.SetRect(emptyListText.rectTransform, new Vector2(0.5f, 0.45f), new Vector2(0.5f, 0.45f), Vector2.zero, new Vector2(460f, 120f));

            // Right column: editor & preview
            var right = Sprint1SceneSetup.CreatePanel("CardEditorPanel", root.transform, Sprint1SceneSetup.CardSurface, roundedCard);
            var rRt = right.GetComponent<RectTransform>();
            rRt.anchorMin = new Vector2(0f, 0f);
            rRt.anchorMax = new Vector2(1f, 1f);
            rRt.offsetMin = new Vector2(564f, 0f);
            rRt.offsetMax = Vector2.zero;

            var formTitle = Sprint1SceneSetup.CreateTmpText("FormTitleText", right.transform, "Nueva tarjeta personalizada", 28f, FontStyles.Bold, Sprint1SceneSetup.TextMain, TextAlignmentOptions.MidlineLeft);
            Sprint1SceneSetup.SetRect(formTitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -38f), new Vector2(-64f, 44f));

            var wordLbl = Sprint1SceneSetup.CreateTmpText("WordLabel", right.transform, "Nombre o palabra:", 21f, FontStyles.Bold, Sprint1SceneSetup.TextMuted, TextAlignmentOptions.MidlineLeft);
            Sprint1SceneSetup.SetRect(wordLbl.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(160f, -88f), new Vector2(260f, 30f));

            var wordInput = Sprint1SceneSetup.CreateTmpInputField("WordInput", right.transform, "Ej. Tío Luis, Abuela, Mi Peluche...", TMP_InputField.ContentType.Standard, 30);
            Sprint1SceneSetup.SetRect(wordInput.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -138f), new Vector2(-64f, 60f));

            var catLbl = Sprint1SceneSetup.CreateTmpText("CategoryLabel", right.transform, "Categoría (por defecto Familia):", 20f, FontStyles.Bold, Sprint1SceneSetup.TextMuted, TextAlignmentOptions.MidlineLeft);
            Sprint1SceneSetup.SetRect(catLbl.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(220f, -190f), new Vector2(380f, 28f));

            var catRow = new GameObject("CategoryRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            catRow.transform.SetParent(right.transform, false);
            var catRt = catRow.GetComponent<RectTransform>();
            catRt.anchorMin = new Vector2(0f, 1f);
            catRt.anchorMax = new Vector2(1f, 1f);
            catRt.pivot = new Vector2(0.5f, 1f);
            catRt.offsetMin = new Vector2(32f, -262f);
            catRt.offsetMax = new Vector2(-32f, -210f);
            var catHlg = catRow.GetComponent<HorizontalLayoutGroup>();
            catHlg.spacing = 10f;
            catHlg.childControlWidth = true;
            catHlg.childControlHeight = true;
            catHlg.childForceExpandWidth = true;
            catHlg.childForceExpandHeight = true;

            var catButtons = new UnityEngine.Object[ActivityProfileHelper.AllCategories.Length];
            var catLabels = new UnityEngine.Object[ActivityProfileHelper.AllCategories.Length];
            for (int i = 0; i < ActivityProfileHelper.AllCategories.Length; i++)
            {
                string label = ActivityProfileHelper.FormatCategoryLabel(ActivityProfileHelper.AllCategories[i]);
                var b = Sprint1SceneSetup.CreateCooldownButton($"Cat_{label}", catRow.transform, label, Sprint1SceneSetup.InputSurface, Sprint1SceneSetup.TextMain, 20f, roundedCard);
                catButtons[i] = b;
                catLabels[i] = b.GetComponentInChildren<TextMeshProUGUI>();
            }

            // Photo box
            var photoFrame = Sprint1SceneSetup.CreatePanel("PhotoPreviewBox", right.transform, Sprint1SceneSetup.InputSurface, roundedCard);
            Sprint1SceneSetup.SetRect(photoFrame.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(146f, -408f), new Vector2(228f, 228f));

            var photoImgGo = new GameObject("PhotoPreviewImage", typeof(RectTransform), typeof(Image));
            photoImgGo.transform.SetParent(photoFrame.transform, false);
            var photoImg = photoImgGo.GetComponent<Image>();
            photoImg.preserveAspect = true;
            photoImg.enabled = false;
            var piRt = photoImgGo.GetComponent<RectTransform>();
            piRt.anchorMin = new Vector2(0.06f, 0.06f);
            piRt.anchorMax = new Vector2(0.94f, 0.94f);
            piRt.offsetMin = Vector2.zero;
            piRt.offsetMax = Vector2.zero;

            var photoPh = Sprint1SceneSetup.CreateTmpText("PhotoPlaceholder", photoFrame.transform, "Sin foto\n(máx. 512x512)", 20f, FontStyles.Italic, Sprint1SceneSetup.TextMuted, TextAlignmentOptions.Center);
            Sprint1SceneSetup.Stretch(photoPh.rectTransform);

            var takePhotoBtn = Sprint1SceneSetup.CreateCooldownButton("TakePhotoButton", right.transform, "Tomar foto", Sprint1SceneSetup.SuccessGreen, Sprint1SceneSetup.TextLight, 21f, roundedCard);
            Sprint1SceneSetup.SetRect(takePhotoBtn.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(399f, -326f), new Vector2(214f, 58f));
            var pickPhotoBtn = Sprint1SceneSetup.CreateCooldownButton("PickPhotoButton", right.transform, "Elegir foto", Sprint1SceneSetup.CalmBlue, Sprint1SceneSetup.TextLight, 21f, roundedCard);
            Sprint1SceneSetup.SetRect(pickPhotoBtn.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(629f, -326f), new Vector2(214f, 58f));
            var testPhotoBtn = Sprint1SceneSetup.CreateCooldownButton("TestPhotoButton", right.transform, "Foto prueba", Sprint1SceneSetup.SkyPastel, Sprint1SceneSetup.TextMain, 21f, roundedCard);
            Sprint1SceneSetup.SetRect(testPhotoBtn.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(859f, -326f), new Vector2(214f, 58f));
            var clearPhotoBtn = Sprint1SceneSetup.CreateCooldownButton("ClearPhotoButton", right.transform, "Quitar", Sprint1SceneSetup.InputSurface, Sprint1SceneSetup.TextMuted, 20f, roundedCard);
            Sprint1SceneSetup.SetRect(clearPhotoBtn.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(1062f, -326f), new Vector2(160f, 58f));

            var photoHint = Sprint1SceneSetup.CreateTmpText("PhotoHint", right.transform, "Privacidad local: las fotos se redimensionan a 512 px y jamás salen del dispositivo.", 18f, FontStyles.Normal, Sprint1SceneSetup.TextMuted, TextAlignmentOptions.MidlineLeft);
            Sprint1SceneSetup.SetRect(photoHint.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(150f, -384f), new Vector2(-340f, 34f));

            // Replace base card row (prevents duplicate words in cards & quizzes)
            var replaceTitle = Sprint1SceneSetup.CreateTmpText("ReplaceBaseTitle", right.transform, "Reemplazar tarjeta base (evita duplicados):", 19f, FontStyles.Bold, Sprint1SceneSetup.TextMain, TextAlignmentOptions.MidlineLeft);
            Sprint1SceneSetup.SetRect(replaceTitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(150f, -430f), new Vector2(-340f, 28f));

            var pickReplaceBtn = Sprint1SceneSetup.CreateCooldownButton("PickReplaceBaseButton", right.transform, "Ninguna (tarjeta adicional)", Sprint1SceneSetup.InputSurface, Sprint1SceneSetup.TextMain, 20f, roundedCard);
            Sprint1SceneSetup.SetRect(pickReplaceBtn.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(632f, -480f), new Vector2(680f, 54f));
            var replaceLabel = pickReplaceBtn.GetComponentInChildren<TextMeshProUGUI>();
            var clearReplaceBtn = Sprint1SceneSetup.CreateCooldownButton("ClearReplaceBaseButton", right.transform, "Quitar", Sprint1SceneSetup.InputSurface, Sprint1SceneSetup.TextMuted, 20f, roundedCard);
            Sprint1SceneSetup.SetRect(clearReplaceBtn.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(1062f, -480f), new Vector2(150f, 54f));

            // Voice row (optional pronunciation)
            var voiceBox = Sprint1SceneSetup.CreatePanel("VoiceAudioRow", right.transform, Sprint1SceneSetup.InputSurface, roundedCard);
            Sprint1SceneSetup.SetRect(voiceBox.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -576f), new Vector2(1220f, 76f));
            var voiceTitle = Sprint1SceneSetup.CreateTmpText("VoiceTitle", voiceBox.transform, "Voz (pronunciación):", 20f, FontStyles.Bold, Sprint1SceneSetup.TextMain, TextAlignmentOptions.MidlineLeft);
            Sprint1SceneSetup.SetRect(voiceTitle.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(148f, 12f), new Vector2(256f, 28f));
            var voiceStatus = Sprint1SceneSetup.CreateTmpText("VoiceStatusText", voiceBox.transform, "Sin voz (usa TTS del sistema)", 17f, FontStyles.Normal, Sprint1SceneSetup.TextMuted, TextAlignmentOptions.MidlineLeft);
            Sprint1SceneSetup.SetRect(voiceStatus.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(226f, -16f), new Vector2(410f, 24f));
            var recVoiceBtn = Sprint1SceneSetup.CreateCooldownButton("RecordVoiceButton", voiceBox.transform, "Grabar voz", Sprint1SceneSetup.CalmBlue, Sprint1SceneSetup.TextLight, 20f, roundedCard);
            Sprint1SceneSetup.SetRect(recVoiceBtn.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-438f, 0f), new Vector2(190f, 52f));
            var playVoiceBtn = Sprint1SceneSetup.CreateCooldownButton("PlayVoiceButton", voiceBox.transform, "Escuchar", Sprint1SceneSetup.SuccessGreen, Sprint1SceneSetup.TextLight, 20f, roundedCard);
            Sprint1SceneSetup.SetRect(playVoiceBtn.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-248f, 0f), new Vector2(158f, 52f));
            var clearVoiceBtn = Sprint1SceneSetup.CreateCooldownButton("ClearVoiceButton", voiceBox.transform, "Quitar", Sprint1SceneSetup.CardSurface, Sprint1SceneSetup.TextMuted, 20f, roundedCard);
            Sprint1SceneSetup.SetRect(clearVoiceBtn.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-88f, 0f), new Vector2(130f, 52f));

            // Clue / greeting audio row (required for Magic Box 2-3 stars)
            var clueBox = Sprint1SceneSetup.CreatePanel("ClueAudioRow", right.transform, Sprint1SceneSetup.InputSurface, roundedCard);
            Sprint1SceneSetup.SetRect(clueBox.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -666f), new Vector2(1220f, 76f));
            var clueTitle = Sprint1SceneSetup.CreateTmpText("ClueTitle", clueBox.transform, "Saludo / pista (Caja Mágica):", 20f, FontStyles.Bold, Sprint1SceneSetup.TextMain, TextAlignmentOptions.MidlineLeft);
            Sprint1SceneSetup.SetRect(clueTitle.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(196f, 12f), new Vector2(350f, 28f));
            var clueStatus = Sprint1SceneSetup.CreateTmpText("ClueStatusText", clueBox.transform, "Sin audio de saludo/pista", 17f, FontStyles.Normal, Sprint1SceneSetup.TextMuted, TextAlignmentOptions.MidlineLeft);
            Sprint1SceneSetup.SetRect(clueStatus.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(226f, -16f), new Vector2(410f, 24f));
            var recClueBtn = Sprint1SceneSetup.CreateCooldownButton("RecordClueButton", clueBox.transform, "Grabar pista", Sprint1SceneSetup.CalmBlue, Sprint1SceneSetup.TextLight, 20f, roundedCard);
            Sprint1SceneSetup.SetRect(recClueBtn.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-438f, 0f), new Vector2(190f, 52f));
            var playClueBtn = Sprint1SceneSetup.CreateCooldownButton("PlayClueButton", clueBox.transform, "Escuchar", Sprint1SceneSetup.SuccessGreen, Sprint1SceneSetup.TextLight, 20f, roundedCard);
            Sprint1SceneSetup.SetRect(playClueBtn.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-248f, 0f), new Vector2(158f, 52f));
            var clearClueBtn = Sprint1SceneSetup.CreateCooldownButton("ClearClueButton", clueBox.transform, "Quitar", Sprint1SceneSetup.CardSurface, Sprint1SceneSetup.TextMuted, 20f, roundedCard);
            Sprint1SceneSetup.SetRect(clearClueBtn.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-88f, 0f), new Vector2(130f, 52f));

            // Magic Box eligibility badge
            var badgeGo = Sprint1SceneSetup.CreatePanel("MagicBoxBadge", right.transform, Sprint1SceneSetup.RewardAmber, roundedCard);
            Sprint1SceneSetup.SetRect(badgeGo.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -736f), new Vector2(1220f, 44f));
            var badgeText = Sprint1SceneSetup.CreateTmpText("MagicBoxBadgeText", badgeGo.transform, "Solo en Tarjetas Vivas (agrega foto + pista para Caja Mágica)", 19f, FontStyles.Bold, Sprint1SceneSetup.TextMain, TextAlignmentOptions.Center);
            Sprint1SceneSetup.Stretch(badgeText.rectTransform);

            // Feedback + Save/Delete row
            var feedback = Sprint1SceneSetup.CreateTmpText("CardFeedbackText", right.transform, string.Empty, 20f, FontStyles.Normal, Sprint1SceneSetup.TextMuted, TextAlignmentOptions.MidlineLeft);
            Sprint1SceneSetup.SetRect(feedback.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(360f, 56f), new Vector2(656f, 48f));

            var deleteBtn = Sprint1SceneSetup.CreateCooldownButton("DeleteCardButton", right.transform, "Eliminar", Sprint1SceneSetup.SoftCoral, Sprint1SceneSetup.TextLight, 22f, roundedCard);
            Sprint1SceneSetup.SetRect(deleteBtn.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-418f, 56f), new Vector2(210f, 64f));

            var saveBtn = Sprint1SceneSetup.CreateCooldownButton("SaveCardButton", right.transform, "Guardar tarjeta", Sprint1SceneSetup.SuccessGreen, Sprint1SceneSetup.TextLight, 24f, roundedCard);
            Sprint1SceneSetup.SetRect(saveBtn.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-168f, 56f), new Vector2(270f, 64f));

            // Optional delete confirm modal
            var confirmModal = Sprint1SceneSetup.CreatePanel("DeleteCardConfirmModal", root.transform, Sprint1SceneSetup.BackdropDim);
            Sprint1SceneSetup.Stretch(confirmModal.GetComponent<RectTransform>());
            var confirmCard = Sprint1SceneSetup.CreateModalCard("Card", confirmModal.transform, "Eliminar tarjeta", new Vector2(720f, 340f));
            var confirmText = Sprint1SceneSetup.CreateTmpText("ConfirmText", confirmCard.transform, "¿Eliminar esta tarjeta y sus archivos locales?", 24f, FontStyles.Normal, Sprint1SceneSetup.TextMain, TextAlignmentOptions.Center);
            Sprint1SceneSetup.SetRect(confirmText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 8f), new Vector2(620f, 96f));
            var confirmNo = Sprint1SceneSetup.CreateCooldownButton("ConfirmNoButton", confirmCard.transform, "Cancelar", Sprint1SceneSetup.TextMuted, Sprint1SceneSetup.TextLight, 24f, roundedCard);
            Sprint1SceneSetup.SetRect(confirmNo.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-150f, 60f), new Vector2(240f, 68f));
            var confirmYes = Sprint1SceneSetup.CreateCooldownButton("ConfirmYesButton", confirmCard.transform, "Eliminar", Sprint1SceneSetup.SoftCoral, Sprint1SceneSetup.TextLight, 24f, roundedCard);
            Sprint1SceneSetup.SetRect(confirmYes.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(150f, 60f), new Vector2(240f, 68f));
            confirmModal.SetActive(false);

            // Base card picker modal
            var basePickerModal = Sprint1SceneSetup.CreatePanel("BaseCardPickerModal", root.transform, Sprint1SceneSetup.BackdropDim);
            Sprint1SceneSetup.Stretch(basePickerModal.GetComponent<RectTransform>());
            var pickerCard = Sprint1SceneSetup.CreateModalCard("Card", basePickerModal.transform, "Reemplazar tarjeta base", new Vector2(780f, 680f));
            var pickerTitle = pickerCard.transform.Find("Header/Title")?.GetComponent<TextMeshProUGUI>();
            var pickerContent = CreateVerticalScrollView("PickerScrollView", pickerCard.transform, new Vector2(28f, 108f), new Vector2(-28f, -116f), 10f, roundedCard, true);
            var pickerRow = Sprint1SceneSetup.CreatePanel("BasePickerRowTemplate", pickerContent, Sprint1SceneSetup.InputSurface, roundedCard);
            var pickerRowBtn = pickerRow.AddComponent<CooldownButton>();
            pickerRowBtn.targetGraphic = pickerRow.GetComponent<Image>();
            var pickerRowLe = pickerRow.AddComponent<LayoutElement>();
            pickerRowLe.preferredHeight = 72f;
            var pRowTitle = Sprint1SceneSetup.CreateTmpText("Title", pickerRow.transform, "Tarjeta base", 23f, FontStyles.Bold, Sprint1SceneSetup.TextMain, TextAlignmentOptions.MidlineLeft);
            Sprint1SceneSetup.SetRect(pRowTitle.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 14f), new Vector2(-48f, 30f));
            var pRowSub = Sprint1SceneSetup.CreateTmpText("Subtitle", pickerRow.transform, "Reemplaza esta tarjeta", 17f, FontStyles.Normal, Sprint1SceneSetup.TextMuted, TextAlignmentOptions.MidlineLeft);
            Sprint1SceneSetup.SetRect(pRowSub.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, -16f), new Vector2(-48f, 24f));
            pickerRow.SetActive(false);
            var pickerClose = Sprint1SceneSetup.CreateCooldownButton("PickerCloseButton", pickerCard.transform, "Cerrar", Sprint1SceneSetup.TextMuted, Sprint1SceneSetup.TextLight, 22f, roundedCard);
            Sprint1SceneSetup.SetRect(pickerClose.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 52f), new Vector2(260f, 60f));
            basePickerModal.SetActive(false);

            // Full-screen live camera fallback modal (with confirmation ✓ / Retake)
            Transform camParent = overlayParent != null ? overlayParent : root.transform;
            var cameraModal = Sprint1SceneSetup.CreatePanel("CameraCaptureModal", camParent, Sprint1SceneSetup.Hex("#141B20"));
            Sprint1SceneSetup.Stretch(cameraModal.GetComponent<RectTransform>());
            cameraModal.transform.SetAsLastSibling();

            var camSafe = new GameObject("SafeAreaRoot", typeof(RectTransform), typeof(SafeAreaFitter));
            camSafe.transform.SetParent(cameraModal.transform, false);
            Sprint1SceneSetup.Stretch(camSafe.GetComponent<RectTransform>());

            var camFrame = Sprint1SceneSetup.CreatePanel("CameraPreviewFrame", camSafe.transform, Sprint1SceneSetup.Hex("#0F1418"));
            camFrame.AddComponent<RectMask2D>();
            var cfRt = camFrame.GetComponent<RectTransform>();
            cfRt.anchorMin = Vector2.zero;
            cfRt.anchorMax = Vector2.one;
            cfRt.offsetMin = new Vector2(48f, 184f);
            cfRt.offsetMax = new Vector2(-48f, -36f);

            var rawGo = new GameObject("CameraPreviewRawImage", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
            rawGo.transform.SetParent(camFrame.transform, false);
            var rawImg = rawGo.GetComponent<RawImage>();
            rawImg.raycastTarget = false;
            var arf = rawGo.GetComponent<AspectRatioFitter>();
            arf.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            arf.aspectRatio = 16f / 9f;
            Sprint1SceneSetup.Stretch(rawGo.GetComponent<RectTransform>());

            var camStatus = Sprint1SceneSetup.CreateTmpText("CameraStatusText", camSafe.transform, "Preparando cámara...", 24f, FontStyles.Bold, Sprint1SceneSetup.TextLight, TextAlignmentOptions.Center);
            Sprint1SceneSetup.SetRect(camStatus.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(1100f, 44f));

            var camCancel = Sprint1SceneSetup.CreateCooldownButton("CameraCancelButton", camSafe.transform, "Cancelar", Sprint1SceneSetup.SoftCoral, Sprint1SceneSetup.TextLight, 26f, roundedCard);
            Sprint1SceneSetup.SetRect(camCancel.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-420f, 72f), new Vector2(280f, 84f));
            var camSwitch = Sprint1SceneSetup.CreateCooldownButton("CameraSwitchButton", camSafe.transform, "Cambiar cámara", Sprint1SceneSetup.CardSurface, Sprint1SceneSetup.TextMain, 24f, roundedCard);
            Sprint1SceneSetup.SetRect(camSwitch.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 72f), new Vector2(300f, 84f));
            var camCapture = Sprint1SceneSetup.CreateCooldownButton("CameraCaptureButton", camSafe.transform, "Tomar foto", Sprint1SceneSetup.SuccessGreen, Sprint1SceneSetup.TextLight, 28f, roundedCard);
            Sprint1SceneSetup.SetRect(camCapture.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(420f, 72f), new Vector2(320f, 92f));

            var camRetake = Sprint1SceneSetup.CreateCooldownButton("CameraRetakeButton", camSafe.transform, "Repetir", Sprint1SceneSetup.RewardAmber, Sprint1SceneSetup.TextMain, 26f, roundedCard);
            Sprint1SceneSetup.SetRect(camRetake.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 72f), new Vector2(280f, 84f));
            var camConfirm = Sprint1SceneSetup.CreateCooldownButton("CameraConfirmButton", camSafe.transform, "Usar foto ✓", Sprint1SceneSetup.SuccessGreen, Sprint1SceneSetup.TextLight, 28f, roundedCard);
            Sprint1SceneSetup.SetRect(camConfirm.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(420f, 72f), new Vector2(320f, 92f));
            camRetake.gameObject.SetActive(false);
            camConfirm.gameObject.SetActive(false);
            cameraModal.SetActive(false);

            creator = root.AddComponent<CustomCardCreator>();
            var so = new SerializedObject(creator);
            Sprint1SceneSetup.SetObj(so, "newCardButton", newBtn);
            Sprint1SceneSetup.SetObj(so, "cardListContainer", scrollContent);
            Sprint1SceneSetup.SetObj(so, "cardRowTemplate", rowTemplate);
            Sprint1SceneSetup.SetObj(so, "emptyListText", emptyListText);
            Sprint1SceneSetup.SetObj(so, "formTitleText", formTitle);
            Sprint1SceneSetup.SetObj(so, "wordInput", wordInput);
            Sprint1SceneSetup.SetObjArray(so, "categoryButtons", catButtons);
            Sprint1SceneSetup.SetObjArray(so, "categoryLabels", catLabels);
            Sprint1SceneSetup.SetObj(so, "photoPreviewImage", photoImg);
            Sprint1SceneSetup.SetObj(so, "photoPlaceholderText", photoPh);
            Sprint1SceneSetup.SetObj(so, "takePhotoButton", takePhotoBtn);
            Sprint1SceneSetup.SetObj(so, "pickPhotoButton", pickPhotoBtn);
            Sprint1SceneSetup.SetObj(so, "generateTestPhotoButton", testPhotoBtn);
            Sprint1SceneSetup.SetObj(so, "clearPhotoButton", clearPhotoBtn);
            Sprint1SceneSetup.SetObj(so, "baseCardCatalog", baseCardCatalog);
            Sprint1SceneSetup.SetObj(so, "pickReplaceBaseButton", pickReplaceBtn);
            Sprint1SceneSetup.SetObj(so, "replaceBaseLabel", replaceLabel);
            Sprint1SceneSetup.SetObj(so, "clearReplaceBaseButton", clearReplaceBtn);
            Sprint1SceneSetup.SetObj(so, "basePickerModalRoot", basePickerModal);
            Sprint1SceneSetup.SetObj(so, "basePickerTitleText", pickerTitle);
            Sprint1SceneSetup.SetObj(so, "basePickerListContainer", pickerContent);
            Sprint1SceneSetup.SetObj(so, "basePickerRowTemplate", pickerRow);
            Sprint1SceneSetup.SetObj(so, "basePickerCloseButton", pickerClose);
            Sprint1SceneSetup.SetObj(so, "cameraModalRoot", cameraModal);
            Sprint1SceneSetup.SetObj(so, "cameraPreviewRawImage", rawImg);
            Sprint1SceneSetup.SetObj(so, "cameraPreviewAspect", arf);
            Sprint1SceneSetup.SetObj(so, "cameraStatusText", camStatus);
            Sprint1SceneSetup.SetObj(so, "cameraCaptureButton", camCapture);
            Sprint1SceneSetup.SetObj(so, "cameraConfirmButton", camConfirm);
            Sprint1SceneSetup.SetObj(so, "cameraRetakeButton", camRetake);
            Sprint1SceneSetup.SetObj(so, "cameraSwitchButton", camSwitch);
            Sprint1SceneSetup.SetObj(so, "cameraCancelButton", camCancel);
            Sprint1SceneSetup.SetObj(so, "recordVoiceButton", recVoiceBtn);
            Sprint1SceneSetup.SetObj(so, "recordVoiceLabel", recVoiceBtn.GetComponentInChildren<TextMeshProUGUI>());
            Sprint1SceneSetup.SetObj(so, "playVoiceButton", playVoiceBtn);
            Sprint1SceneSetup.SetObj(so, "clearVoiceButton", clearVoiceBtn);
            Sprint1SceneSetup.SetObj(so, "voiceStatusText", voiceStatus);
            Sprint1SceneSetup.SetObj(so, "recordClueButton", recClueBtn);
            Sprint1SceneSetup.SetObj(so, "recordClueLabel", recClueBtn.GetComponentInChildren<TextMeshProUGUI>());
            Sprint1SceneSetup.SetObj(so, "playClueButton", playClueBtn);
            Sprint1SceneSetup.SetObj(so, "clearClueButton", clearClueBtn);
            Sprint1SceneSetup.SetObj(so, "clueStatusText", clueStatus);
            Sprint1SceneSetup.SetObj(so, "magicBoxBadgeBackground", badgeGo.GetComponent<Image>());
            Sprint1SceneSetup.SetObj(so, "magicBoxBadgeText", badgeText);
            Sprint1SceneSetup.SetObj(so, "feedbackText", feedback);
            Sprint1SceneSetup.SetObj(so, "saveCardButton", saveBtn);
            Sprint1SceneSetup.SetObj(so, "deleteCardButton", deleteBtn);
            Sprint1SceneSetup.SetObj(so, "deleteConfirmRoot", confirmModal);
            Sprint1SceneSetup.SetObj(so, "deleteConfirmText", confirmText);
            Sprint1SceneSetup.SetObj(so, "deleteConfirmYesButton", confirmYes);
            Sprint1SceneSetup.SetObj(so, "deleteConfirmNoButton", confirmNo);
            so.ApplyModifiedPropertiesWithoutUndo();

            return root;
        }

        private struct ProgressTabRefs
        {
            public TextMeshProUGUI totalSessions;
            public TextMeshProUGUI approxMinutes;
            public TextMeshProUGUI lastSession;
            public UnityEngine.Object[] statTitles;
            public UnityEngine.Object[] statDetails;
            public UnityEngine.Object[] statDots;
            public CooldownButton copySummaryBtn;
            public TMP_InputField noteInput;
            public CooldownButton saveNoteBtn;
            public TextMeshProUGUI noteFeedback;
            public Transform notesContainer;
            public GameObject noteRowTemplate;
            public TextMeshProUGUI emptyNotesText;
        }

        private static GameObject BuildProgressTab(Transform parent, Sprite roundedCard, out ProgressTabRefs refs)
        {
            refs = new ProgressTabRefs();
            var root = new GameObject("TabProgressPanel", typeof(RectTransform));
            root.transform.SetParent(parent, false);
            Sprint1SceneSetup.Stretch(root.GetComponent<RectTransform>());

            // Top summary cards row
            var topRow = new GameObject("SummaryMetricsRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            topRow.transform.SetParent(root.transform, false);
            var trRt = topRow.GetComponent<RectTransform>();
            trRt.anchorMin = new Vector2(0f, 1f);
            trRt.anchorMax = new Vector2(1f, 1f);
            trRt.pivot = new Vector2(0.5f, 1f);
            trRt.offsetMin = new Vector2(0f, -124f);
            trRt.offsetMax = new Vector2(-340f, 0f);
            var trHlg = topRow.GetComponent<HorizontalLayoutGroup>();
            trHlg.spacing = 22f;
            trHlg.childControlWidth = true;
            trHlg.childControlHeight = true;
            trHlg.childForceExpandWidth = true;
            trHlg.childForceExpandHeight = true;

            refs.totalSessions = CreateMetricCard(topRow.transform, "Sesiones totales", "0", roundedCard);
            refs.approxMinutes = CreateMetricCard(topRow.transform, "Tiempo aproximado", "0 min", roundedCard);
            refs.lastSession = CreateMetricCard(topRow.transform, "Última sesión", "Sin sesiones", roundedCard, 28f);

            refs.copySummaryBtn = Sprint1SceneSetup.CreateCooldownButton("CopySummaryButton", root.transform, "Copiar resumen\n(WhatsApp / texto)", Sprint1SceneSetup.CalmBlue, Sprint1SceneSetup.TextLight, 22f, roundedCard);
            var csRt = refs.copySummaryBtn.GetComponent<RectTransform>();
            csRt.anchorMin = new Vector2(1f, 1f);
            csRt.anchorMax = new Vector2(1f, 1f);
            csRt.pivot = new Vector2(1f, 1f);
            csRt.anchoredPosition = Vector2.zero;
            csRt.sizeDelta = new Vector2(316f, 124f);

            // Activity stats row
            var actRow = new GameObject("ActivityStatsRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            actRow.transform.SetParent(root.transform, false);
            var arRt = actRow.GetComponent<RectTransform>();
            arRt.anchorMin = new Vector2(0f, 1f);
            arRt.anchorMax = new Vector2(1f, 1f);
            arRt.pivot = new Vector2(0.5f, 1f);
            arRt.offsetMin = new Vector2(0f, -278f);
            arRt.offsetMax = new Vector2(0f, -148f);
            var arHlg = actRow.GetComponent<HorizontalLayoutGroup>();
            arHlg.spacing = 20f;
            arHlg.childControlWidth = true;
            arHlg.childControlHeight = true;
            arHlg.childForceExpandWidth = true;
            arHlg.childForceExpandHeight = true;

            string[] activityNames = { "Tarjetas Vivas", "Caja Mágica", "Arma la Acción", "Cuentos" };
            refs.statTitles = new UnityEngine.Object[4];
            refs.statDetails = new UnityEngine.Object[4];
            refs.statDots = new UnityEngine.Object[4];

            for (int i = 0; i < 4; i++)
            {
                var card = Sprint1SceneSetup.CreatePanel($"StatCard_{i}", actRow.transform, Sprint1SceneSetup.CardSurface, roundedCard);
                var dot = Sprint1SceneSetup.CreatePanel("StatusDot", card.transform, Sprint1SceneSetup.CalmBlue, roundedCard).GetComponent<Image>();
                Sprint1SceneSetup.SetRect(dot.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(38f, 16f), new Vector2(26f, 26f));
                var stTitle = Sprint1SceneSetup.CreateTmpText("Title", card.transform, activityNames[i], 26f, FontStyles.Bold, Sprint1SceneSetup.TextMain, TextAlignmentOptions.MidlineLeft);
                Sprint1SceneSetup.SetRect(stTitle.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(32f, 16f), new Vector2(-92f, 36f));
                var stDetail = Sprint1SceneSetup.CreateTmpText("Detail", card.transform, "Sin registros aún", 20f, FontStyles.Normal, Sprint1SceneSetup.TextMuted, TextAlignmentOptions.MidlineLeft);
                Sprint1SceneSetup.SetRect(stDetail.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(4f, -24f), new Vector2(-48f, 36f));

                refs.statTitles[i] = stTitle;
                refs.statDetails[i] = stDetail;
                refs.statDots[i] = dot;
            }

            // Caregiver observations panel
            var notesPanel = Sprint1SceneSetup.CreatePanel("CaregiverNotesPanel", root.transform, Sprint1SceneSetup.CardSurface, roundedCard);
            var npRt = notesPanel.GetComponent<RectTransform>();
            npRt.anchorMin = Vector2.zero;
            npRt.anchorMax = Vector2.one;
            npRt.offsetMin = Vector2.zero;
            npRt.offsetMax = new Vector2(0f, -304f);

            var notesHeading = Sprint1SceneSetup.CreateTmpText("NotesHeading", notesPanel.transform, "Observaciones del Cuidador (guardadas localmente)", 26f, FontStyles.Bold, Sprint1SceneSetup.TextMain, TextAlignmentOptions.MidlineLeft);
            Sprint1SceneSetup.SetRect(notesHeading.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -36f), new Vector2(-56f, 40f));

            refs.noteInput = Sprint1SceneSetup.CreateTmpInputField("NoteInput", notesPanel.transform, "Escribe una nota breve (ej. hoy pronunció 'mamá' al ver la foto)...", TMP_InputField.ContentType.Standard, 240);
            var niRt = refs.noteInput.GetComponent<RectTransform>();
            niRt.anchorMin = new Vector2(0f, 1f);
            niRt.anchorMax = new Vector2(1f, 1f);
            niRt.pivot = new Vector2(0.5f, 1f);
            niRt.offsetMin = new Vector2(28f, -130f);
            niRt.offsetMax = new Vector2(-280f, -66f);

            refs.saveNoteBtn = Sprint1SceneSetup.CreateCooldownButton("SaveNoteButton", notesPanel.transform, "Guardar nota", Sprint1SceneSetup.SuccessGreen, Sprint1SceneSetup.TextLight, 23f, roundedCard);
            var snRt = refs.saveNoteBtn.GetComponent<RectTransform>();
            snRt.anchorMin = new Vector2(1f, 1f);
            snRt.anchorMax = new Vector2(1f, 1f);
            snRt.pivot = new Vector2(1f, 1f);
            snRt.anchoredPosition = new Vector2(-28f, -66f);
            snRt.sizeDelta = new Vector2(232f, 64f);

            refs.noteFeedback = Sprint1SceneSetup.CreateTmpText("NoteFeedbackText", notesPanel.transform, string.Empty, 19f, FontStyles.Normal, Sprint1SceneSetup.SuccessGreen, TextAlignmentOptions.MidlineLeft);
            Sprint1SceneSetup.SetRect(refs.noteFeedback.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -148f), new Vector2(-56f, 28f));

            refs.notesContainer = CreateVerticalScrollView("NotesScrollView", notesPanel.transform, new Vector2(28f, 20f), new Vector2(-28f, -170f), 10f, roundedCard, false);
            var noteRow = Sprint1SceneSetup.CreatePanel("NoteRowTemplate", refs.notesContainer, Sprint1SceneSetup.InputSurface, roundedCard);
            var nrLe = noteRow.AddComponent<LayoutElement>();
            nrLe.preferredHeight = 76f;

            var dText = Sprint1SceneSetup.CreateTmpText("DateText", noteRow.transform, "01/01/2026 10:00", 18f, FontStyles.Bold, Sprint1SceneSetup.CalmBlue, TextAlignmentOptions.MidlineLeft);
            Sprint1SceneSetup.SetRect(dText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(126f, 16f), new Vector2(212f, 26f));
            var bText = Sprint1SceneSetup.CreateTmpText("BodyText", noteRow.transform, "Observación", 21f, FontStyles.Normal, Sprint1SceneSetup.TextMain, TextAlignmentOptions.MidlineLeft);
            Sprint1SceneSetup.SetRect(bText.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-72f, -12f), new Vector2(-200f, 36f));
            var delNoteBtn = Sprint1SceneSetup.CreateCooldownButton("DeleteNoteButton", noteRow.transform, "Borrar", Sprint1SceneSetup.SoftCoral, Sprint1SceneSetup.TextLight, 18f, roundedCard);
            Sprint1SceneSetup.SetRect(delNoteBtn.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-72f, 0f), new Vector2(114f, 44f));
            noteRow.SetActive(false);
            refs.noteRowTemplate = noteRow;

            refs.emptyNotesText = Sprint1SceneSetup.CreateTmpText("EmptyNotesText", notesPanel.transform, "Aún no hay observaciones registradas para este perfil.", 22f, FontStyles.Italic, Sprint1SceneSetup.TextMuted, TextAlignmentOptions.Center);
            Sprint1SceneSetup.SetRect(refs.emptyNotesText.rectTransform, new Vector2(0.5f, 0.34f), new Vector2(0.5f, 0.34f), Vector2.zero, new Vector2(720f, 60f));

            return root;
        }

        private static TextMeshProUGUI CreateMetricCard(Transform parent, string label, string initialValue, Sprite roundedCard, float valueSize = 40f)
        {
            var card = Sprint1SceneSetup.CreatePanel($"Metric_{label}", parent, Sprint1SceneSetup.CardSurface, roundedCard);
            var lbl = Sprint1SceneSetup.CreateTmpText("Label", card.transform, label, 20f, FontStyles.Bold, Sprint1SceneSetup.TextMuted, TextAlignmentOptions.Center);
            Sprint1SceneSetup.SetRect(lbl.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(400f, 32f));
            var val = Sprint1SceneSetup.CreateTmpText("Value", card.transform, initialValue, valueSize, FontStyles.Bold, Sprint1SceneSetup.TextMain, TextAlignmentOptions.Center);
            Sprint1SceneSetup.SetRect(val.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -14f), new Vector2(420f, 60f));
            return val;
        }

        private struct SettingsTabRefs
        {
            public UnityEngine.Object[] starButtons;
            public UnityEngine.Object[] sensoryButtons;
            public UnityEngine.Object[] sensoryLabels;
            public UnityEngine.Object[] qualityButtons;
            public UnityEngine.Object[] qualityLabels;
            public UnityEngine.Object[] timerButtons;
            public UnityEngine.Object[] timerLabels;
            public TextMeshProUGUI statusText;
            public TMP_InputField currentPin;
            public TMP_InputField newPin;
            public TMP_InputField confirmNewPin;
            public CooldownButton changePinBtn;
            public TextMeshProUGUI pinFeedback;
        }

        private static GameObject BuildSettingsTab(
            Transform parent,
            Sprite roundedCard,
            Sprite starFilled,
            Sprite starEmpty,
            out SettingsTabRefs refs)
        {
            refs = new SettingsTabRefs();
            var root = new GameObject("TabSettingsPanel", typeof(RectTransform));
            root.transform.SetParent(parent, false);
            Sprint1SceneSetup.Stretch(root.GetComponent<RectTransform>());

            // Left column: Profile, Sensory, Quality, SessionTimer
            var left = Sprint1SceneSetup.CreatePanel("ProfileSettingsCard", root.transform, Sprint1SceneSetup.CardSurface, roundedCard);
            var lRt = left.GetComponent<RectTransform>();
            lRt.anchorMin = new Vector2(0f, 0f);
            lRt.anchorMax = new Vector2(0.58f, 1f);
            lRt.offsetMin = Vector2.zero;
            lRt.offsetMax = new Vector2(-12f, 0f);

            var sHeader = Sprint1SceneSetup.CreateTmpText("Header", left.transform, "Perfil activo y experiencia", 28f, FontStyles.Bold, Sprint1SceneSetup.TextMain, TextAlignmentOptions.MidlineLeft);
            Sprint1SceneSetup.SetRect(sHeader.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -38f), new Vector2(-64f, 44f));

            refs.statusText = Sprint1SceneSetup.CreateTmpText("SettingsStatusText", left.transform, string.Empty, 20f, FontStyles.Normal, Sprint1SceneSetup.TextMuted, TextAlignmentOptions.MidlineLeft);
            Sprint1SceneSetup.SetRect(refs.statusText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -78f), new Vector2(-64f, 30f));

            // 1. Star Level
            var starLbl = Sprint1SceneSetup.CreateTmpText("StarLabel", left.transform, "Nivel comunicativo por estrellas:", 22f, FontStyles.Bold, Sprint1SceneSetup.TextMain, TextAlignmentOptions.MidlineLeft);
            Sprint1SceneSetup.SetRect(starLbl.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -132f), new Vector2(-64f, 32f));
            var starRow = CreateButtonRow("StarLevelRow", left.transform, -158f, 84f, 16f);
            string[] starNames = { "Exploro", "Construyo", "Aventurero" };
            refs.starButtons = new UnityEngine.Object[3];
            for (int i = 0; i < 3; i++)
            {
                var bGo = Sprint1SceneSetup.CreatePanel($"StarLevel_{i + 1}", starRow, Sprint1SceneSetup.InputSurface, roundedCard);
                var btn = bGo.AddComponent<CooldownButton>();
                btn.targetGraphic = bGo.GetComponent<Image>();
                var si = Sprint1SceneSetup.CreateStarIndicator("Stars", bGo.transform, starFilled, starEmpty, i + 1, 24f, 4f, true, Sprint1SceneSetup.TextMain, Sprint1SceneSetup.TextMuted);
                Sprint1SceneSetup.SetRect(si.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 14f), new Vector2(140f, 28f));
                var t = Sprint1SceneSetup.CreateTmpText("Label", bGo.transform, starNames[i], 20f, FontStyles.Bold, Sprint1SceneSetup.TextMain, TextAlignmentOptions.Center);
                Sprint1SceneSetup.SetRect(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -18f), new Vector2(220f, 28f));
                refs.starButtons[i] = btn;
            }

            // 2. Sensory Mode
            var sensLbl = Sprint1SceneSetup.CreateTmpText("SensoryLabel", left.transform, "Modo sensorial:", 22f, FontStyles.Bold, Sprint1SceneSetup.TextMain, TextAlignmentOptions.MidlineLeft);
            Sprint1SceneSetup.SetRect(sensLbl.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -296f), new Vector2(-64f, 32f));
            var sensRow = CreateButtonRow("SensoryRow", left.transform, -322f, 70f, 16f);
            string[] sensNames = { "Dinámico", "Equilibrado", "Calma Total" };
            refs.sensoryButtons = new UnityEngine.Object[3];
            refs.sensoryLabels = new UnityEngine.Object[3];
            for (int i = 0; i < 3; i++)
            {
                var btn = Sprint1SceneSetup.CreateCooldownButton($"Sensory_{i}", sensRow, sensNames[i], Sprint1SceneSetup.InputSurface, Sprint1SceneSetup.TextMain, 22f, roundedCard);
                refs.sensoryButtons[i] = btn;
                refs.sensoryLabels[i] = btn.GetComponentInChildren<TextMeshProUGUI>();
            }

            // 3. Graphic Quality
            var qualLbl = Sprint1SceneSetup.CreateTmpText("QualityLabel", left.transform, "Calidad gráfica (se aplica al instante):", 22f, FontStyles.Bold, Sprint1SceneSetup.TextMain, TextAlignmentOptions.MidlineLeft);
            Sprint1SceneSetup.SetRect(qualLbl.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -448f), new Vector2(-64f, 32f));
            var qualRow = CreateButtonRow("QualityRow", left.transform, -474f, 70f, 16f);
            string[] qualNames = { "Bajo (30 FPS)", "Medio (60 FPS)", "Alto (60 FPS)" };
            refs.qualityButtons = new UnityEngine.Object[3];
            refs.qualityLabels = new UnityEngine.Object[3];
            for (int i = 0; i < 3; i++)
            {
                var btn = Sprint1SceneSetup.CreateCooldownButton($"Quality_{i}", qualRow, qualNames[i], Sprint1SceneSetup.InputSurface, Sprint1SceneSetup.TextMain, 22f, roundedCard);
                refs.qualityButtons[i] = btn;
                refs.qualityLabels[i] = btn.GetComponentInChildren<TextMeshProUGUI>();
            }

            // 4. Session Timer Limit
            var timerLbl = Sprint1SceneSetup.CreateTmpText("TimerLabel", left.transform, "Límite de tiempo por sesión (descanso amable):", 22f, FontStyles.Bold, Sprint1SceneSetup.TextMain, TextAlignmentOptions.MidlineLeft);
            Sprint1SceneSetup.SetRect(timerLbl.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -600f), new Vector2(-64f, 32f));
            var timerRow = CreateButtonRow("SessionTimerRow", left.transform, -626f, 70f, 12f);
            refs.timerButtons = new UnityEngine.Object[SessionTimer.AllowedLimitMinutes.Length];
            refs.timerLabels = new UnityEngine.Object[SessionTimer.AllowedLimitMinutes.Length];
            for (int i = 0; i < SessionTimer.AllowedLimitMinutes.Length; i++)
            {
                int mins = SessionTimer.AllowedLimitMinutes[i];
                var btn = Sprint1SceneSetup.CreateCooldownButton($"Timer_{mins}", timerRow, SessionTimer.FormatLimitLabel(mins), Sprint1SceneSetup.InputSurface, Sprint1SceneSetup.TextMain, 20f, roundedCard);
                refs.timerButtons[i] = btn;
                refs.timerLabels[i] = btn.GetComponentInChildren<TextMeshProUGUI>();
            }

            var timerNote = Sprint1SceneSetup.CreateTmpText("TimerNote", left.transform, "Al cumplirse el límite durante el juego, aparece un aviso cálido ('Hora de descansar') sin sonidos bruscos. Solo un adulto con PIN puede extenderlo.", 18f, FontStyles.Italic, Sprint1SceneSetup.TextMuted, TextAlignmentOptions.MidlineLeft);
            Sprint1SceneSetup.SetRect(timerNote.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -736f), new Vector2(-64f, 64f));

            // Right column: Change Parental PIN
            var right = Sprint1SceneSetup.CreatePanel("PinSettingsCard", root.transform, Sprint1SceneSetup.CardSurface, roundedCard);
            var rRt = right.GetComponent<RectTransform>();
            rRt.anchorMin = new Vector2(0.58f, 0f);
            rRt.anchorMax = new Vector2(1f, 1f);
            rRt.offsetMin = new Vector2(12f, 0f);
            rRt.offsetMax = Vector2.zero;

            var pHeader = Sprint1SceneSetup.CreateTmpText("PinHeader", right.transform, "Cambiar PIN parental", 28f, FontStyles.Bold, Sprint1SceneSetup.TextMain, TextAlignmentOptions.MidlineLeft);
            Sprint1SceneSetup.SetRect(pHeader.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -38f), new Vector2(-64f, 44f));

            var curLbl = Sprint1SceneSetup.CreateTmpText("CurrentPinLabel", right.transform, "PIN actual (4 números):", 21f, FontStyles.Bold, Sprint1SceneSetup.TextMuted, TextAlignmentOptions.MidlineLeft);
            Sprint1SceneSetup.SetRect(curLbl.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -116f), new Vector2(-64f, 30f));
            refs.currentPin = Sprint1SceneSetup.CreateTmpInputField("CurrentPinInput", right.transform, "****", TMP_InputField.ContentType.Pin, 4);
            Sprint1SceneSetup.SetRect(refs.currentPin.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -168f), new Vector2(-64f, 64f));

            var newLbl = Sprint1SceneSetup.CreateTmpText("NewPinLabel", right.transform, "Nuevo PIN (4 números):", 21f, FontStyles.Bold, Sprint1SceneSetup.TextMuted, TextAlignmentOptions.MidlineLeft);
            Sprint1SceneSetup.SetRect(newLbl.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -242f), new Vector2(-64f, 30f));
            refs.newPin = Sprint1SceneSetup.CreateTmpInputField("NewPinInput", right.transform, "****", TMP_InputField.ContentType.Pin, 4);
            Sprint1SceneSetup.SetRect(refs.newPin.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -294f), new Vector2(-64f, 64f));

            var confLbl = Sprint1SceneSetup.CreateTmpText("ConfirmPinLabel", right.transform, "Repite el nuevo PIN:", 21f, FontStyles.Bold, Sprint1SceneSetup.TextMuted, TextAlignmentOptions.MidlineLeft);
            Sprint1SceneSetup.SetRect(confLbl.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -368f), new Vector2(-64f, 30f));
            refs.confirmNewPin = Sprint1SceneSetup.CreateTmpInputField("ConfirmNewPinInput", right.transform, "****", TMP_InputField.ContentType.Pin, 4);
            Sprint1SceneSetup.SetRect(refs.confirmNewPin.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -420f), new Vector2(-64f, 64f));

            refs.pinFeedback = Sprint1SceneSetup.CreateTmpText("PinFeedbackText", right.transform, string.Empty, 20f, FontStyles.Normal, Sprint1SceneSetup.SoftCoral, TextAlignmentOptions.Center);
            Sprint1SceneSetup.SetRect(refs.pinFeedback.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -496f), new Vector2(640f, 44f));

            refs.changePinBtn = Sprint1SceneSetup.CreateCooldownButton("ChangePinButton", right.transform, "Cambiar PIN", Sprint1SceneSetup.CalmBlue, Sprint1SceneSetup.TextLight, 24f, roundedCard);
            Sprint1SceneSetup.SetRect(refs.changePinBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -568f), new Vector2(340f, 68f));

            var recNote = Sprint1SceneSetup.CreateTmpText("RecoveryInfo", right.transform, "Las 2 preguntas de recuperación offline configuradas inicialmente siguen funcionando si alguna vez olvidas tu PIN.", 18f, FontStyles.Italic, Sprint1SceneSetup.TextMuted, TextAlignmentOptions.Center);
            Sprint1SceneSetup.SetRect(recNote.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 84f), new Vector2(640f, 82f));

            return root;
        }

        private static Transform CreateButtonRow(string name, Transform parent, float topY, float height, float spacing)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(32f, topY - height);
            rt.offsetMax = new Vector2(-32f, topY);
            var hlg = go.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = spacing;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;
            return go.transform;
        }

        private static Transform CreateVerticalScrollView(
            string name,
            Transform parent,
            Vector2 offsetMin,
            Vector2 offsetMax,
            float spacing,
            Sprite roundedCard = null,
            bool alwaysShowScrollbar = false)
        {
            var scrollGo = Sprint1SceneSetup.CreatePanel(name, parent, new Color(0f, 0f, 0f, 0f));
            var scroll = scrollGo.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 32f;
            var sRt = scrollGo.GetComponent<RectTransform>();
            sRt.anchorMin = Vector2.zero;
            sRt.anchorMax = Vector2.one;
            sRt.offsetMin = offsetMin;
            sRt.offsetMax = offsetMax;

            var viewport = Sprint1SceneSetup.CreatePanel("Viewport", scrollGo.transform, new Color(0f, 0f, 0f, 0f));
            viewport.AddComponent<RectMask2D>();
            var vpRt = viewport.GetComponent<RectTransform>();
            vpRt.anchorMin = Vector2.zero;
            vpRt.anchorMax = Vector2.one;
            vpRt.offsetMin = Vector2.zero;
            vpRt.offsetMax = new Vector2(alwaysShowScrollbar ? -24f : 0f, 0f);
            scroll.viewport = vpRt;

            var content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            content.transform.SetParent(viewport.transform, false);
            var cRt = content.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0f, 1f);
            cRt.anchorMax = new Vector2(1f, 1f);
            cRt.pivot = new Vector2(0.5f, 1f);
            cRt.anchoredPosition = Vector2.zero;
            cRt.sizeDelta = Vector2.zero;

            var vlg = content.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = spacing;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = content.GetComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

            scroll.content = cRt;

            // Visible vertical scrollbar so users immediately notice scrollable lists.
            var sbGo = Sprint1SceneSetup.CreatePanel("Scrollbar Vertical", scrollGo.transform, Sprint1SceneSetup.Hex("#E0D9CA"), roundedCard);
            var sbRt = sbGo.GetComponent<RectTransform>();
            sbRt.anchorMin = new Vector2(1f, 0f);
            sbRt.anchorMax = new Vector2(1f, 1f);
            sbRt.pivot = new Vector2(1f, 0.5f);
            sbRt.offsetMin = new Vector2(-16f, 0f);
            sbRt.offsetMax = Vector2.zero;

            var slidingArea = new GameObject("Sliding Area", typeof(RectTransform));
            slidingArea.transform.SetParent(sbGo.transform, false);
            var saRt = slidingArea.GetComponent<RectTransform>();
            saRt.anchorMin = Vector2.zero;
            saRt.anchorMax = Vector2.one;
            saRt.offsetMin = new Vector2(2f, 2f);
            saRt.offsetMax = new Vector2(-2f, -2f);

            var handleGo = Sprint1SceneSetup.CreatePanel("Handle", slidingArea.transform, Sprint1SceneSetup.Hex("#7A8B99"), roundedCard);
            var handleImg = handleGo.GetComponent<Image>();
            var handleRt = handleGo.GetComponent<RectTransform>();
            handleRt.anchorMin = Vector2.zero;
            handleRt.anchorMax = Vector2.one;
            handleRt.offsetMin = Vector2.zero;
            handleRt.offsetMax = Vector2.zero;

            var scrollbar = sbGo.AddComponent<Scrollbar>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scrollbar.handleRect = handleRt;
            scrollbar.targetGraphic = handleImg;

            scroll.verticalScrollbar = scrollbar;
            scroll.verticalScrollbarSpacing = 8f;
            scroll.verticalScrollbarVisibility = alwaysShowScrollbar
                ? ScrollRect.ScrollbarVisibility.Permanent
                : ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;

            return content.transform;
        }

        private static void UpdateBootSceneWithSessionTimer(Sprite roundedCard)
        {
            if (!File.Exists(Path.Combine(Directory.GetCurrentDirectory(), BootScenePath))) return;

            EditorSceneManager.OpenScene(BootScenePath, OpenSceneMode.Single);
            var existing = UnityEngine.Object.FindObjectOfType<SessionTimer>(true);
            if (existing != null)
            {
                UnityEngine.Object.DestroyImmediate(existing.gameObject);
            }

            var timerGo = new GameObject("SessionTimer");
            var timer = timerGo.AddComponent<SessionTimer>();

            var canvas = Sprint1SceneSetup.CreateCanvas("SessionTimerCanvas");
            canvas.transform.SetParent(timerGo.transform, false);
            canvas.sortingOrder = 500;

            var overlay = Sprint1SceneSetup.CreatePanel("WarmRestOverlay", canvas.transform, new Color(0.969f, 0.957f, 0.925f, 0.96f));
            Sprint1SceneSetup.Stretch(overlay.GetComponent<RectTransform>());

            var safeGo = new GameObject("SafeAreaRoot", typeof(RectTransform), typeof(SafeAreaFitter));
            safeGo.transform.SetParent(overlay.transform, false);
            Sprint1SceneSetup.Stretch(safeGo.GetComponent<RectTransform>());

            var card = Sprint1SceneSetup.CreatePanel("RestCard", safeGo.transform, Sprint1SceneSetup.CardSurface, roundedCard);
            Sprint1SceneSetup.SetRect(card.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960f, 580f));

            var headline = Sprint1SceneSetup.CreateTmpText("HeadlineText", card.transform, "¡Muy bien por hoy!", 52f, FontStyles.Bold, Sprint1SceneSetup.TextMain, TextAlignmentOptions.Center);
            Sprint1SceneSetup.SetRect(headline.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(840f, 84f));

            var subtitle = Sprint1SceneSetup.CreateTmpText("SubtitleText", card.transform, "Hora de descansar. Jugaste muy bien.", 32f, FontStyles.Normal, Sprint1SceneSetup.TextMuted, TextAlignmentOptions.Center);
            Sprint1SceneSetup.SetRect(subtitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -196f), new Vector2(820f, 64f));

            var backProfilesBtn = Sprint1SceneSetup.CreateCooldownButton("BackToProfilesButton", card.transform, "Volver a Perfiles", Sprint1SceneSetup.CalmBlue, Sprint1SceneSetup.TextLight, 26f, roundedCard);
            Sprint1SceneSetup.SetRect(backProfilesBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-190f, 178f), new Vector2(320f, 76f));

            var unlockBtn = Sprint1SceneSetup.CreateCooldownButton("UnlockExtendButton", card.transform, "Desbloquear / Extender", Sprint1SceneSetup.RewardAmber, Sprint1SceneSetup.TextMain, 24f, roundedCard);
            Sprint1SceneSetup.SetRect(unlockBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(190f, 178f), new Vector2(340f, 76f));

            // Adult extend options panel (revealed only after passing ParentalGate)
            var extendPanel = Sprint1SceneSetup.CreatePanel("ExtendPanel", card.transform, Sprint1SceneSetup.InputSurface, roundedCard);
            Sprint1SceneSetup.SetRect(extendPanel.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 76f), new Vector2(880f, 108f));

            var extRow = new GameObject("ExtendRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            extRow.transform.SetParent(extendPanel.transform, false);
            var erRt = extRow.GetComponent<RectTransform>();
            erRt.anchorMin = Vector2.zero;
            erRt.anchorMax = Vector2.one;
            erRt.offsetMin = new Vector2(18f, 18f);
            erRt.offsetMax = new Vector2(-18f, -18f);
            var erHlg = extRow.GetComponent<HorizontalLayoutGroup>();
            erHlg.spacing = 12f;
            erHlg.childControlWidth = true;
            erHlg.childControlHeight = true;
            erHlg.childForceExpandWidth = true;
            erHlg.childForceExpandHeight = true;

            var ext10 = Sprint1SceneSetup.CreateCooldownButton("Extend10Button", extRow.transform, "+10 min", Sprint1SceneSetup.SuccessGreen, Sprint1SceneSetup.TextLight, 22f, roundedCard);
            var ext15 = Sprint1SceneSetup.CreateCooldownButton("Extend15Button", extRow.transform, "+15 min", Sprint1SceneSetup.SuccessGreen, Sprint1SceneSetup.TextLight, 22f, roundedCard);
            var disableToday = Sprint1SceneSetup.CreateCooldownButton("DisableTodayButton", extRow.transform, "Desactivar hoy", Sprint1SceneSetup.CardSurface, Sprint1SceneSetup.TextMain, 20f, roundedCard);
            var goCg = Sprint1SceneSetup.CreateCooldownButton("GoCaregiverButton", extRow.transform, "Zona Cuidador", Sprint1SceneSetup.CalmBlue, Sprint1SceneSetup.TextLight, 20f, roundedCard);
            extendPanel.SetActive(false);

            var gate = Sprint1SceneSetup.BuildParentalGateOverlay(overlay.transform);
            overlay.SetActive(false);

            var so = new SerializedObject(timer);
            Sprint1SceneSetup.SetObj(so, "overlayRoot", overlay);
            Sprint1SceneSetup.SetObj(so, "headlineText", headline);
            Sprint1SceneSetup.SetObj(so, "subtitleText", subtitle);
            Sprint1SceneSetup.SetObj(so, "unlockExtendButton", unlockBtn);
            Sprint1SceneSetup.SetObj(so, "backToProfilesButton", backProfilesBtn);
            Sprint1SceneSetup.SetObj(so, "extendPanelRoot", extendPanel);
            Sprint1SceneSetup.SetObj(so, "extend10Button", ext10);
            Sprint1SceneSetup.SetObj(so, "extend15Button", ext15);
            Sprint1SceneSetup.SetObj(so, "disableTodayButton", disableToday);
            Sprint1SceneSetup.SetObj(so, "goCaregiverButton", goCg);
            Sprint1SceneSetup.SetObj(so, "parentalGate", gate);
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        }

        private static void UpdateKidHubWithCaregiverAccess(Sprite roundedCard)
        {
            if (!File.Exists(Path.Combine(Directory.GetCurrentDirectory(), KidHubScenePath))) return;

            EditorSceneManager.OpenScene(KidHubScenePath, OpenSceneMode.Single);
            var hubController = UnityEngine.Object.FindObjectOfType<KidHubController>();
            var hubCanvas = GameObject.Find("KidHubCanvas");
            if (hubController == null || hubCanvas == null) return;

            var topBar = hubCanvas.transform.Find("TopBar");
            CooldownButton cgBtn = null;
            if (topBar != null)
            {
                var existingBtn = topBar.Find("CaregiverZoneButton");
                if (existingBtn != null)
                {
                    cgBtn = existingBtn.GetComponent<CooldownButton>();
                }
                else
                {
                    cgBtn = Sprint1SceneSetup.CreateCooldownButton(
                        "CaregiverZoneButton",
                        topBar,
                        "Cuidador",
                        Sprint1SceneSetup.CardSurface,
                        Sprint1SceneSetup.TextMuted,
                        22f,
                        roundedCard);
                }

                var rt = cgBtn.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(1f, 0.5f);
                rt.anchorMax = new Vector2(1f, 0.5f);
                rt.pivot = new Vector2(1f, 0.5f);
                rt.anchoredPosition = new Vector2(-352f, 0f);
                rt.sizeDelta = new Vector2(185f, 58f);
            }

            var existingGate = hubCanvas.transform.Find("ParentalGateOverlay");
            ParentalGateController gate = existingGate != null
                ? existingGate.GetComponent<ParentalGateController>()
                : Sprint1SceneSetup.BuildParentalGateOverlay(hubCanvas.transform);

            var so = new SerializedObject(hubController);
            if (cgBtn != null) Sprint1SceneSetup.SetObj(so, "caregiverZoneButton", cgBtn);
            if (gate != null) Sprint1SceneSetup.SetObj(so, "parentalGate", gate);
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        }

        private static void UpdateBuildSettings()
        {
            var ordered = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(BootScenePath, true),
                new EditorBuildSettingsScene(ProfileSelectScenePath, true),
                new EditorBuildSettingsScene(KidHubScenePath, true),
                new EditorBuildSettingsScene(CardsScenePath, true),
                new EditorBuildSettingsScene(MagicBoxScenePath, true),
                new EditorBuildSettingsScene(BuildActionScenePath, true),
                new EditorBuildSettingsScene(StoriesScenePath, true),
                new EditorBuildSettingsScene(CaregiverScenePath, true)
            };

            var known = new HashSet<string>
            {
                BootScenePath, ProfileSelectScenePath, KidHubScenePath, CardsScenePath,
                MagicBoxScenePath, BuildActionScenePath, StoriesScenePath, CaregiverScenePath,
                LegacyStoryScenePath
            };

            foreach (var existing in EditorBuildSettings.scenes)
            {
                if (!known.Contains(existing.path) && existing.path.StartsWith("Assets/_Project/Scenes/", StringComparison.Ordinal))
                {
                    ordered.Add(existing);
                }
            }

            EditorBuildSettings.scenes = ordered.ToArray();
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException("[Sprint5 SelfCheck] " + message);
            }
        }
    }
}
