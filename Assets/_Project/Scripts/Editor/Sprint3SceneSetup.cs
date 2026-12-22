using System;
using System.Collections.Generic;
using System.IO;
using HablaConmigo.Activities;
using HablaConmigo.Audio;
using HablaConmigo.Characters;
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
    public static class Sprint3SceneSetup
    {
        private const string KidHubScenePath = Sprint1SceneSetup.ScenesDir + "/02_KidHub.unity";
        private const string CardsScenePath = Sprint1SceneSetup.ScenesDir + "/03_Activity_Cards.unity";
        private const string MagicBoxScenePath = Sprint1SceneSetup.ScenesDir + "/04_Activity_MagicBox.unity";
        private const string CatalogAssetPath = Sprint1SceneSetup.ConfigDir + "/HubModuleCatalog.asset";
        private const string PropsPrefabDir = "Assets/_Project/Prefabs/Props";
        private const string PropsMatDir = "Assets/_Project/Art/Materials/Props";
        private const string MagicBoxPrefabPath = PropsPrefabDir + "/Placeholder_MagicBox.prefab";

        private const string CharactersDataDir = "Assets/_Project/Data/Characters";
        private const string PerritoAssetPath = CharactersDataDir + "/Character_Perrito.asset";
        private const string NinoAssetPath = CharactersDataDir + "/Character_Nino.asset";
        private const string NinaAssetPath = CharactersDataDir + "/Character_Nina.asset";
        private const string SharedFaceSetPath = CharactersDataDir + "/FaceExpressionSet.asset";

        [MenuItem("HablaConmigo/Sprint 3/Sincronizar Tarjetas desde CSV")]
        public static void SyncCardsMenu()
        {
            WordCardCsvImporter.SyncFromCsv(false);
            RunCardsSelfCheck();
        }

        [MenuItem("HablaConmigo/Sprint 3/Crear y Configurar Escenas")]
        public static void CreateAndConfigureScenes()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            Sprint1SceneSetup.EnsureFolder(Sprint1SceneSetup.ScenesDir);
            Sprint1SceneSetup.EnsureFolder(PropsPrefabDir);
            Sprint1SceneSetup.EnsureFolder(PropsMatDir);

            WordCardCatalogSO cardCatalog = AssetDatabase.LoadAssetAtPath<WordCardCatalogSO>(WordCardCsvImporter.CardsCatalogPath);
            if (cardCatalog == null || cardCatalog.cards == null || cardCatalog.cards.Count == 0)
            {
                WordCardCsvImporter.SyncFromCsv(true);
                cardCatalog = AssetDatabase.LoadAssetAtPath<WordCardCatalogSO>(WordCardCsvImporter.CardsCatalogPath);
            }

            SensoryPresetsSO sensory = Sprint1SceneSetup.GetOrCreateAsset<SensoryPresetsSO>(Sprint1SceneSetup.SensoryAssetPath);
            Sprint2ArtGenerator.EnsureStarSprites(out Sprite starFilled, out Sprite starEmpty);
            Sprite roundedCard = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/UI_RoundedCard.png");

            CharacterDefinitionSO[] characters = LoadCastDefinitions();
            FaceExpressionSetSO fallbackFaceSet = AssetDatabase.LoadAssetAtPath<FaceExpressionSetSO>(SharedFaceSetPath);
            GameObject magicBoxPrefab = CreateOrUpdateMagicBoxPrefab();

            BuildCardsActivityScene(starFilled, starEmpty, roundedCard, characters, fallbackFaceSet, cardCatalog, sensory);
            BuildMagicBoxActivityScene(starFilled, starEmpty, roundedCard, characters, fallbackFaceSet, magicBoxPrefab, cardCatalog, sensory);

            HubModuleCatalogSO hubCatalog = UpdateHubModuleCatalog();
            UpdateKidHubNonDestructively(hubCatalog);
            UpdateBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorSceneManager.OpenScene(Sprint1SceneSetup.BootScenePath, OpenSceneMode.Single);
            RunSelfCheck();

            EditorUtility.DisplayDialog(
                "Habla Conmigo - Sprint 3",
                "Escenas 03_Activity_Cards y 04_Activity_MagicBox creadas, Hub actualizado (sin tocar el elenco del Sprint 2) y Build Settings listo.\n\n" +
                "Presiona Play desde 00_Boot (o prueba 02_KidHub) para validar ambas actividades.",
                "Listo");
        }

        [MenuItem("HablaConmigo/Sprint 3/Ejecutar Auto-Verificación")]
        public static void RunSelfCheck()
        {
            Sprint1SceneSetup.RunSelfCheck();
            RunCardsSelfCheck();

            // Audio sensory volumes
            Assert(Mathf.Approximately(AudioManager.ComputeSfxVolume(SensoryMode.CalmaTotal), 0f),
                "CalmaTotal debe silenciar SFX (solo voz clara).");
            Assert(AudioManager.ComputeSfxVolume(SensoryMode.Equilibrado) < AudioManager.ComputeSfxVolume(SensoryMode.Dinamico),
                "Equilibrado debe tener volumen SFX menor que Dinámico.");
            float calmClueVol = AudioManager.ComputeClueVolume(SensoryMode.CalmaTotal);
            float dynClueVol = AudioManager.ComputeClueVolume(SensoryMode.Dinamico);
            Assert(calmClueVol > 0f && calmClueVol <= dynClueVol && dynClueVol <= 0.75f,
                "El volumen de pistas sonoras debe estar suavizado.");

            // CalmaTotal keeps slow gentle gestures without freezing the character.
            CharacterMotionController.ComputeSensoryScales(new SensoryPreset { mode = SensoryMode.CalmaTotal, animationSpeed = 0.5f }, out float calmAmp, out float calmSpd);
            CharacterMotionController.ComputeSensoryScales(new SensoryPreset { mode = SensoryMode.Equilibrado, animationSpeed = 0.75f }, out float eqAmp, out float eqSpd);
            Assert(calmAmp > 0f && calmSpd > 0f && calmAmp < eqAmp && calmSpd < eqSpd,
                "CalmaTotal debe conservar gestos lentos y suaves sin congelar al personaje.");

            // Responsive safe-area placement check across 4:3, 16:9 and 20:9.
            var testCamGo = new GameObject("SelfCheckCam");
            try
            {
                var testCam = testCamGo.AddComponent<Camera>();
                testCam.fieldOfView = 32f;
                testCamGo.transform.position = new Vector3(0f, 1.35f, -11.5f);
                testCamGo.transform.rotation = Quaternion.Euler(3f, 0f, 0f);
                (int w, int h)[] sizes = { (1024, 768), (1920, 1080), (2400, 1080) };
                foreach (var sz in sizes)
                {
                    testCam.aspect = (float)sz.w / sz.h;
                    Rect safe = new Rect(sz.w * 0.03f, sz.h * 0.02f, sz.w * 0.94f, sz.h * 0.96f);
                    CharacterPresenter.ComputeResponsiveStagePlacement(
                        testCam, safe, sz.w, sz.h, new Vector2(0.105f, 0.10f), 0f,
                        0.02f, 0.17f, 1.65f, 0.80f, out Vector3 pos, out float scale);
                    Vector3 vp = testCam.WorldToViewportPoint(pos);
                    Assert(vp.x > 0.04f && vp.x < 0.25f && scale > 0.2f,
                        $"Posición responsiva fuera de rango en {sz.w}x{sz.h}: vp={vp}, scale={scale}");
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(testCamGo);
            }

            // Scaling & Magic Box finite round + strict clue filter rules
            Assert(CardsActivityController.GetChoiceCountForLevel(StarLevel.OneStar, false) == 2, "Tarjetas ★ debe mostrar 2 opciones.");
            Assert(CardsActivityController.GetChoiceCountForLevel(StarLevel.TwoStars, false) == 3, "Tarjetas ★★ debe mostrar 3 opciones.");
            Assert(CardsActivityController.GetChoiceCountForLevel(StarLevel.ThreeStars, false) == 4, "Tarjetas ★★★ normal debe mostrar 4 opciones.");
            Assert(CardsActivityController.GetChoiceCountForLevel(StarLevel.ThreeStars, true) == 3, "Tarjetas ★★★ inverso debe mostrar 3 opciones.");
            Assert(MagicBoxActivityController.SurprisesPerRound == 5, "Caja Mágica debe tener rondas de 5 sorpresas.");
            Assert(MagicBoxActivityController.GetOptionCountForLevel(StarLevel.OneStar) == 0, "Caja Mágica ★ debe ser causa-efecto (0 opciones).");
            Assert(MagicBoxActivityController.GetOptionCountForLevel(StarLevel.TwoStars) == 3, "Caja Mágica ★★ debe mostrar 3 opciones.");
            Assert(MagicBoxActivityController.GetOptionCountForLevel(StarLevel.ThreeStars) == 4, "Caja Mágica ★★★ debe mostrar 4 opciones.");

            AudioClip dummyClip = AudioClip.Create("hc_dummy", 100, 1, 22050, false);
            Sprite dummySprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
            var baseNotCurated = ScriptableObject.CreateInstance<WordCardSO>();
            var baseCuratedNoClip = ScriptableObject.CreateInstance<WordCardSO>();
            var familyNoClip = ScriptableObject.CreateInstance<WordCardSO>();
            var customNoClip = ScriptableObject.CreateInstance<WordCardSO>();
            var customValid = ScriptableObject.CreateInstance<WordCardSO>();
            try
            {
                baseNotCurated.id = "t_silent";
                baseNotCurated.category = WordCategory.Objetos;
                baseNotCurated.includeInMagicBoxQuiz = false;

                baseCuratedNoClip.id = "t_curated";
                baseCuratedNoClip.category = WordCategory.Animales;
                baseCuratedNoClip.includeInMagicBoxQuiz = true;

                familyNoClip.id = "fam_noclip";
                familyNoClip.category = WordCategory.Familia;
                familyNoClip.includeInMagicBoxQuiz = true;

                customNoClip.id = "c_noclip";
                customNoClip.isCustom = true;
                customNoClip.image = dummySprite;
                customNoClip.voiceClip = dummyClip;
                customNoClip.includeInMagicBoxQuiz = true;

                customValid.id = "c_valid";
                customValid.isCustom = true;
                customValid.image = dummySprite;
                customValid.clueAudioClip = dummyClip;
                customValid.includeInMagicBoxQuiz = true;

                var testList = new List<WordCardSO> { baseNotCurated, baseCuratedNoClip, familyNoClip, customNoClip, customValid };
                Assert(MagicBoxActivityController.FilterEligibleMagicBoxTargets(testList, StarLevel.OneStar).Count == 5,
                    "Caja Mágica ★ debe aceptar todas las tarjetas para causa-efecto directo.");
                var quizEligible = MagicBoxActivityController.FilterEligibleMagicBoxTargets(testList, StarLevel.TwoStars);
                Assert(quizEligible.Count == 2 && quizEligible.Contains(baseCuratedNoClip) && quizEligible.Contains(customValid),
                    "Caja Mágica ★★/★★★ solo debe aceptar tarjetas base curadas o Familia/custom con foto + clueAudioClip.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(baseNotCurated);
                UnityEngine.Object.DestroyImmediate(baseCuratedNoClip);
                UnityEngine.Object.DestroyImmediate(familyNoClip);
                UnityEngine.Object.DestroyImmediate(customNoClip);
                UnityEngine.Object.DestroyImmediate(customValid);
                UnityEngine.Object.DestroyImmediate(dummySprite);
                UnityEngine.Object.DestroyImmediate(dummyClip);
            }

            // ActivitySessionLogger round-trip in isolated temp directory
            string tmpDir = Path.Combine(Path.GetTempPath(), "habla_conmigo_s3_" + Guid.NewGuid().ToString("N"));
            try
            {
                var storage = new LocalStorageService(tmpDir);
                var logger = new ActivitySessionLogger(storage);
                Assert(!logger.RecordAttempt(string.Empty, ActivityModuleId.TarjetasVivas, WordCategory.Familia, "fam_mama", StarLevel.OneStar, true),
                    "Modo invitado no debe persistir intentos.");
                Assert(logger.RecordAttempt("p_test", ActivityModuleId.TarjetasVivas, WordCategory.Animales, "ani_perro", StarLevel.TwoStars, true),
                    "Debe guardar acierto.");
                Assert(logger.RecordAttempt("p_test", ActivityModuleId.CajaMagica, WordCategory.Animales, "ani_gato", StarLevel.TwoStars, false),
                    "Debe guardar error amable.");

                logger.GetCategorySummary("p_test", WordCategory.Animales, out int ok, out int err);
                Assert(ok == 1 && err == 1, $"Resumen inesperado: ok={ok}, err={err}");
            }
            finally
            {
                if (Directory.Exists(tmpDir))
                {
                    Directory.Delete(tmpDir, true);
                }
            }

            // HubModuleCatalog flags
            HubModuleCatalogSO hubCatalog = AssetDatabase.LoadAssetAtPath<HubModuleCatalogSO>(CatalogAssetPath);
            Assert(hubCatalog != null, "Falta HubModuleCatalog.asset.");
            foreach (HubModuleDefinition mod in hubCatalog.GetEnabledModules())
            {
                if (mod.id == ActivityModuleId.TarjetasVivas || mod.id == ActivityModuleId.CajaMagica)
                {
                    Assert(mod.isImplemented, $"'{mod.title}' debe estar marcada como implementada.");
                }
                else if (mod.id == ActivityModuleId.ArmaLaAccion || mod.id == ActivityModuleId.Cuentos)
                {
                    Assert(!mod.isImplemented, $"'{mod.title}' no debe adelantarse antes del Sprint 4.");
                }
            }

            // Build Settings contains 00..04
            string[] requiredScenes =
            {
                Sprint1SceneSetup.BootScenePath,
                Sprint1SceneSetup.ProfileSelectScenePath,
                KidHubScenePath,
                CardsScenePath,
                MagicBoxScenePath
            };
            foreach (string scenePath in requiredScenes)
            {
                bool found = false;
                foreach (var s in EditorBuildSettings.scenes)
                {
                    if (s.path == scenePath && s.enabled) { found = true; break; }
                }
                Assert(found, $"Escena '{scenePath}' no está habilitada en Build Settings.");
            }

            // Ensure Sprint 2 cast prefabs remain intact
            foreach (CharacterDefinitionSO def in LoadCastDefinitions())
            {
                if (def != null)
                {
                    Assert(def.modelPrefab != null, $"{def.displayName} perdió su placeholder modelPrefab.");
                    if (def.useRealModel)
                    {
                        Assert(def.realModelPrefab != null, $"{def.displayName} tiene useRealModel activo sin realModelPrefab.");
                    }
                }
            }

            Debug.Log("[HablaConmigo] Auto-verificación Sprint 3 OK.");
        }

        private static void RunCardsSelfCheck()
        {
            List<string> parsed = WordCardCsvImporter.ParseCsvLine("fam_mama,\"Mamá\",Familia,1,\"Mamá, casa\"");
            Assert(parsed.Count == 5 && parsed[1] == "Mamá" && parsed[4] == "Mamá, casa", "Parser CSV con comillas/acentos falló.");

            WordCardCatalogSO catalog = AssetDatabase.LoadAssetAtPath<WordCardCatalogSO>(WordCardCsvImporter.CardsCatalogPath);
            Assert(catalog != null && catalog.cards != null && catalog.cards.Count >= 90,
                $"WordCardCatalog debería tener al menos 90 tarjetas base (actual: {(catalog?.cards?.Count ?? 0)}).");

            foreach (WordCategory cat in ActivityProfileHelper.AllCategories)
            {
                Assert(catalog.GetByCategory(cat).Count > 0, $"La categoría '{cat}' no tiene tarjetas.");
            }

            int curatedCount = 0;
            for (int i = 0; i < catalog.cards.Count; i++)
            {
                WordCardSO card = catalog.cards[i];
                Assert(card != null, $"Tarjeta nula en índice {i}.");
                Assert(card.image != null, $"La tarjeta '{card.id}' no tiene sprite asignado.");
                Assert(!ContainsFillerSound(card.GetSpokenText()) && !ContainsFillerSound(card.GetAudioHint()),
                    $"La tarjeta '{card.id}' contiene muletilla prohibida.");

                if (!card.isCustom && card.includeInMagicBoxQuiz) curatedCount++;
                if (card.id == "obj_mesa" || card.id == "com_zanahoria" || card.id == "fam_maestra" || card.id == "fam_tio")
                {
                    Assert(!card.includeInMagicBoxQuiz, $"La tarjeta '{card.id}' no debe estar curada para Caja Mágica.");
                }
            }
            Assert(curatedCount >= 10, $"Se esperaban al menos 10 tarjetas base curadas para Caja Mágica (actual: {curatedCount}).");

            Debug.Log($"[HablaConmigo] Verificación de tarjetas OK ({catalog.cards.Count} tarjetas, {curatedCount} curadas para Caja Mágica).");
        }

        private static CharacterDefinitionSO[] LoadCastDefinitions()
        {
            var list = new List<CharacterDefinitionSO>();
            string[] paths = { PerritoAssetPath, NinoAssetPath, NinaAssetPath };
            foreach (string path in paths)
            {
                var def = AssetDatabase.LoadAssetAtPath<CharacterDefinitionSO>(path);
                if (def != null) list.Add(def);
            }
            return list.ToArray();
        }

        private static HubModuleCatalogSO UpdateHubModuleCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<HubModuleCatalogSO>(CatalogAssetPath);
            if (catalog == null || catalog.modules == null) return catalog;

            for (int i = 0; i < catalog.modules.Count; i++)
            {
                HubModuleDefinition mod = catalog.modules[i];
                if (mod == null) continue;

                if (mod.id == ActivityModuleId.TarjetasVivas)
                {
                    mod.sceneName = SceneNames.ActivityCards;
                    mod.subtitle = "Explora o encuentra palabras";
                    mod.isImplemented = true;
                }
                else if (mod.id == ActivityModuleId.CajaMagica)
                {
                    mod.sceneName = SceneNames.ActivityMagicBox;
                    mod.subtitle = "Pistas y sorpresas divertidas";
                    mod.isImplemented = true;
                }
                else if (mod.id == ActivityModuleId.ArmaLaAccion || mod.id == ActivityModuleId.Cuentos)
                {
                    mod.isImplemented = false;
                }
            }

            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        private static void UpdateKidHubNonDestructively(HubModuleCatalogSO hubCatalog)
        {
            if (!File.Exists(Path.Combine(Directory.GetCurrentDirectory(), KidHubScenePath))) return;

            EditorSceneManager.OpenScene(KidHubScenePath, OpenSceneMode.Single);
            bool dirty = false;

            var hubController = UnityEngine.Object.FindObjectOfType<KidHubController>();
            if (hubController != null && hubCatalog != null)
            {
                var so = new SerializedObject(hubController);
                SerializedProperty catalogProp = so.FindProperty("moduleCatalog");
                if (catalogProp != null && catalogProp.objectReferenceValue != hubCatalog)
                {
                    catalogProp.objectReferenceValue = hubCatalog;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    dirty = true;
                }
            }

            // Configure responsive safe-area placement without touching ModelRoot, FaceController, or synced .glb prefabs.
            var presenter = UnityEngine.Object.FindObjectOfType<CharacterPresenter>();
            if (presenter != null)
            {
                var pso = new SerializedObject(presenter);
                ConfigureResponsivePlacement(
                    pso,
                    Camera.main,
                    new Vector2(0.19f, 0.15f),
                    0f,
                    0.03f,
                    0.25f,
                    1.75f,
                    1.0f);
                pso.ApplyModifiedPropertiesWithoutUndo();
                dirty = true;
            }

            if (dirty)
            {
                EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
                EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            }
        }

        private static GameObject CreateOrUpdateMagicBoxPrefab()
        {
            Material boxBody = GetOrCreatePropMaterial("Mat_MagicBox_Body", Sprint1SceneSetup.Hex("#E3A43B"));
            Material boxLid = GetOrCreatePropMaterial("Mat_MagicBox_Lid", Sprint1SceneSetup.Hex("#F6B84C"));
            Material ribbon = GetOrCreatePropMaterial("Mat_MagicBox_Ribbon", Sprint1SceneSetup.Hex("#F28C7D"));
            Material insideDark = GetOrCreatePropMaterial("Mat_MagicBox_Inside", Sprint1SceneSetup.Hex("#6B4736"));
            Material trim = GetOrCreatePropMaterial("Mat_MagicBox_Trim", Sprint1SceneSetup.Hex("#FAF7F0"));

            var root = new GameObject("Placeholder_MagicBox");

            // Base box + warm decorative ribbons + dark cozy interior plane.
            AddBoxPart(root.transform, "BoxBase", new Vector3(0f, 0.80f, 0f), new Vector3(1.80f, 1.48f, 1.60f), Vector3.zero, boxBody);
            AddBoxPart(root.transform, "BoxInside", new Vector3(0f, 1.52f, 0f), new Vector3(1.58f, 0.08f, 1.38f), Vector3.zero, insideDark);
            AddBoxPart(root.transform, "RibbonFront", new Vector3(0f, 0.80f, -0.82f), new Vector3(0.32f, 1.48f, 0.06f), Vector3.zero, ribbon);
            AddBoxPart(root.transform, "RibbonSideL", new Vector3(-0.92f, 0.80f, 0f), new Vector3(0.06f, 1.48f, 0.32f), Vector3.zero, ribbon);
            AddBoxPart(root.transform, "RibbonSideR", new Vector3(0.92f, 0.80f, 0f), new Vector3(0.06f, 1.48f, 0.32f), Vector3.zero, ribbon);
            AddBoxPart(root.transform, "FrontBadge", new Vector3(0f, 0.84f, -0.86f), new Vector3(0.46f, 0.46f, 0.05f), new Vector3(0f, 0f, 45f), trim);

            // Hinged LidPivot at the back edge (+Z) so rotating -110 deg opens toward the player!
            var lidPivot = new GameObject("LidPivot");
            lidPivot.transform.SetParent(root.transform, false);
            lidPivot.transform.localPosition = new Vector3(0f, 1.54f, 0.80f);

            AddBoxPart(lidPivot.transform, "LidTop", new Vector3(0f, 0.16f, -0.80f), new Vector3(1.96f, 0.34f, 1.76f), Vector3.zero, boxLid);
            AddBoxPart(lidPivot.transform, "LidRibbon", new Vector3(0f, 0.19f, -0.80f), new Vector3(0.34f, 0.36f, 1.80f), Vector3.zero, ribbon);
            AddBoxPart(lidPivot.transform, "LidRibbonCross", new Vector3(0f, 0.19f, -0.80f), new Vector3(2.00f, 0.36f, 0.34f), Vector3.zero, ribbon);
            AddSpherePart(lidPivot.transform, "BowL", new Vector3(-0.24f, 0.48f, -0.80f), new Vector3(0.42f, 0.28f, 0.26f), new Vector3(0f, 0f, 22f), ribbon);
            AddSpherePart(lidPivot.transform, "BowR", new Vector3(0.24f, 0.48f, -0.80f), new Vector3(0.42f, 0.28f, 0.26f), new Vector3(0f, 0f, -22f), ribbon);
            AddSpherePart(lidPivot.transform, "BowCenter", new Vector3(0f, 0.42f, -0.80f), new Vector3(0.22f, 0.22f, 0.22f), Vector3.zero, trim);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, MagicBoxPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        private static void BuildCardsActivityScene(
            Sprite starFilled,
            Sprite starEmpty,
            Sprite roundedCard,
            CharacterDefinitionSO[] characters,
            FaceExpressionSetSO fallbackFaceSet,
            WordCardCatalogSO cardCatalog,
            SensoryPresetsSO sensory)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupWarmCameraAndLight(new Vector3(0f, 1.25f, -12.0f), 3f, Sprint1SceneSetup.BgCream);
            Sprint1SceneSetup.CreateEventSystem();

            // Subtle corner character behind the UI (lower-left safe zone, never overlaps cards in 4:3 / 16:9 / 20:9).
            CharacterDefinitionSO initialChar = characters.Length > 0 ? characters[0] : null;
            CharacterPresenter presenter = BuildCharacterCorner(
                new Vector3(-5.65f, -2.05f, 0f),
                0.78f,
                new Vector3(0f, -16f, 0f),
                initialChar,
                fallbackFaceSet,
                new Vector2(0.105f, 0.10f),
                0.02f,
                0.17f,
                0.80f);

            var canvas = Sprint1SceneSetup.CreateCanvas("CardsActivityCanvas");

            // Background tinted image behind cards, transparent on the left side so the 3D character stays visible.
            var bgPanel = Sprint1SceneSetup.CreatePanel("RightBackdropTint", canvas.transform, Sprint1SceneSetup.BgCream);
            var bgRt = bgPanel.GetComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0.21f, 0f);
            bgRt.anchorMax = new Vector2(1f, 1f);
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            var bgTintImg = bgPanel.GetComponent<Image>();

            // Top Bar
            var topBar = Sprint1SceneSetup.CreatePanel("TopBar", canvas.transform, new Color(0.969f, 0.957f, 0.925f, 0.96f));
            var tbRt = topBar.GetComponent<RectTransform>();
            tbRt.anchorMin = new Vector2(0f, 1f);
            tbRt.anchorMax = new Vector2(1f, 1f);
            tbRt.pivot = new Vector2(0.5f, 1f);
            tbRt.anchoredPosition = Vector2.zero;
            tbRt.sizeDelta = new Vector2(0f, 102f);

            var backBtn = Sprint1SceneSetup.CreateCooldownButton("BackButton", topBar.transform, "< Hub", Sprint1SceneSetup.CardSurface, Sprint1SceneSetup.TextMain, 26f, roundedCard);
            var backRt = backBtn.GetComponent<RectTransform>();
            backRt.anchorMin = new Vector2(0f, 0.5f);
            backRt.anchorMax = new Vector2(0f, 0.5f);
            backRt.pivot = new Vector2(0f, 0.5f);
            backRt.anchoredPosition = new Vector2(28f, 0f);
            backRt.sizeDelta = new Vector2(180f, 66f);

            var starIndicator = Sprint1SceneSetup.CreateStarIndicator("StarIndicator", topBar.transform, starFilled, starEmpty, 1, 32f, 6f, false);
            SetRect(starIndicator.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(305f, 0f), new Vector2(130f, 44f));

            var modeSubtitle = Sprint1SceneSetup.CreateTmpText("ModeSubtitleText", topBar.transform, "Modo Explorar", 28f, FontStyles.Bold, Sprint1SceneSetup.TextMain, TextAlignmentOptions.MidlineLeft);
            SetRect(modeSubtitle.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(610f, 0f), new Vector2(450f, 48f));

            var exploreBtn = Sprint1SceneSetup.CreateCooldownButton("ExploreModeButton", topBar.transform, "Explorar", Sprint1SceneSetup.CalmBlue, Sprint1SceneSetup.TextLight, 26f, roundedCard);
            var exRt = exploreBtn.GetComponent<RectTransform>();
            exRt.anchorMin = new Vector2(1f, 0.5f);
            exRt.anchorMax = new Vector2(1f, 0.5f);
            exRt.pivot = new Vector2(1f, 0.5f);
            exRt.anchoredPosition = new Vector2(-264f, 0f);
            exRt.sizeDelta = new Vector2(216f, 68f);

            var playBtn = Sprint1SceneSetup.CreateCooldownButton("PlayModeButton", topBar.transform, "Jugar", Sprint1SceneSetup.CardSurface, Sprint1SceneSetup.TextMain, 26f, roundedCard);
            var plRt = playBtn.GetComponent<RectTransform>();
            plRt.anchorMin = new Vector2(1f, 0.5f);
            plRt.anchorMax = new Vector2(1f, 0.5f);
            plRt.pivot = new Vector2(1f, 0.5f);
            plRt.anchoredPosition = new Vector2(-28f, 0f);
            plRt.sizeDelta = new Vector2(216f, 68f);

            // Category Tabs Row
            var catBar = new GameObject("CategoryBar", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            catBar.transform.SetParent(canvas.transform, false);
            var cbRt = catBar.GetComponent<RectTransform>();
            cbRt.anchorMin = new Vector2(0f, 1f);
            cbRt.anchorMax = new Vector2(1f, 1f);
            cbRt.pivot = new Vector2(0.5f, 1f);
            cbRt.offsetMin = new Vector2(28f, -186f);
            cbRt.offsetMax = new Vector2(-28f, -116f);
            var cbHlg = catBar.GetComponent<HorizontalLayoutGroup>();
            cbHlg.spacing = 14f;
            cbHlg.childControlWidth = true;
            cbHlg.childControlHeight = true;
            cbHlg.childForceExpandWidth = true;
            cbHlg.childForceExpandHeight = true;

            var catBtns = new UnityEngine.Object[ActivityProfileHelper.AllCategories.Length];
            var catLabels = new UnityEngine.Object[ActivityProfileHelper.AllCategories.Length];
            for (int i = 0; i < ActivityProfileHelper.AllCategories.Length; i++)
            {
                WordCategory cat = ActivityProfileHelper.AllCategories[i];
                var btn = Sprint1SceneSetup.CreateCooldownButton(
                    $"Category_{cat}",
                    catBar.transform,
                    ActivityProfileHelper.FormatCategoryLabel(cat),
                    i == 0 ? ActivityProfileHelper.GetCategoryColor(cat) : Sprint1SceneSetup.CardSurface,
                    i == 0 ? Sprint1SceneSetup.TextLight : Sprint1SceneSetup.TextMain,
                    25f,
                    roundedCard);
                catBtns[i] = btn;
                catLabels[i] = btn.GetComponentInChildren<TextMeshProUGUI>();
            }

            // Speech bubble on left above character corner (proportional for 4:3 / 16:9 / 20:9).
            var bubble = Sprint1SceneSetup.CreatePanel("SpeechBubble", canvas.transform, new Color(0.984f, 0.976f, 0.957f, 0.96f), roundedCard);
            var bRt = bubble.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.015f, 0.62f);
            bRt.anchorMax = new Vector2(0.20f, 0.80f);
            bRt.offsetMin = Vector2.zero;
            bRt.offsetMax = Vector2.zero;

            var speechText = Sprint1SceneSetup.CreateTmpText("SpeechBubbleText", bubble.transform, "Toca cualquier tarjeta para escucharla.", 24f, FontStyles.Normal, Sprint1SceneSetup.TextMain, TextAlignmentOptions.Center);
            var stRt = speechText.rectTransform;
            stRt.anchorMin = Vector2.zero;
            stRt.anchorMax = Vector2.one;
            stRt.offsetMin = new Vector2(18f, 14f);
            stRt.offsetMax = new Vector2(-18f, -14f);
            speechText.enableAutoSizing = true;
            speechText.fontSizeMin = 18f;
            speechText.fontSizeMax = 25f;

            // Explore Panel (right side proportional anchor: never covered by character)
            var explorePanel = new GameObject("ExplorePanel", typeof(RectTransform));
            explorePanel.transform.SetParent(canvas.transform, false);
            var epRt = explorePanel.GetComponent<RectTransform>();
            epRt.anchorMin = new Vector2(0.21f, 0f);
            epRt.anchorMax = new Vector2(1f, 1f);
            epRt.offsetMin = new Vector2(12f, 28f);
            epRt.offsetMax = new Vector2(-28f, -206f);

            var exploreGridGo = new GameObject("ExploreGrid", typeof(RectTransform), typeof(GridLayoutGroup));
            exploreGridGo.transform.SetParent(explorePanel.transform, false);
            var egRt = exploreGridGo.GetComponent<RectTransform>();
            egRt.anchorMin = new Vector2(0f, 0f);
            egRt.anchorMax = new Vector2(1f, 1f);
            egRt.offsetMin = new Vector2(0f, 92f);
            egRt.offsetMax = Vector2.zero;
            var eg = exploreGridGo.GetComponent<GridLayoutGroup>();
            eg.cellSize = new Vector2(342f, 352f);
            eg.spacing = new Vector2(24f, 24f);
            eg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            eg.constraintCount = 4;
            eg.childAlignment = TextAnchor.MiddleCenter;

            var exploreSlots = new UnityEngine.Object[8];
            for (int i = 0; i < 8; i++)
            {
                exploreSlots[i] = BuildWordCardButton($"ExploreCard_{i}", exploreGridGo.transform, roundedCard);
            }

            // Simple Pagination Bar
            var pageBar = new GameObject("PaginationBar", typeof(RectTransform));
            pageBar.transform.SetParent(explorePanel.transform, false);
            var pbRt = pageBar.GetComponent<RectTransform>();
            pbRt.anchorMin = new Vector2(0f, 0f);
            pbRt.anchorMax = new Vector2(1f, 0f);
            pbRt.pivot = new Vector2(0.5f, 0f);
            pbRt.anchoredPosition = Vector2.zero;
            pbRt.sizeDelta = new Vector2(0f, 76f);

            var prevBtn = Sprint1SceneSetup.CreateCooldownButton("PrevPageButton", pageBar.transform, "< Anterior", Sprint1SceneSetup.CardSurface, Sprint1SceneSetup.TextMain, 26f, roundedCard);
            SetRect(prevBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-240f, 0f), new Vector2(230f, 66f));

            var pageIndicator = Sprint1SceneSetup.CreateTmpText("PageIndicatorText", pageBar.transform, "Página 1 / 2", 28f, FontStyles.Bold, Sprint1SceneSetup.TextMain, TextAlignmentOptions.Center);
            SetRect(pageIndicator.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(220f, 52f));

            var nextBtn = Sprint1SceneSetup.CreateCooldownButton("NextPageButton", pageBar.transform, "Siguiente >", Sprint1SceneSetup.CardSurface, Sprint1SceneSetup.TextMain, 26f, roundedCard);
            SetRect(nextBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(240f, 0f), new Vector2(230f, 66f));

            // Play Panel (Find Mode, proportional anchor matching ExplorePanel)
            var playPanel = new GameObject("PlayPanel", typeof(RectTransform));
            playPanel.transform.SetParent(canvas.transform, false);
            var ppRt = playPanel.GetComponent<RectTransform>();
            ppRt.anchorMin = new Vector2(0.21f, 0f);
            ppRt.anchorMax = new Vector2(1f, 1f);
            ppRt.offsetMin = new Vector2(12f, 28f);
            ppRt.offsetMax = new Vector2(-28f, -206f);

            var promptHeader = Sprint1SceneSetup.CreatePanel("PromptHeader", playPanel.transform, new Color(0.937f, 0.918f, 0.875f, 0.92f), roundedCard);
            var phRt = promptHeader.GetComponent<RectTransform>();
            phRt.anchorMin = new Vector2(0f, 1f);
            phRt.anchorMax = new Vector2(1f, 1f);
            phRt.pivot = new Vector2(0.5f, 1f);
            phRt.anchoredPosition = Vector2.zero;
            phRt.sizeDelta = new Vector2(0f, 150f);

            var repeatAudioBtn = Sprint1SceneSetup.CreateCooldownButton("RepeatAudioButton", promptHeader.transform, "Escuchar otra vez", Sprint1SceneSetup.CalmBlue, Sprint1SceneSetup.TextLight, 26f, roundedCard);
            var raRt = repeatAudioBtn.GetComponent<RectTransform>();
            raRt.anchorMin = new Vector2(0f, 0.5f);
            raRt.anchorMax = new Vector2(0f, 0.5f);
            raRt.pivot = new Vector2(0f, 0.5f);
            raRt.anchoredPosition = new Vector2(28f, 0f);
            raRt.sizeDelta = new Vector2(290f, 78f);

            var promptText = Sprint1SceneSetup.CreateTmpText("PromptText", promptHeader.transform, "Escucha y toca la tarjeta correcta", 34f, FontStyles.Bold, Sprint1SceneSetup.TextMain, TextAlignmentOptions.MidlineLeft);
            var ptRt = promptText.rectTransform;
            ptRt.anchorMin = new Vector2(0f, 0f);
            ptRt.anchorMax = new Vector2(1f, 1f);
            ptRt.offsetMin = new Vector2(348f, 12f);
            ptRt.offsetMax = new Vector2(-190f, -12f);
            promptText.enableAutoSizing = true;
            promptText.fontSizeMin = 22f;
            promptText.fontSizeMax = 34f;

            // Optional inverse-mode target image (3 stars only)
            var promptImgFrame = Sprint1SceneSetup.CreatePanel("PromptImageFrame", promptHeader.transform, Sprint1SceneSetup.InputSurface, roundedCard);
            var pifRt = promptImgFrame.GetComponent<RectTransform>();
            pifRt.anchorMin = new Vector2(1f, 0.5f);
            pifRt.anchorMax = new Vector2(1f, 0.5f);
            pifRt.pivot = new Vector2(1f, 0.5f);
            pifRt.anchoredPosition = new Vector2(-24f, 0f);
            pifRt.sizeDelta = new Vector2(132f, 132f);

            var promptImgGo = new GameObject("PromptCardImage", typeof(RectTransform), typeof(Image));
            promptImgGo.transform.SetParent(promptImgFrame.transform, false);
            var promptCardImg = promptImgGo.GetComponent<Image>();
            promptCardImg.preserveAspect = true;
            promptCardImg.raycastTarget = false;
            var piRt = promptImgGo.GetComponent<RectTransform>();
            piRt.anchorMin = new Vector2(0.08f, 0.08f);
            piRt.anchorMax = new Vector2(0.92f, 0.92f);
            piRt.offsetMin = Vector2.zero;
            piRt.offsetMax = Vector2.zero;
            promptImgFrame.SetActive(false);

            var playGridGo = new GameObject("PlayOptionsGrid", typeof(RectTransform), typeof(GridLayoutGroup));
            playGridGo.transform.SetParent(playPanel.transform, false);
            var pgRt = playGridGo.GetComponent<RectTransform>();
            pgRt.anchorMin = new Vector2(0f, 0f);
            pgRt.anchorMax = new Vector2(1f, 1f);
            pgRt.offsetMin = new Vector2(0f, 86f);
            pgRt.offsetMax = new Vector2(0f, -172f);
            var pg = playGridGo.GetComponent<GridLayoutGroup>();
            pg.cellSize = new Vector2(460f, 320f);
            pg.spacing = new Vector2(36f, 28f);
            pg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            pg.constraintCount = 2;
            pg.childAlignment = TextAnchor.MiddleCenter;

            var playOptionSlots = new UnityEngine.Object[4];
            for (int i = 0; i < 4; i++)
            {
                playOptionSlots[i] = BuildWordCardButton($"PlayOption_{i}", playGridGo.transform, roundedCard);
            }

            var nextRoundBtn = Sprint1SceneSetup.CreateCooldownButton("NextRoundButton", playPanel.transform, "Siguiente palabra >", Sprint1SceneSetup.SuccessGreen, Sprint1SceneSetup.TextLight, 26f, roundedCard);
            SetRect(nextRoundBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 38f), new Vector2(340f, 68f));
            nextRoundBtn.gameObject.SetActive(false);

            playPanel.SetActive(false);

            // Wire CardsActivityController
            var controllerGo = new GameObject("CardsActivityController");
            var controller = controllerGo.AddComponent<CardsActivityController>();
            var so = new SerializedObject(controller);
            Sprint1SceneSetup.SetObj(so, "backButton", backBtn);
            Sprint1SceneSetup.SetObj(so, "exploreModeButton", exploreBtn);
            Sprint1SceneSetup.SetObj(so, "exploreModeLabel", exploreBtn.GetComponentInChildren<TextMeshProUGUI>());
            Sprint1SceneSetup.SetObj(so, "playModeButton", playBtn);
            Sprint1SceneSetup.SetObj(so, "playModeLabel", playBtn.GetComponentInChildren<TextMeshProUGUI>());
            Sprint1SceneSetup.SetObjArray(so, "categoryButtons", catBtns);
            Sprint1SceneSetup.SetObjArray(so, "categoryLabels", catLabels);
            Sprint1SceneSetup.SetObj(so, "starIndicator", starIndicator);
            Sprint1SceneSetup.SetObj(so, "modeSubtitleText", modeSubtitle);
            Sprint1SceneSetup.SetObj(so, "backgroundTintImage", bgTintImg);
            Sprint1SceneSetup.SetObj(so, "characterPresenter", presenter);
            Sprint1SceneSetup.SetObjArray(so, "availableCharacters", characters);
            Sprint1SceneSetup.SetObj(so, "speechBubbleText", speechText);
            Sprint1SceneSetup.SetObj(so, "explorePanelRoot", explorePanel);
            Sprint1SceneSetup.SetObjArray(so, "exploreSlots", exploreSlots);
            Sprint1SceneSetup.SetObj(so, "prevPageButton", prevBtn);
            Sprint1SceneSetup.SetObj(so, "nextPageButton", nextBtn);
            Sprint1SceneSetup.SetObj(so, "pageIndicatorText", pageIndicator);
            Sprint1SceneSetup.SetObj(so, "playPanelRoot", playPanel);
            Sprint1SceneSetup.SetObj(so, "repeatAudioButton", repeatAudioBtn);
            Sprint1SceneSetup.SetObj(so, "repeatAudioLabel", repeatAudioBtn.GetComponentInChildren<TextMeshProUGUI>());
            Sprint1SceneSetup.SetObj(so, "promptText", promptText);
            Sprint1SceneSetup.SetObj(so, "promptImageFrame", promptImgFrame);
            Sprint1SceneSetup.SetObj(so, "promptCardImage", promptCardImg);
            Sprint1SceneSetup.SetObj(so, "playOptionsGrid", pg);
            Sprint1SceneSetup.SetObjArray(so, "playOptionSlots", playOptionSlots);
            Sprint1SceneSetup.SetObj(so, "nextRoundButton", nextRoundBtn);
            Sprint1SceneSetup.SetObj(so, "cardCatalog", cardCatalog);
            Sprint1SceneSetup.SetObj(so, "fallbackSensoryPresets", sensory);
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, CardsScenePath);
        }

        private static void BuildMagicBoxActivityScene(
            Sprite starFilled,
            Sprite starEmpty,
            Sprite roundedCard,
            CharacterDefinitionSO[] characters,
            FaceExpressionSetSO fallbackFaceSet,
            GameObject magicBoxPrefab,
            WordCardCatalogSO cardCatalog,
            SensoryPresetsSO sensory)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupWarmCameraAndLight(new Vector3(0f, 1.35f, -11.5f), 3f, Sprint1SceneSetup.SkyPastel);
            Sprint1SceneSetup.CreateEventSystem();

            // Reuse existing 2.5D layers from Sprint 2 so the scene feels cohesive with zero extra textures.
            AmbientSceneryController scenery = BuildMagicBoxStage25D();

            // Character discreetly in bottom-left safe zone reacting to the child (4:3 / 16:9 / 20:9).
            CharacterDefinitionSO initialChar = characters.Length > 0 ? characters[0] : null;
            CharacterPresenter presenter = BuildCharacterCorner(
                new Vector3(-4.95f, -1.78f, -0.3f),
                0.80f,
                new Vector3(0f, -18f, 0f),
                initialChar,
                fallbackFaceSet,
                new Vector2(0.105f, 0.11f),
                0.02f,
                0.17f,
                0.80f);

            // Replaceable 3D Magic Box container in the center-left safe lane.
            MagicBoxPropView magicBoxProp = BuildMagicBoxProp(magicBoxPrefab, new Vector3(-0.95f, -1.55f, 0.25f));

            var canvas = Sprint1SceneSetup.CreateCanvas("MagicBoxCanvas");

            // Top Bar
            var topBar = Sprint1SceneSetup.CreatePanel("TopBar", canvas.transform, new Color(0.969f, 0.957f, 0.925f, 0.94f));
            var tbRt = topBar.GetComponent<RectTransform>();
            tbRt.anchorMin = new Vector2(0f, 1f);
            tbRt.anchorMax = new Vector2(1f, 1f);
            tbRt.pivot = new Vector2(0.5f, 1f);
            tbRt.anchoredPosition = Vector2.zero;
            tbRt.sizeDelta = new Vector2(0f, 106f);

            var backBtn = Sprint1SceneSetup.CreateCooldownButton("BackButton", topBar.transform, "< Hub", Sprint1SceneSetup.CardSurface, Sprint1SceneSetup.TextMain, 26f, roundedCard);
            var backRt = backBtn.GetComponent<RectTransform>();
            backRt.anchorMin = new Vector2(0f, 0.5f);
            backRt.anchorMax = new Vector2(0f, 0.5f);
            backRt.pivot = new Vector2(0f, 0.5f);
            backRt.anchoredPosition = new Vector2(32f, 0f);
            backRt.sizeDelta = new Vector2(190f, 68f);

            var title = Sprint1SceneSetup.CreateTmpText("Title", topBar.transform, "La Caja Mágica", 34f, FontStyles.Bold, Sprint1SceneSetup.TextMain, TextAlignmentOptions.MidlineLeft);
            SetRect(title.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(395f, 0f), new Vector2(300f, 52f));

            var starIndicator = Sprint1SceneSetup.CreateStarIndicator("StarIndicator", topBar.transform, starFilled, starEmpty, 1, 30f, 5f, false);
            SetRect(starIndicator.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(605f, 0f), new Vector2(120f, 44f));

            var levelLabel = Sprint1SceneSetup.CreateTmpText("LevelLabel", topBar.transform, "Nivel 1 - Exploro", 24f, FontStyles.Normal, Sprint1SceneSetup.TextMuted, TextAlignmentOptions.MidlineLeft);
            SetRect(levelLabel.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(825f, 0f), new Vector2(270f, 44f));

            // 5-surprise visual progress dots/stars (no score/error counter shown to child).
            var progressBarGo = new GameObject("ProgressDotsBar", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            progressBarGo.transform.SetParent(topBar.transform, false);
            SetRect(progressBarGo.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(265f, 0f), new Vector2(240f, 44f));
            var pHlg = progressBarGo.GetComponent<HorizontalLayoutGroup>();
            pHlg.spacing = 10f;
            pHlg.childAlignment = TextAnchor.MiddleCenter;
            pHlg.childControlWidth = false;
            pHlg.childControlHeight = false;
            pHlg.childForceExpandWidth = false;
            pHlg.childForceExpandHeight = false;

            var progressImages = new UnityEngine.Object[MagicBoxActivityController.SurprisesPerRound];
            for (int i = 0; i < progressImages.Length; i++)
            {
                var dotGo = new GameObject($"Progress_{i + 1}", typeof(RectTransform), typeof(Image));
                dotGo.transform.SetParent(progressBarGo.transform, false);
                dotGo.GetComponent<RectTransform>().sizeDelta = new Vector2(36f, 36f);
                var img = dotGo.GetComponent<Image>();
                img.sprite = starEmpty;
                img.color = new Color(0.173f, 0.227f, 0.278f, 0.26f);
                img.preserveAspect = true;
                img.raycastTarget = false;
                progressImages[i] = img;
            }

            var repeatHintBtn = Sprint1SceneSetup.CreateCooldownButton("RepeatHintButton", topBar.transform, "Repetir pista", Sprint1SceneSetup.CalmBlue, Sprint1SceneSetup.TextLight, 26f, roundedCard);
            var rhRt = repeatHintBtn.GetComponent<RectTransform>();
            rhRt.anchorMin = new Vector2(1f, 0.5f);
            rhRt.anchorMax = new Vector2(1f, 0.5f);
            rhRt.pivot = new Vector2(1f, 0.5f);
            rhRt.anchoredPosition = new Vector2(-32f, 0f);
            rhRt.sizeDelta = new Vector2(270f, 68f);

            // Speech bubble on upper left above character (proportional for 4:3 / 16:9 / 20:9).
            var bubble = Sprint1SceneSetup.CreatePanel("SpeechBubble", canvas.transform, new Color(0.984f, 0.976f, 0.957f, 0.96f), roundedCard);
            var bRt = bubble.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.015f, 0.68f);
            bRt.anchorMax = new Vector2(0.24f, 0.86f);
            bRt.offsetMin = Vector2.zero;
            bRt.offsetMax = Vector2.zero;

            var speechText = Sprint1SceneSetup.CreateTmpText("SpeechBubbleText", bubble.transform, "Algo se esconde en la caja. Tócala para abrirla.", 26f, FontStyles.Normal, Sprint1SceneSetup.TextMain, TextAlignmentOptions.Center);
            var stRt = speechText.rectTransform;
            stRt.anchorMin = Vector2.zero;
            stRt.anchorMax = Vector2.one;
            stRt.offsetMin = new Vector2(20f, 12f);
            stRt.offsetMax = new Vector2(-20f, -12f);
            speechText.enableAutoSizing = true;
            speechText.fontSizeMin = 18f;
            speechText.fontSizeMax = 27f;

            // Forgiving invisible tap area aligned proportionally over the 3D box.
            var tapGo = Sprint1SceneSetup.CreatePanel("BoxTapButton", canvas.transform, new Color(1f, 1f, 1f, 0f));
            var tapBtn = tapGo.AddComponent<CooldownButton>();
            tapBtn.targetGraphic = tapGo.GetComponent<Image>();
            SetRect(tapGo.GetComponent<RectTransform>(), new Vector2(0.42f, 0.45f), new Vector2(0.42f, 0.45f), Vector2.zero, new Vector2(460f, 440f));

            // 1-Star direct prompt pill beneath box
            var openPromptPill = Sprint1SceneSetup.CreatePanel("OpenPromptPill", canvas.transform, Sprint1SceneSetup.RewardAmber, roundedCard);
            SetRect(openPromptPill.GetComponent<RectTransform>(), new Vector2(0.42f, 0.09f), new Vector2(0.42f, 0.09f), Vector2.zero, new Vector2(360f, 76f));
            var openPromptLabel = Sprint1SceneSetup.CreateTmpText("OpenPromptLabel", openPromptPill.transform, "¡Toca la caja!", 32f, FontStyles.Bold, Sprint1SceneSetup.TextMain, TextAlignmentOptions.Center);
            Sprint1SceneSetup.Stretch(openPromptLabel.rectTransform);

            // Right-side Options Panel (proportional anchors: never overlaps character or box)
            var optionsPanel = Sprint1SceneSetup.CreatePanel("OptionsPanel", canvas.transform, new Color(0.969f, 0.957f, 0.925f, 0.88f), roundedCard);
            var opRt = optionsPanel.GetComponent<RectTransform>();
            opRt.anchorMin = new Vector2(0.56f, 0.12f);
            opRt.anchorMax = new Vector2(0.98f, 0.80f);
            opRt.offsetMin = Vector2.zero;
            opRt.offsetMax = Vector2.zero;

            var opHeader = Sprint1SceneSetup.CreateTmpText("OptionsHeader", optionsPanel.transform, "¿Qué hay dentro?", 34f, FontStyles.Bold, Sprint1SceneSetup.TextMain, TextAlignmentOptions.Center);
            SetRect(opHeader.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -48f), new Vector2(740f, 54f));

            var optGridGo = new GameObject("OptionsGrid", typeof(RectTransform), typeof(GridLayoutGroup));
            optGridGo.transform.SetParent(optionsPanel.transform, false);
            var ogRt = optGridGo.GetComponent<RectTransform>();
            ogRt.anchorMin = new Vector2(0f, 0f);
            ogRt.anchorMax = new Vector2(1f, 1f);
            ogRt.offsetMin = new Vector2(28f, 28f);
            ogRt.offsetMax = new Vector2(-28f, -92f);
            var og = optGridGo.GetComponent<GridLayoutGroup>();
            og.cellSize = new Vector2(310f, 260f);
            og.spacing = new Vector2(20f, 20f);
            og.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            og.constraintCount = 2;
            og.childAlignment = TextAnchor.MiddleCenter;

            var optionSlots = new UnityEngine.Object[4];
            for (int i = 0; i < 4; i++)
            {
                optionSlots[i] = BuildWordCardButton($"MagicOption_{i}", optGridGo.transform, roundedCard);
            }
            optionsPanel.SetActive(false);

            // Reveal Panel (proportional right side, never hides open 3D box!)
            var revealPanel = Sprint1SceneSetup.CreatePanel("RevealPanel", canvas.transform, new Color(0.984f, 0.976f, 0.957f, 0.96f), roundedCard);
            var rpRt = revealPanel.GetComponent<RectTransform>();
            rpRt.anchorMin = new Vector2(0.58f, 0.22f);
            rpRt.anchorMax = new Vector2(0.96f, 0.78f);
            rpRt.offsetMin = Vector2.zero;
            rpRt.offsetMax = Vector2.zero;

            var revealSpeakBtn = revealPanel.AddComponent<CooldownButton>();
            revealSpeakBtn.targetGraphic = revealPanel.GetComponent<Image>();

            var revealImgGo = new GameObject("RevealCardImage", typeof(RectTransform), typeof(Image));
            revealImgGo.transform.SetParent(revealPanel.transform, false);
            var revealImg = revealImgGo.GetComponent<Image>();
            revealImg.preserveAspect = true;
            revealImg.raycastTarget = false;
            SetRect(revealImgGo.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 54f), new Vector2(320f, 320f));

            var revealWord = Sprint1SceneSetup.CreateTmpText("RevealWordText", revealPanel.transform, "Sorpresa", 48f, FontStyles.Bold, Sprint1SceneSetup.TextMain, TextAlignmentOptions.Center);
            SetRect(revealWord.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 68f), new Vector2(580f, 76f));
            revealPanel.SetActive(false);

            var nextSurpriseBtn = Sprint1SceneSetup.CreateCooldownButton("NextSurpriseButton", canvas.transform, "Siguiente sorpresa", Sprint1SceneSetup.SuccessGreen, Sprint1SceneSetup.TextLight, 32f, roundedCard);
            var nsRt = nextSurpriseBtn.GetComponent<RectTransform>();
            nsRt.anchorMin = new Vector2(0.77f, 0.08f);
            nsRt.anchorMax = new Vector2(0.77f, 0.08f);
            nsRt.pivot = new Vector2(0.5f, 0.5f);
            nsRt.anchoredPosition = Vector2.zero;
            nsRt.sizeDelta = new Vector2(480f, 88f);
            nextSurpriseBtn.gameObject.SetActive(false);

            // Warm round completion panel (no score/error counter shown to child)
            var completionPanel = Sprint1SceneSetup.CreatePanel("CompletionPanel", canvas.transform, new Color(0.984f, 0.976f, 0.957f, 0.96f), roundedCard);
            var cpRt = completionPanel.GetComponent<RectTransform>();
            cpRt.anchorMin = new Vector2(0.30f, 0.18f);
            cpRt.anchorMax = new Vector2(0.88f, 0.78f);
            cpRt.offsetMin = Vector2.zero;
            cpRt.offsetMax = Vector2.zero;

            var compTitle = Sprint1SceneSetup.CreateTmpText("CompletionTitle", completionPanel.transform, "¡Excelente trabajo!", 54f, FontStyles.Bold, Sprint1SceneSetup.TextMain, TextAlignmentOptions.Center);
            SetRect(compTitle.rectTransform, new Vector2(0.5f, 0.70f), new Vector2(0.5f, 0.70f), Vector2.zero, new Vector2(780f, 88f));

            var compSub = Sprint1SceneSetup.CreateTmpText("CompletionSubtitle", completionPanel.transform, "Abriste las 5 sorpresas de la Caja Mágica.", 32f, FontStyles.Normal, Sprint1SceneSetup.TextMuted, TextAlignmentOptions.Center);
            SetRect(compSub.rectTransform, new Vector2(0.5f, 0.52f), new Vector2(0.5f, 0.52f), Vector2.zero, new Vector2(760f, 64f));

            var playAgainBtn = Sprint1SceneSetup.CreateCooldownButton("PlayAgainButton", completionPanel.transform, "Jugar otra vez", Sprint1SceneSetup.SuccessGreen, Sprint1SceneSetup.TextLight, 30f, roundedCard);
            SetRect(playAgainBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.25f), new Vector2(0.5f, 0.25f), new Vector2(-190f, 0f), new Vector2(340f, 92f));

            var returnHubBtn = Sprint1SceneSetup.CreateCooldownButton("ReturnHubButton", completionPanel.transform, "Volver al Hub", Sprint1SceneSetup.CalmBlue, Sprint1SceneSetup.TextLight, 30f, roundedCard);
            SetRect(returnHubBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.25f), new Vector2(0.5f, 0.25f), new Vector2(190f, 0f), new Vector2(340f, 92f));
            completionPanel.SetActive(false);

            // Wire MagicBoxActivityController
            var controllerGo = new GameObject("MagicBoxActivityController");
            var controller = controllerGo.AddComponent<MagicBoxActivityController>();
            var so = new SerializedObject(controller);
            Sprint1SceneSetup.SetObj(so, "backButton", backBtn);
            Sprint1SceneSetup.SetObj(so, "starIndicator", starIndicator);
            Sprint1SceneSetup.SetObj(so, "levelLabel", levelLabel);
            Sprint1SceneSetup.SetObjArray(so, "progressIndicators", progressImages);
            Sprint1SceneSetup.SetObj(so, "progressFilledSprite", starFilled);
            Sprint1SceneSetup.SetObj(so, "progressEmptySprite", starEmpty);
            Sprint1SceneSetup.SetObj(so, "repeatHintButton", repeatHintBtn);
            Sprint1SceneSetup.SetObj(so, "repeatHintLabel", repeatHintBtn.GetComponentInChildren<TextMeshProUGUI>());
            Sprint1SceneSetup.SetObj(so, "ambientScenery", scenery);
            Sprint1SceneSetup.SetObj(so, "characterPresenter", presenter);
            Sprint1SceneSetup.SetObjArray(so, "availableCharacters", characters);
            Sprint1SceneSetup.SetObj(so, "magicBoxProp", magicBoxProp);
            Sprint1SceneSetup.SetObj(so, "speechBubbleText", speechText);
            Sprint1SceneSetup.SetObj(so, "boxTapButton", tapBtn);
            Sprint1SceneSetup.SetObj(so, "openPromptRoot", openPromptPill);
            Sprint1SceneSetup.SetObj(so, "openPromptLabel", openPromptLabel);
            Sprint1SceneSetup.SetObj(so, "optionsPanelRoot", optionsPanel);
            Sprint1SceneSetup.SetObj(so, "optionsGrid", og);
            Sprint1SceneSetup.SetObjArray(so, "optionSlots", optionSlots);
            Sprint1SceneSetup.SetObj(so, "revealPanelRoot", revealPanel);
            Sprint1SceneSetup.SetObj(so, "revealCardImage", revealImg);
            Sprint1SceneSetup.SetObj(so, "revealWordText", revealWord);
            Sprint1SceneSetup.SetObj(so, "revealSpeakButton", revealSpeakBtn);
            Sprint1SceneSetup.SetObj(so, "nextSurpriseButton", nextSurpriseBtn);
            Sprint1SceneSetup.SetObj(so, "nextSurpriseButtonLabel", nextSurpriseBtn.GetComponentInChildren<TextMeshProUGUI>());
            Sprint1SceneSetup.SetObj(so, "completionPanelRoot", completionPanel);
            Sprint1SceneSetup.SetObj(so, "playAgainButton", playAgainBtn);
            Sprint1SceneSetup.SetObj(so, "returnHubButton", returnHubBtn);
            Sprint1SceneSetup.SetObj(so, "cardCatalog", cardCatalog);
            Sprint1SceneSetup.SetObj(so, "fallbackSensoryPresets", sensory);
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, MagicBoxScenePath);
        }

        private static WordCardButtonView BuildWordCardButton(string name, Transform parent, Sprite roundedCard)
        {
            var root = Sprint1SceneSetup.CreatePanel(name, parent, Sprint1SceneSetup.InputSurface, roundedCard);
            var bgImg = root.GetComponent<Image>();
            var cg = root.AddComponent<CanvasGroup>();
            var btn = root.AddComponent<CooldownButton>();
            btn.targetGraphic = bgImg;

            var frameGo = Sprint1SceneSetup.CreatePanel("HighlightFrame", root.transform, new Color(0f, 0f, 0f, 0f), roundedCard);
            var frameImg = frameGo.GetComponent<Image>();
            frameImg.raycastTarget = false;
            var fRt = frameGo.GetComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero;
            fRt.anchorMax = Vector2.one;
            fRt.offsetMin = new Vector2(-6f, -6f);
            fRt.offsetMax = new Vector2(6f, 6f);
            frameGo.transform.SetAsFirstSibling();

            var imgGo = new GameObject("CardImage", typeof(RectTransform), typeof(Image));
            imgGo.transform.SetParent(root.transform, false);
            var cardImg = imgGo.GetComponent<Image>();
            cardImg.preserveAspect = true;
            cardImg.raycastTarget = false;
            var iRt = imgGo.GetComponent<RectTransform>();
            iRt.anchorMin = new Vector2(0.10f, 0.25f);
            iRt.anchorMax = new Vector2(0.90f, 0.94f);
            iRt.offsetMin = Vector2.zero;
            iRt.offsetMax = Vector2.zero;

            var label = Sprint1SceneSetup.CreateTmpText("WordLabel", root.transform, "Palabra", 32f, FontStyles.Bold, Sprint1SceneSetup.TextMain, TextAlignmentOptions.Center);
            var lRt = label.rectTransform;
            lRt.anchorMin = new Vector2(0.06f, 0.04f);
            lRt.anchorMax = new Vector2(0.94f, 0.24f);
            lRt.offsetMin = Vector2.zero;
            lRt.offsetMax = Vector2.zero;
            label.enableAutoSizing = true;
            label.fontSizeMin = 20f;
            label.fontSizeMax = 36f;

            var view = root.AddComponent<WordCardButtonView>();
            var so = new SerializedObject(view);
            Sprint1SceneSetup.SetObj(so, "button", btn);
            Sprint1SceneSetup.SetObj(so, "cardBackground", bgImg);
            Sprint1SceneSetup.SetObj(so, "highlightFrame", frameImg);
            Sprint1SceneSetup.SetObj(so, "cardImage", cardImg);
            Sprint1SceneSetup.SetObj(so, "wordLabel", label);
            Sprint1SceneSetup.SetObj(so, "canvasGroup", cg);
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        private static AmbientSceneryController BuildMagicBoxStage25D()
        {
            var stage = new GameObject("MagicBoxStage25D");
            var controller = stage.AddComponent<AmbientSceneryController>();

            Sprite skySp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Backgrounds25D/Hub_Sky.png");
            Sprite hillsFarSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Backgrounds25D/Hub_HillsFar.png");
            Sprite hillsMidSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Backgrounds25D/Hub_HillsMid.png");
            Sprite groundSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Backgrounds25D/Hub_Ground.png");
            Sprite cloudSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Backgrounds25D/Hub_Cloud.png");
            Sprite bushSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Backgrounds25D/Hub_Bush.png");

            var sky = CreateSpriteLayer("Layer_Sky", stage.transform, skySp, new Vector3(0f, 1.5f, 10f), new Vector3(2.2f, 2.0f, 1f), -50);
            var hillsFar = CreateSpriteLayer("Layer_HillsFar", stage.transform, hillsFarSp, new Vector3(0f, 0.25f, 6.5f), new Vector3(1.9f, 1.25f, 1f), -40);
            var hillsMid = CreateSpriteLayer("Layer_HillsMid", stage.transform, hillsMidSp, new Vector3(-0.6f, -0.45f, 3.2f), new Vector3(1.7f, 1.15f, 1f), -25);
            var ground = CreateSpriteLayer("Layer_Ground", stage.transform, groundSp, new Vector3(0f, -2.65f, 0.6f), new Vector3(1.8f, 1.25f, 1f), -10);

            var cloud1 = CreateSpriteLayer("Cloud_1", stage.transform, cloudSp, new Vector3(-5.8f, 3.9f, 5.5f), new Vector3(1.15f, 1.15f, 1f), -35);
            var cloud2 = CreateSpriteLayer("Cloud_2", stage.transform, cloudSp, new Vector3(3.4f, 4.3f, 5.8f), new Vector3(1.0f, 1.0f, 1f), -36);
            var bush1 = CreateSpriteLayer("Bush_Left", stage.transform, bushSp, new Vector3(-6.2f, -1.65f, -0.5f), new Vector3(0.85f, 0.85f, 1f), 6);

            var so = new SerializedObject(controller);
            Sprint1SceneSetup.SetObjArray(so, "driftingClouds", new UnityEngine.Object[] { cloud1.transform, cloud2.transform });
            Sprint1SceneSetup.SetObjArray(so, "swayingProps", new UnityEngine.Object[] { bush1.transform });
            Sprint1SceneSetup.SetObjArray(so, "paletteRenderers", new UnityEngine.Object[] { sky, hillsFar, hillsMid, ground, cloud1, cloud2, bush1 });
            so.ApplyModifiedPropertiesWithoutUndo();
            return controller;
        }

        private static MagicBoxPropView BuildMagicBoxProp(GameObject magicBoxPrefab, Vector3 worldPos)
        {
            var propRoot = new GameObject("MagicBoxPropRoot");
            propRoot.transform.position = worldPos;
            propRoot.transform.rotation = Quaternion.Euler(0f, -20f, 0f);

            Sprite shadowSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Backgrounds25D/Hub_BlobShadow.png");
            var shadow = CreateSpriteLayer("BlobShadow", propRoot.transform, shadowSp, new Vector3(0f, 0.04f, 0f), new Vector3(2.4f, 2.2f, 1f), 1);
            shadow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            var visualContainer = new GameObject("BoxVisualContainer");
            visualContainer.transform.SetParent(propRoot.transform, false);

            Transform lidPivot = null;
            if (magicBoxPrefab != null)
            {
                var inst = PrefabUtility.InstantiatePrefab(magicBoxPrefab, visualContainer.transform) as GameObject;
                if (inst != null)
                {
                    inst.name = magicBoxPrefab.name;
                    lidPivot = CharacterPresenter.FindChildRecursiveIgnoreCase(inst.transform, "LidPivot");
                }
            }

            // Soft celebration particles (disabled automatically in CalmaTotal mode).
            var psGo = new GameObject("CelebrationParticles");
            psGo.transform.SetParent(propRoot.transform, false);
            psGo.transform.localPosition = new Vector3(0f, 1.55f, 0f);
            var ps = psGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.85f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.3f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 2.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.22f);
            main.gravityModifier = 0.45f;
            main.maxParticles = 24;
            main.startColor = new ParticleSystem.MinMaxGradient(Sprint1SceneSetup.RewardAmber, Sprint1SceneSetup.SuccessGreen);

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 18) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 32f;
            shape.radius = 0.45f;

            var psRenderer = psGo.GetComponent<ParticleSystemRenderer>();
            if (psRenderer != null)
            {
                Shader pShader = Shader.Find("Sprites/Default") ?? Shader.Find("Particles/Standard Unlit");
                if (pShader != null)
                {
                    psRenderer.material = new Material(pShader);
                }
            }

            var view = propRoot.AddComponent<MagicBoxPropView>();
            var so = new SerializedObject(view);
            Sprint1SceneSetup.SetObj(so, "boxVisualContainer", visualContainer.transform);
            Sprint1SceneSetup.SetObj(so, "lidPivot", lidPivot);
            Sprint1SceneSetup.SetObj(so, "celebrationParticles", ps);
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        private static CharacterPresenter BuildCharacterCorner(
            Vector3 worldPos,
            float uniformScale,
            Vector3 eulerRot,
            CharacterDefinitionSO initialCharacter,
            FaceExpressionSetSO fallbackFaceSet,
            Vector2 safeAnchor,
            float minMarginNorm,
            float maxWidthFrac,
            float baseStageScale)
        {
            var stageRoot = new GameObject("CharacterStage");
            stageRoot.transform.position = worldPos;
            stageRoot.transform.rotation = Quaternion.Euler(eulerRot);
            stageRoot.transform.localScale = Vector3.one * uniformScale;

            Sprite shadowSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Backgrounds25D/Hub_BlobShadow.png");
            var shadow = CreateSpriteLayer("BlobShadow", stageRoot.transform, shadowSp, new Vector3(0f, 0.04f, 0f), new Vector3(1.5f, 1.5f, 1f), 1);
            shadow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            var bounceRoot = new GameObject("VisualBounceRoot");
            bounceRoot.transform.SetParent(stageRoot.transform, false);

            var modelRoot = new GameObject("ModelRoot");
            modelRoot.transform.SetParent(bounceRoot.transform, false);

            bool useReal = initialCharacter != null && initialCharacter.HasActiveRealModel;
            GameObject prefab = initialCharacter != null ? (useReal ? initialCharacter.realModelPrefab : initialCharacter.modelPrefab) : null;
            if (prefab != null)
            {
                var preview = PrefabUtility.InstantiatePrefab(prefab, modelRoot.transform) as GameObject;
                if (preview != null)
                {
                    preview.name = prefab.name;
                    preview.transform.localPosition = useReal ? initialCharacter.realModelLocalOffset : initialCharacter.modelLocalOffset;
                    preview.transform.localRotation = useReal ? Quaternion.Euler(initialCharacter.realModelLocalRotation) : Quaternion.identity;
                    preview.transform.localScale = useReal ? initialCharacter.realModelLocalScale : initialCharacter.modelLocalScale;
                }
            }

            FaceExpressionSetSO activeSet = (useReal && initialCharacter.realExpressionSet != null)
                ? initialCharacter.realExpressionSet
                : (initialCharacter != null && initialCharacter.expressionSet != null ? initialCharacter.expressionSet : fallbackFaceSet);

            var faceGo = new GameObject("FacePlane");
            faceGo.transform.SetParent(bounceRoot.transform, false);
            faceGo.transform.localPosition = initialCharacter != null ? (useReal ? initialCharacter.realFaceLocalOffset : initialCharacter.faceLocalOffset) : new Vector3(0f, 1.54f, -0.56f);
            faceGo.transform.localScale = Vector3.one * (initialCharacter != null ? (useReal ? initialCharacter.realFaceScale : initialCharacter.faceScale) : 0.76f);
            var faceSr = faceGo.AddComponent<SpriteRenderer>();
            faceSr.sortingOrder = 5;
            faceSr.sprite = activeSet != null ? activeSet.GetSprite(FaceExpression.Feliz) : null;

            var faceController = faceGo.AddComponent<FaceExpressionController>();
            var fso = new SerializedObject(faceController);
            Sprint1SceneSetup.SetObj(fso, "faceRenderer", faceSr);
            Sprint1SceneSetup.SetObj(fso, "expressionSet", activeSet);
            fso.ApplyModifiedPropertiesWithoutUndo();

            var presenter = stageRoot.AddComponent<CharacterPresenter>();
            var pso = new SerializedObject(presenter);
            Sprint1SceneSetup.SetObj(pso, "visualBounceRoot", bounceRoot.transform);
            Sprint1SceneSetup.SetObj(pso, "modelRoot", modelRoot.transform);
            Sprint1SceneSetup.SetObj(pso, "faceController", faceController);
            Sprint1SceneSetup.SetBool(pso, "useRealModels", true);
            ConfigureResponsivePlacement(pso, Camera.main, safeAnchor, worldPos.z, minMarginNorm, maxWidthFrac, 1.65f, baseStageScale);
            pso.ApplyModifiedPropertiesWithoutUndo();

            return presenter;
        }

        private static void ConfigureResponsivePlacement(
            SerializedObject presenterSo,
            Camera cam,
            Vector2 safeAnchor,
            float depthZ,
            float minMarginNorm,
            float maxWidthFrac,
            float refWorldWidth,
            float baseScale)
        {
            Sprint1SceneSetup.SetBool(presenterSo, "useResponsiveViewportPlacement", true);
            Sprint1SceneSetup.SetObj(presenterSo, "placementCamera", cam);
            SerializedProperty anchorProp = presenterSo.FindProperty("safeViewportAnchor");
            if (anchorProp != null) anchorProp.vector2Value = safeAnchor;
            SerializedProperty zProp = presenterSo.FindProperty("viewportDepthZ");
            if (zProp != null) zProp.floatValue = depthZ;
            SerializedProperty mProp = presenterSo.FindProperty("minHorizontalMarginNormalized");
            if (mProp != null) mProp.floatValue = minMarginNorm;
            SerializedProperty wProp = presenterSo.FindProperty("maxCharacterWidthFraction");
            if (wProp != null) wProp.floatValue = maxWidthFrac;
            SerializedProperty refProp = presenterSo.FindProperty("referenceCharacterWorldWidth");
            if (refProp != null) refProp.floatValue = refWorldWidth;
            SerializedProperty scaleProp = presenterSo.FindProperty("baseStageScale");
            if (scaleProp != null) scaleProp.floatValue = baseScale;
        }

        private static void SetupWarmCameraAndLight(Vector3 camPos, float pitchDeg, Color bgColor)
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = bgColor;
            cam.orthographic = false;
            cam.fieldOfView = 32f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 60f;
            camGo.transform.position = camPos;
            camGo.transform.rotation = Quaternion.Euler(pitchDeg, 0f, 0f);
            camGo.AddComponent<AudioListener>();

            var lightGo = new GameObject("WarmKeyLight");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = Sprint1SceneSetup.Hex("#FFF6E5");
            light.intensity = 1.05f;
            light.shadows = LightShadows.None;
            lightGo.transform.rotation = Quaternion.Euler(38f, -24f, 0f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = Sprint1SceneSetup.Hex("#DCE6EE");
        }

        private static SpriteRenderer CreateSpriteLayer(string name, Transform parent, Sprite sprite, Vector3 pos, Vector3 scale, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder;
            return sr;
        }

        private static void AddBoxPart(Transform parent, string name, Vector3 pos, Vector3 scale, Vector3 euler, Material mat)
        {
            AddPrimitivePart(parent, name, PrimitiveType.Cube, pos, scale, euler, mat);
        }

        private static void AddSpherePart(Transform parent, string name, Vector3 pos, Vector3 scale, Vector3 euler, Material mat)
        {
            AddPrimitivePart(parent, name, PrimitiveType.Sphere, pos, scale, euler, mat);
        }

        private static void AddPrimitivePart(Transform parent, string name, PrimitiveType type, Vector3 pos, Vector3 scale, Vector3 euler, Material mat)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = pos;
            part.transform.localRotation = Quaternion.Euler(euler);
            part.transform.localScale = scale;

            Collider col = part.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.DestroyImmediate(col);

            var renderer = part.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = mat;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
        }

        private static Material GetOrCreatePropMaterial(string name, Color color)
        {
            string path = PropsMatDir + "/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("Standard")
                ?? Shader.Find("Mobile/Diffuse");

            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (shader != null && mat.shader != shader)
            {
                mat.shader = shader;
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.12f);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.12f);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void UpdateBuildSettings()
        {
            var ordered = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(Sprint1SceneSetup.BootScenePath, true),
                new EditorBuildSettingsScene(Sprint1SceneSetup.ProfileSelectScenePath, true),
                new EditorBuildSettingsScene(KidHubScenePath, true),
                new EditorBuildSettingsScene(CardsScenePath, true),
                new EditorBuildSettingsScene(MagicBoxScenePath, true)
            };

            foreach (var existing in EditorBuildSettings.scenes)
            {
                if (existing.path == Sprint1SceneSetup.BootScenePath
                    || existing.path == Sprint1SceneSetup.ProfileSelectScenePath
                    || existing.path == KidHubScenePath
                    || existing.path == CardsScenePath
                    || existing.path == MagicBoxScenePath)
                {
                    continue;
                }
                if (existing.path.StartsWith("Assets/_Project/Scenes/", StringComparison.Ordinal))
                {
                    ordered.Add(existing);
                }
            }

            EditorBuildSettings.scenes = ordered.ToArray();
        }

        private static bool ContainsFillerSound(string text)
        {
            return !string.IsNullOrEmpty(text) && text.IndexOf("guau", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta)
            => Sprint1SceneSetup.SetRect(rt, anchorMin, anchorMax, anchoredPos, sizeDelta);

        private static void Assert(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException("[Sprint3 SelfCheck] " + message);
            }
        }
    }
}
