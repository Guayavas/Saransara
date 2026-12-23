using System;
using System.IO;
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
    public static class SprintQA4GuideAndTourSetup
    {
        private const string ProfileSelectScenePath = Sprint1SceneSetup.ProfileSelectScenePath;
        private const string KidHubScenePath = Sprint1SceneSetup.ScenesDir + "/02_KidHub.unity";
        private const string CaregiverScenePath = Sprint1SceneSetup.ScenesDir + "/07_CaregiverPanel.unity";

        [MenuItem("HablaConmigo/Sprint QA-4/Configurar Guia y Recorrido")]
        public static void ConfigureGuideAndTour()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            Sprite roundedCard = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/UI_RoundedCard.png");

            ConfigureProfileSelectScene(roundedCard);
            ConfigureKidHubScene(roundedCard);
            ConfigureCaregiverScene(roundedCard);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            RunQa4SelfCheck();

            EditorUtility.DisplayDialog(
                "Habla Conmigo - Sprint QA-4",
                "Botón permanente de Guía Rápida, panel de instrucciones y Recorrido Guiado configurados en:\n" +
                "- 01_ProfileSelect\n- 02_KidHub\n- 07_CaregiverPanel\n\n" +
                "Auto-verificación QA-4 completada sin errores.",
                "Listo");
        }

        [MenuItem("HablaConmigo/Sprint QA-4/Ejecutar Auto-Verificación")]
        public static void RunQa4SelfCheck()
        {
            // 1. Persistence round-trip + backward compatibility for legacy parental_config.json.
            string tmpDir = Path.Combine(Path.GetTempPath(), "habla_conmigo_qa4_" + Guid.NewGuid().ToString("N"));
            try
            {
                var storage = new LocalStorageService(tmpDir);
                Directory.CreateDirectory(tmpDir);
                string cfgPath = Path.Combine(tmpDir, "parental_config.json");
                File.WriteAllText(cfgPath, "{\"schemaVersion\":1,\"hasSeenCaregiverGuide\":true,\"hasPinConfigured\":false}");

                ParentalConfigData legacy = storage.LoadParentalConfig();
                Assert(legacy.hasSeenCaregiverGuide && !legacy.hasCompletedHomeTour && !legacy.hasCompletedCaregiverTour,
                    "JSON antiguo sin banderas de tour debe cargar en false.");

                legacy.hasCompletedHomeTour = true;
                legacy.hasCompletedCaregiverTour = true;
                storage.SaveParentalConfig(legacy);

                ParentalConfigData reloaded = storage.LoadParentalConfig();
                Assert(reloaded.hasCompletedHomeTour && reloaded.hasCompletedCaregiverTour,
                    "Round-trip de banderas de recorrido guiado falló.");
            }
            finally
            {
                if (Directory.Exists(tmpDir)) Directory.Delete(tmpDir, true);
            }

            // 2. Quick Guide content checks.
            Assert(QuickGuideController.TabTitles.Length == 4 && QuickGuideController.TabBodies.Length == 4,
                "QuickGuideController debe tener exactamente 4 pestañas.");
            for (int i = 0; i < 4; i++)
            {
                Assert(!string.IsNullOrWhiteSpace(QuickGuideController.TabTitles[i])
                    && !string.IsNullOrWhiteSpace(QuickGuideController.TabBodies[i]),
                    $"Pestaña {i} de Guía Rápida está vacía.");
            }
            Assert(QuickGuideController.TabBodies[2].Contains("no reemplaza la terapia presencial"),
                "La Guía Rápida debe incluir el recordatorio de complemento terapéutico.");

            // 3. Sensory rule for highlight frame.
            Assert(!GuidedTourController.ShouldPulseHighlight(SensoryMode.CalmaTotal),
                "Calma Total no debe pulsar el marco del recorrido.");
            Assert(GuidedTourController.ShouldPulseHighlight(SensoryMode.Dinamico),
                "Dinámico debe permitir pulso suave.");

            // 4. Tooltip positioning never clips or overlaps target in 4:3, 16:9 and 20:9.
            Rect[] containers =
            {
                new Rect(-512f, -384f, 1024f, 768f),
                new Rect(-960f, -540f, 1920f, 1080f),
                new Rect(-1200f, -540f, 2400f, 1080f)
            };
            Vector2 cardSize = new Vector2(520f, 250f);
            foreach (Rect c in containers)
            {
                Rect[] targets =
                {
                    new Rect(c.xMax - 220f, c.yMax - 90f, 180f, 64f), // top-right button
                    new Rect(-180f, c.yMin + 40f, 360f, 80f),         // bottom-center button
                    new Rect(c.xMin + 40f, -60f, 280f, 120f)          // center-left element
                };
                foreach (Rect t in targets)
                {
                    Vector2 pos = GuidedTourController.ComputeTooltipPosition(c, t, cardSize, 24f, 24f);
                    Rect cardRect = new Rect(pos.x - cardSize.x * 0.5f, pos.y - cardSize.y * 0.5f, cardSize.x, cardSize.y);
                    Assert(cardRect.xMin >= c.xMin - 0.1f && cardRect.xMax <= c.xMax + 0.1f
                        && cardRect.yMin >= c.yMin - 0.1f && cardRect.yMax <= c.yMax + 0.1f,
                        $"Tooltip fuera de pantalla en {c.width}x{c.height}: {cardRect}");
                    Assert(!cardRect.Overlaps(t),
                        $"Tooltip tapa el objetivo en {c.width}x{c.height}: card={cardRect}, target={t}");
                }
            }

            Debug.Log("[HablaConmigo] Auto-verificación Sprint QA-4 OK.");
        }

        private static void ConfigureProfileSelectScene(Sprite roundedCard)
        {
            if (!File.Exists(Path.Combine(Directory.GetCurrentDirectory(), ProfileSelectScenePath))) return;

            EditorSceneManager.OpenScene(ProfileSelectScenePath, OpenSceneMode.Single);
            var controller = UnityEngine.Object.FindObjectOfType<ProfileSelectController>();
            var canvasGo = GameObject.Find("ProfileSelectCanvas");
            if (controller == null || canvasGo == null) return;

            Transform topBar = FindDeep(canvasGo.transform, "TopBar");
            CooldownButton guideBtn = null;
            if (topBar != null)
            {
                Transform titleTf = topBar.Find("HeaderTitle");
                if (titleTf != null)
                {
                    var trt = titleTf.GetComponent<RectTransform>();
                    trt.anchorMax = new Vector2(0.62f, 1f);
                }

                DestroyChildIfExists(topBar, "QuickGuideButton");
                guideBtn = Sprint1SceneSetup.CreateCooldownButton(
                    "QuickGuideButton",
                    topBar,
                    "? Guía rápida",
                    Sprint1SceneSetup.CardSurface,
                    Sprint1SceneSetup.TextMain,
                    24f,
                    roundedCard);
                var gRt = guideBtn.GetComponent<RectTransform>();
                gRt.anchorMin = new Vector2(1f, 0.5f);
                gRt.anchorMax = new Vector2(1f, 0.5f);
                gRt.pivot = new Vector2(1f, 0.5f);
                gRt.anchoredPosition = new Vector2(-318f, 0f);
                gRt.sizeDelta = new Vector2(214f, 68f);
            }

            // Replace legacy first-time modal cleanly with QuickGuideModal (no duplicates).
            DestroyChildIfExists(canvasGo.transform, "CaregiverGuideModal");
            QuickGuideController quickGuide = BuildQuickGuideModal(canvasGo.transform, roundedCard);

            var homeSteps = new[]
            {
                new GuidedTourStep
                {
                    title = "1. Perfiles locales",
                    description = "Aquí ves los perfiles guardados en este dispositivo o puedes crear uno nuevo con '+ Crear Perfil'.",
                    targetRect = FindDeep(canvasGo.transform, "ProfilesScrollView") as RectTransform
                },
                new GuidedTourStep
                {
                    title = "2. Nivel por estrellas",
                    description = "Elige 1 estrella (Exploro), 2 estrellas (Construyo) o 3 estrellas (Aventurero) según la comunicación actual, no por edad.",
                    targetRect = FindDeep(canvasGo.transform, "OpenCreateProfileButton") as RectTransform
                },
                new GuidedTourStep
                {
                    title = "3. Guía rápida siempre visible",
                    description = "Toca '? Guía rápida' cuando quieras revisar las actividades, modos sensoriales o repetir este recorrido.",
                    targetRect = guideBtn != null ? guideBtn.GetComponent<RectTransform>() : null
                },
                new GuidedTourStep
                {
                    title = "4. Zona Cuidador",
                    description = "Desde aquí entras con tu PIN de 4 dígitos para crear tarjetas con foto/voz, ajustar descansos y ver el progreso.",
                    targetRect = FindDeep(canvasGo.transform, "CaregiverZoneButton") as RectTransform
                }
            };
            GuidedTourController tour = BuildGuidedTourOverlay(canvasGo.transform, roundedCard, homeSteps);

            var so = new SerializedObject(controller);
            Sprint1SceneSetup.SetObj(so, "guideModalRoot", null);
            Sprint1SceneSetup.SetObj(so, "guideConfirmButton", null);
            Sprint1SceneSetup.SetObj(so, "quickGuideButton", guideBtn);
            Sprint1SceneSetup.SetObj(so, "quickGuideController", quickGuide);
            Sprint1SceneSetup.SetObj(so, "guidedTourController", tour);
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        }

        private static void ConfigureKidHubScene(Sprite roundedCard)
        {
            if (!File.Exists(Path.Combine(Directory.GetCurrentDirectory(), KidHubScenePath))) return;

            EditorSceneManager.OpenScene(KidHubScenePath, OpenSceneMode.Single);
            var controller = UnityEngine.Object.FindObjectOfType<KidHubController>();
            var canvasGo = GameObject.Find("KidHubCanvas");
            if (controller == null || canvasGo == null) return;

            Transform topBar = canvasGo.transform.Find("TopBar");
            CooldownButton guideBtn = null;
            if (topBar != null)
            {
                DestroyChildIfExists(topBar, "QuickGuideButton");
                guideBtn = Sprint1SceneSetup.CreateCooldownButton(
                    "QuickGuideButton",
                    topBar,
                    "? Guía",
                    Sprint1SceneSetup.CardSurface,
                    Sprint1SceneSetup.TextMuted,
                    22f,
                    roundedCard);
                var gRt = guideBtn.GetComponent<RectTransform>();
                gRt.anchorMin = new Vector2(1f, 0.5f);
                gRt.anchorMax = new Vector2(1f, 0.5f);
                gRt.pivot = new Vector2(1f, 0.5f);
                gRt.anchoredPosition = new Vector2(-552f, 0f);
                gRt.sizeDelta = new Vector2(132f, 58f);
            }

            QuickGuideController quickGuide = BuildQuickGuideModal(canvasGo.transform, roundedCard);
            var hubSteps = new[]
            {
                new GuidedTourStep
                {
                    title = "1. Modo sensorial rápido",
                    description = "Cambia en un toque entre Dinámico, Equilibrado y Calma Total para ajustar estímulos, música y animaciones.",
                    targetRect = FindDeep(canvasGo.transform, "SensoryModeButton") as RectTransform
                },
                new GuidedTourStep
                {
                    title = "2. Acceso a Zona Cuidador",
                    description = "Botón discreto protegido con PIN para crear tarjetas familiares, ver progreso o ajustar el límite de sesión.",
                    targetRect = FindDeep(canvasGo.transform, "CaregiverZoneButton") as RectTransform
                },
                new GuidedTourStep
                {
                    title = "3. Guía rápida",
                    description = "Abre este botón en cualquier momento para consultar la guía o volver a ver este recorrido.",
                    targetRect = guideBtn != null ? guideBtn.GetComponent<RectTransform>() : null
                }
            };
            GuidedTourController tour = BuildGuidedTourOverlay(canvasGo.transform, roundedCard, hubSteps);

            var so = new SerializedObject(controller);
            Sprint1SceneSetup.SetObj(so, "quickGuideButton", guideBtn);
            Sprint1SceneSetup.SetObj(so, "quickGuideController", quickGuide);
            Sprint1SceneSetup.SetObj(so, "guidedTourController", tour);
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        }

        private static void ConfigureCaregiverScene(Sprite roundedCard)
        {
            if (!File.Exists(Path.Combine(Directory.GetCurrentDirectory(), CaregiverScenePath))) return;

            EditorSceneManager.OpenScene(CaregiverScenePath, OpenSceneMode.Single);
            var controller = UnityEngine.Object.FindObjectOfType<CaregiverPanelController>();
            var canvasGo = GameObject.Find("CaregiverPanelCanvas");
            if (controller == null || canvasGo == null) return;

            Transform topBar = FindDeep(canvasGo.transform, "TopBar");
            CooldownButton guideBtn = null;
            if (topBar != null)
            {
                Transform titleTf = topBar.Find("HeaderTitle");
                if (titleTf != null)
                {
                    var trt = titleTf.GetComponent<RectTransform>();
                    trt.sizeDelta = new Vector2(420f, trt.sizeDelta.y);
                    trt.anchoredPosition = new Vector2(436f, trt.anchoredPosition.y);
                }

                DestroyChildIfExists(topBar, "QuickGuideButton");
                guideBtn = Sprint1SceneSetup.CreateCooldownButton(
                    "QuickGuideButton",
                    topBar,
                    "? Guía",
                    Sprint1SceneSetup.CardSurface,
                    Sprint1SceneSetup.TextMain,
                    22f,
                    roundedCard);
                var gRt = guideBtn.GetComponent<RectTransform>();
                gRt.anchorMin = new Vector2(1f, 0.5f);
                gRt.anchorMax = new Vector2(1f, 0.5f);
                gRt.pivot = new Vector2(1f, 0.5f);
                gRt.anchoredPosition = new Vector2(-604f, 0f);
                gRt.sizeDelta = new Vector2(156f, 60f);
            }

            QuickGuideController quickGuide = BuildQuickGuideModal(canvasGo.transform, roundedCard);
            var caregiverSteps = new[]
            {
                new GuidedTourStep
                {
                    title = "1. Pestaña de Tarjetas",
                    description = "Desde aquí creas y editas tarjetas personalizadas para cada perfil. Todo se guarda localmente.",
                    targetRect = FindDeep(canvasGo.transform, "TabCardsButton") as RectTransform,
                    caregiverTabIndex = 0
                },
                new GuidedTourStep
                {
                    title = "2. Foto, galería y voz",
                    description = "Toma una foto o elígela de tu galería (se orienta sola), graba la voz y opcionalmente una pista para Caja Mágica.",
                    targetRect = FindDeep(canvasGo.transform, "PhotoPreviewBox") as RectTransform,
                    caregiverTabIndex = 0
                },
                new GuidedTourStep
                {
                    title = "3. Progreso y notas",
                    description = "Revisa sesiones aproximadas, escribe observaciones y copia un resumen en texto para compartir con tu terapeuta.",
                    targetRect = FindDeep(canvasGo.transform, "TabProgressButton") as RectTransform,
                    caregiverTabIndex = 1
                },
                new GuidedTourStep
                {
                    title = "4. Ajustes y descanso",
                    description = "Configura estrellas, modo sensorial, calidad gráfica, límite de tiempo por sesión y cambio de PIN.",
                    targetRect = FindDeep(canvasGo.transform, "TabSettingsButton") as RectTransform,
                    caregiverTabIndex = 2
                }
            };
            GuidedTourController tour = BuildGuidedTourOverlay(canvasGo.transform, roundedCard, caregiverSteps);

            var so = new SerializedObject(controller);
            Sprint1SceneSetup.SetObj(so, "quickGuideButton", guideBtn);
            Sprint1SceneSetup.SetObj(so, "quickGuideController", quickGuide);
            Sprint1SceneSetup.SetObj(so, "guidedTourController", tour);
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        }

        private static QuickGuideController BuildQuickGuideModal(Transform canvasTransform, Sprite roundedCard)
        {
            DestroyChildIfExists(canvasTransform, "QuickGuideModal");

            var root = Sprint1SceneSetup.CreatePanel("QuickGuideModal", canvasTransform, Sprint1SceneSetup.BackdropDim);
            Sprint1SceneSetup.Stretch(root.GetComponent<RectTransform>());

            var safe = new GameObject("SafeAreaRoot", typeof(RectTransform), typeof(SafeAreaFitter));
            safe.transform.SetParent(root.transform, false);
            Sprint1SceneSetup.Stretch(safe.GetComponent<RectTransform>());

            var card = Sprint1SceneSetup.CreatePanel("Card", safe.transform, Sprint1SceneSetup.BgCream, roundedCard);
            var cardRt = card.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.08f, 0.08f);
            cardRt.anchorMax = new Vector2(0.92f, 0.92f);
            cardRt.offsetMin = Vector2.zero;
            cardRt.offsetMax = Vector2.zero;

            var header = Sprint1SceneSetup.CreatePanel("Header", card.transform, Sprint1SceneSetup.SkyPastel, roundedCard);
            var hRt = header.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0f, 1f);
            hRt.anchorMax = new Vector2(1f, 1f);
            hRt.pivot = new Vector2(0.5f, 1f);
            hRt.anchoredPosition = Vector2.zero;
            hRt.sizeDelta = new Vector2(0f, 88f);

            var headerTitle = Sprint1SceneSetup.CreateTmpText("Title", header.transform, "Guía rápida — Habla Conmigo", 34f, FontStyles.Bold, Sprint1SceneSetup.TextMain, TextAlignmentOptions.Center);
            Sprint1SceneSetup.Stretch(headerTitle.rectTransform);

            // Tabs row
            var tabsRow = new GameObject("GuideTabsRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            tabsRow.transform.SetParent(card.transform, false);
            var trRt = tabsRow.GetComponent<RectTransform>();
            trRt.anchorMin = new Vector2(0f, 1f);
            trRt.anchorMax = new Vector2(1f, 1f);
            trRt.pivot = new Vector2(0.5f, 1f);
            trRt.offsetMin = new Vector2(36f, -168f);
            trRt.offsetMax = new Vector2(-36f, -104f);
            var hlg = tabsRow.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 14f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            var tabBtns = new UnityEngine.Object[4];
            var tabLbls = new UnityEngine.Object[4];
            for (int i = 0; i < 4; i++)
            {
                var btn = Sprint1SceneSetup.CreateCooldownButton(
                    $"GuideTab_{i}",
                    tabsRow.transform,
                    QuickGuideController.TabTitles[i],
                    i == 0 ? Sprint1SceneSetup.CalmBlue : Sprint1SceneSetup.InputSurface,
                    i == 0 ? Sprint1SceneSetup.TextLight : Sprint1SceneSetup.TextMain,
                    22f,
                    roundedCard);
                var lbl = btn.GetComponentInChildren<TextMeshProUGUI>();
                if (lbl != null)
                {
                    lbl.enableAutoSizing = true;
                    lbl.fontSizeMin = 16f;
                    lbl.fontSizeMax = 22f;
                }
                tabBtns[i] = btn;
                tabLbls[i] = lbl;
            }

            // Content card
            var contentBox = Sprint1SceneSetup.CreatePanel("GuideContentBox", card.transform, Sprint1SceneSetup.CardSurface, roundedCard);
            var cbRt = contentBox.GetComponent<RectTransform>();
            cbRt.anchorMin = Vector2.zero;
            cbRt.anchorMax = Vector2.one;
            cbRt.offsetMin = new Vector2(36f, 122f);
            cbRt.offsetMax = new Vector2(-36f, -186f);

            var secTitle = Sprint1SceneSetup.CreateTmpText("SectionTitleText", contentBox.transform, QuickGuideController.TabTitles[0], 30f, FontStyles.Bold, Sprint1SceneSetup.TextMain, TextAlignmentOptions.MidlineLeft);
            var stRt = secTitle.rectTransform;
            stRt.anchorMin = new Vector2(0f, 1f);
            stRt.anchorMax = new Vector2(1f, 1f);
            stRt.pivot = new Vector2(0.5f, 1f);
            stRt.offsetMin = new Vector2(36f, -66f);
            stRt.offsetMax = new Vector2(-36f, -18f);

            var secBody = Sprint1SceneSetup.CreateTmpText("SectionBodyText", contentBox.transform, QuickGuideController.TabBodies[0], 25f, FontStyles.Normal, Sprint1SceneSetup.TextMain, TextAlignmentOptions.TopLeft);
            var sbRt = secBody.rectTransform;
            sbRt.anchorMin = Vector2.zero;
            sbRt.anchorMax = Vector2.one;
            sbRt.offsetMin = new Vector2(36f, 24f);
            sbRt.offsetMax = new Vector2(-36f, -76f);
            secBody.enableAutoSizing = true;
            secBody.fontSizeMin = 17f;
            secBody.fontSizeMax = 25f;
            secBody.lineSpacing = 8f;

            // Bottom action buttons
            var tourBtn = Sprint1SceneSetup.CreateCooldownButton("StartTourButton", card.transform, "Iniciar recorrido guiado", Sprint1SceneSetup.CalmBlue, Sprint1SceneSetup.TextLight, 24f, roundedCard);
            var tRt = tourBtn.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0.5f, 0f);
            tRt.anchorMax = new Vector2(0.5f, 0f);
            tRt.pivot = new Vector2(0.5f, 0f);
            tRt.anchoredPosition = new Vector2(-190f, 28f);
            tRt.sizeDelta = new Vector2(350f, 72f);

            var closeBtn = Sprint1SceneSetup.CreateCooldownButton("CloseGuideButton", card.transform, "Cerrar", Sprint1SceneSetup.SuccessGreen, Sprint1SceneSetup.TextLight, 26f, roundedCard);
            var cRt = closeBtn.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.5f, 0f);
            cRt.anchorMax = new Vector2(0.5f, 0f);
            cRt.pivot = new Vector2(0.5f, 0f);
            cRt.anchoredPosition = new Vector2(190f, 28f);
            cRt.sizeDelta = new Vector2(280f, 72f);

            var ctrl = root.AddComponent<QuickGuideController>();
            var so = new SerializedObject(ctrl);
            Sprint1SceneSetup.SetObj(so, "modalRoot", root);
            Sprint1SceneSetup.SetObjArray(so, "tabButtons", tabBtns);
            Sprint1SceneSetup.SetObjArray(so, "tabLabels", tabLbls);
            Sprint1SceneSetup.SetObj(so, "sectionTitleText", secTitle);
            Sprint1SceneSetup.SetObj(so, "sectionBodyText", secBody);
            Sprint1SceneSetup.SetObj(so, "startTourButton", tourBtn);
            Sprint1SceneSetup.SetObj(so, "closeButton", closeBtn);
            so.ApplyModifiedPropertiesWithoutUndo();

            root.SetActive(false);
            return ctrl;
        }

        private static GuidedTourController BuildGuidedTourOverlay(
            Transform canvasTransform,
            Sprite roundedCard,
            GuidedTourStep[] steps)
        {
            DestroyChildIfExists(canvasTransform, "GuidedTourOverlay");

            var root = new GameObject("GuidedTourOverlay", typeof(RectTransform), typeof(CanvasGroup), typeof(GuidedTourController));
            root.transform.SetParent(canvasTransform, false);
            var rootRt = root.GetComponent<RectTransform>();
            Sprint1SceneSetup.Stretch(rootRt);
            var group = root.GetComponent<CanvasGroup>();

            Color dimColor = new Color(0.10f, 0.14f, 0.18f, 0.62f);
            RectTransform dimTop = CreateDimSlice("DimTop", root.transform, dimColor);
            RectTransform dimBottom = CreateDimSlice("DimBottom", root.transform, dimColor);
            RectTransform dimLeft = CreateDimSlice("DimLeft", root.transform, dimColor);
            RectTransform dimRight = CreateDimSlice("DimRight", root.transform, dimColor);

            // 4-edge warm highlight frame (raycastTarget = false so nothing flickers or blocks).
            var frameGo = new GameObject("HighlightFrame", typeof(RectTransform));
            frameGo.transform.SetParent(root.transform, false);
            var frameRt = frameGo.GetComponent<RectTransform>();
            Color frameColor = Sprint1SceneSetup.RewardAmber;
            CreateFrameEdge(frameGo.transform, "Top", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -6f), Vector2.zero, frameColor);
            CreateFrameEdge(frameGo.transform, "Bottom", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 6f), frameColor);
            CreateFrameEdge(frameGo.transform, "Left", new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(6f, 0f), frameColor);
            CreateFrameEdge(frameGo.transform, "Right", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-6f, 0f), Vector2.zero, frameColor);

            // Tooltip Card
            var card = Sprint1SceneSetup.CreatePanel("TooltipCard", root.transform, Sprint1SceneSetup.BgCream, roundedCard);
            var cardRt = card.GetComponent<RectTransform>();
            cardRt.sizeDelta = new Vector2(560f, 286f);

            var counter = Sprint1SceneSetup.CreateTmpText("StepCounterText", card.transform, "Paso 1 de 4", 19f, FontStyles.Bold, Sprint1SceneSetup.CalmBlue, TextAlignmentOptions.MidlineLeft);
            Sprint1SceneSetup.SetRect(counter.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -30f), new Vector2(-56f, 28f));

            var title = Sprint1SceneSetup.CreateTmpText("TooltipTitleText", card.transform, "Título", 28f, FontStyles.Bold, Sprint1SceneSetup.TextMain, TextAlignmentOptions.MidlineLeft);
            Sprint1SceneSetup.SetRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -68f), new Vector2(-56f, 38f));

            var body = Sprint1SceneSetup.CreateTmpText("TooltipBodyText", card.transform, "Descripción", 22f, FontStyles.Normal, Sprint1SceneSetup.TextMuted, TextAlignmentOptions.TopLeft);
            var bRt = body.rectTransform;
            bRt.anchorMin = Vector2.zero;
            bRt.anchorMax = Vector2.one;
            bRt.offsetMin = new Vector2(28f, 92f);
            bRt.offsetMax = new Vector2(-28f, -96f);
            body.enableAutoSizing = true;
            body.fontSizeMin = 16f;
            body.fontSizeMax = 22f;

            var skipBtn = Sprint1SceneSetup.CreateCooldownButton("SkipTourButton", card.transform, "Saltar", Sprint1SceneSetup.InputSurface, Sprint1SceneSetup.TextMuted, 20f, roundedCard);
            Sprint1SceneSetup.SetRect(skipBtn.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(96f, 44f), new Vector2(132f, 56f));

            var prevBtn = Sprint1SceneSetup.CreateCooldownButton("PrevStepButton", card.transform, "Anterior", Sprint1SceneSetup.CardSurface, Sprint1SceneSetup.TextMain, 20f, roundedCard);
            Sprint1SceneSetup.SetRect(prevBtn.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-252f, 44f), new Vector2(150f, 56f));

            var nextBtn = Sprint1SceneSetup.CreateCooldownButton("NextStepButton", card.transform, "Siguiente", Sprint1SceneSetup.SuccessGreen, Sprint1SceneSetup.TextLight, 21f, roundedCard);
            Sprint1SceneSetup.SetRect(nextBtn.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-94f, 44f), new Vector2(152f, 56f));

            var tour = root.GetComponent<GuidedTourController>();
            var so = new SerializedObject(tour);
            Sprint1SceneSetup.SetObj(so, "overlayRoot", rootRt);
            Sprint1SceneSetup.SetObj(so, "overlayCanvasGroup", group);
            Sprint1SceneSetup.SetObj(so, "dimTop", dimTop);
            Sprint1SceneSetup.SetObj(so, "dimBottom", dimBottom);
            Sprint1SceneSetup.SetObj(so, "dimLeft", dimLeft);
            Sprint1SceneSetup.SetObj(so, "dimRight", dimRight);
            Sprint1SceneSetup.SetObj(so, "highlightFrame", frameRt);
            Sprint1SceneSetup.SetObj(so, "tooltipCard", cardRt);
            Sprint1SceneSetup.SetObj(so, "stepCounterText", counter);
            Sprint1SceneSetup.SetObj(so, "tooltipTitleText", title);
            Sprint1SceneSetup.SetObj(so, "tooltipBodyText", body);
            Sprint1SceneSetup.SetObj(so, "prevButton", prevBtn);
            Sprint1SceneSetup.SetObj(so, "nextButton", nextBtn);
            Sprint1SceneSetup.SetObj(so, "nextButtonLabel", nextBtn.GetComponentInChildren<TextMeshProUGUI>());
            Sprint1SceneSetup.SetObj(so, "skipButton", skipBtn);

            SerializedProperty stepsProp = so.FindProperty("steps");
            if (stepsProp != null)
            {
                stepsProp.arraySize = steps != null ? steps.Length : 0;
                for (int i = 0; i < stepsProp.arraySize; i++)
                {
                    SerializedProperty elem = stepsProp.GetArrayElementAtIndex(i);
                    elem.FindPropertyRelative("title").stringValue = steps[i].title ?? string.Empty;
                    elem.FindPropertyRelative("description").stringValue = steps[i].description ?? string.Empty;
                    elem.FindPropertyRelative("targetRect").objectReferenceValue = steps[i].targetRect;
                    elem.FindPropertyRelative("caregiverTabIndex").intValue = steps[i].caregiverTabIndex;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            root.SetActive(false);
            return tour;
        }

        private static RectTransform CreateDimSlice(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = true; // Absorbs stray taps outside the highlighted area.
            return go.GetComponent<RectTransform>();
        }

        private static void CreateFrameEdge(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = oMin;
            rt.offsetMax = oMax;
        }

        private static Transform FindDeep(Transform root, string targetName)
        {
            if (root == null) return null;
            if (root.name == targetName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindDeep(root.GetChild(i), targetName);
                if (found != null) return found;
            }
            return null;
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
                throw new InvalidOperationException("[SprintQA4 SelfCheck] " + message);
            }
        }
    }
}
