using System;
using System.Collections.Generic;
using System.IO;
using HablaConmigo.Activities;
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
    public static class Sprint4SceneSetup
    {
        private const string KidHubScenePath = Sprint1SceneSetup.ScenesDir + "/02_KidHub.unity";
        private const string CardsScenePath = Sprint1SceneSetup.ScenesDir + "/03_Activity_Cards.unity";
        private const string MagicBoxScenePath = Sprint1SceneSetup.ScenesDir + "/04_Activity_MagicBox.unity";
        private const string BuildActionScenePath = Sprint1SceneSetup.ScenesDir + "/05_Activity_BuildAction.unity";
        private const string StoriesScenePath = Sprint1SceneSetup.ScenesDir + "/06_Activity_Stories.unity";
        private const string LegacyStoryScenePath = Sprint1SceneSetup.ScenesDir + "/06_Activity_Story.unity";

        private const string HubCatalogPath = Sprint1SceneSetup.ConfigDir + "/HubModuleCatalog.asset";
        private const string BuildActionDataDir = "Assets/_Project/Data/BuildAction";
        private const string BuildActionCatalogPath = BuildActionDataDir + "/BuildActionCatalog.asset";
        private const string StoriesDataDir = "Assets/_Project/Data/Stories";
        private const string StoryCakePath = StoriesDataDir + "/Story_01_Pastel.asset";
        private const string StoryStorePath = StoriesDataDir + "/Story_02_Tienda.asset";

        private const string CharactersDataDir = "Assets/_Project/Data/Characters";
        private const string PerritoAssetPath = CharactersDataDir + "/Character_Perrito.asset";
        private const string NinoAssetPath = CharactersDataDir + "/Character_Nino.asset";
        private const string NinaAssetPath = CharactersDataDir + "/Character_Nina.asset";
        private const string SharedFaceSetPath = CharactersDataDir + "/FaceExpressionSet.asset";
        private const string CardsArtDir = "Assets/_Project/Art/UI/Cards/";

        [MenuItem("HablaConmigo/Sprint 4/Crear y Configurar Escenas")]
        public static void CreateAndConfigureScenes()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            Sprint1SceneSetup.EnsureFolder(Sprint1SceneSetup.ScenesDir);
            Sprint1SceneSetup.EnsureFolder(BuildActionDataDir);
            Sprint1SceneSetup.EnsureFolder(StoriesDataDir);

            SensoryPresetsSO sensory = Sprint1SceneSetup.GetOrCreateAsset<SensoryPresetsSO>(Sprint1SceneSetup.SensoryAssetPath);
            Sprint2ArtGenerator.EnsureStarSprites(out Sprite starFilled, out Sprite starEmpty);
            Sprite roundedCard = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/UI_RoundedCard.png");
            CharacterDefinitionSO[] characters = LoadCastDefinitions();
            FaceExpressionSetSO fallbackFaceSet = AssetDatabase.LoadAssetAtPath<FaceExpressionSetSO>(SharedFaceSetPath);

            BuildActionCatalogSO buildActionCatalog = CreateOrUpdateBuildActionCatalog();
            StoryDataSO storyCake = CreateOrUpdateCakeStory();
            StoryDataSO storyStore = CreateOrUpdateStoreStory();

            BuildBuildActionScene(starFilled, starEmpty, roundedCard, characters, fallbackFaceSet, buildActionCatalog, sensory);
            BuildStoriesScene(starFilled, starEmpty, roundedCard, characters, fallbackFaceSet, new[] { storyCake, storyStore }, sensory);

            HubModuleCatalogSO hubCatalog = UpdateHubModuleCatalog();
            UpdateKidHubNonDestructively(hubCatalog);
            UpdateBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorSceneManager.OpenScene(Sprint1SceneSetup.BootScenePath, OpenSceneMode.Single);
            RunSelfCheck();

            EditorUtility.DisplayDialog(
                "Habla Conmigo - Sprint 4",
                "Escenas 05_Activity_BuildAction y 06_Activity_Stories creadas, cuentos piloto y catálogo de fichas generados, Hub conectado (4 actividades activas) y Build Settings actualizado.\n\n" +
                "Presiona Play desde 00_Boot o prueba 02_KidHub.",
                "Listo");
        }

        [MenuItem("HablaConmigo/Sprint QA-2/Actualizar Catálogo Arma la Acción")]
        public static void UpdateBuildActionCatalogForQa2()
        {
            Sprint1SceneSetup.EnsureFolder(BuildActionDataDir);
            CreateOrUpdateBuildActionCatalog();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            RunQa2SelfCheck();

            EditorUtility.DisplayDialog(
                "Habla Conmigo - Sprint QA-2",
                "Catálogo BuildActionCatalog.asset actualizado con reglas semánticas, conectores dinámicos y concordancia de género.\n\n" +
                "Auto-verificación QA-2 completada sin errores.",
                "Listo");
        }

        [MenuItem("HablaConmigo/Sprint 4/Ejecutar Auto-Verificación")]
        public static void RunSelfCheck()
        {
            Sprint1SceneSetup.RunSelfCheck();
            RunQa2SelfCheck();

            // Responsive placement across 4:3, 16:9 and 20:9 for centered actor & 2-actor story stage.
            var testCamGo = new GameObject("S4SelfCheckCam");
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
                        testCam, safe, sz.w, sz.h, new Vector2(0.50f, 0.44f), 0f,
                        0.03f, 0.22f, 1.65f, 0.92f, out Vector3 centerPos, out float centerScale);
                    Vector3 centerVp = testCam.WorldToViewportPoint(centerPos);
                    Assert(centerVp.x > 0.35f && centerVp.x < 0.65f && centerScale > 0.2f,
                        $"Actor centrado fuera de rango en {sz.w}x{sz.h}: vp={centerVp}, scale={centerScale}");

                    CharacterPresenter.ComputeResponsiveStagePlacement(
                        testCam, safe, sz.w, sz.h, new Vector2(0.76f, 0.34f), 0f,
                        0.03f, 0.20f, 1.65f, 0.88f, out Vector3 rightPos, out float rightScale);
                    Vector3 rightVp = testCam.WorldToViewportPoint(rightPos);
                    Assert(rightVp.x > 0.60f && rightVp.x < 0.96f && rightScale > 0.2f,
                        $"Actor derecho fuera de rango en {sz.w}x{sz.h}: vp={rightVp}, scale={rightScale}");
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(testCamGo);
            }

            // Build Action scaling, sentence composition, funny combo detection, and zero filler words.
            Assert(BuildActionActivityController.GetSlotCountForLevel(StarLevel.OneStar) == 2, "Arma la Acción ★ debe usar 2 casillas.");
            Assert(BuildActionActivityController.GetSlotCountForLevel(StarLevel.TwoStars) == 3, "Arma la Acción ★★ debe usar 3 casillas.");
            Assert(BuildActionActivityController.GetSlotCountForLevel(StarLevel.ThreeStars) == 4, "Arma la Acción ★★★ debe usar 4 casillas.");
            Assert(BuildActionActivityController.GetTrayOptionCountForLevel(StarLevel.OneStar) == 3, "Arma la Acción ★ debe mostrar 3 opciones.");

            BuildActionCatalogSO baCatalog = AssetDatabase.LoadAssetAtPath<BuildActionCatalogSO>(BuildActionCatalogPath);
            Assert(baCatalog != null && baCatalog.entries != null && baCatalog.entries.Count > 0, "Falta BuildActionCatalog.asset.");
            Assert(baCatalog.GetByRole(BuildActionSlotRole.Who).Count == 3, "Deben existir los 3 personajes en Quién.");
            Assert(baCatalog.GetByRole(BuildActionSlotRole.Action).Count >= 5, "Faltan acciones en BuildActionCatalog.");
            Assert(baCatalog.GetByRole(BuildActionSlotRole.Object).Count >= 5, "Faltan objetos en BuildActionCatalog.");
            Assert(baCatalog.GetByRole(BuildActionSlotRole.PlaceOrEmotion).Count >= 4, "Faltan lugares/emociones en BuildActionCatalog.");

            for (int i = 0; i < baCatalog.entries.Count; i++)
            {
                BuildActionTileEntry e = baCatalog.entries[i];
                Assert(e != null && e.icon != null, $"Ficha '{e?.id}' sin sprite en BuildActionCatalog.");
                Assert(!ContainsFillerSound(e.displayWord) && !ContainsFillerSound(e.spokenPhrase),
                    $"Ficha '{e.id}' contiene muletilla prohibida.");
            }

            BuildActionTileEntry who = baCatalog.FindById("who_perrito");
            BuildActionTileEntry eat = baCatalog.FindById("act_comer");
            BuildActionTileEntry apple = baCatalog.FindById("obj_manzana");
            BuildActionTileEntry shoe = baCatalog.FindById("obj_zapato");
            BuildActionTileEntry happy = baCatalog.FindById("ext_feliz");
            string normalSentence = BuildActionActivityController.ComposeSentence(who, eat, apple, happy, out bool normalFunny);
            string funnySentence = BuildActionActivityController.ComposeSentence(who, eat, shoe, null, out bool isFunny);
            Assert(!normalFunny && !ContainsFillerSound(normalSentence), $"Frase normal inesperada: '{normalSentence}'");
            Assert(isFunny && !ContainsFillerSound(funnySentence), $"Combinación graciosa no detectada: '{funnySentence}'");

            // Magnetic DragOrTapTile helper check (Canvas overlay with generous margin).
            var canvasGo = new GameObject("S4MagCanvas", typeof(Canvas));
            var slotGo = new GameObject("S4MagSlot", typeof(RectTransform), typeof(ActionSlot));
            try
            {
                canvasGo.transform.localScale = Vector3.one;
                slotGo.transform.SetParent(canvasGo.transform, false);
                var rt = slotGo.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.zero;
                rt.anchoredPosition = new Vector2(500f, 500f);
                rt.sizeDelta = new Vector2(200f, 160f);
                // Measure actual world center because an un-laid-out EditMode Canvas has a default 100x100 rect centered at (0,0).
                Vector3 worldCenter = rt.TransformPoint(rt.rect.center);
                Vector2 center = new Vector2(worldCenter.x, worldCenter.y);
                var slot = slotGo.GetComponent<ActionSlot>();
                var list = new List<ActionSlot> { slot };
                Assert(DragOrTapTile.FindBestMagneticSlot(center, null, list, 72f) == slot,
                    "Encaje magnético debe detectar punto interior.");
                Assert(DragOrTapTile.FindBestMagneticSlot(center + new Vector2(150f, 0f), null, list, 72f) == slot,
                    "Encaje magnético debe detectar punto dentro del margen amplio.");
                Assert(DragOrTapTile.FindBestMagneticSlot(center + new Vector2(350f, 0f), null, list, 72f) == null,
                    "Encaje magnético no debe aceptar puntos lejanos.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(canvasGo);
            }

            // Stories validation (2 pilot stories, 5 steps each, 3 star levels valid, no filler sounds).
            ValidateStoryAsset(StoryCakePath);
            ValidateStoryAsset(StoryStorePath);
            Assert(StoriesActivityController.ValidateSequence("a", "b", "a", "b"), "Secuencia correcta falló.");
            Assert(!StoriesActivityController.ValidateSequence("b", "a", "a", "b"), "Secuencia invertida no debe validarse.");

            // CalmaTotal invariants preserved.
            CharacterMotionController.ComputeSensoryScales(new SensoryPreset { mode = SensoryMode.CalmaTotal, animationSpeed = 0.5f }, out float calmAmp, out float calmSpd);
            Assert(calmAmp > 0f && calmSpd > 0f, "CalmaTotal debe conservar gestos lentos y suaves.");

            // Silent logging round-trip in isolated temp directory.
            string tmpDir = Path.Combine(Path.GetTempPath(), "habla_conmigo_s4_" + Guid.NewGuid().ToString("N"));
            try
            {
                var storage = new LocalStorageService(tmpDir);
                var logger = new ActivitySessionLogger(storage);
                Assert(logger.RecordAttempt("p_s4", ActivityModuleId.ArmaLaAccion, WordCategory.Acciones, "who_perrito_act_comer", StarLevel.OneStar, true),
                    "Debe guardar frase de Arma la Acción.");
                Assert(logger.RecordAttempt("p_s4", ActivityModuleId.Cuentos, WordCategory.Emociones, "cake_step_1", StarLevel.TwoStars, true),
                    "Debe guardar paso de Cuentos.");
                logger.GetCategorySummary("p_s4", WordCategory.Acciones, out int okAcc, out _);
                logger.GetCategorySummary("p_s4", WordCategory.Emociones, out int okEmo, out _);
                Assert(okAcc == 1 && okEmo == 1, $"Resumen Sprint 4 inesperado: acc={okAcc}, emo={okEmo}");
            }
            finally
            {
                if (Directory.Exists(tmpDir)) Directory.Delete(tmpDir, true);
            }

            // HubModuleCatalog: all 4 core activities implemented, Phase-2 disabled.
            HubModuleCatalogSO hubCatalog = AssetDatabase.LoadAssetAtPath<HubModuleCatalogSO>(HubCatalogPath);
            Assert(hubCatalog != null, "Falta HubModuleCatalog.asset.");
            int implementedCore = 0;
            foreach (HubModuleDefinition mod in hubCatalog.GetEnabledModules())
            {
                Assert(mod.isImplemented, $"El módulo '{mod.title}' debe estar implementado.");
                if (mod.id == ActivityModuleId.Cuentos)
                {
                    Assert(mod.sceneName == SceneNames.ActivityStories, $"Cuentos apunta a '{mod.sceneName}' en vez de '{SceneNames.ActivityStories}'.");
                }
                implementedCore++;
            }
            Assert(implementedCore == 4, $"Se esperaban 4 actividades principales activas (actual: {implementedCore}).");

            // Build Settings contains 00..06
            string[] requiredScenes =
            {
                Sprint1SceneSetup.BootScenePath,
                Sprint1SceneSetup.ProfileSelectScenePath,
                KidHubScenePath,
                CardsScenePath,
                MagicBoxScenePath,
                BuildActionScenePath,
                StoriesScenePath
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

            // Sprint 2 cast prefabs intact.
            foreach (CharacterDefinitionSO def in LoadCastDefinitions())
            {
                Assert(def != null && def.modelPrefab != null, "Falta prefab placeholder del elenco Sprint 2.");
                if (def.useRealModel) Assert(def.realModelPrefab != null, $"{def.displayName} perdió realModelPrefab.");
            }

            Debug.Log("[HablaConmigo] Auto-verificación Sprint 4 OK.");
        }

        private static void RunQa2SelfCheck()
        {
            BuildActionCatalogSO baCatalog = AssetDatabase.LoadAssetAtPath<BuildActionCatalogSO>(BuildActionCatalogPath);
            Assert(baCatalog != null && baCatalog.entries != null && baCatalog.entries.Count > 0, "Falta BuildActionCatalog.asset.");

            // BUG-04: Level ★ never ends with a dangling connector.
            List<BuildActionTileEntry> whos = baCatalog.GetByRole(BuildActionSlotRole.Who);
            List<BuildActionTileEntry> actions = baCatalog.GetByRole(BuildActionSlotRole.Action);
            BuildActionTileEntry defaultWho = whos.Count > 0 ? whos[0] : null;
            for (int i = 0; i < actions.Count; i++)
            {
                BuildActionTileEntry act = actions[i];
                string level1 = BuildActionActivityController.ComposeSentence(defaultWho, act, null, null, out _);
                Assert(!level1.EndsWith(" con.") && !level1.EndsWith(" en.") && !level1.EndsWith(" a.") && !level1.EndsWith(" de."),
                    $"Conector suelto en nivel ★: '{level1}'");

                // BUG-05: Every verb has >=2 valid objects and >=2 positive/safe extras.
                List<BuildActionTileEntry> objs = BuildActionActivityController.FilterCompatibleEntries(baCatalog, BuildActionSlotRole.Object, act);
                Assert(objs.Count >= 2, $"Acción '{act.id}' tiene muy pocos objetos compatibles ({objs.Count}).");
                for (int j = 0; j < objs.Count; j++)
                {
                    Assert(!BuildActionActivityController.IsFunnyCombination(act, objs[j]),
                        $"Objeto incompatible filtrado para '{act.id}': '{objs[j].id}'");
                }

                List<BuildActionTileEntry> extras = BuildActionActivityController.FilterCompatibleEntries(baCatalog, BuildActionSlotRole.PlaceOrEmotion, act);
                Assert(extras.Count >= 2, $"Acción '{act.id}' tiene muy pocos extras compatibles ({extras.Count}).");
                for (int j = 0; j < extras.Count; j++)
                {
                    Assert(!BuildActionTileEntry.IsNegativeExtraId(extras[j].id),
                        $"Emoción negativa permitida en '{act.id}': '{extras[j].id}'");
                }
            }

            // Feminine agreement check.
            BuildActionTileEntry nina = baCatalog.FindById("who_nina");
            BuildActionTileEntry leer = baCatalog.FindById("act_leer");
            BuildActionTileEntry libro = baCatalog.FindById("obj_libro");
            BuildActionTileEntry tranquilo = baCatalog.FindById("ext_tranquilo");
            string femSentence = BuildActionActivityController.ComposeSentence(nina, leer, libro, tranquilo, out _);
            Assert(femSentence == "La niña lee un libro muy tranquila.",
                $"Concordancia femenina inesperada: '{femSentence}'");

            // Legacy asset fallback check (strips dangling " con" even before regenerating asset).
            var legacyVerb = new BuildActionTileEntry { id = "legacy", displayWord = "Salta", spokenPhrase = "salta con", objectConnector = "" };
            string legacyL1 = BuildActionActivityController.ComposeSentence(defaultWho, legacyVerb, null, null, out _);
            Assert(!legacyL1.EndsWith(" con."), $"Fallback legacy dejó conector colgante: '{legacyL1}'");

            Debug.Log("[HablaConmigo] Auto-verificación Sprint QA-2 OK.");
        }

        private static void ValidateStoryAsset(string path)
        {
            StoryDataSO story = AssetDatabase.LoadAssetAtPath<StoryDataSO>(path);
            Assert(story != null, $"Falta el cuento '{path}'.");
            Assert(story.steps != null && story.steps.Count >= 5, $"El cuento '{story.title}' debe tener al menos 5 pasos.");
            Assert(!ContainsFillerSound(story.title) && !ContainsFillerSound(story.subtitle),
                $"Título/subtítulo de '{story.storyId}' contiene muletilla prohibida.");

            for (int i = 0; i < story.steps.Count; i++)
            {
                StoryStepData step = story.steps[i];
                Assert(step != null && !string.IsNullOrWhiteSpace(step.narrationText), $"Paso {i} vacío en '{story.title}'.");
                Assert(!ContainsFillerSound(step.narrationText), $"Narración '{step.stepId}' contiene muletilla prohibida.");
                Assert(step.propSprite != null, $"Paso '{step.stepId}' sin propSprite fallback.");
                Assert(step.twoStarOptions != null && step.twoStarOptions.Count == 3, $"Paso '{step.stepId}' debe tener 3 opciones ★★.");
                int correctCount = 0;
                for (int j = 0; j < step.twoStarOptions.Count; j++)
                {
                    if (step.twoStarOptions[j] != null && step.twoStarOptions[j].isCorrect) correctCount++;
                    Assert(!ContainsFillerSound(step.twoStarOptions[j]?.displayWord) && !ContainsFillerSound(step.twoStarOptions[j]?.gentleFeedback),
                        $"Opción ★★ de '{step.stepId}' contiene muletilla prohibida.");
                }
                Assert(correctCount == 1, $"Paso '{step.stepId}' debe tener exactamente 1 opción correcta ★★.");
                Assert(!string.IsNullOrWhiteSpace(step.GetPositiveFeedback(string.Empty)),
                    $"Paso '{step.stepId}' debe tener retroalimentación positiva contextual parametrizada.");
                Assert(step.threeStarOptions != null && step.threeStarOptions.Count >= 3, $"Paso '{step.stepId}' debe tener al menos 3 opciones ★★★.");
                Assert(!string.IsNullOrEmpty(step.expectedFirstId) && !string.IsNullOrEmpty(step.expectedSecondId),
                    $"Paso '{step.stepId}' sin secuencia esperada ★★★.");
            }
        }

        private static BuildActionCatalogSO CreateOrUpdateBuildActionCatalog()
        {
            var catalog = Sprint1SceneSetup.GetOrCreateAsset<BuildActionCatalogSO>(BuildActionCatalogPath);
            catalog.entries = new List<BuildActionTileEntry>
            {
                // Who (3 cast members)
                Tile("who_perrito", "Perrito", "El perrito", BuildActionSlotRole.Who, "Card_ani_perro.png", Sprint1SceneSetup.RewardAmber, characterId: "perrito"),
                Tile("who_nino", "Niño", "El niño", BuildActionSlotRole.Who, "Card_fam_hermano.png", Sprint1SceneSetup.CalmBlue, characterId: "nino"),
                Tile("who_nina", "Niña", "La niña", BuildActionSlotRole.Who, "Card_fam_hermana.png", Sprint1SceneSetup.SoftCoral, characterId: "nina", isFeminine: true),

                // Actions (base verb without dangling connectors; connector inserted only when an object slot is filled)
                Tile("act_comer", "Come", "come", BuildActionSlotRole.Action, "Card_acc_comer.png", Sprint1SceneSetup.CalmBlue,
                    anim: CharacterAction.Talk, face: FaceExpression.Feliz,
                    sensible: new[] { "obj_manzana", "obj_pastel", "obj_pan", "obj_galleta" },
                    connector: "",
                    compatibleExtras: new[] { "ext_feliz", "ext_tranquilo", "ext_mesa", "ext_silla" }),
                Tile("act_beber", "Bebe", "bebe", BuildActionSlotRole.Action, "Card_acc_beber.png", Sprint1SceneSetup.CalmBlue,
                    anim: CharacterAction.Talk, face: FaceExpression.Feliz,
                    sensible: new[] { "obj_agua", "obj_leche", "obj_jugo" },
                    connector: "",
                    compatibleExtras: new[] { "ext_feliz", "ext_tranquilo", "ext_mesa", "ext_silla" }),
                Tile("act_jugar", "Juega", "juega", BuildActionSlotRole.Action, "Card_acc_jugar.png", Sprint1SceneSetup.CalmBlue,
                    anim: CharacterAction.Celebrate, face: FaceExpression.Feliz,
                    sensible: new[] { "obj_pelota", "obj_juguete", "obj_auto" },
                    connector: "con",
                    compatibleExtras: new[] { "ext_feliz", "ext_emocionado", "ext_tranquilo", "ext_orgulloso" }),
                Tile("act_leer", "Lee", "lee", BuildActionSlotRole.Action, "Card_acc_leer.png", Sprint1SceneSetup.CalmBlue,
                    anim: CharacterAction.Talk, face: FaceExpression.Pensando,
                    sensible: new[] { "obj_libro", "obj_cuento" },
                    connector: "",
                    compatibleExtras: new[] { "ext_feliz", "ext_tranquilo", "ext_mesa", "ext_silla", "ext_cama" }),
                Tile("act_caminar", "Camina", "camina", BuildActionSlotRole.Action, "Card_acc_caminar.png", Sprint1SceneSetup.CalmBlue,
                    anim: CharacterAction.Walk, face: FaceExpression.Neutral,
                    sensible: new[] { "obj_zapato", "obj_mochila" },
                    connector: "con",
                    compatibleExtras: new[] { "ext_feliz", "ext_tranquilo", "ext_emocionado", "ext_orgulloso" }),
                Tile("act_saltar", "Salta", "salta", BuildActionSlotRole.Action, "Card_acc_saltar.png", Sprint1SceneSetup.CalmBlue,
                    anim: CharacterAction.Celebrate, face: FaceExpression.Sorpresa,
                    sensible: new[] { "obj_pelota", "obj_zapato" },
                    connector: "con",
                    compatibleExtras: new[] { "ext_feliz", "ext_emocionado", "ext_orgulloso" }),
                Tile("act_ayudar", "Ayuda", "ayuda", BuildActionSlotRole.Action, "Card_acc_ayudar.png", Sprint1SceneSetup.CalmBlue,
                    anim: CharacterAction.Encourage, face: FaceExpression.Animo,
                    sensible: new[] { "obj_mochila", "obj_plato", "obj_juguete", "obj_libro" },
                    connector: "con",
                    compatibleExtras: new[] { "ext_feliz", "ext_tranquilo", "ext_orgulloso", "ext_mesa" }),
                Tile("act_lavar", "Lava", "lava", BuildActionSlotRole.Action, "Card_acc_lavar.png", Sprint1SceneSetup.CalmBlue,
                    anim: CharacterAction.Encourage, face: FaceExpression.Feliz,
                    sensible: new[] { "obj_plato", "obj_vaso", "obj_manzana" },
                    connector: "",
                    compatibleExtras: new[] { "ext_feliz", "ext_tranquilo", "ext_orgulloso" }),

                // Objects (natural Spanish articles)
                Tile("obj_manzana", "Manzana", "una manzana", BuildActionSlotRole.Object, "Card_com_manzana.png", Sprint1SceneSetup.SuccessGreen),
                Tile("obj_pastel", "Pastel", "un pastel", BuildActionSlotRole.Object, "Card_com_pastel.png", Sprint1SceneSetup.SuccessGreen),
                Tile("obj_pan", "Pan", "un pan", BuildActionSlotRole.Object, "Card_com_pan.png", Sprint1SceneSetup.SuccessGreen),
                Tile("obj_galleta", "Galleta", "una galleta", BuildActionSlotRole.Object, "Card_com_galleta.png", Sprint1SceneSetup.SuccessGreen),
                Tile("obj_agua", "Agua", "agua", BuildActionSlotRole.Object, "Card_obj_agua.png", Sprint1SceneSetup.SuccessGreen),
                Tile("obj_leche", "Leche", "leche", BuildActionSlotRole.Object, "Card_com_leche.png", Sprint1SceneSetup.SuccessGreen),
                Tile("obj_jugo", "Jugo", "jugo", BuildActionSlotRole.Object, "Card_com_jugo.png", Sprint1SceneSetup.SuccessGreen),
                Tile("obj_pelota", "Pelota", "la pelota", BuildActionSlotRole.Object, "Card_obj_pelota.png", Sprint1SceneSetup.SuccessGreen),
                Tile("obj_juguete", "Juguete", "el juguete", BuildActionSlotRole.Object, "Card_obj_juguete.png", Sprint1SceneSetup.SuccessGreen),
                Tile("obj_auto", "Carrito", "el carrito", BuildActionSlotRole.Object, "Card_obj_auto.png", Sprint1SceneSetup.SuccessGreen),
                Tile("obj_libro", "Libro", "un libro", BuildActionSlotRole.Object, "Card_obj_libro.png", Sprint1SceneSetup.SuccessGreen),
                Tile("obj_cuento", "Cuento", "un cuento", BuildActionSlotRole.Object, "Card_obj_libro.png", Sprint1SceneSetup.SuccessGreen),
                Tile("obj_zapato", "Zapatos", "sus zapatos", BuildActionSlotRole.Object, "Card_obj_zapato.png", Sprint1SceneSetup.SuccessGreen),
                Tile("obj_mochila", "Mochila", "su mochila", BuildActionSlotRole.Object, "Card_obj_mochila.png", Sprint1SceneSetup.SuccessGreen),
                Tile("obj_plato", "Plato", "el plato", BuildActionSlotRole.Object, "Card_obj_plato.png", Sprint1SceneSetup.SuccessGreen),
                Tile("obj_vaso", "Vaso", "el vaso", BuildActionSlotRole.Object, "Card_obj_vaso.png", Sprint1SceneSetup.SuccessGreen),

                // Place / Emotion (4th slot for ★★★ — positive and safe tone only)
                Tile("ext_feliz", "Feliz", "muy feliz", BuildActionSlotRole.PlaceOrEmotion, "Card_emo_feliz.png", Sprint1SceneSetup.SoftCoral,
                    anim: CharacterAction.Celebrate, face: FaceExpression.Feliz, isEmotion: true),
                Tile("ext_tranquilo", "Tranquilo", "muy tranquilo", BuildActionSlotRole.PlaceOrEmotion, "Card_emo_tranquilo.png", Sprint1SceneSetup.SoftCoral,
                    anim: CharacterAction.Idle, face: FaceExpression.Neutral, isEmotion: true, femininePhrase: "muy tranquila"),
                Tile("ext_emocionado", "Emocionado", "muy emocionado", BuildActionSlotRole.PlaceOrEmotion, "Card_emo_emocionado.png", Sprint1SceneSetup.SoftCoral,
                    anim: CharacterAction.Celebrate, face: FaceExpression.Feliz, isEmotion: true, femininePhrase: "muy emocionada"),
                Tile("ext_orgulloso", "Orgulloso", "muy orgulloso", BuildActionSlotRole.PlaceOrEmotion, "Card_emo_orgulloso.png", Sprint1SceneSetup.SoftCoral,
                    anim: CharacterAction.Encourage, face: FaceExpression.Feliz, isEmotion: true, femininePhrase: "muy orgullosa"),
                Tile("ext_mesa", "En la mesa", "en la mesa", BuildActionSlotRole.PlaceOrEmotion, "Card_obj_mesa.png", Sprint1SceneSetup.SoftCoral,
                    anim: CharacterAction.Idle, face: FaceExpression.Feliz),
                Tile("ext_silla", "En la silla", "en la silla", BuildActionSlotRole.PlaceOrEmotion, "Card_obj_silla.png", Sprint1SceneSetup.SoftCoral,
                    anim: CharacterAction.Idle, face: FaceExpression.Feliz),
                Tile("ext_cama", "En la cama", "en la cama", BuildActionSlotRole.PlaceOrEmotion, "Card_obj_cama.png", Sprint1SceneSetup.SoftCoral,
                    anim: CharacterAction.Idle, face: FaceExpression.Neutral)
            };

            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        private static StoryDataSO CreateOrUpdateCakeStory()
        {
            var story = Sprint1SceneSetup.GetOrCreateAsset<StoryDataSO>(StoryCakePath);
            story.storyId = "story_01_pastel";
            story.title = "¡Oh no, se cayó el pastel!";
            story.subtitle = "Emociones, pedir ayuda y resolver juntos";
            story.coverSprite = LoadCardSprite("Card_com_pastel.png");
            story.themeColor = Sprint1SceneSetup.SoftCoral;
            story.backdropTheme = StoryBackdropTheme.KitchenDining;
            story.skyTint = Sprint1SceneSetup.Hex("#F9EFE0");
            story.midTint = Sprint1SceneSetup.Hex("#EEDBC3");
            story.groundTint = Sprint1SceneSetup.Hex("#DAC0A3");

            story.steps = new List<StoryStepData>
            {
                new StoryStepData
                {
                    stepId = "cake_01",
                    stepTitle = "El pastel listo",
                    logCategory = WordCategory.Emociones,
                    narrationText = "Hoy es una tarde especial. La niña y Perrito llevan un pastel rico hacia la mesa.",
                    primaryCharacterId = "nina", primaryAction = CharacterAction.Walk, primaryExpression = FaceExpression.Feliz,
                    secondaryCharacterId = "perrito", secondaryAction = CharacterAction.Walk, secondaryExpression = FaceExpression.Feliz,
                    propId = "pastel", propLabel = "Pastel", propSprite = LoadCardSprite("Card_com_pastel.png"),
                    oneStarTarget = StoryHotspotTarget.Prop, oneStarPrompt = "Toca el pastel", oneStarIcon = LoadCardSprite("Card_com_pastel.png"),
                    twoStarPrompt = "¿Qué llevan a la mesa?",
                    twoStarOptions = new List<StoryChoiceOption>
                    {
                        Opt("pastel", "Pastel", "Card_com_pastel.png", true, "¡Sí! Llevan un pastel muy rico."),
                        Opt("zapato", "Zapato", "Card_obj_zapato.png", false, "El zapato no va en la mesa. Intentemos otra vez."),
                        Opt("llave", "Llave", "Card_obj_llave.png", false, "La llave abre la puerta. ¿Qué se come?")
                    },
                    threeStarPrompt = "Ordena el inicio", firstSlotLabel = "1º", secondSlotLabel = "2º",
                    expectedFirstId = "pastel", expectedSecondId = "mesa",
                    threeStarOptions = new List<StoryChoiceOption>
                    {
                        Opt("pastel", "Pastel", "Card_com_pastel.png", true, ""),
                        Opt("mesa", "Mesa", "Card_obj_mesa.png", true, ""),
                        Opt("cama", "Cama", "Card_obj_cama.png", false, "")
                    }
                },
                new StoryStepData
                {
                    stepId = "cake_02",
                    stepTitle = "¡Ups, se cayó!",
                    logCategory = WordCategory.Emociones,
                    narrationText = "Oh no. Al dar un paso, el pastel se resbaló y cayó al suelo.",
                    primaryCharacterId = "nina", primaryAction = CharacterAction.Surprised, primaryExpression = FaceExpression.Sorpresa,
                    secondaryCharacterId = "perrito", secondaryAction = CharacterAction.Surprised, secondaryExpression = FaceExpression.Sorpresa,
                    propId = "plato", propLabel = "Plato", propSprite = LoadCardSprite("Card_obj_plato.png"),
                    oneStarTarget = StoryHotspotTarget.PrimaryCharacter, oneStarPrompt = "Toca a la niña", oneStarIcon = LoadCardSprite("Card_fam_hermana.png"),
                    twoStarPrompt = "¿Cómo se siente la niña?",
                    twoStarOptions = new List<StoryChoiceOption>
                    {
                        Opt("sorprendido", "Sorprendida", "Card_emo_sorprendido.png", true, "Sí, se sorprendió mucho cuando cayó."),
                        Opt("dormir", "Con sueño", "Card_acc_dormir.png", false, "No tiene sueño ahora. Mira su cara."),
                        Opt("feliz", "Muy feliz", "Card_emo_feliz.png", false, "Cuando algo se cae, casi siempre nos sorprendemos.")
                    },
                    threeStarPrompt = "¿Qué pasó primero y después?", firstSlotLabel = "1º", secondSlotLabel = "2º",
                    expectedFirstId = "caminar", expectedSecondId = "sorprendido",
                    threeStarOptions = new List<StoryChoiceOption>
                    {
                        Opt("caminar", "Caminar", "Card_acc_caminar.png", true, ""),
                        Opt("sorprendido", "Sorpresa", "Card_emo_sorprendido.png", true, ""),
                        Opt("cantar", "Cantar", "Card_acc_cantar.png", false, "")
                    }
                },
                new StoryStepData
                {
                    stepId = "cake_03",
                    stepTitle = "Respirar con calma",
                    logCategory = WordCategory.Emociones,
                    narrationText = "La niña se siente triste. Perrito se acerca despacio y respira tranquilo con ella.",
                    primaryCharacterId = "nina", primaryAction = CharacterAction.Sad, primaryExpression = FaceExpression.Pensando,
                    secondaryCharacterId = "perrito", secondaryAction = CharacterAction.Encourage, secondaryExpression = FaceExpression.Animo,
                    propId = "triste", propLabel = "Triste", propSprite = LoadCardSprite("Card_emo_triste.png"),
                    oneStarTarget = StoryHotspotTarget.SecondaryCharacter, oneStarPrompt = "Toca a Perrito", oneStarIcon = LoadCardSprite("Card_ani_perro.png"),
                    twoStarPrompt = "¿Qué ayuda cuando estamos tristes?",
                    twoStarOptions = new List<StoryChoiceOption>
                    {
                        Opt("tranquilo", "Respirar tranquilo", "Card_emo_tranquilo.png", true, "Muy bien. Respirar tranquilo ayuda mucho."),
                        Opt("enojado", "Enojarse", "Card_emo_enojado.png", false, "Probemos algo que nos dé calma."),
                        Opt("correr", "Correr rápido", "Card_acc_correr.png", false, "Mejor algo suave para sentirnos mejor.")
                    },
                    threeStarPrompt = "Completa la calma", firstSlotLabel = "1º", secondSlotLabel = "2º",
                    expectedFirstId = "triste", expectedSecondId = "tranquilo",
                    threeStarOptions = new List<StoryChoiceOption>
                    {
                        Opt("triste", "Triste", "Card_emo_triste.png", true, ""),
                        Opt("tranquilo", "Tranquilo", "Card_emo_tranquilo.png", true, ""),
                        Opt("enojado", "Enojado", "Card_emo_enojado.png", false, "")
                    }
                },
                new StoryStepData
                {
                    stepId = "cake_04",
                    stepTitle = "Pedir ayuda",
                    logCategory = WordCategory.Acciones,
                    narrationText = "Podemos pedir ayuda a mamá y limpiar juntos con calma.",
                    primaryCharacterId = "nina", primaryAction = CharacterAction.Talk, primaryExpression = FaceExpression.Animo,
                    secondaryCharacterId = "perrito", secondaryAction = CharacterAction.Encourage, secondaryExpression = FaceExpression.Feliz,
                    propId = "mama", propLabel = "Ayuda", propSprite = LoadCardSprite("Card_fam_mama.png"),
                    oneStarTarget = StoryHotspotTarget.Prop, oneStarPrompt = "Toca a mamá", oneStarIcon = LoadCardSprite("Card_fam_mama.png"),
                    twoStarPrompt = "¿Qué pueden hacer ahora?",
                    twoStarOptions = new List<StoryChoiceOption>
                    {
                        Opt("ayudar", "Pedir ayuda", "Card_acc_ayudar.png", true, "¡Excelente! Pedir ayuda nos hace sentir acompañados."),
                        Opt("dormir", "Ir a dormir", "Card_acc_dormir.png", false, "Todavía falta resolver lo del pastel."),
                        Opt("zapato", "Esconderse", "Card_obj_zapato.png", false, "No hace falta esconderse. Podemos pedir ayuda.")
                    },
                    threeStarPrompt = "Arma el paso de equipo", firstSlotLabel = "1º", secondSlotLabel = "2º",
                    expectedFirstId = "pedir", expectedSecondId = "lavar",
                    threeStarOptions = new List<StoryChoiceOption>
                    {
                        Opt("pedir", "Pedir ayuda", "Card_acc_pedir.png", true, ""),
                        Opt("lavar", "Limpiar", "Card_acc_lavar.png", true, ""),
                        Opt("saltar", "Saltar", "Card_acc_saltar.png", false, "")
                    }
                },
                new StoryStepData
                {
                    stepId = "cake_05",
                    stepTitle = "Una rica solución",
                    logCategory = WordCategory.Emociones,
                    narrationText = "Juntos preparan fruta fresca con galletas. Ahora todos están contentos y tranquilos.",
                    primaryCharacterId = "nina", primaryAction = CharacterAction.Celebrate, primaryExpression = FaceExpression.Feliz,
                    secondaryCharacterId = "perrito", secondaryAction = CharacterAction.Celebrate, secondaryExpression = FaceExpression.Feliz,
                    propId = "fresa", propLabel = "Fruta", propSprite = LoadCardSprite("Card_com_fresa.png"),
                    oneStarTarget = StoryHotspotTarget.Prop, oneStarPrompt = "Toca la fresa", oneStarIcon = LoadCardSprite("Card_com_fresa.png"),
                    twoStarPrompt = "¿Cómo se sienten ahora?",
                    twoStarOptions = new List<StoryChoiceOption>
                    {
                        Opt("feliz", "Felices", "Card_emo_feliz.png", true, "¡Sí! Encontraron una solución juntos."),
                        Opt("asustado", "Asustados", "Card_emo_asustado.png", false, "Ahora ya está todo tranquilo."),
                        Opt("triste", "Tristes", "Card_emo_triste.png", false, "Mira sus sonrisas. Ya están mejor.")
                    },
                    threeStarPrompt = "Cierra la historia", firstSlotLabel = "1º", secondSlotLabel = "2º",
                    expectedFirstId = "compartir", expectedSecondId = "feliz",
                    threeStarOptions = new List<StoryChoiceOption>
                    {
                        Opt("compartir", "Galletas", "Card_com_galleta.png", true, ""),
                        Opt("feliz", "Feliz", "Card_emo_feliz.png", true, ""),
                        Opt("enojado", "Enojado", "Card_emo_enojado.png", false, "")
                    }
                }
            };

            EditorUtility.SetDirty(story);
            return story;
        }

        private static StoryDataSO CreateOrUpdateStoreStory()
        {
            var story = Sprint1SceneSetup.GetOrCreateAsset<StoryDataSO>(StoryStorePath);
            story.storyId = "story_02_tienda";
            story.title = "Vamos a la tienda";
            story.subtitle = "Compras cotidianas, cortesía y conteo simple";
            story.coverSprite = LoadCardSprite("Card_obj_mochila.png");
            story.themeColor = Sprint1SceneSetup.CalmBlue;
            story.backdropTheme = StoryBackdropTheme.NeighborhoodStore;
            story.skyTint = Sprint1SceneSetup.Hex("#CFE9F7");
            story.midTint = Sprint1SceneSetup.Hex("#D4EAD7");
            story.groundTint = Sprint1SceneSetup.Hex("#E3D9C4");

            story.steps = new List<StoryStepData>
            {
                new StoryStepData
                {
                    stepId = "store_01",
                    stepTitle = "Salimos de casa",
                    logCategory = WordCategory.Objetos,
                    narrationText = "El niño y Perrito salen de paseo a la tienda con su bolsa de mandado.",
                    primaryCharacterId = "nino", primaryAction = CharacterAction.Walk, primaryExpression = FaceExpression.Feliz,
                    secondaryCharacterId = "perrito", secondaryAction = CharacterAction.Walk, secondaryExpression = FaceExpression.Feliz,
                    propId = "mochila", propLabel = "Bolsa", propSprite = LoadCardSprite("Card_obj_mochila.png"),
                    oneStarTarget = StoryHotspotTarget.Prop, oneStarPrompt = "Toca la bolsa", oneStarIcon = LoadCardSprite("Card_obj_mochila.png"),
                    twoStarPrompt = "¿Qué llevan para guardar compras?",
                    twoStarOptions = new List<StoryChoiceOption>
                    {
                        Opt("bolsa", "Bolsa", "Card_obj_mochila.png", true, "¡Muy bien! En la bolsa guardan el mandado."),
                        Opt("cama", "Cama", "Card_obj_cama.png", false, "La cama se queda en casa."),
                        Opt("pelota", "Pelota", "Card_obj_pelota.png", false, "La pelota es para jugar en el parque.")
                    },
                    threeStarPrompt = "Antes de salir", firstSlotLabel = "1º", secondSlotLabel = "2º",
                    expectedFirstId = "zapato", expectedSecondId = "bolsa",
                    threeStarOptions = new List<StoryChoiceOption>
                    {
                        Opt("zapato", "Zapatos", "Card_obj_zapato.png", true, ""),
                        Opt("bolsa", "Bolsa", "Card_obj_mochila.png", true, ""),
                        Opt("sopa", "Sopa", "Card_com_sopa.png", false, "")
                    }
                },
                new StoryStepData
                {
                    stepId = "store_02",
                    stepTitle = "Elegir manzanas",
                    logCategory = WordCategory.Comida,
                    narrationText = "En la tienda ven manzanas rojas y leche fresca. Hoy necesitan comprar manzanas.",
                    primaryCharacterId = "nino", primaryAction = CharacterAction.Talk, primaryExpression = FaceExpression.Feliz,
                    secondaryCharacterId = "perrito", secondaryAction = CharacterAction.Idle, secondaryExpression = FaceExpression.Neutral,
                    propId = "manzana", propLabel = "Manzana", propSprite = LoadCardSprite("Card_com_manzana.png"),
                    oneStarTarget = StoryHotspotTarget.Prop, oneStarPrompt = "Toca la manzana", oneStarIcon = LoadCardSprite("Card_com_manzana.png"),
                    twoStarPrompt = "¿Qué fruta necesitan hoy?",
                    twoStarOptions = new List<StoryChoiceOption>
                    {
                        Opt("manzana", "Manzana", "Card_com_manzana.png", true, "¡Sí! Llevan unas manzanas ricas."),
                        Opt("jabon", "Jabón", "Card_obj_jabon.png", false, "El jabón sirve para lavar las manos."),
                        Opt("libro", "Libro", "Card_obj_libro.png", false, "El libro es para leer historias.")
                    },
                    threeStarPrompt = "Arma el pedido corto", firstSlotLabel = "1º", secondSlotLabel = "2º",
                    expectedFirstId = "pedir", expectedSecondId = "manzana",
                    threeStarOptions = new List<StoryChoiceOption>
                    {
                        Opt("pedir", "Por favor", "Card_acc_pedir.png", true, ""),
                        Opt("manzana", "Manzana", "Card_com_manzana.png", true, ""),
                        Opt("dormir", "Dormir", "Card_acc_dormir.png", false, "")
                    }
                },
                new StoryStepData
                {
                    stepId = "store_03",
                    stepTitle = "Se cayó la bolsa",
                    logCategory = WordCategory.Emociones,
                    narrationText = "Oh no. Al caminar, la bolsa se abrió y se cayó un pan al suelo.",
                    primaryCharacterId = "nino", primaryAction = CharacterAction.Surprised, primaryExpression = FaceExpression.Sorpresa,
                    secondaryCharacterId = "perrito", secondaryAction = CharacterAction.Encourage, secondaryExpression = FaceExpression.Animo,
                    propId = "pan", propLabel = "Pan", propSprite = LoadCardSprite("Card_com_pan.png"),
                    oneStarTarget = StoryHotspotTarget.Prop, oneStarPrompt = "Toca el pan", oneStarIcon = LoadCardSprite("Card_com_pan.png"),
                    twoStarPrompt = "¿Qué hacemos si algo se cae?",
                    twoStarOptions = new List<StoryChoiceOption>
                    {
                        Opt("ayudar", "Recoger con calma", "Card_acc_ayudar.png", true, "Muy bien. Lo recogemos con calma y seguimos."),
                        Opt("enojado", "Gritar fuerte", "Card_emo_enojado.png", false, "Respirar y ayudar es más amable."),
                        Opt("correr", "Salir corriendo", "Card_acc_correr.png", false, "Mejor nos quedamos y ayudamos juntos.")
                    },
                    threeStarPrompt = "¿Cómo lo resolvemos?", firstSlotLabel = "1º", secondSlotLabel = "2º",
                    expectedFirstId = "ayudar", expectedSecondId = "tranquilo",
                    threeStarOptions = new List<StoryChoiceOption>
                    {
                        Opt("ayudar", "Ayudar", "Card_acc_ayudar.png", true, ""),
                        Opt("tranquilo", "Tranquilo", "Card_emo_tranquilo.png", true, ""),
                        Opt("enojado", "Enojado", "Card_emo_enojado.png", false, "")
                    }
                },
                new StoryStepData
                {
                    stepId = "store_04",
                    stepTitle = "Pagar con cortesía",
                    logCategory = WordCategory.Acciones,
                    narrationText = "En el mostrador, el niño cuenta con calma: una manzana y un pan. Dice gracias.",
                    primaryCharacterId = "nino", primaryAction = CharacterAction.Talk, primaryExpression = FaceExpression.Animo,
                    secondaryCharacterId = "perrito", secondaryAction = CharacterAction.Idle, secondaryExpression = FaceExpression.Feliz,
                    propId = "leche", propLabel = "Leche", propSprite = LoadCardSprite("Card_com_leche.png"),
                    oneStarTarget = StoryHotspotTarget.PrimaryCharacter, oneStarPrompt = "Toca al niño", oneStarIcon = LoadCardSprite("Card_fam_hermano.png"),
                    twoStarPrompt = "¿Qué palabra amable decimos al pagar?",
                    twoStarOptions = new List<StoryChoiceOption>
                    {
                        Opt("gracias", "Gracias", "Card_acc_dar.png", true, "¡Exacto! Decimos gracias con una sonrisa."),
                        Opt("cerrar", "Nada", "Card_acc_cerrar.png", false, "Decir gracias alegra a los demás."),
                        Opt("enojado", "No quiero", "Card_emo_enojado.png", false, "Cuando nos atienden bien, decimos gracias.")
                    },
                    threeStarPrompt = "Cuenta: 1 manzana y 1 pan", firstSlotLabel = "1º", secondSlotLabel = "2º",
                    expectedFirstId = "manzana", expectedSecondId = "pan",
                    threeStarOptions = new List<StoryChoiceOption>
                    {
                        Opt("manzana", "1 Manzana", "Card_com_manzana.png", true, ""),
                        Opt("pan", "1 Pan", "Card_com_pan.png", true, ""),
                        Opt("zapato", "Zapato", "Card_obj_zapato.png", false, "")
                    }
                },
                new StoryStepData
                {
                    stepId = "store_05",
                    stepTitle = "Regreso contentos",
                    logCategory = WordCategory.Emociones,
                    narrationText = "Con las compras listas, regresan a casa muy orgullosos por haberlo logrado juntos.",
                    primaryCharacterId = "nino", primaryAction = CharacterAction.Celebrate, primaryExpression = FaceExpression.Feliz,
                    secondaryCharacterId = "perrito", secondaryAction = CharacterAction.Celebrate, secondaryExpression = FaceExpression.Feliz,
                    propId = "orgulloso", propLabel = "Casa", propSprite = LoadCardSprite("Card_emo_orgulloso.png"),
                    oneStarTarget = StoryHotspotTarget.SecondaryCharacter, oneStarPrompt = "Toca a Perrito", oneStarIcon = LoadCardSprite("Card_ani_perro.png"),
                    twoStarPrompt = "¿Cómo se sienten al volver a casa?",
                    twoStarOptions = new List<StoryChoiceOption>
                    {
                        Opt("orgulloso", "Orgullosos", "Card_emo_orgulloso.png", true, "¡Sí! Lo hicieron muy bien juntos."),
                        Opt("asustado", "Asustados", "Card_emo_asustado.png", false, "Volver a casa es tranquilo y bonito."),
                        Opt("triste", "Tristes", "Card_emo_triste.png", false, "Mira qué contentos están.")
                    },
                    threeStarPrompt = "Despedida del cuento", firstSlotLabel = "1º", secondSlotLabel = "2º",
                    expectedFirstId = "dar", expectedSecondId = "feliz",
                    threeStarOptions = new List<StoryChoiceOption>
                    {
                        Opt("dar", "Gracias", "Card_acc_dar.png", true, ""),
                        Opt("feliz", "Feliz", "Card_emo_feliz.png", true, ""),
                        Opt("enojado", "Enojado", "Card_emo_enojado.png", false, "")
                    }
                }
            };

            EditorUtility.SetDirty(story);
            return story;
        }

        private static void BuildBuildActionScene(
            Sprite starFilled,
            Sprite starEmpty,
            Sprite roundedCard,
            CharacterDefinitionSO[] characters,
            FaceExpressionSetSO fallbackFaceSet,
            BuildActionCatalogSO catalog,
            SensoryPresetsSO sensory)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupWarmCameraAndLight(new Vector3(0f, 1.35f, -11.5f), 3f, Sprint1SceneSetup.SkyPastel);
            Sprint1SceneSetup.CreateEventSystem();

            AmbientSceneryController scenery = BuildStage25D(
                Sprint1SceneSetup.SkyPastel,
                Sprint1SceneSetup.Hex("#DCE8C8"),
                Sprint1SceneSetup.Hex("#E7DEC8"),
                out _, out _, out _);

            CharacterDefinitionSO initialChar = characters.Length > 0 ? characters[0] : null;
            CharacterPresenter presenter = BuildStageActor(
                "TheaterActor",
                new Vector3(0f, -0.35f, 0f),
                0.92f,
                new Vector3(0f, 0f, 0f),
                initialChar,
                fallbackFaceSet,
                new Vector2(0.50f, 0.44f),
                0.03f,
                0.22f,
                0.92f);

            ParticleSystem particles = CreateCelebrationParticles("StageParticles", new Vector3(0f, 1.6f, 0f));

            var canvas = Sprint1SceneSetup.CreateCanvas("BuildActionCanvas");

            // Top bar
            var topBar = CreateTopBar(canvas.transform, "< Hub", "Arma la Acción", starFilled, starEmpty, roundedCard,
                out CooldownButton backBtn, out StarIndicatorView starInd, out TextMeshProUGUI levelLbl,
                BuildActionActivityController.PhrasesPerRound, out _, out UnityEngine.Object[] progressImgs);

            // Speech bubble in upper-right theater area
            var bubble = Sprint1SceneSetup.CreatePanel("SpeechBubble", canvas.transform, new Color(0.984f, 0.976f, 0.957f, 0.95f), roundedCard);
            var bRt = bubble.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.62f, 0.67f);
            bRt.anchorMax = new Vector2(0.96f, 0.86f);
            bRt.offsetMin = Vector2.zero;
            bRt.offsetMax = Vector2.zero;
            var speechText = Sprint1SceneSetup.CreateTmpText("SpeechBubbleText", bubble.transform, "Elige o arrastra una ficha para armar tu frase.", 26f, FontStyles.Bold, Sprint1SceneSetup.TextMain, TextAlignmentOptions.Center);
            var stRt = speechText.rectTransform;
            stRt.anchorMin = Vector2.zero;
            stRt.anchorMax = Vector2.one;
            stRt.offsetMin = new Vector2(20f, 14f);
            stRt.offsetMax = new Vector2(-20f, -14f);
            speechText.enableAutoSizing = true;
            speechText.fontSizeMin = 18f;
            speechText.fontSizeMax = 28f;

            // Optional floating prop / extra badges flanking the theater character
            var propBadge = Sprint1SceneSetup.CreatePanel("StagePropBadge", canvas.transform, new Color(0.984f, 0.976f, 0.957f, 0.94f), roundedCard);
            SetRect(propBadge.GetComponent<RectTransform>(), new Vector2(0.28f, 0.62f), new Vector2(0.28f, 0.62f), Vector2.zero, new Vector2(140f, 140f));
            var propBadgeImg = CreateCenteredImage("PropBadgeImage", propBadge.transform, new Vector2(0.12f, 0.12f), new Vector2(0.88f, 0.88f));
            propBadge.SetActive(false);

            var extraBadge = Sprint1SceneSetup.CreatePanel("StageExtraBadge", canvas.transform, new Color(0.984f, 0.976f, 0.957f, 0.94f), roundedCard);
            SetRect(extraBadge.GetComponent<RectTransform>(), new Vector2(0.14f, 0.62f), new Vector2(0.14f, 0.62f), Vector2.zero, new Vector2(124f, 124f));
            var extraBadgeImg = CreateCenteredImage("ExtraBadgeImage", extraBadge.transform, new Vector2(0.12f, 0.12f), new Vector2(0.88f, 0.88f));
            extraBadge.SetActive(false);

            // Lower Interaction Dock (Sentence Slots + Tray + Big Buttons)
            var interactionRoot = Sprint1SceneSetup.CreatePanel("InteractionDock", canvas.transform, new Color(0.969f, 0.957f, 0.925f, 0.94f), roundedCard);
            var irRt = interactionRoot.GetComponent<RectTransform>();
            irRt.anchorMin = new Vector2(0.02f, 0.02f);
            irRt.anchorMax = new Vector2(0.98f, 0.44f);
            irRt.offsetMin = Vector2.zero;
            irRt.offsetMax = Vector2.zero;

            var slotsRow = new GameObject("SlotsRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            slotsRow.transform.SetParent(interactionRoot.transform, false);
            var srRt = slotsRow.GetComponent<RectTransform>();
            srRt.anchorMin = new Vector2(0.02f, 0.56f);
            srRt.anchorMax = new Vector2(0.75f, 0.95f);
            srRt.offsetMin = Vector2.zero;
            srRt.offsetMax = Vector2.zero;
            var sHlg = slotsRow.GetComponent<HorizontalLayoutGroup>();
            sHlg.spacing = 18f;
            sHlg.childControlWidth = true;
            sHlg.childControlHeight = true;
            sHlg.childForceExpandWidth = true;
            sHlg.childForceExpandHeight = true;

            var slotObjs = new UnityEngine.Object[4];
            for (int i = 0; i < 4; i++)
            {
                slotObjs[i] = BuildActionSlot($"ActionSlot_{i}", slotsRow.transform, roundedCard);
            }

            // Right control buttons column inside dock
            var actBtn = Sprint1SceneSetup.CreateCooldownButton("ActButton", interactionRoot.transform, "¡A actuar!", Sprint1SceneSetup.SuccessGreen, Sprint1SceneSetup.TextLight, 30f, roundedCard);
            var abRt = actBtn.GetComponent<RectTransform>();
            abRt.anchorMin = new Vector2(0.77f, 0.68f);
            abRt.anchorMax = new Vector2(0.98f, 0.94f);
            abRt.offsetMin = Vector2.zero;
            abRt.offsetMax = Vector2.zero;

            var repeatBtn = Sprint1SceneSetup.CreateCooldownButton("RepeatSentenceButton", interactionRoot.transform, "Repetir frase", Sprint1SceneSetup.CalmBlue, Sprint1SceneSetup.TextLight, 26f, roundedCard);
            var rbRt = repeatBtn.GetComponent<RectTransform>();
            rbRt.anchorMin = new Vector2(0.77f, 0.36f);
            rbRt.anchorMax = new Vector2(0.98f, 0.62f);
            rbRt.offsetMin = Vector2.zero;
            rbRt.offsetMax = Vector2.zero;
            repeatBtn.gameObject.SetActive(false);

            var newPhraseBtn = Sprint1SceneSetup.CreateCooldownButton("NewPhraseButton", interactionRoot.transform, "Nueva frase", Sprint1SceneSetup.RewardAmber, Sprint1SceneSetup.TextMain, 26f, roundedCard);
            var nbRt = newPhraseBtn.GetComponent<RectTransform>();
            nbRt.anchorMin = new Vector2(0.77f, 0.05f);
            nbRt.anchorMax = new Vector2(0.98f, 0.31f);
            nbRt.offsetMin = Vector2.zero;
            nbRt.offsetMax = Vector2.zero;
            newPhraseBtn.gameObject.SetActive(false);

            var trayPrompt = Sprint1SceneSetup.CreateTmpText("TrayPromptLabel", interactionRoot.transform, "Toca o arrastra: ¿Quién?", 24f, FontStyles.Bold, Sprint1SceneSetup.TextMuted, TextAlignmentOptions.MidlineLeft);
            var tpRt = trayPrompt.rectTransform;
            tpRt.anchorMin = new Vector2(0.03f, 0.44f);
            tpRt.anchorMax = new Vector2(0.75f, 0.54f);
            tpRt.offsetMin = Vector2.zero;
            tpRt.offsetMax = Vector2.zero;

            var trayRow = new GameObject("TrayRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            trayRow.transform.SetParent(interactionRoot.transform, false);
            var trRt = trayRow.GetComponent<RectTransform>();
            trRt.anchorMin = new Vector2(0.02f, 0.05f);
            trRt.anchorMax = new Vector2(0.75f, 0.43f);
            trRt.offsetMin = Vector2.zero;
            trRt.offsetMax = Vector2.zero;
            var tHlg = trayRow.GetComponent<HorizontalLayoutGroup>();
            tHlg.spacing = 18f;
            tHlg.childControlWidth = true;
            tHlg.childControlHeight = true;
            tHlg.childForceExpandWidth = true;
            tHlg.childForceExpandHeight = true;

            var trayObjs = new UnityEngine.Object[4];
            for (int i = 0; i < 4; i++)
            {
                trayObjs[i] = BuildDragOrTapTile($"TrayTile_{i}", trayRow.transform, roundedCard);
            }

            // Warm Completion Panel
            var completionPanel = CreateCompletionPanel(canvas.transform, roundedCard, "¡Qué buenas historias!", "Inventamos frases muy divertidas juntos.",
                "Jugar otra vez", "Volver al Hub", out _, out CooldownButton playAgainBtn, out CooldownButton returnHubBtn);

            // Controller
            var controllerGo = new GameObject("BuildActionActivityController");
            var controller = controllerGo.AddComponent<BuildActionActivityController>();
            var so = new SerializedObject(controller);
            Sprint1SceneSetup.SetObj(so, "backButton", backBtn);
            Sprint1SceneSetup.SetObj(so, "starIndicator", starInd);
            Sprint1SceneSetup.SetObj(so, "levelLabel", levelLbl);
            Sprint1SceneSetup.SetObjArray(so, "progressIndicators", progressImgs);
            Sprint1SceneSetup.SetObj(so, "progressFilledSprite", starFilled);
            Sprint1SceneSetup.SetObj(so, "progressEmptySprite", starEmpty);
            Sprint1SceneSetup.SetObj(so, "ambientScenery", scenery);
            Sprint1SceneSetup.SetObj(so, "characterPresenter", presenter);
            Sprint1SceneSetup.SetObjArray(so, "availableCharacters", characters);
            Sprint1SceneSetup.SetObj(so, "celebrationParticles", particles);
            Sprint1SceneSetup.SetObj(so, "speechBubbleText", speechText);
            Sprint1SceneSetup.SetObj(so, "propBadgeRoot", propBadge);
            Sprint1SceneSetup.SetObj(so, "propBadgeImage", propBadgeImg);
            Sprint1SceneSetup.SetObj(so, "extraBadgeRoot", extraBadge);
            Sprint1SceneSetup.SetObj(so, "extraBadgeImage", extraBadgeImg);
            Sprint1SceneSetup.SetObjArray(so, "slots", slotObjs);
            Sprint1SceneSetup.SetObj(so, "trayPromptLabel", trayPrompt);
            Sprint1SceneSetup.SetObjArray(so, "trayTiles", trayObjs);
            Sprint1SceneSetup.SetObj(so, "interactionRoot", interactionRoot);
            Sprint1SceneSetup.SetObj(so, "actButton", actBtn);
            Sprint1SceneSetup.SetObj(so, "repeatSentenceButton", repeatBtn);
            Sprint1SceneSetup.SetObj(so, "newPhraseButton", newPhraseBtn);
            Sprint1SceneSetup.SetObj(so, "newPhraseButtonLabel", newPhraseBtn.GetComponentInChildren<TextMeshProUGUI>());
            Sprint1SceneSetup.SetObj(so, "completionPanelRoot", completionPanel);
            Sprint1SceneSetup.SetObj(so, "playAgainButton", playAgainBtn);
            Sprint1SceneSetup.SetObj(so, "returnHubButton", returnHubBtn);
            Sprint1SceneSetup.SetObj(so, "actionCatalog", catalog);
            Sprint1SceneSetup.SetObj(so, "fallbackSensoryPresets", sensory);
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, BuildActionScenePath);
        }

        private static void BuildStoriesScene(
            Sprite starFilled,
            Sprite starEmpty,
            Sprite roundedCard,
            CharacterDefinitionSO[] characters,
            FaceExpressionSetSO fallbackFaceSet,
            StoryDataSO[] stories,
            SensoryPresetsSO sensory)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupWarmCameraAndLight(new Vector3(0f, 1.35f, -11.5f), 3f, Sprint1SceneSetup.BgCream);
            Sprint1SceneSetup.CreateEventSystem();

            AmbientSceneryController scenery = BuildStage25D(
                Sprint1SceneSetup.Hex("#F9EFE0"),
                Sprint1SceneSetup.Hex("#EEDBC3"),
                Sprint1SceneSetup.Hex("#DAC0A3"),
                out SpriteRenderer skyLayer,
                out SpriteRenderer midLayer,
                out SpriteRenderer groundLayer);

            CharacterDefinitionSO ninaDef = characters.Length > 2 ? characters[2] : (characters.Length > 0 ? characters[0] : null);
            CharacterDefinitionSO perritoDef = characters.Length > 0 ? characters[0] : null;

            CharacterPresenter primaryActor = BuildStageActor(
                "PrimaryActor",
                new Vector3(-3.3f, -0.55f, 0f),
                0.88f,
                new Vector3(0f, -18f, 0f),
                ninaDef,
                fallbackFaceSet,
                new Vector2(0.24f, 0.38f),
                0.03f,
                0.20f,
                0.88f);

            CharacterPresenter secondaryActor = BuildStageActor(
                "SecondaryActor",
                new Vector3(3.3f, -0.55f, 0f),
                0.88f,
                new Vector3(0f, 18f, 0f),
                perritoDef,
                fallbackFaceSet,
                new Vector2(0.76f, 0.38f),
                0.03f,
                0.20f,
                0.88f);

            StoryStagePropContainer propContainer = BuildStoryPropContainer(new Vector3(0f, 0.65f, 0.25f));
            ParticleSystem particles = CreateCelebrationParticles("StoryParticles", new Vector3(0f, 1.5f, 0f));

            var canvas = Sprint1SceneSetup.CreateCanvas("StoriesCanvas");

            var topBar = CreateTopBar(canvas.transform, "< Hub", "Cuentos Cotidianos", starFilled, starEmpty, roundedCard,
                out CooldownButton backBtn, out StarIndicatorView starInd, out _,
                5, out GameObject progressBarRoot, out UnityEngine.Object[] progressImgs);
            var headerTitleText = topBar.transform.Find("Title")?.GetComponent<TextMeshProUGUI>();
            var backButtonLabel = backBtn.GetComponentInChildren<TextMeshProUGUI>();

            // Story Select Panel
            var selectPanel = Sprint1SceneSetup.CreatePanel("StorySelectPanel", canvas.transform, new Color(0.969f, 0.957f, 0.925f, 0.88f), roundedCard);
            var spRt = selectPanel.GetComponent<RectTransform>();
            spRt.anchorMin = new Vector2(0.08f, 0.14f);
            spRt.anchorMax = new Vector2(0.92f, 0.80f);
            spRt.offsetMin = Vector2.zero;
            spRt.offsetMax = Vector2.zero;

            var selectHeader = Sprint1SceneSetup.CreateTmpText("SelectHeader", selectPanel.transform, "Elige un cuento para leer juntos", 42f, FontStyles.Bold, Sprint1SceneSetup.TextMain, TextAlignmentOptions.Center);
            SetRect(selectHeader.rectTransform, new Vector2(0.5f, 0.88f), new Vector2(0.5f, 0.88f), Vector2.zero, new Vector2(1100f, 70f));

            var cardsRow = new GameObject("StoryCardsRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            cardsRow.transform.SetParent(selectPanel.transform, false);
            var crRt = cardsRow.GetComponent<RectTransform>();
            crRt.anchorMin = new Vector2(0.06f, 0.10f);
            crRt.anchorMax = new Vector2(0.94f, 0.78f);
            crRt.offsetMin = Vector2.zero;
            crRt.offsetMax = Vector2.zero;
            var crHlg = cardsRow.GetComponent<HorizontalLayoutGroup>();
            crHlg.spacing = 48f;
            crHlg.childControlWidth = true;
            crHlg.childControlHeight = true;
            crHlg.childForceExpandWidth = true;
            crHlg.childForceExpandHeight = true;

            var selectBtns = new UnityEngine.Object[2];
            var coverImgs = new UnityEngine.Object[2];
            var titleLbls = new UnityEngine.Object[2];
            var subLbls = new UnityEngine.Object[2];
            for (int i = 0; i < 2; i++)
            {
                var cardGo = Sprint1SceneSetup.CreatePanel($"StoryCard_{i}", cardsRow.transform, Sprint1SceneSetup.InputSurface, roundedCard);
                var btn = cardGo.AddComponent<CooldownButton>();
                btn.targetGraphic = cardGo.GetComponent<Image>();

                var cover = CreateCenteredImage("CoverImage", cardGo.transform, new Vector2(0.20f, 0.36f), new Vector2(0.80f, 0.90f));
                var tLbl = Sprint1SceneSetup.CreateTmpText("StoryTitle", cardGo.transform, "Cuento", 36f, FontStyles.Bold, Sprint1SceneSetup.TextMain, TextAlignmentOptions.Center);
                var tlRt = tLbl.rectTransform;
                tlRt.anchorMin = new Vector2(0.06f, 0.18f);
                tlRt.anchorMax = new Vector2(0.94f, 0.34f);
                tlRt.offsetMin = Vector2.zero;
                tlRt.offsetMax = Vector2.zero;
                tLbl.enableAutoSizing = true;
                tLbl.fontSizeMin = 24f;
                tLbl.fontSizeMax = 38f;

                var sLbl = Sprint1SceneSetup.CreateTmpText("StorySubtitle", cardGo.transform, "", 24f, FontStyles.Normal, Sprint1SceneSetup.TextMuted, TextAlignmentOptions.Center);
                var slRt = sLbl.rectTransform;
                slRt.anchorMin = new Vector2(0.06f, 0.05f);
                slRt.anchorMax = new Vector2(0.94f, 0.18f);
                slRt.offsetMin = Vector2.zero;
                slRt.offsetMax = Vector2.zero;

                selectBtns[i] = btn;
                coverImgs[i] = cover;
                titleLbls[i] = tLbl;
                subLbls[i] = sLbl;
            }

            // Story Player Panel
            var playerPanel = new GameObject("StoryPlayerPanel", typeof(RectTransform));
            playerPanel.transform.SetParent(canvas.transform, false);
            Sprint1SceneSetup.Stretch(playerPanel.GetComponent<RectTransform>());

            // Subtitle + Repeat button bar (below top bar)
            var subtitleBar = Sprint1SceneSetup.CreatePanel("SubtitleBar", playerPanel.transform, new Color(0.984f, 0.976f, 0.957f, 0.95f), roundedCard);
            var sbRt = subtitleBar.GetComponent<RectTransform>();
            sbRt.anchorMin = new Vector2(0.04f, 0.72f);
            sbRt.anchorMax = new Vector2(0.96f, 0.87f);
            sbRt.offsetMin = Vector2.zero;
            sbRt.offsetMax = Vector2.zero;

            var subtitleText = Sprint1SceneSetup.CreateTmpText("SubtitleText", subtitleBar.transform, "", 32f, FontStyles.Bold, Sprint1SceneSetup.TextMain, TextAlignmentOptions.MidlineLeft);
            var sbtRt = subtitleText.rectTransform;
            sbtRt.anchorMin = new Vector2(0.03f, 0.08f);
            sbtRt.anchorMax = new Vector2(0.76f, 0.92f);
            sbtRt.offsetMin = Vector2.zero;
            sbtRt.offsetMax = Vector2.zero;
            subtitleText.enableAutoSizing = true;
            subtitleText.fontSizeMin = 20f;
            subtitleText.fontSizeMax = 32f;

            var repeatNarrationBtn = Sprint1SceneSetup.CreateCooldownButton("RepeatNarrationButton", subtitleBar.transform, "Repetir narración", Sprint1SceneSetup.CalmBlue, Sprint1SceneSetup.TextLight, 26f, roundedCard);
            var rnRt = repeatNarrationBtn.GetComponent<RectTransform>();
            rnRt.anchorMin = new Vector2(0.78f, 0.16f);
            rnRt.anchorMax = new Vector2(0.98f, 0.84f);
            rnRt.offsetMin = Vector2.zero;
            rnRt.offsetMax = Vector2.zero;

            // Bottom Challenge Dock
            var challengeDock = Sprint1SceneSetup.CreatePanel("ChallengeDock", playerPanel.transform, new Color(0.969f, 0.957f, 0.925f, 0.93f), roundedCard);
            var cdRt = challengeDock.GetComponent<RectTransform>();
            cdRt.anchorMin = new Vector2(0.06f, 0.03f);
            cdRt.anchorMax = new Vector2(0.94f, 0.31f);
            cdRt.offsetMin = Vector2.zero;
            cdRt.offsetMax = Vector2.zero;

            var challengePrompt = Sprint1SceneSetup.CreateTmpText("ChallengePromptText", challengeDock.transform, "", 28f, FontStyles.Bold, Sprint1SceneSetup.TextMain, TextAlignmentOptions.Center);
            var cpRt = challengePrompt.rectTransform;
            cpRt.anchorMin = new Vector2(0.04f, 0.76f);
            cpRt.anchorMax = new Vector2(0.96f, 0.96f);
            cpRt.offsetMin = Vector2.zero;
            cpRt.offsetMax = Vector2.zero;

            // ★ Hotspot Panel
            var oneStarRoot = new GameObject("OneStarPanel", typeof(RectTransform));
            oneStarRoot.transform.SetParent(playerPanel.transform, false);
            Sprint1SceneSetup.Stretch(oneStarRoot.GetComponent<RectTransform>());

            var hotspotGo = Sprint1SceneSetup.CreatePanel("StageHotspotButton", oneStarRoot.transform, new Color(1f, 1f, 1f, 0f));
            var stageHotspotBtn = hotspotGo.AddComponent<CooldownButton>();
            stageHotspotBtn.targetGraphic = hotspotGo.GetComponent<Image>();
            SetRect(hotspotGo.GetComponent<RectTransform>(), new Vector2(0.50f, 0.56f), new Vector2(0.50f, 0.56f), Vector2.zero, new Vector2(360f, 340f));

            var pillGo = Sprint1SceneSetup.CreatePanel("OneStarPillButton", oneStarRoot.transform, Sprint1SceneSetup.RewardAmber, roundedCard);
            var pillBtn = pillGo.AddComponent<CooldownButton>();
            pillBtn.targetGraphic = pillGo.GetComponent<Image>();
            SetRect(pillGo.GetComponent<RectTransform>(), new Vector2(0.50f, 0.13f), new Vector2(0.50f, 0.13f), Vector2.zero, new Vector2(520f, 120f));
            var pillIcon = CreateCenteredImage("PillIcon", pillGo.transform, new Vector2(0.06f, 0.14f), new Vector2(0.24f, 0.86f));
            var pillLbl = Sprint1SceneSetup.CreateTmpText("PillLabel", pillGo.transform, "Toca el objeto", 32f, FontStyles.Bold, Sprint1SceneSetup.TextMain, TextAlignmentOptions.MidlineLeft);
            var plRt = pillLbl.rectTransform;
            plRt.anchorMin = new Vector2(0.27f, 0.10f);
            plRt.anchorMax = new Vector2(0.94f, 0.90f);
            plRt.offsetMin = Vector2.zero;
            plRt.offsetMax = Vector2.zero;
            oneStarRoot.SetActive(false);

            // ★★ 3-Option Panel
            var twoStarRoot = new GameObject("TwoStarOptionsRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            twoStarRoot.transform.SetParent(challengeDock.transform, false);
            var tsRt = twoStarRoot.GetComponent<RectTransform>();
            tsRt.anchorMin = new Vector2(0.04f, 0.08f);
            tsRt.anchorMax = new Vector2(0.96f, 0.72f);
            tsRt.offsetMin = Vector2.zero;
            tsRt.offsetMax = Vector2.zero;
            var tsHlg = twoStarRoot.GetComponent<HorizontalLayoutGroup>();
            tsHlg.spacing = 28f;
            tsHlg.childControlWidth = true;
            tsHlg.childControlHeight = true;
            tsHlg.childForceExpandWidth = true;
            tsHlg.childForceExpandHeight = true;

            var twoBtns = new UnityEngine.Object[3];
            var twoIcons = new UnityEngine.Object[3];
            var twoLabels = new UnityEngine.Object[3];
            var twoGroups = new UnityEngine.Object[3];
            for (int i = 0; i < 3; i++)
            {
                var optGo = Sprint1SceneSetup.CreatePanel($"TwoStarOption_{i}", twoStarRoot.transform, Sprint1SceneSetup.InputSurface, roundedCard);
                var cg = optGo.AddComponent<CanvasGroup>();
                var btn = optGo.AddComponent<CooldownButton>();
                btn.targetGraphic = optGo.GetComponent<Image>();
                var icon = CreateCenteredImage("Icon", optGo.transform, new Vector2(0.08f, 0.28f), new Vector2(0.92f, 0.94f));
                var lbl = Sprint1SceneSetup.CreateTmpText("Label", optGo.transform, "Opción", 28f, FontStyles.Bold, Sprint1SceneSetup.TextMain, TextAlignmentOptions.Center);
                var lRt = lbl.rectTransform;
                lRt.anchorMin = new Vector2(0.06f, 0.04f);
                lRt.anchorMax = new Vector2(0.94f, 0.26f);
                lRt.offsetMin = Vector2.zero;
                lRt.offsetMax = Vector2.zero;
                lbl.enableAutoSizing = true;
                lbl.fontSizeMin = 18f;
                lbl.fontSizeMax = 28f;

                twoBtns[i] = btn;
                twoIcons[i] = icon;
                twoLabels[i] = lbl;
                twoGroups[i] = cg;
            }
            twoStarRoot.SetActive(false);

            // ★★★ 2-Slot Sequence Panel (DragOrTapTile + ActionSlot)
            var threeStarRoot = new GameObject("ThreeStarSequencePanel", typeof(RectTransform));
            threeStarRoot.transform.SetParent(challengeDock.transform, false);
            var thRt = threeStarRoot.GetComponent<RectTransform>();
            thRt.anchorMin = new Vector2(0.03f, 0.08f);
            thRt.anchorMax = new Vector2(0.97f, 0.72f);
            thRt.offsetMin = Vector2.zero;
            thRt.offsetMax = Vector2.zero;

            var seqSlotsRow = new GameObject("SeqSlotsRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            seqSlotsRow.transform.SetParent(threeStarRoot.transform, false);
            var ssrRt = seqSlotsRow.GetComponent<RectTransform>();
            ssrRt.anchorMin = new Vector2(0f, 0f);
            ssrRt.anchorMax = new Vector2(0.40f, 1f);
            ssrRt.offsetMin = Vector2.zero;
            ssrRt.offsetMax = Vector2.zero;
            var ssrHlg = seqSlotsRow.GetComponent<HorizontalLayoutGroup>();
            ssrHlg.spacing = 18f;
            ssrHlg.childControlWidth = true;
            ssrHlg.childControlHeight = true;
            ssrHlg.childForceExpandWidth = true;
            ssrHlg.childForceExpandHeight = true;

            var seqSlotObjs = new UnityEngine.Object[2];
            for (int i = 0; i < 2; i++)
            {
                seqSlotObjs[i] = BuildActionSlot($"SeqSlot_{i}", seqSlotsRow.transform, roundedCard);
            }

            var seqTrayRow = new GameObject("SeqTrayRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            seqTrayRow.transform.SetParent(threeStarRoot.transform, false);
            var strRt = seqTrayRow.GetComponent<RectTransform>();
            strRt.anchorMin = new Vector2(0.44f, 0f);
            strRt.anchorMax = new Vector2(1f, 1f);
            strRt.offsetMin = Vector2.zero;
            strRt.offsetMax = Vector2.zero;
            var strHlg = seqTrayRow.GetComponent<HorizontalLayoutGroup>();
            strHlg.spacing = 18f;
            strHlg.childControlWidth = true;
            strHlg.childControlHeight = true;
            strHlg.childForceExpandWidth = true;
            strHlg.childForceExpandHeight = true;

            var seqTrayObjs = new UnityEngine.Object[4];
            for (int i = 0; i < 4; i++)
            {
                seqTrayObjs[i] = BuildDragOrTapTile($"SeqTile_{i}", seqTrayRow.transform, roundedCard);
            }
            threeStarRoot.SetActive(false);

            playerPanel.SetActive(false);

            // Warm Completion Panel
            var completionPanel = CreateCompletionPanel(canvas.transform, roundedCard, "¡Fin del cuento!", "¡Qué bien lo pasamos leyendo juntos!",
                "Volver a cuentos", "Volver al Hub", out TextMeshProUGUI completionSub, out CooldownButton backToStoriesBtn, out CooldownButton returnHubBtn);

            // Controller
            var controllerGo = new GameObject("StoriesActivityController");
            var controller = controllerGo.AddComponent<StoriesActivityController>();
            var so = new SerializedObject(controller);
            Sprint1SceneSetup.SetObj(so, "backButton", backBtn);
            Sprint1SceneSetup.SetObj(so, "backButtonLabel", backButtonLabel);
            Sprint1SceneSetup.SetObj(so, "headerTitleText", headerTitleText);
            Sprint1SceneSetup.SetObj(so, "starIndicator", starInd);
            Sprint1SceneSetup.SetObj(so, "progressBarRoot", progressBarRoot);
            Sprint1SceneSetup.SetObjArray(so, "progressIndicators", progressImgs);
            Sprint1SceneSetup.SetObj(so, "progressFilledSprite", starFilled);
            Sprint1SceneSetup.SetObj(so, "progressEmptySprite", starEmpty);
            Sprint1SceneSetup.SetObj(so, "ambientScenery", scenery);
            Sprint1SceneSetup.SetObj(so, "skyLayer", skyLayer);
            Sprint1SceneSetup.SetObj(so, "midLayer", midLayer);
            Sprint1SceneSetup.SetObj(so, "groundLayer", groundLayer);
            Sprint1SceneSetup.SetObj(so, "primaryActor", primaryActor);
            Sprint1SceneSetup.SetObj(so, "secondaryActor", secondaryActor);
            Sprint1SceneSetup.SetObjArray(so, "availableCharacters", characters);
            Sprint1SceneSetup.SetObj(so, "propContainer", propContainer);
            Sprint1SceneSetup.SetObj(so, "celebrationParticles", particles);
            Sprint1SceneSetup.SetObj(so, "storySelectPanelRoot", selectPanel);
            Sprint1SceneSetup.SetObjArray(so, "storySelectButtons", selectBtns);
            Sprint1SceneSetup.SetObjArray(so, "storyCoverImages", coverImgs);
            Sprint1SceneSetup.SetObjArray(so, "storyTitleLabels", titleLbls);
            Sprint1SceneSetup.SetObjArray(so, "storySubtitleLabels", subLbls);
            Sprint1SceneSetup.SetObj(so, "storyPlayerPanelRoot", playerPanel);
            Sprint1SceneSetup.SetObj(so, "subtitleText", subtitleText);
            Sprint1SceneSetup.SetObj(so, "repeatNarrationButton", repeatNarrationBtn);
            Sprint1SceneSetup.SetObj(so, "challengePromptText", challengePrompt);
            Sprint1SceneSetup.SetObj(so, "oneStarPanelRoot", oneStarRoot);
            Sprint1SceneSetup.SetObj(so, "oneStarStageHotspotButton", stageHotspotBtn);
            Sprint1SceneSetup.SetObj(so, "oneStarPillButton", pillBtn);
            Sprint1SceneSetup.SetObj(so, "oneStarPillIcon", pillIcon);
            Sprint1SceneSetup.SetObj(so, "oneStarPillLabel", pillLbl);
            Sprint1SceneSetup.SetObj(so, "twoStarPanelRoot", twoStarRoot);
            Sprint1SceneSetup.SetObjArray(so, "twoStarOptionButtons", twoBtns);
            Sprint1SceneSetup.SetObjArray(so, "twoStarOptionIcons", twoIcons);
            Sprint1SceneSetup.SetObjArray(so, "twoStarOptionLabels", twoLabels);
            Sprint1SceneSetup.SetObjArray(so, "twoStarOptionGroups", twoGroups);
            Sprint1SceneSetup.SetObj(so, "threeStarPanelRoot", threeStarRoot);
            Sprint1SceneSetup.SetObjArray(so, "sequenceSlots", seqSlotObjs);
            Sprint1SceneSetup.SetObjArray(so, "sequenceTrayTiles", seqTrayObjs);
            Sprint1SceneSetup.SetObj(so, "completionPanelRoot", completionPanel);
            Sprint1SceneSetup.SetObj(so, "completionSubtitleText", completionSub);
            Sprint1SceneSetup.SetObj(so, "backToStoriesButton", backToStoriesBtn);
            Sprint1SceneSetup.SetObj(so, "returnHubButton", returnHubBtn);
            Sprint1SceneSetup.SetObjArray(so, "availableStories", stories);
            Sprint1SceneSetup.SetObj(so, "fallbackSensoryPresets", sensory);
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, StoriesScenePath);
        }

        private static ActionSlot BuildActionSlot(string name, Transform parent, Sprite roundedCard)
        {
            var root = Sprint1SceneSetup.CreatePanel(name, parent, Sprint1SceneSetup.CardSurface, roundedCard);
            var bg = root.GetComponent<Image>();
            var cg = root.AddComponent<CanvasGroup>();

            var frameGo = Sprint1SceneSetup.CreatePanel("HighlightFrame", root.transform, new Color(0f, 0f, 0f, 0f), roundedCard);
            var frameImg = frameGo.GetComponent<Image>();
            frameImg.raycastTarget = false;
            var fRt = frameGo.GetComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero;
            fRt.anchorMax = Vector2.one;
            fRt.offsetMin = new Vector2(-5f, -5f);
            fRt.offsetMax = new Vector2(5f, 5f);
            frameGo.transform.SetAsFirstSibling();

            var roleLbl = Sprint1SceneSetup.CreateTmpText("RoleHeader", root.transform, "Casilla", 20f, FontStyles.Bold, Sprint1SceneSetup.TextMuted, TextAlignmentOptions.Center);
            var rlRt = roleLbl.rectTransform;
            rlRt.anchorMin = new Vector2(0.06f, 0.78f);
            rlRt.anchorMax = new Vector2(0.94f, 0.96f);
            rlRt.offsetMin = Vector2.zero;
            rlRt.offsetMax = Vector2.zero;
            roleLbl.enableAutoSizing = true;
            roleLbl.fontSizeMin = 15f;
            roleLbl.fontSizeMax = 21f;

            var emptyGo = new GameObject("EmptyPlaceholder", typeof(RectTransform), typeof(Image));
            emptyGo.transform.SetParent(root.transform, false);
            var emptyImg = emptyGo.GetComponent<Image>();
            emptyImg.sprite = roundedCard;
            emptyImg.type = Image.Type.Sliced;
            emptyImg.color = new Color(0.173f, 0.227f, 0.278f, 0.08f);
            emptyImg.raycastTarget = false;
            var eRt = emptyGo.GetComponent<RectTransform>();
            eRt.anchorMin = new Vector2(0.22f, 0.28f);
            eRt.anchorMax = new Vector2(0.78f, 0.76f);
            eRt.offsetMin = Vector2.zero;
            eRt.offsetMax = Vector2.zero;

            var placedImg = CreateCenteredImage("PlacedIcon", root.transform, new Vector2(0.16f, 0.27f), new Vector2(0.84f, 0.79f));
            placedImg.enabled = false;

            var wordLbl = Sprint1SceneSetup.CreateTmpText("WordLabel", root.transform, string.Empty, 24f, FontStyles.Bold, Sprint1SceneSetup.TextMain, TextAlignmentOptions.Center);
            var wlRt = wordLbl.rectTransform;
            wlRt.anchorMin = new Vector2(0.05f, 0.04f);
            wlRt.anchorMax = new Vector2(0.95f, 0.25f);
            wlRt.offsetMin = Vector2.zero;
            wlRt.offsetMax = Vector2.zero;
            wordLbl.enableAutoSizing = true;
            wordLbl.fontSizeMin = 16f;
            wordLbl.fontSizeMax = 26f;

            var slot = root.AddComponent<ActionSlot>();
            var so = new SerializedObject(slot);
            Sprint1SceneSetup.SetObj(so, "backgroundImage", bg);
            Sprint1SceneSetup.SetObj(so, "highlightFrame", frameImg);
            Sprint1SceneSetup.SetObj(so, "emptyIconImage", emptyImg);
            Sprint1SceneSetup.SetObj(so, "placedIconImage", placedImg);
            Sprint1SceneSetup.SetObj(so, "roleHeaderLabel", roleLbl);
            Sprint1SceneSetup.SetObj(so, "wordLabel", wordLbl);
            Sprint1SceneSetup.SetObj(so, "canvasGroup", cg);
            so.ApplyModifiedPropertiesWithoutUndo();
            return slot;
        }

        private static DragOrTapTile BuildDragOrTapTile(string name, Transform parent, Sprite roundedCard)
        {
            var root = Sprint1SceneSetup.CreatePanel(name, parent, Sprint1SceneSetup.InputSurface, roundedCard);
            var bg = root.GetComponent<Image>();
            var cg = root.AddComponent<CanvasGroup>();

            var frameGo = Sprint1SceneSetup.CreatePanel("HighlightFrame", root.transform, new Color(0f, 0f, 0f, 0f), roundedCard);
            var frameImg = frameGo.GetComponent<Image>();
            frameImg.raycastTarget = false;
            var fRt = frameGo.GetComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero;
            fRt.anchorMax = Vector2.one;
            fRt.offsetMin = new Vector2(-5f, -5f);
            fRt.offsetMax = new Vector2(5f, 5f);
            frameGo.transform.SetAsFirstSibling();

            var icon = CreateCenteredImage("Icon", root.transform, new Vector2(0.12f, 0.28f), new Vector2(0.88f, 0.94f));

            var wordLbl = Sprint1SceneSetup.CreateTmpText("WordLabel", root.transform, "Palabra", 26f, FontStyles.Bold, Sprint1SceneSetup.TextMain, TextAlignmentOptions.Center);
            var wlRt = wordLbl.rectTransform;
            wlRt.anchorMin = new Vector2(0.05f, 0.04f);
            wlRt.anchorMax = new Vector2(0.95f, 0.27f);
            wlRt.offsetMin = Vector2.zero;
            wlRt.offsetMax = Vector2.zero;
            wordLbl.enableAutoSizing = true;
            wordLbl.fontSizeMin = 17f;
            wordLbl.fontSizeMax = 28f;

            var tile = root.AddComponent<DragOrTapTile>();
            var so = new SerializedObject(tile);
            Sprint1SceneSetup.SetObj(so, "backgroundImage", bg);
            Sprint1SceneSetup.SetObj(so, "highlightFrame", frameImg);
            Sprint1SceneSetup.SetObj(so, "iconImage", icon);
            Sprint1SceneSetup.SetObj(so, "wordLabel", wordLbl);
            Sprint1SceneSetup.SetObj(so, "canvasGroup", cg);
            so.ApplyModifiedPropertiesWithoutUndo();
            return tile;
        }

        private static GameObject CreateTopBar(
            Transform parent,
            string backLabel,
            string titleText,
            Sprite starFilled,
            Sprite starEmpty,
            Sprite roundedCard,
            out CooldownButton backBtn,
            out StarIndicatorView starInd,
            out TextMeshProUGUI levelLbl,
            int progressCount,
            out GameObject progressBarRoot,
            out UnityEngine.Object[] progressImgs)
        {
            var topBar = Sprint1SceneSetup.CreatePanel("TopBar", parent, new Color(0.969f, 0.957f, 0.925f, 0.95f));
            var tbRt = topBar.GetComponent<RectTransform>();
            tbRt.anchorMin = new Vector2(0f, 1f);
            tbRt.anchorMax = new Vector2(1f, 1f);
            tbRt.pivot = new Vector2(0.5f, 1f);
            tbRt.anchoredPosition = Vector2.zero;
            tbRt.sizeDelta = new Vector2(0f, 98f);

            backBtn = Sprint1SceneSetup.CreateCooldownButton("BackButton", topBar.transform, backLabel, Sprint1SceneSetup.CardSurface, Sprint1SceneSetup.TextMain, 24f, roundedCard);
            var backRt = backBtn.GetComponent<RectTransform>();
            backRt.anchorMin = new Vector2(0f, 0.5f);
            backRt.anchorMax = new Vector2(0f, 0.5f);
            backRt.pivot = new Vector2(0f, 0.5f);
            backRt.anchoredPosition = new Vector2(28f, 0f);
            backRt.sizeDelta = new Vector2(200f, 64f);

            var title = Sprint1SceneSetup.CreateTmpText("Title", topBar.transform, titleText, 32f, FontStyles.Bold, Sprint1SceneSetup.TextMain, TextAlignmentOptions.MidlineLeft);
            SetRect(title.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(460f, 0f), new Vector2(440f, 52f));

            starInd = Sprint1SceneSetup.CreateStarIndicator("StarIndicator", topBar.transform, starFilled, starEmpty, 1, 30f, 5f, false);
            SetRect(starInd.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-100f, 0f), new Vector2(120f, 44f));

            levelLbl = Sprint1SceneSetup.CreateTmpText("LevelLabel", topBar.transform, "Nivel 1", 24f, FontStyles.Normal, Sprint1SceneSetup.TextMuted, TextAlignmentOptions.MidlineRight);
            SetRect(levelLbl.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-315f, 0f), new Vector2(260f, 44f));

            progressBarRoot = new GameObject("ProgressDotsBar", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            progressBarRoot.transform.SetParent(topBar.transform, false);
            SetRect(progressBarRoot.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(120f, 0f), new Vector2(240f, 44f));
            var pHlg = progressBarRoot.GetComponent<HorizontalLayoutGroup>();
            pHlg.spacing = 10f;
            pHlg.childAlignment = TextAnchor.MiddleCenter;
            pHlg.childControlWidth = false;
            pHlg.childControlHeight = false;
            pHlg.childForceExpandWidth = false;
            pHlg.childForceExpandHeight = false;

            progressImgs = new UnityEngine.Object[progressCount];
            for (int i = 0; i < progressCount; i++)
            {
                var dotGo = new GameObject($"Progress_{i + 1}", typeof(RectTransform), typeof(Image));
                dotGo.transform.SetParent(progressBarRoot.transform, false);
                dotGo.GetComponent<RectTransform>().sizeDelta = new Vector2(34f, 34f);
                var img = dotGo.GetComponent<Image>();
                img.sprite = starEmpty;
                img.color = new Color(0.173f, 0.227f, 0.278f, 0.26f);
                img.preserveAspect = true;
                img.raycastTarget = false;
                progressImgs[i] = img;
            }

            return topBar;
        }

        private static GameObject CreateCompletionPanel(
            Transform parent,
            Sprite roundedCard,
            string titleText,
            string subtitleText,
            string primaryBtnLabel,
            string secondaryBtnLabel,
            out TextMeshProUGUI subTmp,
            out CooldownButton primaryBtn,
            out CooldownButton secondaryBtn)
        {
            var panel = Sprint1SceneSetup.CreatePanel("CompletionPanel", parent, new Color(0.984f, 0.976f, 0.957f, 0.97f), roundedCard);
            var rt = panel.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.22f, 0.18f);
            rt.anchorMax = new Vector2(0.78f, 0.72f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var title = Sprint1SceneSetup.CreateTmpText("CompletionTitle", panel.transform, titleText, 52f, FontStyles.Bold, Sprint1SceneSetup.TextMain, TextAlignmentOptions.Center);
            SetRect(title.rectTransform, new Vector2(0.5f, 0.72f), new Vector2(0.5f, 0.72f), Vector2.zero, new Vector2(820f, 84f));

            subTmp = Sprint1SceneSetup.CreateTmpText("CompletionSubtitle", panel.transform, subtitleText, 30f, FontStyles.Normal, Sprint1SceneSetup.TextMuted, TextAlignmentOptions.Center);
            SetRect(subTmp.rectTransform, new Vector2(0.5f, 0.52f), new Vector2(0.5f, 0.52f), Vector2.zero, new Vector2(780f, 64f));

            primaryBtn = Sprint1SceneSetup.CreateCooldownButton("PrimaryButton", panel.transform, primaryBtnLabel, Sprint1SceneSetup.SuccessGreen, Sprint1SceneSetup.TextLight, 28f, roundedCard);
            SetRect(primaryBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.24f), new Vector2(0.5f, 0.24f), new Vector2(-190f, 0f), new Vector2(340f, 88f));

            secondaryBtn = Sprint1SceneSetup.CreateCooldownButton("SecondaryButton", panel.transform, secondaryBtnLabel, Sprint1SceneSetup.CalmBlue, Sprint1SceneSetup.TextLight, 28f, roundedCard);
            SetRect(secondaryBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.24f), new Vector2(0.5f, 0.24f), new Vector2(190f, 0f), new Vector2(340f, 88f));

            panel.SetActive(false);
            return panel;
        }

        private static AmbientSceneryController BuildStage25D(
            Color skyTint,
            Color midTint,
            Color groundTint,
            out SpriteRenderer skyLayer,
            out SpriteRenderer midLayer,
            out SpriteRenderer groundLayer)
        {
            var stage = new GameObject("Stage25D");
            var controller = stage.AddComponent<AmbientSceneryController>();

            Sprite skySp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Backgrounds25D/Hub_Sky.png");
            Sprite hillsFarSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Backgrounds25D/Hub_HillsFar.png");
            Sprite hillsMidSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Backgrounds25D/Hub_HillsMid.png");
            Sprite groundSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Backgrounds25D/Hub_Ground.png");
            Sprite cloudSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Backgrounds25D/Hub_Cloud.png");

            skyLayer = CreateSpriteLayer("Layer_Sky", stage.transform, skySp, new Vector3(0f, 1.5f, 10f), new Vector3(2.2f, 2.0f, 1f), -50);
            skyLayer.color = skyTint;
            var hillsFar = CreateSpriteLayer("Layer_HillsFar", stage.transform, hillsFarSp, new Vector3(0f, 0.25f, 6.5f), new Vector3(1.9f, 1.25f, 1f), -40);
            hillsFar.color = Color.Lerp(skyTint, midTint, 0.6f);
            midLayer = CreateSpriteLayer("Layer_HillsMid", stage.transform, hillsMidSp, new Vector3(0f, -0.45f, 3.2f), new Vector3(1.85f, 1.15f, 1f), -25);
            midLayer.color = midTint;
            groundLayer = CreateSpriteLayer("Layer_Ground", stage.transform, groundSp, new Vector3(0f, -2.55f, 0.6f), new Vector3(1.9f, 1.3f, 1f), -10);
            groundLayer.color = groundTint;

            var cloud1 = CreateSpriteLayer("Cloud_1", stage.transform, cloudSp, new Vector3(-5.8f, 3.8f, 5.5f), new Vector3(1.1f, 1.1f, 1f), -35);
            var cloud2 = CreateSpriteLayer("Cloud_2", stage.transform, cloudSp, new Vector3(3.6f, 4.2f, 5.8f), new Vector3(0.95f, 0.95f, 1f), -36);

            var so = new SerializedObject(controller);
            Sprint1SceneSetup.SetObjArray(so, "driftingClouds", new UnityEngine.Object[] { cloud1.transform, cloud2.transform });
            Sprint1SceneSetup.SetObjArray(so, "paletteRenderers", new UnityEngine.Object[] { skyLayer, hillsFar, midLayer, groundLayer, cloud1, cloud2 });
            so.ApplyModifiedPropertiesWithoutUndo();
            return controller;
        }

        private static StoryStagePropContainer BuildStoryPropContainer(Vector3 worldPos)
        {
            var root = new GameObject("StoryPropContainer");
            root.transform.position = worldPos;

            var glbMount = new GameObject("CustomGlbMount");
            glbMount.transform.SetParent(root.transform, false);

            Sprite haloSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Backgrounds25D/Hub_BlobShadow.png");
            var ring = CreateSpriteLayer("HighlightRing", root.transform, haloSprite, new Vector3(0f, 0f, 0.1f), new Vector3(2.4f, 2.4f, 1f), 2);
            ring.color = new Color(Sprint1SceneSetup.RewardAmber.r, Sprint1SceneSetup.RewardAmber.g, Sprint1SceneSetup.RewardAmber.b, 0f);

            var fallbackSr = CreateSpriteLayer("FallbackSprite25D", root.transform, LoadCardSprite("Card_com_pastel.png"), Vector3.zero, new Vector3(0.55f, 0.55f, 1f), 4);

            var container = root.AddComponent<StoryStagePropContainer>();
            var so = new SerializedObject(container);
            Sprint1SceneSetup.SetObj(so, "customGlbMount", glbMount.transform);
            Sprint1SceneSetup.SetObj(so, "fallbackSpriteRenderer", fallbackSr);
            Sprint1SceneSetup.SetObj(so, "highlightRing", ring);
            so.ApplyModifiedPropertiesWithoutUndo();
            return container;
        }

        private static CharacterPresenter BuildStageActor(
            string name,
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
            var stageRoot = new GameObject(name);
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
            Sprint1SceneSetup.SetBool(pso, "useResponsiveViewportPlacement", true);
            Sprint1SceneSetup.SetObj(pso, "placementCamera", Camera.main);
            pso.FindProperty("safeViewportAnchor").vector2Value = safeAnchor;
            pso.FindProperty("viewportDepthZ").floatValue = worldPos.z;
            pso.FindProperty("minHorizontalMarginNormalized").floatValue = minMarginNorm;
            pso.FindProperty("maxCharacterWidthFraction").floatValue = maxWidthFrac;
            pso.FindProperty("referenceCharacterWorldWidth").floatValue = 1.65f;
            pso.FindProperty("baseStageScale").floatValue = baseStageScale;
            pso.ApplyModifiedPropertiesWithoutUndo();
            return presenter;
        }

        private static ParticleSystem CreateCelebrationParticles(string name, Vector3 pos)
        {
            var psGo = new GameObject(name);
            psGo.transform.position = pos;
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
                if (pShader != null) psRenderer.material = new Material(pShader);
            }
            return ps;
        }

        private static HubModuleCatalogSO UpdateHubModuleCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<HubModuleCatalogSO>(HubCatalogPath);
            if (catalog == null || catalog.modules == null) return catalog;

            for (int i = 0; i < catalog.modules.Count; i++)
            {
                HubModuleDefinition mod = catalog.modules[i];
                if (mod == null) continue;

                switch (mod.id)
                {
                    case ActivityModuleId.TarjetasVivas:
                        mod.sceneName = SceneNames.ActivityCards;
                        mod.isImplemented = true;
                        break;
                    case ActivityModuleId.CajaMagica:
                        mod.sceneName = SceneNames.ActivityMagicBox;
                        mod.isImplemented = true;
                        break;
                    case ActivityModuleId.ArmaLaAccion:
                        mod.sceneName = SceneNames.ActivityBuildAction;
                        mod.subtitle = "Crea frases y mira la escena";
                        mod.isImplemented = true;
                        break;
                    case ActivityModuleId.Cuentos:
                        mod.sceneName = SceneNames.ActivityStories;
                        mod.subtitle = "Historias interactivas en papel";
                        mod.isImplemented = true;
                        break;
                }
            }

            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        private static void UpdateKidHubNonDestructively(HubModuleCatalogSO hubCatalog)
        {
            if (!File.Exists(Path.Combine(Directory.GetCurrentDirectory(), KidHubScenePath))) return;

            EditorSceneManager.OpenScene(KidHubScenePath, OpenSceneMode.Single);
            var hubController = UnityEngine.Object.FindObjectOfType<KidHubController>();
            if (hubController != null && hubCatalog != null)
            {
                var so = new SerializedObject(hubController);
                SerializedProperty prop = so.FindProperty("moduleCatalog");
                if (prop != null && prop.objectReferenceValue != hubCatalog)
                {
                    prop.objectReferenceValue = hubCatalog;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
                    EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
                }
            }
        }

        private static void UpdateBuildSettings()
        {
            var ordered = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(Sprint1SceneSetup.BootScenePath, true),
                new EditorBuildSettingsScene(Sprint1SceneSetup.ProfileSelectScenePath, true),
                new EditorBuildSettingsScene(KidHubScenePath, true),
                new EditorBuildSettingsScene(CardsScenePath, true),
                new EditorBuildSettingsScene(MagicBoxScenePath, true),
                new EditorBuildSettingsScene(BuildActionScenePath, true),
                new EditorBuildSettingsScene(StoriesScenePath, true)
            };

            var known = new HashSet<string>
            {
                Sprint1SceneSetup.BootScenePath,
                Sprint1SceneSetup.ProfileSelectScenePath,
                KidHubScenePath,
                CardsScenePath,
                MagicBoxScenePath,
                BuildActionScenePath,
                StoriesScenePath,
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

        private static BuildActionTileEntry Tile(
            string id,
            string displayWord,
            string spokenPhrase,
            BuildActionSlotRole role,
            string cardFile,
            Color color,
            string characterId = null,
            CharacterAction anim = CharacterAction.Talk,
            FaceExpression face = FaceExpression.Feliz,
            string[] sensible = null,
            bool isEmotion = false,
            string connector = "",
            string[] compatibleExtras = null,
            bool isFeminine = false,
            string femininePhrase = null)
        {
            return new BuildActionTileEntry
            {
                id = id,
                displayWord = displayWord,
                spokenPhrase = spokenPhrase,
                role = role,
                icon = LoadCardSprite(cardFile),
                accentColor = color,
                characterId = characterId,
                characterAction = anim,
                expression = face,
                objectConnector = connector ?? string.Empty,
                sensibleObjectIds = sensible,
                compatibleExtraIds = compatibleExtras,
                isEmotionModifier = isEmotion,
                isFeminineSubject = isFeminine,
                feminineSpokenPhrase = femininePhrase
            };
        }

        private static StoryChoiceOption Opt(string id, string word, string cardFile, bool isCorrect, string feedback)
        {
            return new StoryChoiceOption
            {
                id = id,
                displayWord = word,
                icon = LoadCardSprite(cardFile),
                isCorrect = isCorrect,
                gentleFeedback = feedback
            };
        }

        private static Sprite LoadCardSprite(string fileName) =>
            AssetDatabase.LoadAssetAtPath<Sprite>(CardsArtDir + fileName);

        private static CharacterDefinitionSO[] LoadCastDefinitions()
        {
            var list = new List<CharacterDefinitionSO>();
            string[] paths = { PerritoAssetPath, NinoAssetPath, NinaAssetPath };
            foreach (string p in paths)
            {
                var def = AssetDatabase.LoadAssetAtPath<CharacterDefinitionSO>(p);
                if (def != null) list.Add(def);
            }
            return list.ToArray();
        }

        private static Image CreateCenteredImage(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.preserveAspect = true;
            img.raycastTarget = false;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return img;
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

        private static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta)
            => Sprint1SceneSetup.SetRect(rt, anchorMin, anchorMax, anchoredPos, sizeDelta);

        private static bool ContainsFillerSound(string text)
        {
            return !string.IsNullOrEmpty(text) && text.IndexOf("guau", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException("[Sprint4 SelfCheck] " + message);
            }
        }
    }
}
