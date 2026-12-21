using System;
using System.Collections.Generic;
using System.IO;
using HablaConmigo.Caregiver;
using HablaConmigo.Core;
using HablaConmigo.Data;
using HablaConmigo.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HablaConmigo.Editor
{
    public static class Sprint1SceneSetup
    {
        private const string ScenesDir = "Assets/_Project/Scenes";
        private const string ConfigDir = "Assets/_Project/Data/Config";
        private const string BootScenePath = ScenesDir + "/00_Boot.unity";
        private const string ProfileSelectScenePath = ScenesDir + "/01_ProfileSelect.unity";
        private const string SensoryAssetPath = ConfigDir + "/SensoryPresets.asset";
        private const string QualityAssetPath = ConfigDir + "/QualityProfiles.asset";

        // Warm palette (GuiaInicial.md Section 4 — no pure #FFFFFF).
        private static readonly Color BgCream = Hex("#F7F4EC");
        private static readonly Color CardSurface = Hex("#EFEADF");
        private static readonly Color InputSurface = Hex("#FBF9F4");
        private static readonly Color SkyPastel = Hex("#CFE9F7");
        private static readonly Color CalmBlue = Hex("#4A90E2");
        private static readonly Color SuccessGreen = Hex("#5CC489");
        private static readonly Color RewardAmber = Hex("#F6B84C");
        private static readonly Color SoftCoral = Hex("#F28C7D");
        private static readonly Color TextMain = Hex("#2C3A47");
        private static readonly Color TextMuted = Hex("#5C6B78");
        private static readonly Color TextLight = Hex("#F7F4EC");
        private static readonly Color BackdropDim = new Color(0.173f, 0.227f, 0.278f, 0.58f);

        private static Font _cachedFont;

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

            BuildBootScene(quality, sensory);
            BuildProfileSelectScene();
            UpdateBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorSceneManager.OpenScene(BootScenePath, OpenSceneMode.Single);
            RunSelfCheck();

            EditorUtility.DisplayDialog(
                "Habla Conmigo — Sprint 1",
                "Escenas 00_Boot y 01_ProfileSelect creadas, conectadas y agregadas a Build Settings.\n\n" +
                "Presiona Play desde 00_Boot para probar el flujo completo.",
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
                    createdAtUtc = DateTime.UtcNow.ToString("o")
                });
                profiles.lastSelectedProfileId = "p1";
                storage.SaveProfiles(profiles);

                var loadedProfiles = storage.LoadProfiles();
                Assert(loadedProfiles.profiles.Count == 1 && loadedProfiles.profiles[0].displayName == "Sofía",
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

                // Regression check: re-saving guide flag via reload must preserve configured PIN.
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

        private static void BuildBootScene(QualityProfilesSO quality, SensoryPresetsSO sensory)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCamera();

            var bootGo = new GameObject("AppBootstrap");
            var bootstrap = bootGo.AddComponent<AppBootstrap>();
            var so = new SerializedObject(bootstrap);
            SetObj(so, "qualityProfiles", quality);
            SetObj(so, "sensoryPresets", sensory);
            SetBool(so, "autoLoadProfileSelectOnBoot", true);
            so.ApplyModifiedPropertiesWithoutUndo();

            var canvas = CreateCanvas("BootCanvas");
            var bg = CreatePanel("Background", canvas.transform, BgCream);
            Stretch(bg.GetComponent<RectTransform>());

            var title = CreateText("Title", bg.transform, "Habla Conmigo", 72, FontStyle.Bold, TextMain, TextAnchor.MiddleCenter);
            SetRect(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 36f), new Vector2(900f, 110f));

            var sub = CreateText("LoadingText", bg.transform, "Cargando...", 34, FontStyle.Normal, TextMuted, TextAnchor.MiddleCenter);
            SetRect(sub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -44f), new Vector2(600f, 60f));

            EditorSceneManager.SaveScene(scene, BootScenePath);
        }

        private static void BuildProfileSelectScene()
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

            var titleText = CreateText("HeaderTitle", topBar.transform, "Habla Conmigo — ¿Quién va a jugar hoy?", 42, FontStyle.Bold, TextMain, TextAnchor.MiddleLeft);
            var titleRect = titleText.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 0f);
            titleRect.anchorMax = new Vector2(0.76f, 1f);
            titleRect.offsetMin = new Vector2(48f, 0f);
            titleRect.offsetMax = new Vector2(0f, 0f);

            var caregiverBtn = CreateCooldownButton("CaregiverZoneButton", topBar.transform, "Zona Cuidador", TextMuted, TextLight, 24);
            var cgRect = caregiverBtn.GetComponent<RectTransform>();
            cgRect.anchorMin = new Vector2(1f, 0.5f);
            cgRect.anchorMax = new Vector2(1f, 0.5f);
            cgRect.pivot = new Vector2(1f, 0.5f);
            cgRect.anchoredPosition = new Vector2(-40f, 0f);
            cgRect.sizeDelta = new Vector2(260f, 68f);

            // Status banner
            var statusBanner = CreateText("StatusBannerText", bg.transform, "Elige tu perfil o crea uno nuevo.", 30, FontStyle.Normal, TextMuted, TextAnchor.MiddleCenter);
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
            contentRt.sizeDelta = new Vector2(0f, 520f);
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

            // Profile card template (inside Content, initially disabled)
            var cardTemplate = BuildProfileCardTemplate(contentGo.transform);
            cardTemplate.gameObject.SetActive(false);

            // Empty state label
            var emptyText = CreateText("EmptyStateText", scrollGo.transform, "Crea el primer perfil para empezar a jugar.", 38, FontStyle.Bold, TextMuted, TextAnchor.MiddleCenter);
            Stretch(emptyText.rectTransform);

            // Bottom action bar
            var createBtn = CreateCooldownButton("OpenCreateProfileButton", bg.transform, "+ Crear Perfil", SuccessGreen, TextLight, 34);
            var createBtnRt = createBtn.GetComponent<RectTransform>();
            createBtnRt.anchorMin = new Vector2(0.5f, 0f);
            createBtnRt.anchorMax = new Vector2(0.5f, 0f);
            createBtnRt.pivot = new Vector2(0.5f, 0f);
            createBtnRt.anchoredPosition = new Vector2(0f, 44f);
            createBtnRt.sizeDelta = new Vector2(440f, 96f);

            // Create Profile Modal
            var createModal = BuildCreateProfileModal(canvas.transform, out var newNameInput, out var newStar1, out var newStar2, out var newStar3, out var createFeedback, out var createConfirm, out var createCancel);
            createModal.SetActive(false);

            // First-Time Caregiver Guide Modal
            var guideModal = BuildCaregiverGuideModal(canvas.transform, out var guideConfirmBtn);
            guideModal.SetActive(false);

            // Parental Gate Overlay
            var gateController = BuildParentalGateOverlay(canvas.transform);

            // Controller object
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
            SetObj(so, "newProfileNameInput", newNameInput);
            SetObj(so, "newStar1Button", newStar1);
            SetObj(so, "newStar2Button", newStar2);
            SetObj(so, "newStar3Button", newStar3);
            SetObj(so, "createFeedbackText", createFeedback);
            SetObj(so, "createConfirmButton", createConfirm);
            SetObj(so, "createCancelButton", createCancel);
            SetObj(so, "parentalGate", gateController);
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ProfileSelectScenePath);
        }

        private static ProfileCardView BuildProfileCardTemplate(Transform parent)
        {
            var cardGo = CreatePanel("ProfileCardTemplate", parent, CardSurface);
            var cardRt = cardGo.GetComponent<RectTransform>();
            cardRt.sizeDelta = new Vector2(420f, 470f);
            var cardBg = cardGo.GetComponent<Image>();

            var nameText = CreateText("NameText", cardGo.transform, "Nombre", 44, FontStyle.Bold, TextMain, TextAnchor.MiddleCenter);
            SetRect(nameText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -72f), new Vector2(372f, 80f));

            var summaryText = CreateText("StarSummaryText", cardGo.transform, "★ Exploro", 28, FontStyle.Normal, TextMuted, TextAnchor.MiddleCenter);
            SetRect(summaryText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -138f), new Vector2(372f, 48f));

            var starRowLabel = CreateText("StarRowLabel", cardGo.transform, "Nivel comunicativo:", 22, FontStyle.Normal, TextMuted, TextAnchor.MiddleCenter);
            SetRect(starRowLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -196f), new Vector2(372f, 36f));

            var s1 = CreateCooldownButton("Star1Button", cardGo.transform, "★", RewardAmber, TextMain, 28);
            SetRect(s1.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-120f, -264f), new Vector2(104f, 76f));

            var s2 = CreateCooldownButton("Star2Button", cardGo.transform, "★★", CardSurface, TextMain, 28);
            SetRect(s2.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -264f), new Vector2(104f, 76f));

            var s3 = CreateCooldownButton("Star3Button", cardGo.transform, "★★★", CardSurface, TextMain, 26);
            SetRect(s3.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(120f, -264f), new Vector2(104f, 76f));

            var playBtn = CreateCooldownButton("SelectButton", cardGo.transform, "Jugar", CalmBlue, TextLight, 34);
            SetRect(playBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 78f), new Vector2(340f, 92f));
            var playLabel = playBtn.GetComponentInChildren<Text>();

            var view = cardGo.AddComponent<ProfileCardView>();
            var so = new SerializedObject(view);
            SetObj(so, "cardBackground", cardBg);
            SetObj(so, "nameText", nameText);
            SetObj(so, "starSummaryText", summaryText);
            SetObj(so, "selectButton", playBtn);
            SetObj(so, "selectButtonLabel", playLabel);
            SetObj(so, "star1Button", s1);
            SetObj(so, "star2Button", s2);
            SetObj(so, "star3Button", s3);
            so.ApplyModifiedPropertiesWithoutUndo();

            return view;
        }

        private static GameObject BuildCreateProfileModal(
            Transform parent,
            out InputField nameInput,
            out CooldownButton star1,
            out CooldownButton star2,
            out CooldownButton star3,
            out Text feedback,
            out CooldownButton confirmBtn,
            out CooldownButton cancelBtn)
        {
            var root = CreatePanel("CreateProfileModal", parent, BackdropDim);
            Stretch(root.GetComponent<RectTransform>());

            var card = CreatePanel("Card", root.transform, BgCream);
            SetRect(card.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(920f, 600f));

            var header = CreatePanel("Header", card.transform, SkyPastel);
            var hRt = header.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0f, 1f);
            hRt.anchorMax = new Vector2(1f, 1f);
            hRt.pivot = new Vector2(0.5f, 1f);
            hRt.anchoredPosition = Vector2.zero;
            hRt.sizeDelta = new Vector2(0f, 96f);

            var title = CreateText("Title", header.transform, "Nuevo perfil", 38, FontStyle.Bold, TextMain, TextAnchor.MiddleCenter);
            Stretch(title.rectTransform);

            var nameLabel = CreateText("NameLabel", card.transform, "Nombre del niño o niña:", 28, FontStyle.Normal, TextMain, TextAnchor.MiddleLeft);
            SetRect(nameLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -148f), new Vector2(760f, 44f));

            nameInput = CreateInputField("NewProfileNameInput", card.transform, "Ej. Sofía", InputField.ContentType.Standard, 24);
            SetRect(nameInput.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -216f), new Vector2(760f, 76f));

            var starsLabel = CreateText("StarsLabel", card.transform, "Nivel inicial por estrellas:", 28, FontStyle.Normal, TextMain, TextAnchor.MiddleLeft);
            SetRect(starsLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -296f), new Vector2(760f, 44f));

            star1 = CreateCooldownButton("NewStar1Button", card.transform, "★ Exploro", RewardAmber, TextMain, 24);
            SetRect(star1.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-260f, -372f), new Vector2(236f, 82f));

            star2 = CreateCooldownButton("NewStar2Button", card.transform, "★★ Construyo", CardSurface, TextMain, 24);
            SetRect(star2.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -372f), new Vector2(236f, 82f));

            star3 = CreateCooldownButton("NewStar3Button", card.transform, "★★★ Aventurero", CardSurface, TextMain, 22);
            SetRect(star3.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(260f, -372f), new Vector2(236f, 82f));

            feedback = CreateText("CreateFeedbackText", card.transform, string.Empty, 24, FontStyle.Normal, SoftCoral, TextAnchor.MiddleCenter);
            SetRect(feedback.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 146f), new Vector2(760f, 44f));

            cancelBtn = CreateCooldownButton("CreateCancelButton", card.transform, "Cancelar", SoftCoral, TextLight, 28);
            SetRect(cancelBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-170f, 68f), new Vector2(280f, 82f));

            confirmBtn = CreateCooldownButton("CreateConfirmButton", card.transform, "Guardar", SuccessGreen, TextLight, 28);
            SetRect(confirmBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(170f, 68f), new Vector2(280f, 82f));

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

            var title = CreateText("Title", header.transform, "Guía breve para cuidadores", 40, FontStyle.Bold, TextMain, TextAnchor.MiddleCenter);
            Stretch(title.rectTransform);

            string bodyContent =
                "• Acompaña la sesión cuando sea posible: nombra, señala y celebra cada intento con calma.\n\n" +
                "• Adapta el nivel con estrellas (★, ★★, ★★★) según la comunicación actual, no por edad.\n\n" +
                "• Sin prisas ni castigos: aquí no hay zumbidos ni pantallas de error agresivas.\n\n" +
                "• Privacidad 100% local: no hay cuentas ni nube; los datos viven únicamente en este dispositivo.";

            var body = CreateText("GuideBodyText", card.transform, bodyContent, 26, FontStyle.Normal, TextMain, TextAnchor.UpperLeft);
            var bRt = body.rectTransform;
            bRt.anchorMin = new Vector2(0f, 0f);
            bRt.anchorMax = new Vector2(1f, 1f);
            bRt.offsetMin = new Vector2(68f, 308f);
            bRt.offsetMax = new Vector2(-68f, -118f);
            body.lineSpacing = 1.2f;
            body.verticalOverflow = VerticalWrapMode.Truncate;
            body.resizeTextForBestFit = true;
            body.resizeTextMinSize = 18;
            body.resizeTextMaxSize = 26;

            var noticeBox = CreatePanel("GuideNoticeBox", card.transform, CardSurface);
            var nbRt = noticeBox.GetComponent<RectTransform>();
            nbRt.anchorMin = new Vector2(0f, 0f);
            nbRt.anchorMax = new Vector2(1f, 0f);
            nbRt.pivot = new Vector2(0.5f, 0f);
            nbRt.offsetMin = new Vector2(68f, 152f);
            nbRt.offsetMax = new Vector2(-68f, 288f);

            var noticeText = CreateText(
                "GuideNoticeText",
                noticeBox.transform,
                "Aviso importante: Habla Conmigo es un complemento educativo de acompañamiento y NO reemplaza la evaluación ni la terapia profesional de lenguaje.",
                25,
                FontStyle.Bold,
                TextMain,
                TextAnchor.MiddleLeft);
            var ntRt = noticeText.rectTransform;
            ntRt.anchorMin = Vector2.zero;
            ntRt.anchorMax = Vector2.one;
            ntRt.offsetMin = new Vector2(28f, 14f);
            ntRt.offsetMax = new Vector2(-28f, -14f);
            noticeText.verticalOverflow = VerticalWrapMode.Truncate;
            noticeText.resizeTextForBestFit = true;
            noticeText.resizeTextMinSize = 18;
            noticeText.resizeTextMaxSize = 25;

            var footer = CreatePanel("Footer", card.transform, CardSurface);
            var fRt = footer.GetComponent<RectTransform>();
            fRt.anchorMin = new Vector2(0f, 0f);
            fRt.anchorMax = new Vector2(1f, 0f);
            fRt.pivot = new Vector2(0.5f, 0f);
            fRt.anchoredPosition = Vector2.zero;
            fRt.sizeDelta = new Vector2(0f, 132f);

            confirmBtn = CreateCooldownButton("GuideConfirmButton", footer.transform, "Entendido", SuccessGreen, TextLight, 32);
            SetRect(confirmBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 66f), new Vector2(360f, 84f));

            return root;
        }

        private static ParentalGateController BuildParentalGateOverlay(Transform parent)
        {
            var overlay = CreatePanel("ParentalGateOverlay", parent, BackdropDim);
            Stretch(overlay.GetComponent<RectTransform>());
            overlay.SetActive(false);

            var controller = overlay.AddComponent<ParentalGateController>();

            // 1. Setup panel
            var setupPanel = CreateModalCard("SetupPanel", overlay.transform, "Configurar Zona Cuidador (Offline)", new Vector2(1060f, 840f));
            var setupPinLbl = CreateText("PinLabel", setupPanel.transform, "Crea un PIN de 4 números:", 24, FontStyle.Normal, TextMain, TextAnchor.MiddleLeft);
            SetRect(setupPinLbl.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-240f, -126f), new Vector2(420f, 36f));
            var setupPin = CreateInputField("SetupPinInput", setupPanel.transform, "••••", InputField.ContentType.Pin, 4);
            SetRect(setupPin.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-240f, -180f), new Vector2(420f, 64f));

            var setupConfLbl = CreateText("ConfirmLabel", setupPanel.transform, "Repite el PIN:", 24, FontStyle.Normal, TextMain, TextAnchor.MiddleLeft);
            SetRect(setupConfLbl.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(240f, -126f), new Vector2(420f, 36f));
            var setupConf = CreateInputField("SetupPinConfirmInput", setupPanel.transform, "••••", InputField.ContentType.Pin, 4);
            SetRect(setupConf.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(240f, -180f), new Vector2(420f, 64f));

            var recoveryNoteBanner = CreatePanel("RecoveryNoteBanner", setupPanel.transform, CardSurface);
            SetRect(recoveryNoteBanner.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -256f), new Vector2(900f, 56f));
            var recoveryNoteText = CreateText(
                "RecoveryNoteText",
                recoveryNoteBanner.transform,
                "Preguntas de recuperación: se usarán únicamente si olvidas tu PIN para poder restablecerlo sin internet.",
                22,
                FontStyle.Normal,
                TextMain,
                TextAnchor.MiddleCenter);
            var rnRt = recoveryNoteText.rectTransform;
            rnRt.anchorMin = Vector2.zero;
            rnRt.anchorMax = Vector2.one;
            rnRt.offsetMin = new Vector2(18f, 6f);
            rnRt.offsetMax = new Vector2(-18f, -6f);
            recoveryNoteText.verticalOverflow = VerticalWrapMode.Truncate;
            recoveryNoteText.resizeTextForBestFit = true;
            recoveryNoteText.resizeTextMinSize = 16;
            recoveryNoteText.resizeTextMaxSize = 22;

            var setupQ1 = CreateText("SetupQuestion1Label", setupPanel.transform, ParentalConfigData.DefaultQuestion1, 24, FontStyle.Bold, TextMain, TextAnchor.MiddleLeft);
            SetRect(setupQ1.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -322f), new Vector2(900f, 40f));
            var setupA1 = CreateInputField("SetupAnswer1Input", setupPanel.transform, "Respuesta 1", InputField.ContentType.Standard, 64);
            SetRect(setupA1.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -379f), new Vector2(900f, 62f));

            var setupQ2 = CreateText("SetupQuestion2Label", setupPanel.transform, ParentalConfigData.DefaultQuestion2, 24, FontStyle.Bold, TextMain, TextAnchor.MiddleLeft);
            SetRect(setupQ2.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -452f), new Vector2(900f, 40f));
            var setupA2 = CreateInputField("SetupAnswer2Input", setupPanel.transform, "Respuesta 2", InputField.ContentType.Standard, 64);
            SetRect(setupA2.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -509f), new Vector2(900f, 62f));

            var setupFeedback = CreateText("SetupFeedbackText", setupPanel.transform, string.Empty, 24, FontStyle.Normal, SoftCoral, TextAnchor.MiddleCenter);
            SetRect(setupFeedback.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 148f), new Vector2(900f, 46f));

            var setupCancel = CreateCooldownButton("SetupCancelButton", setupPanel.transform, "Cancelar", SoftCoral, TextLight, 28);
            SetRect(setupCancel.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-180f, 68f), new Vector2(300f, 82f));
            var setupSave = CreateCooldownButton("SetupSaveButton", setupPanel.transform, "Guardar PIN", SuccessGreen, TextLight, 28);
            SetRect(setupSave.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(180f, 68f), new Vector2(300f, 82f));

            // 2. Unlock panel
            var unlockPanel = CreateModalCard("UnlockPanel", overlay.transform, "Zona Cuidador", new Vector2(760f, 540f));
            var unlockHint = CreateText("UnlockHint", unlockPanel.transform, "Ingresa tu PIN de 4 números:", 28, FontStyle.Normal, TextMain, TextAnchor.MiddleCenter);
            SetRect(unlockHint.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -158f), new Vector2(620f, 48f));
            var unlockPin = CreateInputField("UnlockPinInput", unlockPanel.transform, "••••", InputField.ContentType.Pin, 4);
            unlockPin.textComponent.alignment = TextAnchor.MiddleCenter;
            SetRect(unlockPin.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -236f), new Vector2(320f, 82f));

            var unlockFeedback = CreateText("UnlockFeedbackText", unlockPanel.transform, string.Empty, 24, FontStyle.Normal, SoftCoral, TextAnchor.MiddleCenter);
            SetRect(unlockFeedback.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 200f), new Vector2(640f, 48f));

            var forgotBtn = CreateCooldownButton("ForgotPinButton", unlockPanel.transform, "¿Olvidaste tu PIN?", CardSurface, TextMuted, 22);
            SetRect(forgotBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 140f), new Vector2(300f, 52f));

            var unlockCancel = CreateCooldownButton("UnlockCancelButton", unlockPanel.transform, "Cancelar", SoftCoral, TextLight, 28);
            SetRect(unlockCancel.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-160f, 64f), new Vector2(260f, 78f));
            var unlockSubmit = CreateCooldownButton("UnlockSubmitButton", unlockPanel.transform, "Entrar", CalmBlue, TextLight, 28);
            SetRect(unlockSubmit.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(160f, 64f), new Vector2(260f, 78f));

            // 3. Recovery panel
            var recoveryPanel = CreateModalCard("RecoveryPanel", overlay.transform, "Recuperar PIN sin internet", new Vector2(1040f, 800f));
            var recQ1 = CreateText("RecoveryQuestion1Label", recoveryPanel.transform, ParentalConfigData.DefaultQuestion1, 24, FontStyle.Bold, TextMain, TextAnchor.MiddleLeft);
            SetRect(recQ1.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -138f), new Vector2(880f, 44f));
            var recA1 = CreateInputField("RecoveryAnswer1Input", recoveryPanel.transform, "Respuesta 1", InputField.ContentType.Standard, 64);
            SetRect(recA1.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -198f), new Vector2(880f, 66f));

            var recQ2 = CreateText("RecoveryQuestion2Label", recoveryPanel.transform, ParentalConfigData.DefaultQuestion2, 24, FontStyle.Bold, TextMain, TextAnchor.MiddleLeft);
            SetRect(recQ2.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -280f), new Vector2(880f, 44f));
            var recA2 = CreateInputField("RecoveryAnswer2Input", recoveryPanel.transform, "Respuesta 2", InputField.ContentType.Standard, 64);
            SetRect(recA2.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -340f), new Vector2(880f, 66f));

            var recPinLbl = CreateText("NewPinLabel", recoveryPanel.transform, "Nuevo PIN (4 números):", 24, FontStyle.Normal, TextMain, TextAnchor.MiddleLeft);
            SetRect(recPinLbl.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-235f, -424f), new Vector2(410f, 36f));
            var recNewPin = CreateInputField("RecoveryNewPinInput", recoveryPanel.transform, "••••", InputField.ContentType.Pin, 4);
            SetRect(recNewPin.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-235f, -482f), new Vector2(410f, 66f));

            var recConfLbl = CreateText("ConfirmNewPinLabel", recoveryPanel.transform, "Repite el nuevo PIN:", 24, FontStyle.Normal, TextMain, TextAnchor.MiddleLeft);
            SetRect(recConfLbl.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(235f, -424f), new Vector2(410f, 36f));
            var recConfPin = CreateInputField("RecoveryConfirmPinInput", recoveryPanel.transform, "••••", InputField.ContentType.Pin, 4);
            SetRect(recConfPin.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(235f, -482f), new Vector2(410f, 66f));

            var recFeedback = CreateText("RecoveryFeedbackText", recoveryPanel.transform, string.Empty, 24, FontStyle.Normal, SoftCoral, TextAnchor.MiddleCenter);
            SetRect(recFeedback.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 152f), new Vector2(880f, 48f));

            var recBack = CreateCooldownButton("RecoveryBackButton", recoveryPanel.transform, "Volver", SoftCoral, TextLight, 28);
            SetRect(recBack.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-180f, 72f), new Vector2(300f, 82f));
            var recConfirm = CreateCooldownButton("RecoveryConfirmButton", recoveryPanel.transform, "Restablecer PIN", SuccessGreen, TextLight, 26);
            SetRect(recConfirm.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(180f, 72f), new Vector2(300f, 82f));

            // 4. Unlocked placeholder panel
            var unlockedPanel = CreateModalCard("UnlockedPanel", overlay.transform, "Zona Cuidador desbloqueada", new Vector2(860f, 480f));
            var unlockedInfo = CreateText("UnlockedInfoText", unlockedPanel.transform, "Acceso verificado 100% offline.", 28, FontStyle.Normal, TextMain, TextAnchor.MiddleCenter);
            SetRect(unlockedInfo.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(740f, 140f));

            var reopenGuide = CreateCooldownButton("ReopenGuideButton", unlockedPanel.transform, "Ver guía inicial", CalmBlue, TextLight, 26);
            SetRect(reopenGuide.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-180f, 76f), new Vector2(300f, 82f));
            var unlockedClose = CreateCooldownButton("UnlockedCloseButton", unlockedPanel.transform, "Volver", SuccessGreen, TextLight, 28);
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

        private static GameObject CreateModalCard(string name, Transform parent, string titleText, Vector2 size)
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

            var title = CreateText("Title", header.transform, titleText, 36, FontStyle.Bold, TextMain, TextAnchor.MiddleCenter);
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

        private static void CreateCamera()
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = BgCream;
            cam.orthographic = true;
            camGo.AddComponent<AudioListener>();
        }

        private static void CreateEventSystem()
        {
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<StandaloneInputModule>();
        }

        private static Canvas CreateCanvas(string name)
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

        private static GameObject CreatePanel(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = color;
            return go;
        }

        private static Text CreateText(string name, Transform parent, string content, int fontSize, FontStyle style, Color color, TextAnchor align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            // shortcut: uses built-in LegacyRuntime.ttf with UnityEngine.UI until TMP Essential Resources and Nunito/Fredoka SDF fonts are imported.
            text.font = GetUiFont();
            text.text = content;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.color = color;
            text.alignment = align;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private static CooldownButton CreateCooldownButton(string name, Transform parent, string label, Color bgColor, Color textColor, int fontSize)
        {
            var go = CreatePanel(name, parent, bgColor);
            var btn = go.AddComponent<CooldownButton>();
            btn.targetGraphic = go.GetComponent<Image>();

            var text = CreateText("Label", go.transform, label, fontSize, FontStyle.Bold, textColor, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform);
            return btn;
        }

        private static InputField CreateInputField(string name, Transform parent, string placeholderText, InputField.ContentType contentType, int characterLimit)
        {
            var go = CreatePanel(name, parent, InputSurface);
            var field = go.AddComponent<InputField>();
            field.targetGraphic = go.GetComponent<Image>();
            field.contentType = contentType;
            field.characterLimit = characterLimit;

            var textComp = CreateText("Text", go.transform, string.Empty, 28, FontStyle.Normal, TextMain, TextAnchor.MiddleLeft);
            textComp.supportRichText = false;
            textComp.horizontalOverflow = HorizontalWrapMode.Overflow;
            textComp.verticalOverflow = VerticalWrapMode.Truncate;
            textComp.rectTransform.anchorMin = Vector2.zero;
            textComp.rectTransform.anchorMax = Vector2.one;
            textComp.rectTransform.offsetMin = new Vector2(20f, 8f);
            textComp.rectTransform.offsetMax = new Vector2(-20f, -8f);

            var placeholder = CreateText("Placeholder", go.transform, placeholderText, 28, FontStyle.Italic, TextMuted, TextAnchor.MiddleLeft);
            placeholder.rectTransform.anchorMin = Vector2.zero;
            placeholder.rectTransform.anchorMax = Vector2.one;
            placeholder.rectTransform.offsetMin = new Vector2(20f, 8f);
            placeholder.rectTransform.offsetMax = new Vector2(-20f, -8f);

            field.textComponent = textComp;
            field.placeholder = placeholder;
            return field;
        }

        private static Font GetUiFont()
        {
            if (_cachedFont != null) return _cachedFont;
            _cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_cachedFont == null)
            {
                _cachedFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }
            return _cachedFont;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
        }

        private static void SetObj(SerializedObject so, string propName, UnityEngine.Object value)
        {
            var prop = so.FindProperty(propName);
            if (prop == null)
            {
                throw new MissingFieldException($"SerializedProperty '{propName}' no encontrada en '{so.targetObject.GetType().Name}'.");
            }
            prop.objectReferenceValue = value;
        }

        private static void SetBool(SerializedObject so, string propName, bool value)
        {
            var prop = so.FindProperty(propName);
            if (prop == null)
            {
                throw new MissingFieldException($"SerializedProperty '{propName}' no encontrada en '{so.targetObject.GetType().Name}'.");
            }
            prop.boolValue = value;
        }

        private static T GetOrCreateAsset<T>(string path) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;

            var instance = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(instance, path);
            return instance;
        }

        private static void EnsureFolder(string assetPath)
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

        private static Color Hex(string hex)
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
