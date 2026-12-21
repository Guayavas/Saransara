using System;
using HablaConmigo.Core;
using HablaConmigo.Data;
using HablaConmigo.UI;
using TMPro;
using UnityEngine;

namespace HablaConmigo.Caregiver
{
    public class ParentalGateController : MonoBehaviour
    {
        [Header("Root")]
        [SerializeField] private GameObject overlayRoot;

        [Header("First-Time Setup Panel")]
        [SerializeField] private GameObject setupPanel;
        [SerializeField] private TMP_InputField setupPinInput;
        [SerializeField] private TMP_InputField setupPinConfirmInput;
        [SerializeField] private TextMeshProUGUI setupQuestion1Label;
        [SerializeField] private TMP_InputField setupAnswer1Input;
        [SerializeField] private TextMeshProUGUI setupQuestion2Label;
        [SerializeField] private TMP_InputField setupAnswer2Input;
        [SerializeField] private TextMeshProUGUI setupFeedbackText;
        [SerializeField] private CooldownButton setupSaveButton;
        [SerializeField] private CooldownButton setupCancelButton;

        [Header("Unlock Panel")]
        [SerializeField] private GameObject unlockPanel;
        [SerializeField] private TMP_InputField unlockPinInput;
        [SerializeField] private TextMeshProUGUI unlockFeedbackText;
        [SerializeField] private CooldownButton unlockSubmitButton;
        [SerializeField] private CooldownButton forgotPinButton;
        [SerializeField] private CooldownButton unlockCancelButton;

        [Header("Offline Recovery Panel")]
        [SerializeField] private GameObject recoveryPanel;
        [SerializeField] private TextMeshProUGUI recoveryQuestion1Label;
        [SerializeField] private TMP_InputField recoveryAnswer1Input;
        [SerializeField] private TextMeshProUGUI recoveryQuestion2Label;
        [SerializeField] private TMP_InputField recoveryAnswer2Input;
        [SerializeField] private TMP_InputField recoveryNewPinInput;
        [SerializeField] private TMP_InputField recoveryConfirmPinInput;
        [SerializeField] private TextMeshProUGUI recoveryFeedbackText;
        [SerializeField] private CooldownButton recoveryConfirmButton;
        [SerializeField] private CooldownButton recoveryBackButton;

        [Header("Unlocked Panel (Sprint 1 Placeholder)")]
        [SerializeField] private GameObject unlockedPanel;
        [SerializeField] private TextMeshProUGUI unlockedInfoText;
        [SerializeField] private CooldownButton reopenGuideButton;
        [SerializeField] private CooldownButton unlockedCloseButton;

        private LocalStorageService _storage;
        private ParentalConfigData _config;
        private Action _onRequestShowGuide;
        private Action _pendingAuthorizedAction;
        private bool _listenersBound;

        public void Initialize(LocalStorageService storage, Action onRequestShowGuide)
        {
            _storage = storage;
            _onRequestShowGuide = onRequestShowGuide;
            BindListenersOnce();
            Close();
        }

        public void Open()
        {
            OpenForAction(null);
        }

        public void OpenForAction(Action onAuthorized)
        {
            if (_storage == null)
            {
                _storage = new LocalStorageService();
            }

            BindListenersOnce();
            _pendingAuthorizedAction = onAuthorized;
            _config = _storage.LoadParentalConfig();
            ClearAllInputsAndFeedback();

            if (setupQuestion1Label != null) setupQuestion1Label.text = _config.question1;
            if (setupQuestion2Label != null) setupQuestion2Label.text = _config.question2;
            if (recoveryQuestion1Label != null) recoveryQuestion1Label.text = _config.question1;
            if (recoveryQuestion2Label != null) recoveryQuestion2Label.text = _config.question2;

            if (overlayRoot != null) overlayRoot.SetActive(true);
            ShowPanel(IsPinConfigured(_config) ? unlockPanel : setupPanel);
        }

