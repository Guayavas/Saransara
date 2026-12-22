using System;
using System.Collections.Generic;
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
    public static class Sprint2SceneSetup
    {
        private const string KidHubScenePath = Sprint1SceneSetup.ScenesDir + "/02_KidHub.unity";
        private const string CatalogAssetPath = Sprint1SceneSetup.ConfigDir + "/HubModuleCatalog.asset";
        private const string CharactersDataDir = "Assets/_Project/Data/Characters";
        private const string PerritoAssetPath = CharactersDataDir + "/Character_Perrito.asset";
        private const string NinoAssetPath = CharactersDataDir + "/Character_Nino.asset";
        private const string NinaAssetPath = CharactersDataDir + "/Character_Nina.asset";

        [MenuItem("HablaConmigo/Sprint 2/Crear y Configurar Escenas")]
        public static void CreateAndConfigureScenes()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            Sprint1SceneSetup.EnsureFolder(Sprint1SceneSetup.ScenesDir);
            Sprint1SceneSetup.EnsureFolder(Sprint1SceneSetup.ConfigDir);
            Sprint1SceneSetup.EnsureFolder(CharactersDataDir);

            SensoryPresetsSO sensory = Sprint1SceneSetup.GetOrCreateAsset<SensoryPresetsSO>(Sprint1SceneSetup.SensoryAssetPath);
            QualityProfilesSO quality = Sprint1SceneSetup.GetOrCreateAsset<QualityProfilesSO>(Sprint1SceneSetup.QualityAssetPath);

            Sprint2ArtBundle art = Sprint2ArtGenerator.GenerateAllAssets();
            CharacterDefinitionSO[] characters = CreateOrUpdateCharacters(art);
            HubModuleCatalogSO catalog = CreateOrUpdateModuleCatalog(art);

            Sprint1SceneSetup.BuildBootScene(quality, sensory);
            Sprint1SceneSetup.BuildProfileSelectScene(art.starFilled, art.starEmpty);
            BuildKidHubScene(art, characters, catalog, sensory);
            UpdateBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorSceneManager.OpenScene(Sprint1SceneSetup.BootScenePath, OpenSceneMode.Single);
            RunSelfCheck();

            EditorUtility.DisplayDialog(
                "Habla Conmigo - Sprint 2",
                "TMP migrado, escenas 01_ProfileSelect y 02_KidHub generadas, 3 personajes placeholder y 5 expresiones 2D listas.\n\n" +
                "Presiona Play desde 00_Boot (o abre 02_KidHub) para probar el Hub.",
                "Listo");
        }

        [MenuItem("HablaConmigo/Sprint 2/Ejecutar Auto-Verificación")]
        public static void RunSelfCheck()
        {
            Sprint1SceneSetup.RunSelfCheck();

            foreach (StarLevel level in new[] { StarLevel.OneStar, StarLevel.TwoStars, StarLevel.ThreeStars })
            {
                string label = ProfileCardView.FormatStarLabel(level);
                Assert(!label.Contains("★"), $"FormatStarLabel no debe incluir el glifo '★': '{label}'");
            }

            var catalog = AssetDatabase.LoadAssetAtPath<HubModuleCatalogSO>(CatalogAssetPath);
            Assert(catalog != null, "HubModuleCatalog.asset no existe.");
            var enabled = catalog.GetEnabledModules();
            Assert(enabled.Count == 4, $"Se esperaban exactamente 4 módulos MVP activos en el Hub, encontrados: {enabled.Count}");

            string[] charPaths = { PerritoAssetPath, NinoAssetPath, NinaAssetPath };
            foreach (string path in charPaths)
            {
                var def = AssetDatabase.LoadAssetAtPath<CharacterDefinitionSO>(path);
                Assert(def != null, $"Falta CharacterDefinitionSO en '{path}'.");
                Assert(def.modelPrefab != null, $"'{def.displayName}' no tiene modelPrefab asignado.");
                Assert(def.expressionSet != null, $"'{def.displayName}' no tiene expressionSet asignado.");
                Assert(!ContainsFillerSound(def.activitySoonTemplate), $"'{def.displayName}' usa muletilla prohibida en activitySoonTemplate.");

                foreach (FaceExpression expr in Enum.GetValues(typeof(FaceExpression)))
                {
                    Assert(def.expressionSet.GetSprite(expr) != null, $"Falta sprite para expresión '{expr}'.");
                }

                Assert(def.greetings != null && def.greetings.Length > 0, $"'{def.displayName}' no tiene saludos.");
                foreach (string line in def.greetings)
                {
                    Assert(!ContainsFillerSound(line), $"Saludo de '{def.displayName}' contiene muletilla prohibida: '{line}'");
                }
            }

            float dynFactor = CharacterPresenter.ComputeMotionFactor(new SensoryPreset { mode = SensoryMode.Dinamico });
            float eqFactor = CharacterPresenter.ComputeMotionFactor(new SensoryPreset { mode = SensoryMode.Equilibrado });
            float calmFactor = CharacterPresenter.ComputeMotionFactor(new SensoryPreset { mode = SensoryMode.CalmaTotal });
            Assert(Mathf.Approximately(dynFactor, 1f), "Dinámico debería usar motionFactor = 1.");
            Assert(eqFactor > calmFactor && eqFactor < dynFactor, "Equilibrado debería estar entre CalmaTotal y Dinámico.");
            Assert(calmFactor > 0f && calmFactor < eqFactor, "CalmaTotal debería conservar movimiento lento y suave (> 0 y < Equilibrado).");

            Debug.Log("[HablaConmigo] Auto-verificación Sprint 2 OK.");
        }

        private static CharacterDefinitionSO[] CreateOrUpdateCharacters(Sprint2ArtBundle art)
        {
            var perrito = UpdateCharacterAsset(
                PerritoAssetPath,
                "perrito",
                "Perrito",
                Sprint1SceneSetup.Hex("#D99438"),
                art.perritoPrefab,
                new Vector3(0f, 1.56f, -0.58f),
                0.76f,
                art.expressionSet,
                new[]
                {
                    "Hola, {name}. Me alegra verte hoy. Vamos a jugar con calma.",
                    "Qué bien que llegaste, {name}. Elige la actividad que te guste."
                });

            var nino = UpdateCharacterAsset(
                NinoAssetPath,
                "nino",
                "Niño",
                Sprint1SceneSetup.CalmBlue,
                art.ninoPrefab,
                new Vector3(0f, 1.54f, -0.56f),
                0.74f,
                art.expressionSet,
                new[]
                {
                    "Hola, {name}. Estoy listo para jugar contigo hoy.",
                    "Qué gusto verte, {name}. Cuando quieras, toca una tarjeta de juego."
                });

            var nina = UpdateCharacterAsset(
                NinaAssetPath,
                "nina",
                "Niña",
                Sprint1SceneSetup.SoftCoral,
                art.ninaPrefab,
                new Vector3(0f, 1.54f, -0.56f),
                0.74f,
                art.expressionSet,
                new[]
                {
                    "Hola, {name}. Qué bueno compartir este rato contigo.",
                    "Aquí estoy para acompañarte, {name}. Elige a qué jugamos."
                });

            return new[] { perrito, nino, nina };
        }

        private static CharacterDefinitionSO UpdateCharacterAsset(
            string path,
            string id,
            string displayName,
            Color accentColor,
            GameObject prefab,
            Vector3 faceOffset,
            float faceScale,
            FaceExpressionSetSO expressionSet,
            string[] greetings)
        {
            var def = Sprint1SceneSetup.GetOrCreateAsset<CharacterDefinitionSO>(path);
            def.characterId = id;
            def.displayName = displayName;
            def.accentColor = accentColor;
            def.modelPrefab = prefab;
            def.modelLocalOffset = Vector3.zero;
            def.modelLocalScale = Vector3.one;
            def.faceLocalOffset = faceOffset;
            def.faceScale = faceScale;
            def.expressionSet = expressionSet;
            def.greetings = greetings;
            def.activitySoonTemplate = "¡Qué buena elección! {activity} estará disponible pronto.";
            EditorUtility.SetDirty(def);
            return def;
        }

        private static HubModuleCatalogSO CreateOrUpdateModuleCatalog(Sprint2ArtBundle art)
        {
            var catalog = Sprint1SceneSetup.GetOrCreateAsset<HubModuleCatalogSO>(CatalogAssetPath);
            catalog.modules = new List<HubModuleDefinition>
            {
                new HubModuleDefinition
                {
                    id = ActivityModuleId.TarjetasVivas,
                    title = "Tarjetas Vivas",
                    subtitle = "Palabras, emociones y familia",
                    sceneName = SceneNames.ActivityCards,
                    cardColor = Sprint1SceneSetup.CalmBlue,
                    iconSprite = art.iconTarjetas,
                    enabledInCurrentVersion = true,
                    isImplemented = false
                },
                new HubModuleDefinition
                {
                    id = ActivityModuleId.CajaMagica,
                    title = "Caja Mágica",
                    subtitle = "Pistas y sorpresas divertidas",
                    sceneName = SceneNames.ActivityMagicBox,
                    cardColor = Sprint1SceneSetup.Hex("#E3A43B"),
                    iconSprite = art.iconCaja,
                    enabledInCurrentVersion = true,
                    isImplemented = false
                },
                new HubModuleDefinition
                {
                    id = ActivityModuleId.ArmaLaAccion,
                    title = "Arma la Acción",
                    subtitle = "Crea frases y mira la escena",
                    sceneName = SceneNames.ActivityBuildAction,
                    cardColor = Sprint1SceneSetup.SuccessGreen,
                    iconSprite = art.iconAccion,
                    enabledInCurrentVersion = true,
                    isImplemented = false
                },
                new HubModuleDefinition
                {
                    id = ActivityModuleId.Cuentos,
                    title = "Cuentos Cotidianos",
                    subtitle = "Historias interactivas en papel",
                    sceneName = SceneNames.ActivityStory,
                    cardColor = Sprint1SceneSetup.SoftCoral,
                    iconSprite = art.iconCuentos,
                    enabledInCurrentVersion = true,
                    isImplemented = false
                },
                // Phase-2 pluggable slots (disabled in v1.0).
                new HubModuleDefinition
                {
                    id = ActivityModuleId.Escritura,
                    title = "Escritura",
                    subtitle = "Fase 2",
                    sceneName = string.Empty,
                    cardColor = Sprint1SceneSetup.Hex("#7E9BB8"),
                    iconSprite = null,
                    enabledInCurrentVersion = false,
                    isImplemented = false
                },
                new HubModuleDefinition
                {
                    id = ActivityModuleId.Matematicas,
                    title = "Matemáticas Cotidianas",
                    subtitle = "Fase 2",
                    sceneName = string.Empty,
                    cardColor = Sprint1SceneSetup.Hex("#88B59B"),
                    iconSprite = null,
                    enabledInCurrentVersion = false,
                    isImplemented = false
                }
            };
            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        private static void BuildKidHubScene(
            Sprint2ArtBundle art,
            CharacterDefinitionSO[] characters,
            HubModuleCatalogSO catalog,
            SensoryPresetsSO sensory)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Warm 2.5D camera & flat toy lighting
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Sprint1SceneSetup.SkyPastel;
            cam.orthographic = false;
            cam.fieldOfView = 32f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 60f;
            camGo.transform.position = new Vector3(0f, 1.35f, -11.5f);
            camGo.transform.rotation = Quaternion.Euler(3f, 0f, 0f);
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

            Sprint1SceneSetup.CreateEventSystem();

            // 2.5D Paper Mario layered stage
            var scenery = BuildStage25D(art);

            // Blockbench-ready character presenter on left foreground
            var presenter = BuildCharacterStage(art, characters[0]);

            // Landscape 1920x1080 UI
            var canvas = Sprint1SceneSetup.CreateCanvas("KidHubCanvas");

            // Top header bar
            var topBar = Sprint1SceneSetup.CreatePanel("TopBar", canvas.transform, new Color(0.969f, 0.957f, 0.925f, 0.94f));
            var tbRt = topBar.GetComponent<RectTransform>();
            tbRt.anchorMin = new Vector2(0f, 1f);
            tbRt.anchorMax = new Vector2(1f, 1f);
            tbRt.pivot = new Vector2(0.5f, 1f);
            tbRt.anchoredPosition = Vector2.zero;
            tbRt.sizeDelta = new Vector2(0f, 112f);

            var backBtn = Sprint1SceneSetup.CreateCooldownButton(
                "BackToProfilesButton",
                topBar.transform,
                "< Perfiles",
                Sprint1SceneSetup.CardSurface,
                Sprint1SceneSetup.TextMain,
                26f,
                art.roundedCard);
            var backRt = backBtn.GetComponent<RectTransform>();
            backRt.anchorMin = new Vector2(0f, 0.5f);
            backRt.anchorMax = new Vector2(0f, 0.5f);
            backRt.pivot = new Vector2(0f, 0.5f);
            backRt.anchoredPosition = new Vector2(36f, 0f);
            backRt.sizeDelta = new Vector2(210f, 68f);

            var profileNameText = Sprint1SceneSetup.CreateTmpText(
                "ProfileNameText",
                topBar.transform,
                "Invitado",
                36f,
                FontStyles.Bold,
                Sprint1SceneSetup.TextMain,
                TextAlignmentOptions.MidlineLeft);
            SetRect(profileNameText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(465f, 0f), new Vector2(360f, 54f));

            var profileStars = Sprint1SceneSetup.CreateStarIndicator(
                "ProfileStarIndicator",
                topBar.transform,
                art.starFilled,
                art.starEmpty,
                1,
                34f,
                6f,
                false);
            SetRect(profileStars.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(720f, 0f), new Vector2(140f, 44f));

            var profileLevelText = Sprint1SceneSetup.CreateTmpText(
                "ProfileLevelText",
                topBar.transform,
                "Nivel 1 - Exploro",
                26f,
                FontStyles.Normal,
                Sprint1SceneSetup.TextMuted,
                TextAlignmentOptions.MidlineLeft);
            SetRect(profileLevelText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(960f, 0f), new Vector2(300f, 44f));

            var sensoryBtn = Sprint1SceneSetup.CreateCooldownButton(
                "SensoryModeButton",
                topBar.transform,
                "Modo: Dinámico",
                Sprint1SceneSetup.SkyPastel,
                Sprint1SceneSetup.TextMain,
                24f,
                art.roundedCard);
            var sRt = sensoryBtn.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(1f, 0.5f);
            sRt.anchorMax = new Vector2(1f, 0.5f);
            sRt.pivot = new Vector2(1f, 0.5f);
            sRt.anchoredPosition = new Vector2(-36f, 0f);
            sRt.sizeDelta = new Vector2(300f, 68f);
            var sensoryBtnLabel = sensoryBtn.GetComponentInChildren<TextMeshProUGUI>();

            // Left column: speech bubble above character + cast selector buttons at bottom-left
            var bubble = Sprint1SceneSetup.CreatePanel(
                "SpeechBubble",
                canvas.transform,
                new Color(0.984f, 0.976f, 0.957f, 0.95f),
                art.roundedCard);
            var bRt = bubble.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0f, 1f);
            bRt.anchorMax = new Vector2(0f, 1f);
            bRt.pivot = new Vector2(0f, 1f);
            bRt.anchoredPosition = new Vector2(64f, -148f);
            bRt.sizeDelta = new Vector2(620f, 132f);

            var speechText = Sprint1SceneSetup.CreateTmpText(
                "SpeechBubbleText",
                bubble.transform,
                "Hola. Me alegra verte hoy. Vamos a jugar con calma.",
                27f,
                FontStyles.Normal,
                Sprint1SceneSetup.TextMain,
                TextAlignmentOptions.Center);
            var stRt = speechText.rectTransform;
            stRt.anchorMin = Vector2.zero;
            stRt.anchorMax = Vector2.one;
            stRt.offsetMin = new Vector2(28f, 16f);
            stRt.offsetMax = new Vector2(-28f, -16f);
            speechText.enableAutoSizing = true;
            speechText.fontSizeMin = 20f;
            speechText.fontSizeMax = 28f;
            speechText.overflowMode = TextOverflowModes.Truncate;

            var selectorBar = new GameObject("CharacterSelectorBar", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            selectorBar.transform.SetParent(canvas.transform, false);
            var sbRt = selectorBar.GetComponent<RectTransform>();
            sbRt.anchorMin = new Vector2(0f, 0f);
            sbRt.anchorMax = new Vector2(0f, 0f);
            sbRt.pivot = new Vector2(0f, 0f);
            sbRt.anchoredPosition = new Vector2(64f, 44f);
            sbRt.sizeDelta = new Vector2(620f, 84f);
            var sbHlg = selectorBar.GetComponent<HorizontalLayoutGroup>();
            sbHlg.spacing = 18f;
            sbHlg.childAlignment = TextAnchor.MiddleCenter;
            sbHlg.childControlWidth = true;
            sbHlg.childControlHeight = true;
            sbHlg.childForceExpandWidth = true;
            sbHlg.childForceExpandHeight = true;

            var charButtons = new UnityEngine.Object[characters.Length];
            var charLabels = new UnityEngine.Object[characters.Length];
            for (int i = 0; i < characters.Length; i++)
            {
                var cBtn = Sprint1SceneSetup.CreateCooldownButton(
                    $"SelectChar_{characters[i].characterId}",
                    selectorBar.transform,
                    characters[i].displayName,
                    i == 0 ? characters[i].accentColor : Sprint1SceneSetup.CardSurface,
                    i == 0 ? Sprint1SceneSetup.TextLight : Sprint1SceneSetup.TextMain,
                    26f,
                    art.roundedCard);
                charButtons[i] = cBtn;
                charLabels[i] = cBtn.GetComponentInChildren<TextMeshProUGUI>();
            }

            // Right column: activities header + 2x2 modular grid
            var activitiesHeader = Sprint1SceneSetup.CreateTmpText(
                "ActivitiesHeader",
                canvas.transform,
                "¿A qué jugamos hoy?",
                38f,
                FontStyles.Bold,
                Sprint1SceneSetup.TextMain,
                TextAlignmentOptions.MidlineLeft);
            var ahRt = activitiesHeader.rectTransform;
            ahRt.anchorMin = new Vector2(1f, 1f);
            ahRt.anchorMax = new Vector2(1f, 1f);
            ahRt.pivot = new Vector2(1f, 1f);
            ahRt.anchoredPosition = new Vector2(-64f, -148f);
            ahRt.sizeDelta = new Vector2(1028f, 56f);

            var gridGo = new GameObject("ActivityGrid", typeof(RectTransform), typeof(GridLayoutGroup));
            gridGo.transform.SetParent(canvas.transform, false);
            var gridRt = gridGo.GetComponent<RectTransform>();
            gridRt.anchorMin = new Vector2(1f, 0.5f);
            gridRt.anchorMax = new Vector2(1f, 0.5f);
            gridRt.pivot = new Vector2(1f, 0.5f);
            gridRt.anchoredPosition = new Vector2(-64f, -44f);
            gridRt.sizeDelta = new Vector2(1028f, 688f);
            var grid = gridGo.GetComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(500f, 330f);
            grid.spacing = new Vector2(28f, 28f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            grid.childAlignment = TextAnchor.MiddleCenter;

            var tileTemplate = BuildActivityTileTemplate(gridGo.transform, art.roundedCard);
            tileTemplate.gameObject.SetActive(false);

            // Non-intrusive toast notification
            var toast = Sprint1SceneSetup.CreatePanel(
                "ToastBanner",
                canvas.transform,
                new Color(0.173f, 0.227f, 0.278f, 0.88f),
                art.roundedCard);
            var tRt = toast.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(1f, 0f);
            tRt.anchorMax = new Vector2(1f, 0f);
            tRt.pivot = new Vector2(1f, 0f);
            tRt.anchoredPosition = new Vector2(-64f, 38f);
            tRt.sizeDelta = new Vector2(620f, 70f);
            var toastText = Sprint1SceneSetup.CreateTmpText(
                "ToastText",
                toast.transform,
                "Disponible pronto",
                26f,
                FontStyles.Bold,
                Sprint1SceneSetup.TextLight,
                TextAlignmentOptions.Center);
            Stretch(toastText.rectTransform);
            toast.SetActive(false);

            // Wire KidHubController
            var controllerGo = new GameObject("KidHubController");
            var controller = controllerGo.AddComponent<KidHubController>();
            var so = new SerializedObject(controller);
            Sprint1SceneSetup.SetObj(so, "backToProfilesButton", backBtn);
            Sprint1SceneSetup.SetObj(so, "profileNameText", profileNameText);
            Sprint1SceneSetup.SetObj(so, "profileStarIndicator", profileStars);
            Sprint1SceneSetup.SetObj(so, "profileLevelText", profileLevelText);
            Sprint1SceneSetup.SetObj(so, "sensoryModeButton", sensoryBtn);
            Sprint1SceneSetup.SetObj(so, "sensoryModeButtonLabel", sensoryBtnLabel);
            Sprint1SceneSetup.SetObj(so, "characterPresenter", presenter);
            Sprint1SceneSetup.SetObj(so, "ambientScenery", scenery);
            Sprint1SceneSetup.SetObjArray(so, "availableCharacters", characters);
            Sprint1SceneSetup.SetObjArray(so, "characterSelectButtons", charButtons);
            Sprint1SceneSetup.SetObjArray(so, "characterSelectLabels", charLabels);
            Sprint1SceneSetup.SetObj(so, "speechBubbleText", speechText);
            Sprint1SceneSetup.SetObj(so, "moduleCatalog", catalog);
            Sprint1SceneSetup.SetObj(so, "activityGridContainer", gridGo.transform);
            Sprint1SceneSetup.SetObj(so, "activityTileTemplate", tileTemplate);
            Sprint1SceneSetup.SetObj(so, "toastRoot", toast);
            Sprint1SceneSetup.SetObj(so, "toastText", toastText);
            Sprint1SceneSetup.SetObj(so, "fallbackSensoryPresets", sensory);
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, KidHubScenePath);
        }

        private static AmbientSceneryController BuildStage25D(Sprint2ArtBundle art)
        {
            var stage = new GameObject("HubStage25D");
            var controller = stage.AddComponent<AmbientSceneryController>();

            var sky = CreateSpriteLayer("Layer_Sky", stage.transform, art.sky, new Vector3(0f, 1.5f, 10f), new Vector3(2.15f, 1.95f, 1f), -50);
            var hillsFar = CreateSpriteLayer("Layer_HillsFar", stage.transform, art.hillsFar, new Vector3(0f, 0.2f, 6.5f), new Vector3(1.85f, 1.25f, 1f), -40);
            var hillsMid = CreateSpriteLayer("Layer_HillsMid", stage.transform, art.hillsMid, new Vector3(0.4f, -0.5f, 3.2f), new Vector3(1.65f, 1.15f, 1f), -25);
            var ground = CreateSpriteLayer("Layer_Ground", stage.transform, art.ground, new Vector3(0f, -2.55f, 0.4f), new Vector3(1.75f, 1.25f, 1f), -10);

            var cloud1 = CreateSpriteLayer("Cloud_1", stage.transform, art.cloud, new Vector3(-6.8f, 4.1f, 5.5f), new Vector3(1.3f, 1.3f, 1f), -35);
            var cloud2 = CreateSpriteLayer("Cloud_2", stage.transform, art.cloud, new Vector3(1.8f, 4.6f, 5.8f), new Vector3(1.05f, 1.05f, 1f), -36);
            var cloud3 = CreateSpriteLayer("Cloud_3", stage.transform, art.cloud, new Vector3(7.4f, 3.5f, 5.6f), new Vector3(1.2f, 1.2f, 1f), -35);

            var tree1 = CreateSpriteLayer("Tree_Left", stage.transform, art.tree, new Vector3(-6.6f, 0.55f, 2.7f), new Vector3(1.35f, 1.35f, 1f), -20);
            var tree2 = CreateSpriteLayer("Tree_Center", stage.transform, art.tree, new Vector3(-1.1f, 0.35f, 2.9f), new Vector3(1.1f, 1.1f, 1f), -22);
            var tree3 = CreateSpriteLayer("Tree_Right", stage.transform, art.tree, new Vector3(6.8f, 0.45f, 2.8f), new Vector3(1.25f, 1.25f, 1f), -21);

            var bush1 = CreateSpriteLayer("Bush_Left", stage.transform, art.bush, new Vector3(-5.9f, -1.35f, -0.7f), new Vector3(0.95f, 0.95f, 1f), 8);
            var bush2 = CreateSpriteLayer("Bush_Right", stage.transform, art.bush, new Vector3(-0.9f, -1.42f, -0.8f), new Vector3(0.85f, 0.85f, 1f), 9);

            var so = new SerializedObject(controller);
            Sprint1SceneSetup.SetObjArray(so, "driftingClouds", new UnityEngine.Object[] { cloud1.transform, cloud2.transform, cloud3.transform });
            Sprint1SceneSetup.SetObjArray(so, "swayingProps", new UnityEngine.Object[] { tree1.transform, tree2.transform, tree3.transform, bush1.transform, bush2.transform });
            Sprint1SceneSetup.SetObjArray(so, "paletteRenderers", new UnityEngine.Object[]
            {
                sky, hillsFar, hillsMid, ground, cloud1, cloud2, cloud3, tree1, tree2, tree3, bush1, bush2
            });
            so.ApplyModifiedPropertiesWithoutUndo();

            return controller;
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

        private static CharacterPresenter BuildCharacterStage(Sprint2ArtBundle art, CharacterDefinitionSO initialCharacter)
        {
            var stageRoot = new GameObject("CharacterStage");
            stageRoot.transform.position = new Vector3(-3.15f, -1.25f, 0f);
            stageRoot.transform.rotation = Quaternion.Euler(0f, -10f, 0f);

            var shadow = CreateSpriteLayer("BlobShadow", stageRoot.transform, art.blobShadow, new Vector3(0f, 0.04f, 0f), new Vector3(1.55f, 1.55f, 1f), 1);
            shadow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            var bounceRoot = new GameObject("VisualBounceRoot");
            bounceRoot.transform.SetParent(stageRoot.transform, false);

            var modelRoot = new GameObject("ModelRoot");
            modelRoot.transform.SetParent(bounceRoot.transform, false);

            // Preview instance in EditMode so Scene view immediately shows Perrito; runtime swaps cleanly clear ModelRoot.
            if (initialCharacter != null && initialCharacter.modelPrefab != null)
            {
                var preview = PrefabUtility.InstantiatePrefab(initialCharacter.modelPrefab, modelRoot.transform) as GameObject;
                if (preview != null)
                {
                    preview.name = initialCharacter.modelPrefab.name;
                    preview.transform.localPosition = initialCharacter.modelLocalOffset;
                    preview.transform.localRotation = Quaternion.identity;
                    preview.transform.localScale = initialCharacter.modelLocalScale;
                }
            }

            var faceGo = new GameObject("FacePlane");
            faceGo.transform.SetParent(bounceRoot.transform, false);
            faceGo.transform.localPosition = initialCharacter != null ? initialCharacter.faceLocalOffset : new Vector3(0f, 1.56f, -0.58f);
            faceGo.transform.localScale = Vector3.one * (initialCharacter != null ? initialCharacter.faceScale : 0.76f);
            var faceSr = faceGo.AddComponent<SpriteRenderer>();
            faceSr.sortingOrder = 5;
            faceSr.sprite = art.expressionSet != null ? art.expressionSet.GetSprite(FaceExpression.Feliz) : null;

            var faceController = faceGo.AddComponent<FaceExpressionController>();
            var fso = new SerializedObject(faceController);
            Sprint1SceneSetup.SetObj(fso, "faceRenderer", faceSr);
            Sprint1SceneSetup.SetObj(fso, "expressionSet", art.expressionSet);
            fso.ApplyModifiedPropertiesWithoutUndo();

            var presenter = stageRoot.AddComponent<CharacterPresenter>();
            var pso = new SerializedObject(presenter);
            Sprint1SceneSetup.SetObj(pso, "visualBounceRoot", bounceRoot.transform);
            Sprint1SceneSetup.SetObj(pso, "modelRoot", modelRoot.transform);
            Sprint1SceneSetup.SetObj(pso, "faceController", faceController);
            pso.ApplyModifiedPropertiesWithoutUndo();

            return presenter;
        }

        private static ActivityTileView BuildActivityTileTemplate(Transform parent, Sprite roundedCard)
        {
            var tileGo = Sprint1SceneSetup.CreatePanel("ActivityTileTemplate", parent, Sprint1SceneSetup.CalmBlue, roundedCard);
            var bg = tileGo.GetComponent<Image>();
            var btn = tileGo.AddComponent<CooldownButton>();
            btn.targetGraphic = bg;

            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(tileGo.transform, false);
            var iconImg = iconGo.GetComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;
            SetRect(iconGo.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -106f), new Vector2(138f, 138f));

            var titleText = Sprint1SceneSetup.CreateTmpText(
                "Title",
                tileGo.transform,
                "Actividad",
                36f,
                FontStyles.Bold,
                Sprint1SceneSetup.TextLight,
                TextAlignmentOptions.Center);
            SetRect(titleText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 96f), new Vector2(440f, 52f));

            var subtitleText = Sprint1SceneSetup.CreateTmpText(
                "Subtitle",
                tileGo.transform,
                "Descripción breve",
                23f,
                FontStyles.Normal,
                Sprint1SceneSetup.TextLight,
                TextAlignmentOptions.Center);
            SetRect(subtitleText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 44f), new Vector2(440f, 40f));

            var view = tileGo.AddComponent<ActivityTileView>();
            var so = new SerializedObject(view);
            Sprint1SceneSetup.SetObj(so, "button", btn);
            Sprint1SceneSetup.SetObj(so, "backgroundImage", bg);
            Sprint1SceneSetup.SetObj(so, "iconImage", iconImg);
            Sprint1SceneSetup.SetObj(so, "titleText", titleText);
            Sprint1SceneSetup.SetObj(so, "subtitleText", subtitleText);
            so.ApplyModifiedPropertiesWithoutUndo();

            return view;
        }

        private static void UpdateBuildSettings()
        {
            var ordered = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(Sprint1SceneSetup.BootScenePath, true),
                new EditorBuildSettingsScene(Sprint1SceneSetup.ProfileSelectScenePath, true),
                new EditorBuildSettingsScene(KidHubScenePath, true)
            };

            foreach (var existing in EditorBuildSettings.scenes)
            {
                if (existing.path == Sprint1SceneSetup.BootScenePath
                    || existing.path == Sprint1SceneSetup.ProfileSelectScenePath
                    || existing.path == KidHubScenePath)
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

        private static void Stretch(RectTransform rt) => Sprint1SceneSetup.Stretch(rt);

        private static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta)
            => Sprint1SceneSetup.SetRect(rt, anchorMin, anchorMax, anchoredPos, sizeDelta);

        private static void Assert(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException("[Sprint2 SelfCheck] " + message);
            }
        }
    }
}
