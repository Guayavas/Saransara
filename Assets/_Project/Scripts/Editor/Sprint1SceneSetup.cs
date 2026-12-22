using System;
using System.Collections.Generic;
using System.IO;
using HablaConmigo.Caregiver;
using HablaConmigo.Core;
using HablaConmigo.Data;
using HablaConmigo.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HablaConmigo.Editor
{
    public static class Sprint1SceneSetup
    {
        internal const string ScenesDir = "Assets/_Project/Scenes";
        internal const string ConfigDir = "Assets/_Project/Data/Config";
        internal const string BootScenePath = ScenesDir + "/00_Boot.unity";
        internal const string ProfileSelectScenePath = ScenesDir + "/01_ProfileSelect.unity";
        internal const string SensoryAssetPath = ConfigDir + "/SensoryPresets.asset";
        internal const string QualityAssetPath = ConfigDir + "/QualityProfiles.asset";

        private const string FallbackTmpFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        // Warm palette (GuiaInicial.md Section 4 — no pure #FFFFFF).
        internal static readonly Color BgCream = Hex("#F7F4EC");
        internal static readonly Color CardSurface = Hex("#EFEADF");
        internal static readonly Color InputSurface = Hex("#FBF9F4");
        internal static readonly Color SkyPastel = Hex("#CFE9F7");
        internal static readonly Color CalmBlue = Hex("#4A90E2");
        internal static readonly Color SuccessGreen = Hex("#5CC489");
        internal static readonly Color RewardAmber = Hex("#F6B84C");
        internal static readonly Color SoftCoral = Hex("#F28C7D");
        internal static readonly Color TextMain = Hex("#2C3A47");
        internal static readonly Color TextMuted = Hex("#5C6B78");
        internal static readonly Color TextLight = Hex("#F7F4EC");
        internal static readonly Color BackdropDim = new Color(0.173f, 0.227f, 0.278f, 0.58f);

        private static TMP_FontAsset _cachedTmpFont;

        [MenuItem("HablaConmigo/Sprint 1/Crear y Configurar Escenas")]
        public static void CreateAndConfigureScenes()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            EnsureFolder(ScenesDir);
            EnsureFolder(ConfigDir);

            SensoryPresetsSO sensory = GetOrCreateAsset<SensoryPresetsSO>(SensoryAssetPath);
            QualityProfilesSO quality = GetOrCreateAsset<QualityProfilesSO>(QualityAssetPath);
            Sprint2ArtGenerator.EnsureStarSprites(out Sprite filledStar, out Sprite emptyStar);

            BuildBootScene(quality, sensory);
            BuildProfileSelectScene(filledStar, emptyStar);
            UpdateBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorSceneManager.OpenScene(BootScenePath, OpenSceneMode.Single);
            RunSelfCheck();

            EditorUtility.DisplayDialog(
                "Habla Conmigo — Sprint 1",
                "Escenas 00_Boot y 01_ProfileSelect creadas con TextMeshPro y estrellas en sprite.\n\n" +
                "Presiona Play desde 00_Boot para probar el flujo.",
                "Listo");
        }

        [MenuItem("HablaConmigo/Sprint 1/Ejecutar Auto-Verificación")]
        public static void RunSelfCheck()
        {
            Assert(ParentalSecurity.IsValidPin("1234"), "PIN 1234 debería ser válido.");
            Assert(!ParentalSecurity.IsValidPin("123"), "PIN de 3 dígitos no debería ser válido.");
            Assert(!ParentalSecurity.IsValidPin("12a4"), "PIN con letras no debería ser válido.");

            string normalized = ParentalSecurity.NormalizeAnswer("  Lulú   Pérez  ");
            Assert(normalized == "lulu perez", $"Normalización inesperada: '{normalized}'");

            string salt = ParentalSecurity.GenerateSalt();
            string pinHash = ParentalSecurity.ComputeHash(salt, "4321");
            Assert(ParentalSecurity.VerifyHash(salt, "4321", pinHash), "Hash de PIN correcto falló.");
            Assert(!ParentalSecurity.VerifyHash(salt, "0000", pinHash), "Hash de PIN incorrecto no debería coincidir.");

            string tmpDir = Path.Combine(Path.GetTempPath(), "habla_conmigo_selfcheck_" + Guid.NewGuid().ToString("N"));
            try
            {
                var storage = new LocalStorageService(tmpDir);
                var profiles = storage.LoadProfiles();
                profiles.profiles.Add(new ChildProfileData
                {
                    id = "p1",
                    displayName = "Sofía",
                    starLevel = StarLevel.TwoStars,
                    sensoryMode = SensoryMode.Equilibrado,
                    selectedCharacterId = "nina",
                    createdAtUtc = DateTime.UtcNow.ToString("o")
                });
                profiles.lastSelectedProfileId = "p1";
                storage.SaveProfiles(profiles);

                var loadedProfiles = storage.LoadProfiles();
                Assert(loadedProfiles.profiles.Count == 1
                    && loadedProfiles.profiles[0].displayName == "Sofía"
                    && loadedProfiles.profiles[0].selectedCharacterId == "nina",
                    "Round-trip de profiles.json falló.");

                var config = storage.LoadParentalConfig();
                config.hasSeenCaregiverGuide = true;
                config.hasPinConfigured = true;
                config.salt = salt;
                config.pinHash = pinHash;
                storage.SaveParentalConfig(config);

                var loadedConfig = storage.LoadParentalConfig();
                Assert(loadedConfig.hasSeenCaregiverGuide && loadedConfig.hasPinConfigured && loadedConfig.pinHash == pinHash,
                    "Round-trip de parental_config.json falló.");

                var reloadedForGuide = storage.LoadParentalConfig();
                reloadedForGuide.hasSeenCaregiverGuide = true;
                storage.SaveParentalConfig(reloadedForGuide);
                var afterGuideSave = storage.LoadParentalConfig();
                Assert(afterGuideSave.hasPinConfigured && afterGuideSave.pinHash == pinHash && afterGuideSave.salt == salt,
                    "Guardar guía inicial sobrescribió el PIN configurado.");
            }
            finally
            {
                if (Directory.Exists(tmpDir))
                {
                    Directory.Delete(tmpDir, true);
                }
            }

            Debug.Log("[HablaConmigo] Auto-verificación Sprint 1 OK.");
        }

        internal const string BootSplashAssetPath = "Assets/_Project/Art/Images/FondoInicio.jpeg";

        internal static Sprite EnsureBootSplashSprite()
        {
            var importer = AssetImporter.GetAtPath(BootSplashAssetPath) as TextureImporter;
            if (importer != null)
            {
                bool changed = false;
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    changed = true;
                }
                if (importer.mipmapEnabled)
                {
                    importer.mipmapEnabled = false;
                    changed = true;
                }
                if (importer.maxTextureSize != 2048)
                {
                    importer.maxTextureSize = 2048;
                    changed = true;
                }
                if (changed)
                {
                    importer.SaveAndReimport();
                }
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(BootSplashAssetPath);
        }

        internal static void BuildBootScene(QualityProfilesSO quality, SensoryPresetsSO sensory)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCamera();

            Sprite splashSprite = EnsureBootSplashSprite();
            Sprite roundedCard = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/UI_RoundedCard.png");

            var canvas = CreateCanvas("BootCanvas");
            var bg = CreatePanel("Background", canvas.transform, BgCream);
            bg.AddComponent<RectMask2D>();
            Stretch(bg.GetComponent<RectTransform>());

            if (splashSprite != null)
            {
                var splashGo = new GameObject("SplashImage", typeof(RectTransform), typeof(Image), typeof(AspectRatioFitter));
                splashGo.transform.SetParent(bg.transform, false);
                var splashImg = splashGo.GetComponent<Image>();
                splashImg.sprite = splashSprite;
                splashImg.raycastTarget = false;
                var arf = splashGo.GetComponent<AspectRatioFitter>();
                arf.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                arf.aspectRatio = splashSprite.rect.height > 0f
                    ? splashSprite.rect.width / splashSprite.rect.height
                    : 16f / 9f;
                Stretch(splashGo.GetComponent<RectTransform>());
            }

            var safeGo = new GameObject("SafeAreaRoot", typeof(RectTransform), typeof(SafeAreaFitter));
            safeGo.transform.SetParent(canvas.transform, false);
            Stretch(safeGo.GetComponent<RectTransform>());

            // Bottom loading pill with rounded progress slider and percentage readout.
            var pill = CreatePanel("LoadingPill", safeGo.transform, new Color(0.969f, 0.957f, 0.925f, 0.92f), roundedCard);
            var pillRt = pill.GetComponent<RectTransform>();
            pillRt.anchorMin = new Vector2(0.5f, 0f);
            pillRt.anchorMax = new Vector2(0.5f, 0f);
            pillRt.pivot = new Vector2(0.5f, 0f);
            pillRt.anchoredPosition = new Vector2(0f, 26f);
            pillRt.sizeDelta = new Vector2(680f, 64f);

            var sliderGo = new GameObject("LoadingSlider", typeof(RectTransform), typeof(Slider));
            sliderGo.transform.SetParent(pill.transform, false);
            var sRt = sliderGo.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0f, 0.5f);
            sRt.anchorMax = new Vector2(1f, 0.5f);
            sRt.offsetMin = new Vector2(28f, -14f);
            sRt.offsetMax = new Vector2(-116f, 14f);

            var track = CreatePanel("Track", sliderGo.transform, Hex("#DFD8C8"), roundedCard);
            Stretch(track.GetComponent<RectTransform>());
            track.GetComponent<Image>().raycastTarget = false;

            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(sliderGo.transform, false);
            Stretch(fillArea.GetComponent<RectTransform>());

            var fill = CreatePanel("Fill", fillArea.transform, SuccessGreen, roundedCard);
            var fillRt = fill.GetComponent<RectTransform>();
            fillRt.anchorMin = new Vector2(0f, 0f);
            fillRt.anchorMax = new Vector2(0f, 1f);
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            fill.GetComponent<Image>().raycastTarget = false;

            var slider = sliderGo.GetComponent<Slider>();
            slider.interactable = false;
            slider.transition = Selectable.Transition.None;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0f;
            slider.fillRect = fillRt;

            var pctText = CreateTmpText("LoadingPercentText", pill.transform, "0%", 28f, FontStyles.Bold, TextMain, TextAlignmentOptions.MidlineRight);
            var pctRt = pctText.rectTransform;
            pctRt.anchorMin = new Vector2(1f, 0.5f);
            pctRt.anchorMax = new Vector2(1f, 0.5f);
            pctRt.pivot = new Vector2(1f, 0.5f);
            pctRt.anchoredPosition = new Vector2(-24f, 0f);
            pctRt.sizeDelta = new Vector2(82f, 44f);

            var bootGo = new GameObject("AppBootstrap");
            var bootstrap = bootGo.AddComponent<AppBootstrap>();
            var so = new SerializedObject(bootstrap);
            SetObj(so, "qualityProfiles", quality);
            SetObj(so, "sensoryPresets", sensory);
            SetBool(so, "autoLoadProfileSelectOnBoot", true);
            SetObj(so, "bootProgressSlider", slider);
            SetObj(so, "bootProgressText", pctText);
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, BootScenePath);
        }

        internal static void BuildProfileSelectScene(Sprite filledStar, Sprite emptyStar)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCamera();
            CreateEventSystem();

            var canvas = CreateCanvas("ProfileSelectCanvas");
            var bg = CreatePanel("Background", canvas.transform, BgCream);
            Stretch(bg.GetComponent<RectTransform>());

            // Top bar
            var topBar = CreatePanel("TopBar", bg.transform, SkyPastel);
            var topBarRect = topBar.GetComponent<RectTransform>();
            topBarRect.anchorMin = new Vector2(0f, 1f);
            topBarRect.anchorMax = new Vector2(1f, 1f);
            topBarRect.pivot = new Vector2(0.5f, 1f);
            topBarRect.anchoredPosition = Vector2.zero;
            topBarRect.sizeDelta = new Vector2(0f, 124f);

            var titleText = CreateTmpText("HeaderTitle", topBar.transform, "Habla Conmigo - ¿Quién va a jugar hoy?", 42f, FontStyles.Bold, TextMain, TextAlignmentOptions.MidlineLeft);
            var titleRect = titleText.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 0f);
            titleRect.anchorMax = new Vector2(0.76f, 1f);
            titleRect.offsetMin = new Vector2(48f, 0f);
            titleRect.offsetMax = new Vector2(0f, 0f);

            var caregiverBtn = CreateCooldownButton("CaregiverZoneButton", topBar.transform, "Zona Cuidador", TextMuted, TextLight, 24f);
            var cgRect = caregiverBtn.GetComponent<RectTransform>();
            cgRect.anchorMin = new Vector2(1f, 0.5f);
            cgRect.anchorMax = new Vector2(1f, 0.5f);
            cgRect.pivot = new Vector2(1f, 0.5f);
            cgRect.anchoredPosition = new Vector2(-40f, 0f);
            cgRect.sizeDelta = new Vector2(260f, 68f);

            // Status banner
            var statusBanner = CreateTmpText("StatusBannerText", bg.transform, "Elige tu perfil o crea uno nuevo.", 30f, FontStyles.Normal, TextMuted, TextAlignmentOptions.Center);
            var sbRect = statusBanner.rectTransform;
            sbRect.anchorMin = new Vector2(0f, 1f);
            sbRect.anchorMax = new Vector2(1f, 1f);
            sbRect.pivot = new Vector2(0.5f, 1f);
            sbRect.anchoredPosition = new Vector2(0f, -150f);
            sbRect.sizeDelta = new Vector2(-120f, 56f);

            // Horizontal ScrollRect for profiles
            var scrollGo = CreatePanel("ProfilesScrollView", bg.transform, new Color(0f, 0f, 0f, 0f));
            var scrollRectComp = scrollGo.AddComponent<ScrollRect>();
            scrollRectComp.horizontal = true;
            scrollRectComp.vertical = false;
            scrollRectComp.movementType = ScrollRect.MovementType.Clamped;
            var scrollRt = scrollGo.GetComponent<RectTransform>();
            scrollRt.anchorMin = new Vector2(0f, 0f);
            scrollRt.anchorMax = new Vector2(1f, 1f);
            scrollRt.offsetMin = new Vector2(56f, 168f);
            scrollRt.offsetMax = new Vector2(-56f, -226f);

            var viewportGo = CreatePanel("Viewport", scrollGo.transform, new Color(0f, 0f, 0f, 0f));
            viewportGo.AddComponent<RectMask2D>();
            Stretch(viewportGo.GetComponent<RectTransform>());
            scrollRectComp.viewport = viewportGo.GetComponent<RectTransform>();

            var contentGo = new GameObject("Content", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(viewportGo.transform, false);
            var contentRt = contentGo.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 0.5f);
            contentRt.anchorMax = new Vector2(0f, 0.5f);
            contentRt.pivot = new Vector2(0f, 0.5f);
            contentRt.anchoredPosition = Vector2.zero;
            contentRt.sizeDelta = new Vector2(0f, 556f);
            var hlg = contentGo.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 32f;
            hlg.padding = new RectOffset(28, 28, 16, 16);
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            var csf = contentGo.GetComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            csf.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
            scrollRectComp.content = contentRt;

            var cardTemplate = BuildProfileCardTemplate(contentGo.transform, filledStar, emptyStar);
            cardTemplate.gameObject.SetActive(false);

            var emptyText = CreateTmpText("EmptyStateText", scrollGo.transform, "Crea el primer perfil para empezar a jugar.", 38f, FontStyles.Bold, TextMuted, TextAlignmentOptions.Center);
            Stretch(emptyText.rectTransform);

            var createBtn = CreateCooldownButton("OpenCreateProfileButton", bg.transform, "+ Crear Perfil", SuccessGreen, TextLight, 34f);
            var createBtnRt = createBtn.GetComponent<RectTransform>();
            createBtnRt.anchorMin = new Vector2(0.5f, 0f);
            createBtnRt.anchorMax = new Vector2(0.5f, 0f);
            createBtnRt.pivot = new Vector2(0.5f, 0f);
            createBtnRt.anchoredPosition = new Vector2(0f, 44f);
            createBtnRt.sizeDelta = new Vector2(440f, 96f);

            var createModal = BuildCreateProfileModal(
                canvas.transform,
                filledStar,
                emptyStar,
                out var createModalTitle,
                out var newNameInput,
                out var newStar1,
                out var newStar2,
                out var newStar3,
                out var createFeedback,
                out var createConfirm,
                out var createCancel);
            createModal.SetActive(false);

            var deleteModal = BuildDeleteProfileModal(
                canvas.transform,
                out var deleteMessage,
                out var deleteConfirm,
                out var deleteCancel);
            deleteModal.SetActive(false);

            var guideModal = BuildCaregiverGuideModal(canvas.transform, out var guideConfirmBtn);
            guideModal.SetActive(false);

            var gateController = BuildParentalGateOverlay(canvas.transform);

            var controllerGo = new GameObject("ProfileSelectController");
            var controller = controllerGo.AddComponent<ProfileSelectController>();
            var so = new SerializedObject(controller);
            SetObj(so, "guideModalRoot", guideModal);
            SetObj(so, "guideConfirmButton", guideConfirmBtn);
            SetObj(so, "profileListContainer", contentGo.transform);
            SetObj(so, "profileCardTemplate", cardTemplate);
            SetObj(so, "emptyStateText", emptyText);
            SetObj(so, "statusBannerText", statusBanner);
            SetObj(so, "openCreateProfileButton", createBtn);
            SetObj(so, "caregiverZoneButton", caregiverBtn);
            SetObj(so, "createModalRoot", createModal);
            SetObj(so, "createModalTitleText", createModalTitle);
            SetObj(so, "newProfileNameInput", newNameInput);
            SetObj(so, "newStar1Button", newStar1);
            SetObj(so, "newStar2Button", newStar2);
            SetObj(so, "newStar3Button", newStar3);
            SetObj(so, "createFeedbackText", createFeedback);
            SetObj(so, "createConfirmButton", createConfirm);
            SetObj(so, "createCancelButton", createCancel);
            SetObj(so, "deleteModalRoot", deleteModal);
            SetObj(so, "deleteMessageText", deleteMessage);
            SetObj(so, "deleteConfirmButton", deleteConfirm);
            SetObj(so, "deleteCancelButton", deleteCancel);
            SetObj(so, "parentalGate", gateController);
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ProfileSelectScenePath);
        }

        private static ProfileCardView BuildProfileCardTemplate(Transform parent, Sprite filledStar, Sprite emptyStar)
        {
            var cardGo = CreatePanel("ProfileCardTemplate", parent, CardSurface);
            var cardRt = cardGo.GetComponent<RectTransform>();
            cardRt.sizeDelta = new Vector2(420f, 524f);
            var cardBg = cardGo.GetComponent<Image>();

            var nameText = CreateTmpText("NameText", cardGo.transform, "Nombre", 42f, FontStyles.Bold, TextMain, TextAlignmentOptions.Center);
            SetRect(nameText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(372f, 68f));

            var starIndicator = CreateStarIndicator("StarIndicator", cardGo.transform, filledStar, emptyStar, 1, 36f, 8f, false);
            SetRect(starIndicator.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -118f), new Vector2(160f, 44f));

            var summaryText = CreateTmpText("StarSummaryText", cardGo.transform, "Nivel 1 - Exploro", 26f, FontStyles.Normal, TextMuted, TextAlignmentOptions.Center);
            SetRect(summaryText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -162f), new Vector2(372f, 40f));

            var starRowLabel = CreateTmpText("StarRowLabel", cardGo.transform, "Nivel comunicativo:", 21f, FontStyles.Normal, TextMuted, TextAlignmentOptions.Center);
            SetRect(starRowLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -208f), new Vector2(372f, 32f));

            var s1 = CreateStarLevelButton("Star1Button", cardGo.transform, filledStar, emptyStar, 1, RewardAmber, new Vector2(108f, 74f), null);
            SetRect(s1.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-120f, -268f), new Vector2(108f, 74f));

            var s2 = CreateStarLevelButton("Star2Button", cardGo.transform, filledStar, emptyStar, 2, CardSurface, new Vector2(108f, 74f), null);
            SetRect(s2.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -268f), new Vector2(108f, 74f));

            var s3 = CreateStarLevelButton("Star3Button", cardGo.transform, filledStar, emptyStar, 3, CardSurface, new Vector2(108f, 74f), null);
            SetRect(s3.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(120f, -268f), new Vector2(108f, 74f));

            var playBtn = CreateCooldownButton("SelectButton", cardGo.transform, "Jugar", CalmBlue, TextLight, 32f);
            SetRect(playBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 122f), new Vector2(340f, 76f));
            var playLabel = playBtn.GetComponentInChildren<TextMeshProUGUI>();

            var editBtn = CreateCooldownButton("EditButton", cardGo.transform, "Editar", TextMuted, TextLight, 22f);
            SetRect(editBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-89f, 44f), new Vector2(162f, 52f));

            var deleteBtn = CreateCooldownButton("DeleteButton", cardGo.transform, "Eliminar", SoftCoral, TextLight, 22f);
            SetRect(deleteBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(89f, 44f), new Vector2(162f, 52f));

            var view = cardGo.AddComponent<ProfileCardView>();
            var so = new SerializedObject(view);
            SetObj(so, "cardBackground", cardBg);
            SetObj(so, "nameText", nameText);
            SetObj(so, "starIndicator", starIndicator);
            SetObj(so, "starSummaryText", summaryText);
            SetObj(so, "selectButton", playBtn);
            SetObj(so, "selectButtonLabel", playLabel);
            SetObj(so, "star1Button", s1);
            SetObj(so, "star2Button", s2);
            SetObj(so, "star3Button", s3);
            SetObj(so, "editButton", editBtn);
            SetObj(so, "deleteButton", deleteBtn);
            so.ApplyModifiedPropertiesWithoutUndo();

            return view;
        }

        private static CooldownButton CreateStarLevelButton(
            string name,
            Transform parent,
            Sprite filledStar,
            Sprite emptyStar,
            int starCount,
            Color bgColor,
            Vector2 size,
            string labelText)
        {
            var go = CreatePanel(name, parent, bgColor);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = size;
            var btn = go.AddComponent<CooldownButton>();
            btn.targetGraphic = go.GetComponent<Image>();

            float starSize = string.IsNullOrEmpty(labelText) ? 28f : 26f;
            float yOffset = string.IsNullOrEmpty(labelText) ? 0f : 14f;
            var stars = CreateStarIndicator("Stars", go.transform, filledStar, emptyStar, starCount, starSize, 4f, true, TextMain, TextMuted);
            SetRect(stars.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, yOffset), new Vector2(size.x - 12f, starSize + 4f));

            if (!string.IsNullOrEmpty(labelText))
            {
                var lbl = CreateTmpText("Label", go.transform, labelText, 21f, FontStyles.Bold, TextMain, TextAlignmentOptions.Center);
                SetRect(lbl.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -18f), new Vector2(size.x - 12f, 30f));
            }

            return btn;
        }

        private static GameObject BuildCreateProfileModal(
            Transform parent,
            Sprite filledStar,
            Sprite emptyStar,
            out TextMeshProUGUI titleLabel,
            out TMP_InputField nameInput,
            out CooldownButton star1,
            out CooldownButton star2,
            out CooldownButton star3,
            out TextMeshProUGUI feedback,
            out CooldownButton confirmBtn,
            out CooldownButton cancelBtn)
        {
            var root = CreatePanel("CreateProfileModal", parent, BackdropDim);
            Stretch(root.GetComponent<RectTransform>());

            var card = CreatePanel("Card", root.transform, BgCream);
            SetRect(card.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(920f, 610f));

            var header = CreatePanel("Header", card.transform, SkyPastel);
            var hRt = header.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0f, 1f);
            hRt.anchorMax = new Vector2(1f, 1f);
            hRt.pivot = new Vector2(0.5f, 1f);
            hRt.anchoredPosition = Vector2.zero;
            hRt.sizeDelta = new Vector2(0f, 96f);

            titleLabel = CreateTmpText("Title", header.transform, "Nuevo perfil", 38f, FontStyles.Bold, TextMain, TextAlignmentOptions.Center);
            Stretch(titleLabel.rectTransform);

            var nameLabel = CreateTmpText("NameLabel", card.transform, "Nombre del niño o niña:", 28f, FontStyles.Normal, TextMain, TextAlignmentOptions.MidlineLeft);
            SetRect(nameLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -148f), new Vector2(760f, 44f));

            nameInput = CreateTmpInputField("NewProfileNameInput", card.transform, "Ej. Sofía", TMP_InputField.ContentType.Standard, 24);
            SetRect(nameInput.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -216f), new Vector2(760f, 76f));

            var starsLabel = CreateTmpText("StarsLabel", card.transform, "Nivel inicial por estrellas:", 28f, FontStyles.Normal, TextMain, TextAlignmentOptions.MidlineLeft);
            SetRect(starsLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -296f), new Vector2(760f, 44f));

            star1 = CreateStarLevelButton("NewStar1Button", card.transform, filledStar, emptyStar, 1, RewardAmber, new Vector2(236f, 92f), "Exploro");
            SetRect(star1.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-260f, -376f), new Vector2(236f, 92f));

            star2 = CreateStarLevelButton("NewStar2Button", card.transform, filledStar, emptyStar, 2, CardSurface, new Vector2(236f, 92f), "Construyo");
            SetRect(star2.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -376f), new Vector2(236f, 92f));

            star3 = CreateStarLevelButton("NewStar3Button", card.transform, filledStar, emptyStar, 3, CardSurface, new Vector2(236f, 92f), "Aventurero");
            SetRect(star3.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(260f, -376f), new Vector2(236f, 92f));

            feedback = CreateTmpText("CreateFeedbackText", card.transform, string.Empty, 24f, FontStyles.Normal, SoftCoral, TextAlignmentOptions.Center);
            SetRect(feedback.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 146f), new Vector2(760f, 44f));

            cancelBtn = CreateCooldownButton("CreateCancelButton", card.transform, "Cancelar", SoftCoral, TextLight, 28f);
            SetRect(cancelBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-170f, 68f), new Vector2(280f, 82f));

            confirmBtn = CreateCooldownButton("CreateConfirmButton", card.transform, "Guardar", SuccessGreen, TextLight, 28f);
            SetRect(confirmBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(170f, 68f), new Vector2(280f, 82f));

            return root;
        }

        private static GameObject BuildDeleteProfileModal(
            Transform parent,
            out TextMeshProUGUI messageText,
            out CooldownButton confirmBtn,
            out CooldownButton cancelBtn)
        {
            var root = CreatePanel("DeleteProfileModal", parent, BackdropDim);
            Stretch(root.GetComponent<RectTransform>());

            var card = CreateModalCard("Card", root.transform, "Eliminar perfil", new Vector2(780f, 390f));

            messageText = CreateTmpText(
                "DeleteMessageText",
                card.transform,
                "¿Eliminar este perfil?\nEsta acción no se puede deshacer.",
                28f,
                FontStyles.Normal,
                TextMain,
                TextAlignmentOptions.Center);
            SetRect(messageText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 8f), new Vector2(660f, 120f));

            cancelBtn = CreateCooldownButton("DeleteCancelButton", card.transform, "Cancelar", TextMuted, TextLight, 28f);
            SetRect(cancelBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-165f, 68f), new Vector2(270f, 78f));

            confirmBtn = CreateCooldownButton("DeleteConfirmButton", card.transform, "Eliminar", SoftCoral, TextLight, 28f);
            SetRect(confirmBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(165f, 68f), new Vector2(270f, 78f));

            return root;
        }

        private static GameObject BuildCaregiverGuideModal(Transform parent, out CooldownButton confirmBtn)
        {
            var root = CreatePanel("CaregiverGuideModal", parent, BackdropDim);
            Stretch(root.GetComponent<RectTransform>());

            var card = CreatePanel("Card", root.transform, BgCream);
            SetRect(card.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1340f, 820f));

            var header = CreatePanel("Header", card.transform, SkyPastel);
            var hRt = header.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0f, 1f);
            hRt.anchorMax = new Vector2(1f, 1f);
            hRt.pivot = new Vector2(0.5f, 1f);
            hRt.anchoredPosition = Vector2.zero;
            hRt.sizeDelta = new Vector2(0f, 96f);

            var title = CreateTmpText("Title", header.transform, "Guía breve para cuidadores", 40f, FontStyles.Bold, TextMain, TextAlignmentOptions.Center);
            Stretch(title.rectTransform);

            string bodyContent =
                "- Acompaña la sesión cuando sea posible: nombra, señala y celebra cada intento con calma.\n\n" +
                "- Adapta el nivel con estrellas (1, 2 o 3 estrellas) según la comunicación actual, no por edad.\n\n" +
                "- Sin prisas ni castigos: aquí no hay zumbidos ni pantallas de error agresivas.\n\n" +
                "- Privacidad 100% local: no hay cuentas ni nube; los datos viven únicamente en este dispositivo.";

            var body = CreateTmpText("GuideBodyText", card.transform, bodyContent, 26f, FontStyles.Normal, TextMain, TextAlignmentOptions.TopLeft);
            var bRt = body.rectTransform;
            bRt.anchorMin = new Vector2(0f, 0f);
            bRt.anchorMax = new Vector2(1f, 1f);
            bRt.offsetMin = new Vector2(68f, 308f);
            bRt.offsetMax = new Vector2(-68f, -118f);
            body.lineSpacing = 12f;
            body.overflowMode = TextOverflowModes.Truncate;
            body.enableAutoSizing = true;
            body.fontSizeMin = 18f;
            body.fontSizeMax = 26f;

            var noticeBox = CreatePanel("GuideNoticeBox", card.transform, CardSurface);
            var nbRt = noticeBox.GetComponent<RectTransform>();
            nbRt.anchorMin = new Vector2(0f, 0f);
            nbRt.anchorMax = new Vector2(1f, 0f);
            nbRt.pivot = new Vector2(0.5f, 0f);
            nbRt.offsetMin = new Vector2(68f, 152f);
            nbRt.offsetMax = new Vector2(-68f, 288f);

            var noticeText = CreateTmpText(
                "GuideNoticeText",
                noticeBox.transform,
                "Aviso importante: Habla Conmigo es un complemento educativo de acompañamiento y NO reemplaza la evaluación ni la terapia profesional de lenguaje.",
                25f,
                FontStyles.Bold,
                TextMain,
                TextAlignmentOptions.MidlineLeft);
            var ntRt = noticeText.rectTransform;
            ntRt.anchorMin = Vector2.zero;
            ntRt.anchorMax = Vector2.one;
            ntRt.offsetMin = new Vector2(28f, 14f);
            ntRt.offsetMax = new Vector2(-28f, -14f);
            noticeText.overflowMode = TextOverflowModes.Truncate;
            noticeText.enableAutoSizing = true;
            noticeText.fontSizeMin = 18f;
            noticeText.fontSizeMax = 25f;

            var footer = CreatePanel("Footer", card.transform, CardSurface);
            var fRt = footer.GetComponent<RectTransform>();
            fRt.anchorMin = new Vector2(0f, 0f);
            fRt.anchorMax = new Vector2(1f, 0f);
            fRt.pivot = new Vector2(0.5f, 0f);
            fRt.anchoredPosition = Vector2.zero;
            fRt.sizeDelta = new Vector2(0f, 132f);

            confirmBtn = CreateCooldownButton("GuideConfirmButton", footer.transform, "Entendido", SuccessGreen, TextLight, 32f);
            SetRect(confirmBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 66f), new Vector2(360f, 84f));

            return root;
        }

        internal static ParentalGateController BuildParentalGateOverlay(Transform parent)
        {
            var overlay = CreatePanel("ParentalGateOverlay", parent, BackdropDim);
            Stretch(overlay.GetComponent<RectTransform>());
            overlay.SetActive(false);

            var controller = overlay.AddComponent<ParentalGateController>();

            // 1. Setup panel
            var setupPanel = CreateModalCard("SetupPanel", overlay.transform, "Configurar Zona Cuidador (Offline)", new Vector2(1060f, 840f));
            var setupPinLbl = CreateTmpText("PinLabel", setupPanel.transform, "Crea un PIN de 4 números:", 24f, FontStyles.Normal, TextMain, TextAlignmentOptions.MidlineLeft);
            SetRect(setupPinLbl.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-240f, -126f), new Vector2(420f, 36f));
            var setupPin = CreateTmpInputField("SetupPinInput", setupPanel.transform, "****", TMP_InputField.ContentType.Pin, 4);
            SetRect(setupPin.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-240f, -180f), new Vector2(420f, 64f));

            var setupConfLbl = CreateTmpText("ConfirmLabel", setupPanel.transform, "Repite el PIN:", 24f, FontStyles.Normal, TextMain, TextAlignmentOptions.MidlineLeft);
            SetRect(setupConfLbl.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(240f, -126f), new Vector2(420f, 36f));
            var setupConf = CreateTmpInputField("SetupPinConfirmInput", setupPanel.transform, "****", TMP_InputField.ContentType.Pin, 4);
            SetRect(setupConf.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(240f, -180f), new Vector2(420f, 64f));

            var recoveryNoteBanner = CreatePanel("RecoveryNoteBanner", setupPanel.transform, CardSurface);
            SetRect(recoveryNoteBanner.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -256f), new Vector2(900f, 56f));
            var recoveryNoteText = CreateTmpText(
                "RecoveryNoteText",
                recoveryNoteBanner.transform,
                "Preguntas de recuperación: se usarán únicamente si olvidas tu PIN para poder restablecerlo sin internet.",
                22f,
                FontStyles.Normal,
                TextMain,
                TextAlignmentOptions.Center);
            var rnRt = recoveryNoteText.rectTransform;
            rnRt.anchorMin = Vector2.zero;
            rnRt.anchorMax = Vector2.one;
            rnRt.offsetMin = new Vector2(18f, 6f);
            rnRt.offsetMax = new Vector2(-18f, -6f);
            recoveryNoteText.overflowMode = TextOverflowModes.Truncate;
            recoveryNoteText.enableAutoSizing = true;
            recoveryNoteText.fontSizeMin = 16f;
            recoveryNoteText.fontSizeMax = 22f;

            var setupQ1 = CreateTmpText("SetupQuestion1Label", setupPanel.transform, ParentalConfigData.DefaultQuestion1, 24f, FontStyles.Bold, TextMain, TextAlignmentOptions.MidlineLeft);
            SetRect(setupQ1.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -322f), new Vector2(900f, 40f));
            var setupA1 = CreateTmpInputField("SetupAnswer1Input", setupPanel.transform, "Respuesta 1", TMP_InputField.ContentType.Standard, 64);
            SetRect(setupA1.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -379f), new Vector2(900f, 62f));

            var setupQ2 = CreateTmpText("SetupQuestion2Label", setupPanel.transform, ParentalConfigData.DefaultQuestion2, 24f, FontStyles.Bold, TextMain, TextAlignmentOptions.MidlineLeft);
            SetRect(setupQ2.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -452f), new Vector2(900f, 40f));
            var setupA2 = CreateTmpInputField("SetupAnswer2Input", setupPanel.transform, "Respuesta 2", TMP_InputField.ContentType.Standard, 64);
            SetRect(setupA2.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -509f), new Vector2(900f, 62f));

            var setupFeedback = CreateTmpText("SetupFeedbackText", setupPanel.transform, string.Empty, 24f, FontStyles.Normal, SoftCoral, TextAlignmentOptions.Center);
            SetRect(setupFeedback.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 148f), new Vector2(900f, 46f));

            var setupCancel = CreateCooldownButton("SetupCancelButton", setupPanel.transform, "Cancelar", SoftCoral, TextLight, 28f);
            SetRect(setupCancel.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-180f, 68f), new Vector2(300f, 82f));
            var setupSave = CreateCooldownButton("SetupSaveButton", setupPanel.transform, "Guardar PIN", SuccessGreen, TextLight, 28f);
            SetRect(setupSave.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(180f, 68f), new Vector2(300f, 82f));

            // 2. Unlock panel
            var unlockPanel = CreateModalCard("UnlockPanel", overlay.transform, "Zona Cuidador", new Vector2(760f, 540f));
            var unlockHint = CreateTmpText("UnlockHint", unlockPanel.transform, "Ingresa tu PIN de 4 números:", 28f, FontStyles.Normal, TextMain, TextAlignmentOptions.Center);
            SetRect(unlockHint.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -158f), new Vector2(620f, 48f));
            var unlockPin = CreateTmpInputField("UnlockPinInput", unlockPanel.transform, "****", TMP_InputField.ContentType.Pin, 4);
            if (unlockPin.textComponent is TextMeshProUGUI unlockTmp)
            {
                unlockTmp.alignment = TextAlignmentOptions.Center;
            }
            if (unlockPin.placeholder is TextMeshProUGUI unlockPh)
            {
                unlockPh.alignment = TextAlignmentOptions.Center;
            }
            SetRect(unlockPin.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -236f), new Vector2(320f, 82f));

            var unlockFeedback = CreateTmpText("UnlockFeedbackText", unlockPanel.transform, string.Empty, 24f, FontStyles.Normal, SoftCoral, TextAlignmentOptions.Center);
            SetRect(unlockFeedback.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 200f), new Vector2(640f, 48f));

            var forgotBtn = CreateCooldownButton("ForgotPinButton", unlockPanel.transform, "¿Olvidaste tu PIN?", CardSurface, TextMuted, 22f);
            SetRect(forgotBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 140f), new Vector2(300f, 52f));

            var unlockCancel = CreateCooldownButton("UnlockCancelButton", unlockPanel.transform, "Cancelar", SoftCoral, TextLight, 28f);
            SetRect(unlockCancel.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-160f, 64f), new Vector2(260f, 78f));
            var unlockSubmit = CreateCooldownButton("UnlockSubmitButton", unlockPanel.transform, "Entrar", CalmBlue, TextLight, 28f);
            SetRect(unlockSubmit.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(160f, 64f), new Vector2(260f, 78f));

            // 3. Recovery panel
            var recoveryPanel = CreateModalCard("RecoveryPanel", overlay.transform, "Recuperar PIN sin internet", new Vector2(1040f, 800f));
            var recQ1 = CreateTmpText("RecoveryQuestion1Label", recoveryPanel.transform, ParentalConfigData.DefaultQuestion1, 24f, FontStyles.Bold, TextMain, TextAlignmentOptions.MidlineLeft);
            SetRect(recQ1.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -138f), new Vector2(880f, 44f));
            var recA1 = CreateTmpInputField("RecoveryAnswer1Input", recoveryPanel.transform, "Respuesta 1", TMP_InputField.ContentType.Standard, 64);
            SetRect(recA1.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -198f), new Vector2(880f, 66f));

            var recQ2 = CreateTmpText("RecoveryQuestion2Label", recoveryPanel.transform, ParentalConfigData.DefaultQuestion2, 24f, FontStyles.Bold, TextMain, TextAlignmentOptions.MidlineLeft);
            SetRect(recQ2.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -280f), new Vector2(880f, 44f));
            var recA2 = CreateTmpInputField("RecoveryAnswer2Input", recoveryPanel.transform, "Respuesta 2", TMP_InputField.ContentType.Standard, 64);
            SetRect(recA2.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -340f), new Vector2(880f, 66f));

            var recPinLbl = CreateTmpText("NewPinLabel", recoveryPanel.transform, "Nuevo PIN (4 números):", 24f, FontStyles.Normal, TextMain, TextAlignmentOptions.MidlineLeft);
            SetRect(recPinLbl.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-235f, -424f), new Vector2(410f, 36f));
            var recNewPin = CreateTmpInputField("RecoveryNewPinInput", recoveryPanel.transform, "****", TMP_InputField.ContentType.Pin, 4);
            SetRect(recNewPin.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-235f, -482f), new Vector2(410f, 66f));

            var recConfLbl = CreateTmpText("ConfirmNewPinLabel", recoveryPanel.transform, "Repite el nuevo PIN:", 24f, FontStyles.Normal, TextMain, TextAlignmentOptions.MidlineLeft);
            SetRect(recConfLbl.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(235f, -424f), new Vector2(410f, 36f));
            var recConfPin = CreateTmpInputField("RecoveryConfirmPinInput", recoveryPanel.transform, "****", TMP_InputField.ContentType.Pin, 4);
            SetRect(recConfPin.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(235f, -482f), new Vector2(410f, 66f));

            var recFeedback = CreateTmpText("RecoveryFeedbackText", recoveryPanel.transform, string.Empty, 24f, FontStyles.Normal, SoftCoral, TextAlignmentOptions.Center);
            SetRect(recFeedback.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 152f), new Vector2(880f, 48f));

            var recBack = CreateCooldownButton("RecoveryBackButton", recoveryPanel.transform, "Volver", SoftCoral, TextLight, 28f);
            SetRect(recBack.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-180f, 72f), new Vector2(300f, 82f));
            var recConfirm = CreateCooldownButton("RecoveryConfirmButton", recoveryPanel.transform, "Restablecer PIN", SuccessGreen, TextLight, 26f);
            SetRect(recConfirm.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(180f, 72f), new Vector2(300f, 82f));

            // 4. Unlocked placeholder panel
            var unlockedPanel = CreateModalCard("UnlockedPanel", overlay.transform, "Zona Cuidador desbloqueada", new Vector2(860f, 480f));
            var unlockedInfo = CreateTmpText("UnlockedInfoText", unlockedPanel.transform, "Acceso verificado 100% offline.", 28f, FontStyles.Normal, TextMain, TextAlignmentOptions.Center);
            SetRect(unlockedInfo.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(740f, 140f));

            var reopenGuide = CreateCooldownButton("ReopenGuideButton", unlockedPanel.transform, "Ver guía inicial", CalmBlue, TextLight, 26f);
            SetRect(reopenGuide.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-180f, 76f), new Vector2(300f, 82f));
            var unlockedClose = CreateCooldownButton("UnlockedCloseButton", unlockedPanel.transform, "Volver", SuccessGreen, TextLight, 28f);
            SetRect(unlockedClose.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(180f, 76f), new Vector2(300f, 82f));

            setupPanel.SetActive(false);
            unlockPanel.SetActive(false);
            recoveryPanel.SetActive(false);
            unlockedPanel.SetActive(false);

            var so = new SerializedObject(controller);
            SetObj(so, "overlayRoot", overlay);
            SetObj(so, "setupPanel", setupPanel);
            SetObj(so, "setupPinInput", setupPin);
            SetObj(so, "setupPinConfirmInput", setupConf);
            SetObj(so, "setupQuestion1Label", setupQ1);
            SetObj(so, "setupAnswer1Input", setupA1);
            SetObj(so, "setupQuestion2Label", setupQ2);
            SetObj(so, "setupAnswer2Input", setupA2);
            SetObj(so, "setupFeedbackText", setupFeedback);
            SetObj(so, "setupSaveButton", setupSave);
            SetObj(so, "setupCancelButton", setupCancel);
            SetObj(so, "unlockPanel", unlockPanel);
            SetObj(so, "unlockPinInput", unlockPin);
            SetObj(so, "unlockFeedbackText", unlockFeedback);
            SetObj(so, "unlockSubmitButton", unlockSubmit);
            SetObj(so, "forgotPinButton", forgotBtn);
            SetObj(so, "unlockCancelButton", unlockCancel);
            SetObj(so, "recoveryPanel", recoveryPanel);
            SetObj(so, "recoveryQuestion1Label", recQ1);
            SetObj(so, "recoveryAnswer1Input", recA1);
            SetObj(so, "recoveryQuestion2Label", recQ2);
            SetObj(so, "recoveryAnswer2Input", recA2);
            SetObj(so, "recoveryNewPinInput", recNewPin);
            SetObj(so, "recoveryConfirmPinInput", recConfPin);
            SetObj(so, "recoveryFeedbackText", recFeedback);
            SetObj(so, "recoveryConfirmButton", recConfirm);
            SetObj(so, "recoveryBackButton", recBack);
            SetObj(so, "unlockedPanel", unlockedPanel);
            SetObj(so, "unlockedInfoText", unlockedInfo);
            SetObj(so, "reopenGuideButton", reopenGuide);
            SetObj(so, "unlockedCloseButton", unlockedClose);
            so.ApplyModifiedPropertiesWithoutUndo();

            return controller;
        }

        internal static GameObject CreateModalCard(string name, Transform parent, string titleText, Vector2 size)
        {
            var card = CreatePanel(name, parent, BgCream);
            SetRect(card.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);

            var header = CreatePanel("Header", card.transform, SkyPastel);
            var hRt = header.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0f, 1f);
            hRt.anchorMax = new Vector2(1f, 1f);
            hRt.pivot = new Vector2(0.5f, 1f);
            hRt.anchoredPosition = Vector2.zero;
            hRt.sizeDelta = new Vector2(0f, 96f);

            var title = CreateTmpText("Title", header.transform, titleText, 36f, FontStyles.Bold, TextMain, TextAlignmentOptions.Center);
            Stretch(title.rectTransform);
            return card;
        }

        private static void UpdateBuildSettings()
        {
            var ordered = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(BootScenePath, true),
                new EditorBuildSettingsScene(ProfileSelectScenePath, true)
            };

            foreach (var existing in EditorBuildSettings.scenes)
            {
                if (existing.path == BootScenePath || existing.path == ProfileSelectScenePath)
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

        internal static void CreateCamera()
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = BgCream;
            cam.orthographic = true;
            camGo.AddComponent<AudioListener>();
        }

        internal static void CreateEventSystem()
        {
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<StandaloneInputModule>();
        }

        internal static Canvas CreateCanvas(string name)
        {
            var canvasGo = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        internal static GameObject CreatePanel(string name, Transform parent, Color color, Sprite sprite = null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = color;
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            }
            return go;
        }

        internal static TextMeshProUGUI CreateTmpText(
            string name,
            Transform parent,
            string content,
            float fontSize,
            FontStyles style,
            Color color,
            TextAlignmentOptions align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<TextMeshProUGUI>();
            TMP_FontAsset font = GetTmpFont();
            if (font != null) text.font = font;
            text.text = content;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.color = color;
            text.alignment = align;
            text.enableWordWrapping = true;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = false;
            return text;
        }

        internal static CooldownButton CreateCooldownButton(
            string name,
            Transform parent,
            string label,
            Color bgColor,
            Color textColor,
            float fontSize,
            Sprite sprite = null)
        {
            var go = CreatePanel(name, parent, bgColor, sprite);
            var btn = go.AddComponent<CooldownButton>();
            btn.targetGraphic = go.GetComponent<Image>();

            var text = CreateTmpText("Label", go.transform, label, fontSize, FontStyles.Bold, textColor, TextAlignmentOptions.Center);
            Stretch(text.rectTransform);
            return btn;
        }

        internal static TMP_InputField CreateTmpInputField(
            string name,
            Transform parent,
            string placeholderText,
            TMP_InputField.ContentType contentType,
            int characterLimit)
        {
            var go = CreatePanel(name, parent, InputSurface);
            TMP_FontAsset font = GetTmpFont();

            var viewportGo = new GameObject("Text Area", typeof(RectTransform), typeof(RectMask2D));
            viewportGo.transform.SetParent(go.transform, false);
            var vpRt = viewportGo.GetComponent<RectTransform>();
            vpRt.anchorMin = Vector2.zero;
            vpRt.anchorMax = Vector2.one;
            vpRt.offsetMin = new Vector2(20f, 8f);
            vpRt.offsetMax = new Vector2(-20f, -8f);

            var textComp = CreateTmpText("Text", viewportGo.transform, string.Empty, 28f, FontStyles.Normal, TextMain, TextAlignmentOptions.MidlineLeft);
            if (font != null) textComp.font = font;
            textComp.fontSize = 28f;
            textComp.richText = false;
            textComp.enableWordWrapping = false;
            textComp.overflowMode = TextOverflowModes.Overflow;
            Stretch(textComp.rectTransform);

            var placeholder = CreateTmpText("Placeholder", viewportGo.transform, placeholderText, 28f, FontStyles.Italic, TextMuted, TextAlignmentOptions.MidlineLeft);
            if (font != null) placeholder.font = font;
            placeholder.fontSize = 28f;
            placeholder.enableWordWrapping = false;
            placeholder.overflowMode = TextOverflowModes.Ellipsis;
            Stretch(placeholder.rectTransform);

            var field = go.AddComponent<TMP_InputField>();
            field.targetGraphic = go.GetComponent<Image>();
            field.textViewport = vpRt;
            field.textComponent = textComp;
            field.placeholder = placeholder;
            field.contentType = contentType;
            field.characterLimit = characterLimit;
            field.asteriskChar = '*';
            field.customCaretColor = true;
            field.caretColor = TextMain;
            field.selectionColor = new Color(CalmBlue.r, CalmBlue.g, CalmBlue.b, 0.3f);

            // Avoid TMP 3.0.7 SetGlobalFontAsset/SetGlobalPointSize NullReferenceException in EditMode.
            var fieldSo = new SerializedObject(field);
            var fontProp = fieldSo.FindProperty("m_GlobalFontAsset");
            if (fontProp != null && font != null)
            {
                fontProp.objectReferenceValue = font;
            }
            var pointSizeProp = fieldSo.FindProperty("m_GlobalPointSize");
            if (pointSizeProp != null)
            {
                pointSizeProp.floatValue = 28f;
            }
            fieldSo.ApplyModifiedPropertiesWithoutUndo();

            return field;
        }

        internal static StarIndicatorView CreateStarIndicator(
            string name,
            Transform parent,
            Sprite filledStar,
            Sprite emptyStar,
            int initialStars,
            float starSize,
            float spacing,
            bool hideEmptyStars,
            Color? activeColorOverride = null,
            Color? inactiveColorOverride = null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup));
            go.transform.SetParent(parent, false);
            var hlg = go.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = spacing;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var slots = new UnityEngine.Object[3];
            for (int i = 0; i < 3; i++)
            {
                var starGo = new GameObject($"Star_{i + 1}", typeof(RectTransform), typeof(Image));
                starGo.transform.SetParent(go.transform, false);
                var rt = starGo.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(starSize, starSize);
                var img = starGo.GetComponent<Image>();
                img.preserveAspect = true;
                img.raycastTarget = false;
                img.sprite = filledStar;
                slots[i] = img;
            }

            var indicator = go.AddComponent<StarIndicatorView>();
            var so = new SerializedObject(indicator);
            SetObjArray(so, "starSlots", slots);
            SetObj(so, "filledStarSprite", filledStar);
            SetObj(so, "emptyStarSprite", emptyStar);
            SetBool(so, "hideEmptyStars", hideEmptyStars);
            if (activeColorOverride.HasValue) SetColor(so, "activeColor", activeColorOverride.Value);
            if (inactiveColorOverride.HasValue) SetColor(so, "inactiveColor", inactiveColorOverride.Value);
            so.ApplyModifiedPropertiesWithoutUndo();

            indicator.SetStars(initialStars);
            return indicator;
        }

        internal static TMP_FontAsset GetTmpFont()
        {
            if (_cachedTmpFont != null) return _cachedTmpFont;

            _cachedTmpFont = TMP_Settings.defaultFontAsset;
            if (_cachedTmpFont == null)
            {
                _cachedTmpFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FallbackTmpFontPath);
            }
            if (_cachedTmpFont == null)
            {
                string[] guids = AssetDatabase.FindAssets("t:TMP_FontAsset");
                for (int i = 0; i < guids.Length; i++)
                {
                    string assetPath = AssetDatabase.GUIDToAssetPath(guids[i]);
                    var candidate = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
                    if (candidate != null)
                    {
                        _cachedTmpFont = candidate;
                        break;
                    }
                }
            }
            return _cachedTmpFont;
        }

        internal static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        internal static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
        }

        internal static void SetObj(SerializedObject so, string propName, UnityEngine.Object value)
        {
            var prop = so.FindProperty(propName);
            if (prop == null)
            {
                throw new MissingFieldException($"SerializedProperty '{propName}' no encontrada en '{so.targetObject.GetType().Name}'.");
            }
            prop.objectReferenceValue = value;
        }

        internal static void SetObjArray(SerializedObject so, string propName, UnityEngine.Object[] values)
        {
            var prop = so.FindProperty(propName);
            if (prop == null || !prop.isArray)
            {
                throw new MissingFieldException($"SerializedProperty array '{propName}' no encontrada en '{so.targetObject.GetType().Name}'.");
            }
            prop.arraySize = values != null ? values.Length : 0;
            for (int i = 0; i < prop.arraySize; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
        }

        internal static void SetBool(SerializedObject so, string propName, bool value)
        {
            var prop = so.FindProperty(propName);
            if (prop == null)
            {
                throw new MissingFieldException($"SerializedProperty '{propName}' no encontrada en '{so.targetObject.GetType().Name}'.");
            }
            prop.boolValue = value;
        }

        internal static void SetColor(SerializedObject so, string propName, Color value)
        {
            var prop = so.FindProperty(propName);
            if (prop == null)
            {
                throw new MissingFieldException($"SerializedProperty '{propName}' no encontrada en '{so.targetObject.GetType().Name}'.");
            }
            prop.colorValue = value;
        }

        internal static T GetOrCreateAsset<T>(string path) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;

            var instance = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(instance, path);
            return instance;
        }

        internal static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath)) return;
            string[] parts = assetPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }

        internal static Color Hex(string hex)
        {
            if (ColorUtility.TryParseHtmlString(hex, out var color)) return color;
            return BgCream;
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException("[Sprint1 SelfCheck] " + message);
            }
        }
    }
}