        public void Close()
        {
            _pendingAuthorizedAction = null;
            ClearAllInputsAndFeedback();
            SetAllPanelsInactive();
            if (overlayRoot != null) overlayRoot.SetActive(false);
        }

        private void BindListenersOnce()
        {
            if (_listenersBound) return;
            _listenersBound = true;

            if (setupSaveButton != null) setupSaveButton.onClick.AddListener(HandleSetupSave);
            if (setupCancelButton != null) setupCancelButton.onClick.AddListener(Close);

            if (unlockSubmitButton != null) unlockSubmitButton.onClick.AddListener(HandleUnlockSubmit);
            if (forgotPinButton != null) forgotPinButton.onClick.AddListener(OpenRecoveryPanel);
            if (unlockCancelButton != null) unlockCancelButton.onClick.AddListener(Close);

            if (recoveryConfirmButton != null) recoveryConfirmButton.onClick.AddListener(HandleRecoveryConfirm);
            if (recoveryBackButton != null) recoveryBackButton.onClick.AddListener(OpenUnlockPanel);

            if (reopenGuideButton != null) reopenGuideButton.onClick.AddListener(HandleReopenGuide);
            if (unlockedCloseButton != null) unlockedCloseButton.onClick.AddListener(Close);
        }

        private void HandleSetupSave()
        {
            string pin = setupPinInput != null ? setupPinInput.text.Trim() : string.Empty;
            string confirm = setupPinConfirmInput != null ? setupPinConfirmInput.text.Trim() : string.Empty;
            string ans1 = ParentalSecurity.NormalizeAnswer(setupAnswer1Input != null ? setupAnswer1Input.text : string.Empty);
            string ans2 = ParentalSecurity.NormalizeAnswer(setupAnswer2Input != null ? setupAnswer2Input.text : string.Empty);

            if (!ParentalSecurity.IsValidPin(pin))
            {
                SetText(setupFeedbackText, "El PIN debe tener exactamente 4 números.");
                return;
            }
            if (pin != confirm)
            {
                SetText(setupFeedbackText, "Los dos PIN no coinciden.");
                return;
            }
            if (ans1.Length < 2 || ans2.Length < 2)
            {
                SetText(setupFeedbackText, "Escribe una respuesta corta en ambas preguntas (mínimo 2 letras).");
                return;
            }

            _config = _storage.LoadParentalConfig();
            string salt = ParentalSecurity.GenerateSalt();
            _config.salt = salt;
            _config.pinHash = ParentalSecurity.ComputeHash(salt, pin);
            _config.answer1Hash = ParentalSecurity.ComputeHash(salt, ans1);
            _config.answer2Hash = ParentalSecurity.ComputeHash(salt, ans2);
            _config.hasPinConfigured = true;
            _storage.SaveParentalConfig(_config);

            ClearAllInputsAndFeedback();
            OnUnlocked();
        }

        private void HandleUnlockSubmit()
        {
            string pin = unlockPinInput != null ? unlockPinInput.text.Trim() : string.Empty;
            if (!ParentalSecurity.IsValidPin(pin))
            {
                SetText(unlockFeedbackText, "Ingresa un PIN de 4 números.");
                return;
            }

            if (!ParentalSecurity.VerifyHash(_config.salt, pin, _config.pinHash))
            {
                if (unlockPinInput != null) unlockPinInput.text = string.Empty;
                SetText(unlockFeedbackText, "Ese PIN no coincide. Intenta de nuevo.");
                return;
            }

            ClearAllInputsAndFeedback();
            OnUnlocked();
        }

        private void OpenRecoveryPanel()
        {
            ClearAllInputsAndFeedback();
            ShowPanel(recoveryPanel);
        }

        private void OpenUnlockPanel()
        {
            ClearAllInputsAndFeedback();
            ShowPanel(unlockPanel);
        }

