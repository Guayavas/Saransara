using System;
using TMPro;
using UnityEngine;

namespace HablaConmigo.UI
{
    public class QuickGuideController : MonoBehaviour
    {
        public static readonly string[] TabTitles =
        {
            "Inicio y Niveles",
            "Actividades",
            "Modos Sensoriales",
            "Zona Cuidador"
        };

        public static readonly string[] TabBodies =
        {
            "• <b>Perfiles:</b> crea un perfil local para cada niño o niña y elígelo para empezar.\n\n" +
            "• <b>1 estrella (Exploro):</b> causa-efecto, vocabulario básico y respuestas directas sin presión.\n\n" +
            "• <b>2 estrellas (Construyo):</b> elecciones de 3 opciones, pistas y frases cortas con apoyo visual.\n\n" +
            "• <b>3 estrellas (Aventurero):</b> retos más completos, secuencias y frases de 4 fichas.\n\n" +
            "Elige las estrellas según la comunicación actual, no por edad. Puedes cambiarlas en cualquier momento.",

            "• <b>Tarjetas Vivas:</b> explora o encuentra palabras con voz clara en partidas cortas de 8 tarjetas.\n\n" +
            "• <b>La Caja Mágica:</b> escucha pistas suaves y descubre qué objeto sorpresa hay dentro.\n\n" +
            "• <b>Arma la Acción:</b> construye frases lógicas y positivas combinando sujeto, acción y contexto.\n\n" +
            "• <b>Cuentos Cotidianos:</b> historias breves con decisiones amables y retroalimentación positiva en los 3 niveles.",

            "• <b>Dinámico:</b> animaciones alegres, estrellas pastel, música suave y sonidos táctiles cómodos.\n\n" +
            "• <b>Equilibrado:</b> estímulos moderados y música tenue (~50%) para sesiones tranquilas.\n\n" +
            "• <b>Calma Total:</b> cero música, cero partículas y cero parpadeos; solo rostros 2D legibles y voz clara.\n\n" +
            "<b>Importante:</b> Habla Conmigo es un complemento de apoyo en casa y no reemplaza la terapia presencial. Todo funciona 100% offline y se guarda solo en este dispositivo.",

            "• <b>PIN de 4 dígitos:</b> protege ajustes y edición de perfiles con PIN parental y 2 preguntas de recuperación offline.\n\n" +
            "• <b>Tarjetas personalizadas:</b> agrega fotos reales (cámara o galería) y graba voz o pista familiar.\n\n" +
            "• <b>Progreso y notas:</b> consulta sesiones aproximadas, observaciones locales y copia el resumen cuando lo necesites.\n\n" +
            "• <b>Descanso amable:</b> activa un límite de minutos por sesión si deseas avisos suaves para descansar."
        };

        private static readonly Color ActiveTabColor = new Color(0.290f, 0.565f, 0.886f, 1f); // #4A90E2
        private static readonly Color InactiveTabColor = new Color(0.937f, 0.918f, 0.875f, 1f); // #EFEADF
        private static readonly Color TextMain = new Color(0.173f, 0.227f, 0.278f, 1f); // #2C3A47
        private static readonly Color TextLight = new Color(0.969f, 0.957f, 0.925f, 1f);

        [SerializeField] private GameObject modalRoot;
        [SerializeField] private CooldownButton[] tabButtons;
        [SerializeField] private TextMeshProUGUI[] tabLabels;
        [SerializeField] private TextMeshProUGUI sectionTitleText;
        [SerializeField] private TextMeshProUGUI sectionBodyText;
        [SerializeField] private CooldownButton startTourButton;
        [SerializeField] private CooldownButton closeButton;

        private Action _onStartTour;
        private Action _onClosed;
        private bool _listenersBound;

        public bool IsOpen => modalRoot != null && modalRoot.activeSelf;

        public void Configure(Action onStartTour, Action onClosed = null)
        {
            _onStartTour = onStartTour;
            _onClosed = onClosed;
            BindListenersOnce();

            if (startTourButton != null)
            {
                startTourButton.gameObject.SetActive(onStartTour != null);
            }
        }

        public void Open(int initialTabIndex = 0)
        {
            BindListenersOnce();
            SelectTab(initialTabIndex);

            if (modalRoot != null)
            {
                modalRoot.SetActive(true);
                modalRoot.transform.SetAsLastSibling();
            }
        }

        public void Close()
        {
            if (modalRoot != null) modalRoot.SetActive(false);
            _onClosed?.Invoke();
        }

        private void BindListenersOnce()
        {
            if (_listenersBound) return;
            _listenersBound = true;

            if (tabButtons != null)
            {
                for (int i = 0; i < tabButtons.Length; i++)
                {
                    int idx = i;
                    if (tabButtons[i] != null)
                    {
                        tabButtons[i].onClick.AddListener(() => SelectTab(idx));
                    }
                }
            }

            if (startTourButton != null)
            {
                startTourButton.onClick.AddListener(() =>
                {
                    if (modalRoot != null) modalRoot.SetActive(false);
                    _onStartTour?.Invoke();
                });
            }

            if (closeButton != null)
            {
                closeButton.onClick.AddListener(Close);
            }
        }

        private void SelectTab(int index)
        {
            int clamped = Mathf.Clamp(index, 0, TabTitles.Length - 1);

            if (sectionTitleText != null) sectionTitleText.text = TabTitles[clamped];
            if (sectionBodyText != null) sectionBodyText.text = TabBodies[clamped];

            if (tabButtons == null) return;
            for (int i = 0; i < tabButtons.Length; i++)
            {
                bool active = i == clamped;
                if (tabButtons[i] != null && tabButtons[i].targetGraphic != null)
                {
                    tabButtons[i].targetGraphic.color = active ? ActiveTabColor : InactiveTabColor;
                }
                if (tabLabels != null && i < tabLabels.Length && tabLabels[i] != null)
                {
                    tabLabels[i].color = active ? TextLight : TextMain;
                }
            }
        }
    }
}