        private void HandleRecoveryConfirm()
        {
            string ans1 = ParentalSecurity.NormalizeAnswer(recoveryAnswer1Input != null ? recoveryAnswer1Input.text : string.Empty);
            string ans2 = ParentalSecurity.NormalizeAnswer(recoveryAnswer2Input != null ? recoveryAnswer2Input.text : string.Empty);
            string newPin = recoveryNewPinInput != null ? recoveryNewPinInput.text.Trim() : string.Empty;
            string confirm = recoveryConfirmPinInput != null ? recoveryConfirmPinInput.text.Trim() : string.Empty;

            bool ans1Ok = ParentalSecurity.VerifyHash(_config.salt, ans1, _config.answer1Hash);
            bool ans2Ok = ParentalSecurity.VerifyHash(_config.salt, ans2, _config.answer2Hash);
            if (!ans1Ok || !ans2Ok)
            {
                SetText(recoveryFeedbackText, "Las respuestas no coinciden. Revisa e intenta de nuevo.");
                return;
            }
            if (!ParentalSecurity.IsValidPin(newPin))
            {
                SetText(recoveryFeedbackText, "El nuevo PIN debe tener exactamente 4 números.");
                return;
            }
            if (newPin != confirm)
            {
                SetText(recoveryFeedbackText, "Los dos PIN nuevos no coinciden.");
                return;
            }

            _config = _storage.LoadParentalConfig();
            string newSalt = ParentalSecurity.GenerateSalt();
            _config.salt = newSalt;
            _config.pinHash = ParentalSecurity.ComputeHash(newSalt, newPin);
            _config.answer1Hash = ParentalSecurity.ComputeHash(newSalt, ans1);
            _config.answer2Hash = ParentalSecurity.ComputeHash(newSalt, ans2);
            _config.hasPinConfigured = true;
            _storage.SaveParentalConfig(_config);

            ClearAllInputsAndFeedback();
            OnUnlocked();
        }

        private void OnUnlocked()
        {
            if (_pendingAuthorizedAction != null)
            {
                Action callback = _pendingAuthorizedAction;
                Close();
                callback.Invoke();
                return;
            }

            if (SceneRouter.CanLoad(SceneNames.CaregiverPanel))
            {
                Close();
                SceneRouter.GoToCaregiverPanel();
                return;
            }

            SetText(unlockedInfoText, "Acceso verificado 100% offline. El panel completo de cuidadores se agrega en el próximo sprint.");
            ShowPanel(unlockedPanel);
        }

        private void HandleReopenGuide()
        {
            Close();
            _onRequestShowGuide?.Invoke();
        }

        private void ShowPanel(GameObject target)
        {
            SetAllPanelsInactive();
            if (target != null) target.SetActive(true);
        }

        private void SetAllPanelsInactive()
        {
            if (setupPanel != null) setupPanel.SetActive(false);
            if (unlockPanel != null) unlockPanel.SetActive(false);
            if (recoveryPanel != null) recoveryPanel.SetActive(false);
            if (unlockedPanel != null) unlockedPanel.SetActive(false);
        }

        private void ClearAllInputsAndFeedback()
        {
            ClearInput(setupPinInput);
            ClearInput(setupPinConfirmInput);
            ClearInput(setupAnswer1Input);
            ClearInput(setupAnswer2Input);
            ClearInput(unlockPinInput);
            ClearInput(recoveryAnswer1Input);
            ClearInput(recoveryAnswer2Input);
            ClearInput(recoveryNewPinInput);
            ClearInput(recoveryConfirmPinInput);

            SetText(setupFeedbackText, string.Empty);
            SetText(unlockFeedbackText, string.Empty);
            SetText(recoveryFeedbackText, string.Empty);
        }

        private static void ClearInput(TMP_InputField field)
        {
            if (field != null) field.text = string.Empty;
        }

        private static bool IsPinConfigured(ParentalConfigData cfg)
        {
            return cfg != null
                && cfg.hasPinConfigured
                && !string.IsNullOrEmpty(cfg.pinHash)
                && !string.IsNullOrEmpty(cfg.salt);
        }

        private static void SetText(TextMeshProUGUI label, string value)
        {
            if (label != null) label.text = value;
        }
    }
}
