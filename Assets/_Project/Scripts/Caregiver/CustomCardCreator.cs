using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using HablaConmigo.Activities;
using HablaConmigo.Audio;
using HablaConmigo.Core;
using HablaConmigo.Data;
using HablaConmigo.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace HablaConmigo.Caregiver
{
    public class CustomCardCreator : MonoBehaviour
    {
        private enum RecordingTarget
        {
            None,
            Voice,
            Clue
        }

        private static readonly Color SurfaceWarm = new Color(0.937f, 0.918f, 0.875f, 1f); // #EFEADF
        private static readonly Color SurfaceCard = new Color(0.984f, 0.976f, 0.957f, 1f); // #FBF9F4
        private static readonly Color CalmBlue = new Color(0.290f, 0.565f, 0.886f, 1f); // #4A90E2
        private static readonly Color SuccessGreen = new Color(0.361f, 0.769f, 0.537f, 1f); // #5CC489
        private static readonly Color RewardAmber = new Color(0.965f, 0.722f, 0.298f, 1f); // #F6B84C
        private static readonly Color SoftCoral = new Color(0.949f, 0.549f, 0.490f, 1f); // #F28C7D
        private static readonly Color TextMain = new Color(0.173f, 0.227f, 0.278f, 1f); // #2C3A47
        private static readonly Color TextMuted = new Color(0.361f, 0.420f, 0.471f, 1f);
        private static readonly Color TextLight = new Color(0.969f, 0.957f, 0.925f, 1f);

        [Header("Card List (Left)")]
        [SerializeField] private CooldownButton newCardButton;
        [SerializeField] private Transform cardListContainer;
        [SerializeField] private GameObject cardRowTemplate;
        [SerializeField] private TextMeshProUGUI emptyListText;

        [Header("Editor Form (Right)")]
        [SerializeField] private TextMeshProUGUI formTitleText;
        [SerializeField] private TMP_InputField wordInput;
        [SerializeField] private CooldownButton[] categoryButtons;
        [SerializeField] private TextMeshProUGUI[] categoryLabels;

        [Header("Photo")]
        [SerializeField] private Image photoPreviewImage;
        [SerializeField] private TextMeshProUGUI photoPlaceholderText;
        [SerializeField] private CooldownButton takePhotoButton;
        [SerializeField] private CooldownButton pickPhotoButton;
        [SerializeField] private CooldownButton generateTestPhotoButton;
        [SerializeField] private CooldownButton clearPhotoButton;

        [Header("Replace Base Card (Avoid Duplicates)")]
        [SerializeField] private WordCardCatalogSO baseCardCatalog;
        [SerializeField] private CooldownButton pickReplaceBaseButton;
        [SerializeField] private TextMeshProUGUI replaceBaseLabel;
        [SerializeField] private CooldownButton clearReplaceBaseButton;

        [Header("Base Card Picker Modal")]
        [SerializeField] private GameObject basePickerModalRoot;
        [SerializeField] private TextMeshProUGUI basePickerTitleText;
        [SerializeField] private Transform basePickerListContainer;
        [SerializeField] private GameObject basePickerRowTemplate;
        [SerializeField] private CooldownButton basePickerCloseButton;

        [Header("Live Camera Capture Modal")]
        [SerializeField] private GameObject cameraModalRoot;
        [SerializeField] private RawImage cameraPreviewRawImage;
        [SerializeField] private AspectRatioFitter cameraPreviewAspect;
        [SerializeField] private TextMeshProUGUI cameraStatusText;
        [SerializeField] private CooldownButton cameraCaptureButton;
        [SerializeField] private CooldownButton cameraConfirmButton;
        [SerializeField] private CooldownButton cameraRetakeButton;
        [SerializeField] private CooldownButton cameraSwitchButton;
        [SerializeField] private CooldownButton cameraCancelButton;

        [Header("Pronunciation Audio (Optional - falls back to TTS)")]
        [SerializeField] private CooldownButton recordVoiceButton;
        [SerializeField] private TextMeshProUGUI recordVoiceLabel;
        [SerializeField] private CooldownButton playVoiceButton;
        [SerializeField] private CooldownButton clearVoiceButton;
        [SerializeField] private TextMeshProUGUI voiceStatusText;

        [Header("Greeting / Clue Audio (Required for Magic Box 2-3 Stars)")]
        [SerializeField] private CooldownButton recordClueButton;
        [SerializeField] private TextMeshProUGUI recordClueLabel;
        [SerializeField] private CooldownButton playClueButton;
        [SerializeField] private CooldownButton clearClueButton;
        [SerializeField] private TextMeshProUGUI clueStatusText;

        [Header("Eligibility & Actions")]
        [SerializeField] private Image magicBoxBadgeBackground;
        [SerializeField] private TextMeshProUGUI magicBoxBadgeText;
        [SerializeField] private TextMeshProUGUI feedbackText;
        [SerializeField] private CooldownButton saveCardButton;
        [SerializeField] private CooldownButton deleteCardButton;

        [Header("Optional Delete Confirmation")]
        [SerializeField] private GameObject deleteConfirmRoot;
        [SerializeField] private TextMeshProUGUI deleteConfirmText;
        [SerializeField] private CooldownButton deleteConfirmYesButton;
        [SerializeField] private CooldownButton deleteConfirmNoButton;

        private readonly List<GameObject> _spawnedRows = new List<GameObject>();
        private readonly List<GameObject> _spawnedPickerRows = new List<GameObject>();
        private readonly List<UnityEngine.Object> _rowAssets = new List<UnityEngine.Object>();

        private ChildProfileData _activeProfile;
        private LocalStorageService _storage;
        private MediaFileManager _media;
        private CustomCardsStoreData _store;
        private Action<string> _onToast;

        private string _editingCardId;
        private string _replacesBaseCardId = string.Empty;
        private string _existingImageFile = string.Empty;
        private string _existingVoiceFile = string.Empty;
        private string _existingClueFile = string.Empty;
        private WordCategory _selectedCategory = WordCategory.Familia;

        private bool _imageRemoved;
        private bool _voiceRemoved;
        private bool _clueRemoved;

        private Texture2D _stagedImageTex;
        private Sprite _previewSprite;
        private AudioClip _stagedVoiceClip;
        private AudioClip _stagedClueClip;
        private string _stagedVoiceTempFile;
        private string _stagedClueTempFile;

        private RecordingTarget _recordingTarget = RecordingTarget.None;
        private string _recordingDevice;
        private AudioClip _recordingClip;
        private float _recordingElapsed;

        private bool _listenersBound;
        private bool _isOpeningCamera;
        private bool _isWaitingNativeMedia;
        private Texture2D _pendingCameraCapture;
        private WebCamTexture _activeWebCam;
        private WebCamDevice[] _cameraDevices;
        private int _cameraDeviceIndex;

        public void SetProfile(ChildProfileData profile, LocalStorageService storage, MediaFileManager mediaManager, Action<string> onToast)
        {
            StopActiveRecording(false);
            ClearStagedAssets();

            _activeProfile = profile;
            _storage = storage;
            _media = mediaManager;
            _onToast = onToast;

            BindListenersOnce();

            if (cardRowTemplate != null) cardRowTemplate.SetActive(false);
            if (deleteConfirmRoot != null) deleteConfirmRoot.SetActive(false);
            if (basePickerRowTemplate != null) basePickerRowTemplate.SetActive(false);
            if (basePickerModalRoot != null) basePickerModalRoot.SetActive(false);
            CloseCameraModal();
#if !UNITY_EDITOR
            if (generateTestPhotoButton != null) generateTestPhotoButton.gameObject.SetActive(false);
#endif

            bool hasProfile = _activeProfile != null && !string.IsNullOrWhiteSpace(_activeProfile.id);
            if (saveCardButton != null) saveCardButton.interactable = hasProfile;
            if (newCardButton != null) newCardButton.interactable = hasProfile;

            _store = hasProfile && _storage != null
                ? _storage.LoadCustomCards(_activeProfile.id)
                : new CustomCardsStoreData();

            RefreshCardList();
            StartNewCard();
        }

        private void OnDisable()
        {
            StopActiveRecording(false);
            CloseCameraModal();
        }

        private void OnDestroy()
        {
            StopActiveRecording(false);
            CloseCameraModal();
            ClearStagedAssets();
            ClearSpawnedRows();
            ClearPickerRows();
        }

        private void Update()
        {
            if (NativeMediaBridge.TryConsumePendingResult(out string mediaPath, out string mediaErr, out Action<string, string> mediaCallback))
            {
                mediaCallback?.Invoke(mediaPath, mediaErr);
            }

            if (_activeWebCam != null && _activeWebCam.isPlaying && cameraPreviewRawImage != null)
            {
                UpdateCameraPreviewTransform();
            }

            if (_recordingTarget == RecordingTarget.None) return;

            _recordingElapsed += Time.unscaledDeltaTime;
            int remaining = Mathf.Max(0, Mathf.CeilToInt(MediaFileManager.MaxRecordingSeconds - _recordingElapsed));
            string timerText = $"Grabando... {remaining}s (toca Detener)";

            if (_recordingTarget == RecordingTarget.Voice)
            {
                if (voiceStatusText != null) voiceStatusText.text = timerText;
            }
            else if (_recordingTarget == RecordingTarget.Clue)
            {
                if (clueStatusText != null) clueStatusText.text = timerText;
            }

            if (_recordingElapsed >= MediaFileManager.MaxRecordingSeconds)
            {
                StopActiveRecording(true);
            }
        }

        private void BindListenersOnce()
        {
            if (_listenersBound) return;
            _listenersBound = true;

            if (newCardButton != null) newCardButton.onClick.AddListener(StartNewCard);
            if (takePhotoButton != null) takePhotoButton.onClick.AddListener(HandleOpenCamera);
            if (pickPhotoButton != null) pickPhotoButton.onClick.AddListener(HandlePickPhoto);
            if (generateTestPhotoButton != null) generateTestPhotoButton.onClick.AddListener(HandleGenerateTestPhoto);
            if (clearPhotoButton != null) clearPhotoButton.onClick.AddListener(HandleClearPhoto);

            if (pickReplaceBaseButton != null) pickReplaceBaseButton.onClick.AddListener(OpenBaseCardPicker);
            if (clearReplaceBaseButton != null) clearReplaceBaseButton.onClick.AddListener(ClearReplaceBaseSelection);
            if (basePickerCloseButton != null) basePickerCloseButton.onClick.AddListener(CloseBaseCardPicker);

            if (cameraCaptureButton != null) cameraCaptureButton.onClick.AddListener(HandleCaptureCameraPhoto);
            if (cameraConfirmButton != null) cameraConfirmButton.onClick.AddListener(HandleConfirmCapturedPhoto);
            if (cameraRetakeButton != null) cameraRetakeButton.onClick.AddListener(HandleRetakeCameraPhoto);
            if (cameraSwitchButton != null) cameraSwitchButton.onClick.AddListener(HandleSwitchCamera);
            if (cameraCancelButton != null) cameraCancelButton.onClick.AddListener(CloseCameraModal);

            if (recordVoiceButton != null) recordVoiceButton.onClick.AddListener(() => ToggleRecording(RecordingTarget.Voice));
            if (playVoiceButton != null) playVoiceButton.onClick.AddListener(HandlePlayVoicePreview);
            if (clearVoiceButton != null) clearVoiceButton.onClick.AddListener(HandleClearVoice);

            if (recordClueButton != null) recordClueButton.onClick.AddListener(() => ToggleRecording(RecordingTarget.Clue));
            if (playClueButton != null) playClueButton.onClick.AddListener(HandlePlayCluePreview);
            if (clearClueButton != null) clearClueButton.onClick.AddListener(HandleClearClue);

            if (saveCardButton != null) saveCardButton.onClick.AddListener(HandleSaveCard);
            if (deleteCardButton != null) deleteCardButton.onClick.AddListener(HandleRequestDeleteCard);
            if (deleteConfirmYesButton != null) deleteConfirmYesButton.onClick.AddListener(HandleConfirmDeleteCard);
            if (deleteConfirmNoButton != null) deleteConfirmNoButton.onClick.AddListener(() =>
            {
                if (deleteConfirmRoot != null) deleteConfirmRoot.SetActive(false);
            });

            if (categoryButtons != null)
            {
                int count = Mathf.Min(categoryButtons.Length, ActivityProfileHelper.AllCategories.Length);
                for (int i = 0; i < count; i++)
                {
                    WordCategory cat = ActivityProfileHelper.AllCategories[i];
                    if (categoryLabels != null && i < categoryLabels.Length && categoryLabels[i] != null)
                    {
                        categoryLabels[i].text = ActivityProfileHelper.FormatCategoryLabel(cat);
                    }
                    CooldownButton btn = categoryButtons[i];
                    if (btn != null)
                    {
                        btn.onClick.AddListener(() => SetCategory(cat));
                    }
                }
            }
        }

        private void StartNewCard()
        {
            StopActiveRecording(false);
            ClearStagedAssets();

            _editingCardId = null;
            _replacesBaseCardId = string.Empty;
            _existingImageFile = string.Empty;
            _existingVoiceFile = string.Empty;
            _existingClueFile = string.Empty;
            _imageRemoved = false;
            _voiceRemoved = false;
            _clueRemoved = false;

            if (formTitleText != null) formTitleText.text = "Nueva tarjeta personalizada";
            if (wordInput != null) wordInput.text = string.Empty;
            if (deleteCardButton != null) deleteCardButton.gameObject.SetActive(false);
            SetFeedback(string.Empty, TextMuted);

            SetCategory(WordCategory.Familia);
            RefreshFormPreview();
        }

        private void LoadCardIntoEditor(CustomCardRecord record)
        {
            if (record == null || _activeProfile == null) return;

            StopActiveRecording(false);
            ClearStagedAssets();

            _editingCardId = record.id;
            _replacesBaseCardId = record.replacesBaseCardId ?? string.Empty;
            _existingImageFile = record.imageFileName ?? string.Empty;
            _existingVoiceFile = record.voiceAudioFileName ?? string.Empty;
            _existingClueFile = record.clueAudioFileName ?? string.Empty;
            _imageRemoved = false;
            _voiceRemoved = false;
            _clueRemoved = false;

            if (formTitleText != null) formTitleText.text = $"Editar: {record.displayWord}";
            if (wordInput != null) wordInput.text = record.displayWord ?? string.Empty;
            if (deleteCardButton != null) deleteCardButton.gameObject.SetActive(true);
            SetFeedback(string.Empty, TextMuted);

            if (!string.IsNullOrEmpty(_existingImageFile) && _media != null)
            {
                _previewSprite = _media.LoadSprite(_activeProfile.id, _existingImageFile);
            }
            if (!string.IsNullOrEmpty(_existingVoiceFile) && _media != null)
            {
                _stagedVoiceClip = _media.LoadAudioClip(_activeProfile.id, _existingVoiceFile);
            }
            if (!string.IsNullOrEmpty(_existingClueFile) && _media != null)
            {
                _stagedClueClip = _media.LoadAudioClip(_activeProfile.id, _existingClueFile);
            }

            SetCategory(record.category);
            RefreshFormPreview();
        }

        private void SetCategory(WordCategory category)
        {
            _selectedCategory = category;

            if (!string.IsNullOrEmpty(_replacesBaseCardId))
            {
                WordCardSO replaced = FindBaseCardById(_replacesBaseCardId);
                if (replaced != null && replaced.category != _selectedCategory)
                {
                    _replacesBaseCardId = string.Empty;
                }
            }
            RefreshReplaceBaseLabel();

            if (categoryButtons == null) return;

            int count = Mathf.Min(categoryButtons.Length, ActivityProfileHelper.AllCategories.Length);
            for (int i = 0; i < count; i++)
            {
                WordCategory cat = ActivityProfileHelper.AllCategories[i];
                bool selected = cat == _selectedCategory;
                if (categoryButtons[i] != null && categoryButtons[i].targetGraphic != null)
                {
                    categoryButtons[i].targetGraphic.color = selected
                        ? ActivityProfileHelper.GetCategoryColor(cat)
                        : SurfaceWarm;
                }
                if (categoryLabels != null && i < categoryLabels.Length && categoryLabels[i] != null)
                {
                    categoryLabels[i].color = selected ? TextLight : TextMain;
                }
            }
        }

        private void HandlePickPhoto()
        {
            if (_activeProfile == null)
            {
                SetFeedback("Crea o selecciona un perfil primero.", SoftCoral);
                return;
            }

            if (_isWaitingNativeMedia) return;

#if UNITY_EDITOR
            string path = EditorUtility.OpenFilePanel("Elegir foto (PNG/JPG)", "", "png,jpg,jpeg");
            if (string.IsNullOrEmpty(path)) return;

            try
            {
                byte[] bytes = File.ReadAllBytes(path);
                Texture2D normalized = MediaFileManager.DecodeAndNormalizeImageBytes(bytes, MediaFileManager.MaxImageDimension);
                if (normalized == null)
                {
                    SetFeedback("No se pudo leer esa imagen. Usa PNG o JPG.", SoftCoral);
                    return;
                }

                SetStagedImage(normalized);
                SetFeedback($"Foto lista ({normalized.width}x{normalized.height} px).", SuccessGreen);
            }
            catch (Exception ex)
            {
                SetFeedback($"Error leyendo foto: {ex.Message}", SoftCoral);
            }
#elif UNITY_ANDROID || UNITY_IOS
            _isWaitingNativeMedia = true;
            SetFeedback("Abriendo galería...", CalmBlue);
            NativeMediaBridge.PickPhotoFromGallery(MediaFileManager.MaxImageDimension, OnNativeGalleryResult);
#else
            SetFeedback("Selector de galería no disponible en esta plataforma.", SoftCoral);
#endif
        }

        private void OnNativeGalleryResult(string filePath, string errorCode)
        {
            _isWaitingNativeMedia = false;

            if (string.Equals(errorCode, "CANCELLED", StringComparison.Ordinal))
            {
                SetFeedback(string.Empty, TextMuted);
                return;
            }

            if (!string.IsNullOrEmpty(errorCode) || string.IsNullOrEmpty(filePath))
            {
                if (string.Equals(errorCode, "PERMISSION_DENIED", StringComparison.Ordinal))
                {
                    SetFeedback("Permiso de fotos denegado. Habilítalo en Ajustes.", SoftCoral);
                }
                else
                {
                    SetFeedback("No se pudo abrir o cargar la foto de la galería.", SoftCoral);
                }
                return;
            }

            LoadNormalizedTempImage(filePath, "Foto elegida");
        }

        private void HandleOpenCamera()
        {
            if (_activeProfile == null)
            {
                SetFeedback("Crea o selecciona un perfil primero.", SoftCoral);
                return;
            }

            if (_isOpeningCamera || _isWaitingNativeMedia) return;

#if UNITY_IOS && !UNITY_EDITOR
            _isWaitingNativeMedia = true;
            SetFeedback("Abriendo cámara...", CalmBlue);
            NativeMediaBridge.CapturePhotoWithNativeCamera(MediaFileManager.MaxImageDimension, OnNativeCameraResult);
#elif UNITY_ANDROID && !UNITY_EDITOR
            StartCoroutine(OpenAndroidNativeCameraCoroutine());
#else
            OpenWebCamFallbackModal();
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private IEnumerator OpenAndroidNativeCameraCoroutine()
        {
            _isWaitingNativeMedia = true;
            SetFeedback("Abriendo cámara...", CalmBlue);

            if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Camera))
            {
                UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Camera);
                float permWait = 0f;
                while (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Camera) && permWait < 6f)
                {
                    permWait += Time.unscaledDeltaTime;
                    yield return null;
                }
            }

            if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Camera))
            {
                _isWaitingNativeMedia = false;
                SetFeedback("Permiso de cámara denegado.", SoftCoral);
                yield break;
            }

            NativeMediaBridge.CapturePhotoWithNativeCamera(MediaFileManager.MaxImageDimension, OnNativeCameraResult);
        }
#endif

        private void OnNativeCameraResult(string filePath, string errorCode)
        {
            _isWaitingNativeMedia = false;

            if (string.Equals(errorCode, "CANCELLED", StringComparison.Ordinal))
            {
                SetFeedback(string.Empty, TextMuted);
                return;
            }

            if (string.Equals(errorCode, "NO_CAMERA", StringComparison.Ordinal)
                || string.Equals(errorCode, "FALLBACK_WEBCAM", StringComparison.Ordinal))
            {
                OpenWebCamFallbackModal();
                return;
            }

            if (string.Equals(errorCode, "PERMISSION_DENIED", StringComparison.Ordinal))
            {
                SetFeedback("Permiso de cámara denegado. Habilítalo en Ajustes.", SoftCoral);
                return;
            }

            if (!string.IsNullOrEmpty(errorCode) || string.IsNullOrEmpty(filePath))
            {
                SetFeedback("No se pudo obtener la foto de la cámara.", SoftCoral);
                return;
            }

            LoadNormalizedTempImage(filePath, "Foto tomada");
        }

        private void LoadNormalizedTempImage(string tempFilePath, string label)
        {
            try
            {
                byte[] bytes = File.ReadAllBytes(tempFilePath);
                Texture2D normalized = MediaFileManager.DecodeAndNormalizeImageBytes(bytes, MediaFileManager.MaxImageDimension);
                if (normalized == null)
                {
                    SetFeedback("No se pudo procesar la foto seleccionada.", SoftCoral);
                    return;
                }

                SetStagedImage(normalized);
                SetFeedback($"{label} ({normalized.width}x{normalized.height} px).", SuccessGreen);
            }
            catch (Exception ex)
            {
                SetFeedback($"Error cargando foto: {ex.Message}", SoftCoral);
            }
            finally
            {
                try
                {
                    if (File.Exists(tempFilePath)) File.Delete(tempFilePath);
                }
                catch
                {
                    // Ignore temp cache cleanup errors.
                }
            }
        }

        private void OpenWebCamFallbackModal()
        {
            if (_isOpeningCamera) return;
            if (cameraModalRoot == null || cameraPreviewRawImage == null)
            {
                SetFeedback("Vista de cámara no configurada. Re-ejecuta Sprint QA-1.", SoftCoral);
                return;
            }

            ClearPendingCameraCapture();
            ResetCameraPreviewTransform();
            SetCameraModalConfirmMode(false);
            StartCoroutine(OpenCameraCoroutine());
        }

        private IEnumerator OpenCameraCoroutine()
        {
            _isOpeningCamera = true;
            cameraModalRoot.SetActive(true);
            SetCameraModalConfirmMode(false);
            ResetCameraPreviewTransform();
            if (cameraCaptureButton != null) cameraCaptureButton.interactable = false;
            if (cameraSwitchButton != null) cameraSwitchButton.interactable = false;
            if (cameraStatusText != null) cameraStatusText.text = "Abriendo cámara...";

#if UNITY_ANDROID && !UNITY_EDITOR
            if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Camera))
            {
                UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Camera);
                float permWait = 0f;
                while (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Camera) && permWait < 6f)
                {
                    permWait += Time.unscaledDeltaTime;
                    yield return null;
                }
            }

            if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Camera))
            {
                if (cameraStatusText != null) cameraStatusText.text = "Permiso de cámara denegado.";
                SetFeedback("Permiso de cámara denegado.", SoftCoral);
                _isOpeningCamera = false;
                yield break;
            }
#else
            if (!Application.HasUserAuthorization(UserAuthorization.WebCam))
            {
                yield return Application.RequestUserAuthorization(UserAuthorization.WebCam);
            }

            if (!Application.HasUserAuthorization(UserAuthorization.WebCam))
            {
                if (cameraStatusText != null) cameraStatusText.text = "Permiso de cámara denegado.";
                SetFeedback("Permiso de cámara denegado.", SoftCoral);
                _isOpeningCamera = false;
                yield break;
            }
#endif

            _cameraDevices = WebCamTexture.devices;
            if (_cameraDevices == null || _cameraDevices.Length == 0)
            {
                if (cameraStatusText != null) cameraStatusText.text = "No se encontró ninguna cámara en este dispositivo.";
                SetFeedback("No se detectó cámara en este dispositivo.", SoftCoral);
                _isOpeningCamera = false;
                yield break;
            }

            // Prefer rear-facing camera on mobile devices.
            _cameraDeviceIndex = 0;
            for (int i = 0; i < _cameraDevices.Length; i++)
            {
                if (!_cameraDevices[i].isFrontFacing)
                {
                    _cameraDeviceIndex = i;
                    break;
                }
            }

            if (cameraSwitchButton != null)
            {
                cameraSwitchButton.gameObject.SetActive(_cameraDevices.Length > 1);
                cameraSwitchButton.interactable = _cameraDevices.Length > 1;
            }

            yield return StartWebCamAtIndex(_cameraDeviceIndex);
            _isOpeningCamera = false;
        }

        private IEnumerator StartWebCamAtIndex(int index)
        {
            StopActiveWebCam();
            if (_cameraDevices == null || _cameraDevices.Length == 0) yield break;

            _cameraDeviceIndex = Mathf.Clamp(index, 0, _cameraDevices.Length - 1);
            WebCamDevice dev = _cameraDevices[_cameraDeviceIndex];
            _activeWebCam = new WebCamTexture(dev.name, 1280, 720, 30);
            cameraPreviewRawImage.texture = _activeWebCam;
            _activeWebCam.Play();

            float wait = 0f;
            while (_activeWebCam != null && _activeWebCam.width <= 16 && wait < 3f)
            {
                wait += Time.unscaledDeltaTime;
                yield return null;
            }

            if (_activeWebCam == null || _activeWebCam.width <= 16)
            {
                if (cameraStatusText != null) cameraStatusText.text = "No se pudo iniciar la vista de cámara.";
                if (cameraCaptureButton != null) cameraCaptureButton.interactable = false;
                yield break;
            }

            UpdateCameraPreviewTransform();
            if (cameraStatusText != null)
            {
                string side = dev.isFrontFacing ? "Cámara frontal" : "Cámara trasera";
                cameraStatusText.text = $"{side} lista. Toca 'Tomar foto'.";
            }
            if (cameraCaptureButton != null) cameraCaptureButton.interactable = true;
        }

        private void ResetCameraPreviewTransform()
        {
            if (cameraPreviewRawImage == null) return;
            cameraPreviewRawImage.rectTransform.localEulerAngles = Vector3.zero;
            cameraPreviewRawImage.rectTransform.localScale = Vector3.one;
            cameraPreviewRawImage.uvRect = new Rect(0f, 0f, 1f, 1f);
        }

        private void SetCameraModalConfirmMode(bool confirming)
        {
            if (cameraCaptureButton != null) cameraCaptureButton.gameObject.SetActive(!confirming);
            if (cameraSwitchButton != null)
            {
                bool hasMultiple = _cameraDevices != null && _cameraDevices.Length > 1;
                cameraSwitchButton.gameObject.SetActive(!confirming && hasMultiple);
            }
            if (cameraConfirmButton != null) cameraConfirmButton.gameObject.SetActive(confirming);
            if (cameraRetakeButton != null) cameraRetakeButton.gameObject.SetActive(confirming);
        }

        private void ClearPendingCameraCapture()
        {
            DestroyUnityObject(_pendingCameraCapture);
            _pendingCameraCapture = null;
        }

        private void UpdateCameraPreviewTransform()
        {
            if (_activeWebCam == null || cameraPreviewRawImage == null) return;

            int angle = ((_activeWebCam.videoRotationAngle % 360) + 360) % 360;
            cameraPreviewRawImage.rectTransform.localEulerAngles = new Vector3(0f, 0f, -angle);
            cameraPreviewRawImage.rectTransform.localScale = Vector3.one;

            bool mirrorV = _activeWebCam.videoVerticallyMirrored;
            cameraPreviewRawImage.uvRect = mirrorV
                ? new Rect(0f, 1f, 1f, -1f)
                : new Rect(0f, 0f, 1f, 1f);

            if (cameraPreviewAspect != null && _activeWebCam.height > 0)
            {
                cameraPreviewAspect.aspectRatio = (float)_activeWebCam.width / _activeWebCam.height;
            }
        }

        private void HandleSwitchCamera()
        {
            if (_cameraDevices == null || _cameraDevices.Length <= 1 || _isOpeningCamera) return;
            ClearPendingCameraCapture();
            SetCameraModalConfirmMode(false);
            int nextIndex = (_cameraDeviceIndex + 1) % _cameraDevices.Length;
            StartCoroutine(StartWebCamAtIndex(nextIndex));
        }

        private void HandleCaptureCameraPhoto()
        {
            if (_activeWebCam == null || !_activeWebCam.isPlaying)
            {
                SetFeedback("La cámara aún no está lista.", SoftCoral);
                return;
            }

            Texture2D captured = MediaFileManager.CaptureWebCamTexture(_activeWebCam, MediaFileManager.MaxImageDimension);
            if (captured == null)
            {
                SetFeedback("No se pudo capturar la foto. Intenta de nuevo.", SoftCoral);
                return;
            }

            if (cameraConfirmButton == null)
            {
                SetStagedImage(captured);
                CloseCameraModal();
                SetFeedback($"Foto tomada ({captured.width}x{captured.height} px).", SuccessGreen);
                return;
            }

            ClearPendingCameraCapture();
            _pendingCameraCapture = captured;
            StopActiveWebCam();
            ResetCameraPreviewTransform();

            if (cameraPreviewRawImage != null)
            {
                cameraPreviewRawImage.texture = captured;
            }
            if (cameraPreviewAspect != null && captured.height > 0)
            {
                cameraPreviewAspect.aspectRatio = (float)captured.width / captured.height;
            }
            if (cameraStatusText != null)
            {
                cameraStatusText.text = "¿Se ve derecha? Toca 'Usar foto' o 'Repetir'.";
            }
            SetCameraModalConfirmMode(true);
        }

        private void HandleConfirmCapturedPhoto()
        {
            if (_pendingCameraCapture == null)
            {
                CloseCameraModal();
                return;
            }

            Texture2D confirmed = _pendingCameraCapture;
            _pendingCameraCapture = null;
            SetStagedImage(confirmed);
            CloseCameraModal();
            SetFeedback($"Foto tomada ({confirmed.width}x{confirmed.height} px).", SuccessGreen);
        }

        private void HandleRetakeCameraPhoto()
        {
            ClearPendingCameraCapture();
            ResetCameraPreviewTransform();
            SetCameraModalConfirmMode(false);
            if (cameraPreviewRawImage != null) cameraPreviewRawImage.texture = null;
            if (_cameraDevices != null && _cameraDevices.Length > 0)
            {
                StartCoroutine(StartWebCamAtIndex(_cameraDeviceIndex));
            }
            else
            {
                StartCoroutine(OpenCameraCoroutine());
            }
        }

        private void CloseCameraModal()
        {
            _isOpeningCamera = false;
            StopActiveWebCam();
            ClearPendingCameraCapture();
            ResetCameraPreviewTransform();
            if (cameraPreviewRawImage != null) cameraPreviewRawImage.texture = null;
            SetCameraModalConfirmMode(false);
            if (cameraModalRoot != null) cameraModalRoot.SetActive(false);
        }

        private void StopActiveWebCam()
        {
            if (_activeWebCam == null) return;
            if (_activeWebCam.isPlaying)
            {
                _activeWebCam.Stop();
            }
            DestroyUnityObject(_activeWebCam);
            _activeWebCam = null;
        }

        private void OpenBaseCardPicker()
        {
            if (basePickerModalRoot == null || basePickerListContainer == null || basePickerRowTemplate == null) return;

            ClearPickerRows();
            if (basePickerTitleText != null)
            {
                basePickerTitleText.text = $"Reemplazar tarjeta de {ActivityProfileHelper.FormatCategoryLabel(_selectedCategory)}";
            }

            SpawnPickerRow("Ninguna (tarjeta adicional)", "Mantiene todas las tarjetas base", string.IsNullOrEmpty(_replacesBaseCardId), () =>
            {
                _replacesBaseCardId = string.Empty;
                RefreshReplaceBaseLabel();
                CloseBaseCardPicker();
            });

            if (baseCardCatalog != null)
            {
                List<WordCardSO> baseCards = baseCardCatalog.GetByCategory(_selectedCategory);
                for (int i = 0; i < baseCards.Count; i++)
                {
                    WordCardSO card = baseCards[i];
                    if (card == null) continue;
                    string id = card.id;
                    string word = card.displayWord;
                    bool selected = id == _replacesBaseCardId;
                    SpawnPickerRow(word, "Reemplaza la tarjeta base para evitar duplicados", selected, () =>
                    {
                        _replacesBaseCardId = id;
                        if (wordInput != null && string.IsNullOrWhiteSpace(wordInput.text))
                        {
                            wordInput.text = word;
                        }
                        RefreshReplaceBaseLabel();
                        CloseBaseCardPicker();
                    });
                }
            }

            basePickerModalRoot.SetActive(true);

            var scroll = basePickerListContainer.GetComponentInParent<ScrollRect>();
            if (scroll != null)
            {
                Canvas.ForceUpdateCanvases();
                scroll.verticalNormalizedPosition = 1f;
            }
        }

        private void SpawnPickerRow(string title, string subtitle, bool selected, Action onClick)
        {
            GameObject row = Instantiate(basePickerRowTemplate, basePickerListContainer);
            row.SetActive(true);
            _spawnedPickerRows.Add(row);

            var bg = row.GetComponent<Image>();
            if (bg != null) bg.color = selected ? CalmBlue : SurfaceCard;

            var titleTmp = row.transform.Find("Title")?.GetComponent<TextMeshProUGUI>();
            if (titleTmp != null)
            {
                titleTmp.text = title;
                titleTmp.color = selected ? TextLight : TextMain;
            }

            var subTmp = row.transform.Find("Subtitle")?.GetComponent<TextMeshProUGUI>();
            if (subTmp != null)
            {
                subTmp.text = subtitle;
                subTmp.color = selected ? TextLight : TextMuted;
            }

            var btn = row.GetComponent<CooldownButton>();
            if (btn != null)
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => onClick?.Invoke());
            }
        }

        private void ClearReplaceBaseSelection()
        {
            _replacesBaseCardId = string.Empty;
            RefreshReplaceBaseLabel();
        }

        private void CloseBaseCardPicker()
        {
            ClearPickerRows();
            if (basePickerModalRoot != null) basePickerModalRoot.SetActive(false);
        }

        private void ClearPickerRows()
        {
            for (int i = 0; i < _spawnedPickerRows.Count; i++)
            {
                if (_spawnedPickerRows[i] != null) Destroy(_spawnedPickerRows[i]);
            }
            _spawnedPickerRows.Clear();
        }

        private void RefreshReplaceBaseLabel()
        {
            bool hasReplace = !string.IsNullOrEmpty(_replacesBaseCardId);
            if (clearReplaceBaseButton != null) clearReplaceBaseButton.interactable = hasReplace;
            if (replaceBaseLabel == null) return;

            if (!hasReplace)
            {
                replaceBaseLabel.text = "Ninguna (tarjeta adicional)";
                return;
            }

            WordCardSO baseCard = FindBaseCardById(_replacesBaseCardId);
            replaceBaseLabel.text = baseCard != null
                ? $"Reemplaza: {baseCard.displayWord}"
                : $"Reemplaza ID: {_replacesBaseCardId}";
        }

        private WordCardSO FindBaseCardById(string cardId)
        {
            if (baseCardCatalog == null || string.IsNullOrEmpty(cardId) || baseCardCatalog.cards == null) return null;
            for (int i = 0; i < baseCardCatalog.cards.Count; i++)
            {
                WordCardSO c = baseCardCatalog.cards[i];
                if (c != null && c.id == cardId) return c;
            }
            return null;
        }

        private void HandleGenerateTestPhoto()
        {
            string seed = wordInput != null && !string.IsNullOrWhiteSpace(wordInput.text)
                ? wordInput.text.Trim()
                : DateTime.Now.Ticks.ToString();
            Color accent = ActivityProfileHelper.GetCategoryColor(_selectedCategory);
            Texture2D tex = MediaFileManager.GenerateTestPhotoTexture(seed, accent);
            SetStagedImage(tex);
            SetFeedback("Foto de prueba generada (512x512 px).", CalmBlue);
        }

        private void SetStagedImage(Texture2D resized)
        {
            ClearStagedImageOnly();
            _stagedImageTex = resized;
            _previewSprite = Sprite.Create(resized, new Rect(0f, 0f, resized.width, resized.height), new Vector2(0.5f, 0.5f), 100f);
            _imageRemoved = false;
            RefreshFormPreview();
        }

        private void HandleClearPhoto()
        {
            ClearStagedImageOnly();
            _imageRemoved = true;
            RefreshFormPreview();
            SetFeedback("Foto quitada (guarda para aplicar).", TextMuted);
        }

        private void ToggleRecording(RecordingTarget target)
        {
            if (_activeProfile == null || _media == null)
            {
                SetFeedback("Crea o selecciona un perfil primero.", SoftCoral);
                return;
            }

            if (_recordingTarget == target)
            {
                StopActiveRecording(true);
                return;
            }

            if (_recordingTarget != RecordingTarget.None)
            {
                StopActiveRecording(false);
            }

            AudioManager.Instance?.StopVoice();

            if (!MediaFileManager.StartMicrophoneRecording(out string device, out AudioClip clip, out string error))
            {
#if UNITY_EDITOR
                // Allow PlayMode validation from PC even without a connected microphone.
                string tempFile = MediaFileManager.BuildAudioFileName("tmp", target == RecordingTarget.Voice ? "voice" : "clue");
                float freq = target == RecordingTarget.Voice ? 440f : 587.33f;
                if (_media.GenerateTestVoiceWav(_activeProfile.id, tempFile, freq, out AudioClip testClip, out string genErr))
                {
                    AssignStagedAudio(target, testClip, tempFile);
                    SetFeedback("Sin micrófono en PC: audio de prueba creado (0.9s).", CalmBlue);
                    return;
                }
                SetFeedback(genErr ?? error, SoftCoral);
#else
                SetFeedback(error, SoftCoral);
#endif
                return;
            }

            _recordingTarget = target;
            _recordingDevice = device;
            _recordingClip = clip;
            _recordingElapsed = 0f;
            RefreshRecordingButtons();
            SetFeedback("Grabando audio local (máx. 10 segundos)...", CalmBlue);
        }

        private void StopActiveRecording(bool saveResult)
        {
            if (_recordingTarget == RecordingTarget.None) return;

            RecordingTarget finishedTarget = _recordingTarget;
            string device = _recordingDevice;
            AudioClip clip = _recordingClip;
            float elapsed = _recordingElapsed;

            _recordingTarget = RecordingTarget.None;
            _recordingDevice = null;
            _recordingClip = null;
            _recordingElapsed = 0f;

            if (!saveResult || _activeProfile == null || _media == null)
            {
                if (!string.IsNullOrEmpty(device) && Microphone.IsRecording(device))
                {
                    Microphone.End(device);
                }
                DestroyUnityObject(clip);
                RefreshRecordingButtons();
                RefreshFormPreview();
                return;
            }

            string suffix = finishedTarget == RecordingTarget.Voice ? "voice" : "clue";
            string tempFile = MediaFileManager.BuildAudioFileName("tmp", suffix);
            bool ok = _media.StopAndSaveRecording(device, clip, elapsed, _activeProfile.id, tempFile, out AudioClip savedClip, out string error);
            DestroyUnityObject(clip);

            if (ok && savedClip != null)
            {
                AssignStagedAudio(finishedTarget, savedClip, tempFile);
                SetFeedback($"Audio grabado ({savedClip.length:0.0}s, WAV mono 22 kHz).", SuccessGreen);
            }
            else
            {
                SetFeedback(error ?? "No se pudo guardar la grabación.", SoftCoral);
            }

            RefreshRecordingButtons();
            RefreshFormPreview();
        }

        private void AssignStagedAudio(RecordingTarget target, AudioClip clip, string tempFileName)
        {
            if (target == RecordingTarget.Voice)
            {
                DeleteTempFileIfAny(_stagedVoiceTempFile);
                DestroyUnityObject(_stagedVoiceClip);
                _stagedVoiceClip = clip;
                _stagedVoiceTempFile = tempFileName;
                _voiceRemoved = false;
            }
            else if (target == RecordingTarget.Clue)
            {
                DeleteTempFileIfAny(_stagedClueTempFile);
                DestroyUnityObject(_stagedClueClip);
                _stagedClueClip = clip;
                _stagedClueTempFile = tempFileName;
                _clueRemoved = false;
            }
            RefreshFormPreview();
        }

        private void HandlePlayVoicePreview()
        {
            if (_recordingTarget != RecordingTarget.None) StopActiveRecording(true);
            AudioManager audio = AudioManager.EnsureInstance();

            if (_stagedVoiceClip != null && !_voiceRemoved)
            {
                audio.SpeakText(string.Empty, _stagedVoiceClip);
                return;
            }

            string word = wordInput != null ? wordInput.text.Trim() : string.Empty;
            if (!string.IsNullOrEmpty(word))
            {
                audio.SpeakText(word, null);
                SetFeedback("Vista previa usando voz del sistema (TTS).", CalmBlue);
            }
            else
            {
                SetFeedback("Escribe una palabra o graba un audio para escuchar.", TextMuted);
            }
        }

        private void HandlePlayCluePreview()
        {
            if (_recordingTarget != RecordingTarget.None) StopActiveRecording(true);
            if (_stagedClueClip != null && !_clueRemoved)
            {
                AudioManager.EnsureInstance().PlayClueClip(_stagedClueClip);
            }
            else
            {
                SetFeedback("Aún no hay audio de saludo/pista grabado.", TextMuted);
            }
        }

        private void HandleClearVoice()
        {
            if (_recordingTarget == RecordingTarget.Voice) StopActiveRecording(false);
            DeleteTempFileIfAny(_stagedVoiceTempFile);
            _stagedVoiceTempFile = null;
            DestroyUnityObject(_stagedVoiceClip);
            _stagedVoiceClip = null;
            _voiceRemoved = true;
            RefreshFormPreview();
        }

        private void HandleClearClue()
        {
            if (_recordingTarget == RecordingTarget.Clue) StopActiveRecording(false);
            DeleteTempFileIfAny(_stagedClueTempFile);
            _stagedClueTempFile = null;
            DestroyUnityObject(_stagedClueClip);
            _stagedClueClip = null;
            _clueRemoved = true;
            RefreshFormPreview();
        }

        private void HandleSaveCard()
        {
            if (_activeProfile == null || _storage == null || _media == null) return;
            if (_recordingTarget != RecordingTarget.None) StopActiveRecording(true);

            string word = wordInput != null ? wordInput.text.Trim() : string.Empty;
            if (word.Length == 0)
            {
                SetFeedback("Escribe un nombre o palabra para la tarjeta.", SoftCoral);
                return;
            }
            if (word.Length > 30)
            {
                word = word.Substring(0, 30).Trim();
            }

            string profileId = _activeProfile.id;
            bool isNew = string.IsNullOrEmpty(_editingCardId);
            string cardId = isNew ? $"custom_{Guid.NewGuid():N}" : _editingCardId;

            string oldImage = _existingImageFile;
            string oldVoice = _existingVoiceFile;
            string oldClue = _existingClueFile;

            string finalImage = _imageRemoved ? string.Empty : oldImage;
            string finalVoice = _voiceRemoved ? string.Empty : oldVoice;
            string finalClue = _clueRemoved ? string.Empty : oldClue;

            // 1. Save staged image if replaced.
            if (_stagedImageTex != null)
            {
                string newImgFile = MediaFileManager.BuildImageFileName(cardId);
                if (!_media.SaveImageFromTexture(profileId, newImgFile, _stagedImageTex, out string imgErr))
                {
                    SetFeedback(imgErr, SoftCoral);
                    return;
                }
                finalImage = newImgFile;
            }

            // 2. Finalize staged voice temp file if replaced.
            if (!string.IsNullOrEmpty(_stagedVoiceTempFile))
            {
                finalVoice = _stagedVoiceTempFile;
                _stagedVoiceTempFile = null; // Ownership transferred to saved record.
            }

            // 3. Finalize staged clue temp file if replaced.
            if (!string.IsNullOrEmpty(_stagedClueTempFile))
            {
                finalClue = _stagedClueTempFile;
                _stagedClueTempFile = null; // Ownership transferred to saved record.
            }

            // 4. Clean up superseded/removed media files.
            if (!string.IsNullOrEmpty(oldImage) && oldImage != finalImage) _media.DeleteMediaFile(profileId, oldImage);
            if (!string.IsNullOrEmpty(oldVoice) && oldVoice != finalVoice) _media.DeleteMediaFile(profileId, oldVoice);
            if (!string.IsNullOrEmpty(oldClue) && oldClue != finalClue) _media.DeleteMediaFile(profileId, oldClue);

            string nowUtc = DateTime.UtcNow.ToString("o");
            CustomCardRecord record = FindRecord(cardId);
            if (record == null)
            {
                record = new CustomCardRecord
                {
                    id = cardId,
                    profileId = profileId,
                    createdAtUtc = nowUtc
                };
                _store.cards.Add(record);
            }

            record.displayWord = word;
            record.category = _selectedCategory;
            record.imageFileName = finalImage;
            record.voiceAudioFileName = finalVoice;
            record.clueAudioFileName = finalClue;
            record.replacesBaseCardId = _replacesBaseCardId ?? string.Empty;
            record.updatedAtUtc = nowUtc;

            _storage.SaveCustomCards(profileId, _store);
            RefreshCardList();
            LoadCardIntoEditor(record);

            string msg = IsMagicBoxEligible(record)
                ? $"'{word}' guardada (Tarjetas Vivas + Caja Mágica)."
                : $"'{word}' guardada (Tarjetas Vivas).";
            SetFeedback(msg, SuccessGreen);
            _onToast?.Invoke(msg);
        }

        private void HandleRequestDeleteCard()
        {
            if (string.IsNullOrEmpty(_editingCardId)) return;
            CustomCardRecord rec = FindRecord(_editingCardId);
            if (rec == null) return;

            if (deleteConfirmRoot != null)
            {
                if (deleteConfirmText != null)
                {
                    deleteConfirmText.text = $"¿Eliminar la tarjeta '{rec.displayWord}' y sus archivos locales?";
                }
                deleteConfirmRoot.SetActive(true);
            }
            else
            {
                HandleConfirmDeleteCard();
            }
        }

        private void HandleConfirmDeleteCard()
        {
            if (deleteConfirmRoot != null) deleteConfirmRoot.SetActive(false);
            if (_activeProfile == null || string.IsNullOrEmpty(_editingCardId)) return;

            CustomCardRecord rec = FindRecord(_editingCardId);
            if (rec != null)
            {
                string word = rec.displayWord;
                _media?.DeleteCardMedia(_activeProfile.id, rec);
                _store.cards.Remove(rec);
                _storage?.SaveCustomCards(_activeProfile.id, _store);
                RefreshCardList();
                StartNewCard();
                _onToast?.Invoke($"Tarjeta '{word}' eliminada.");
            }
        }

        private void RefreshCardList()
        {
            ClearSpawnedRows();

            bool hasCards = _store?.cards != null && _store.cards.Count > 0;
            if (emptyListText != null) emptyListText.gameObject.SetActive(!hasCards);
            if (!hasCards || cardRowTemplate == null || cardListContainer == null) return;

            for (int i = 0; i < _store.cards.Count; i++)
            {
                CustomCardRecord rec = _store.cards[i];
                if (rec == null) continue;

                GameObject row = Instantiate(cardRowTemplate, cardListContainer);
                row.SetActive(true);
                _spawnedRows.Add(row);

                var thumb = row.transform.Find("Thumb")?.GetComponent<Image>();
                if (thumb != null)
                {
                    Sprite sp = _media != null ? _media.LoadSprite(_activeProfile.id, rec.imageFileName) : null;
                    if (sp != null)
                    {
                        _rowAssets.Add(sp);
                        if (sp.texture != null) _rowAssets.Add(sp.texture);
                        thumb.sprite = sp;
                        thumb.color = Color.white;
                    }
                    else
                    {
                        thumb.sprite = null;
                        thumb.color = SurfaceWarm;
                    }
                }

                var title = row.transform.Find("Title")?.GetComponent<TextMeshProUGUI>();
                if (title != null) title.text = rec.displayWord;

                var meta = row.transform.Find("Meta")?.GetComponent<TextMeshProUGUI>();
                if (meta != null)
                {
                    string cat = ActivityProfileHelper.FormatCategoryLabel(rec.category);
                    string scope = IsMagicBoxEligible(rec) ? "Tarjetas + Caja Mágica" : "Solo Tarjetas";
                    string rep = !string.IsNullOrEmpty(rec.replacesBaseCardId) ? " (Reemplaza base)" : string.Empty;
                    meta.text = $"{cat} - {scope}{rep}";
                }

                var btn = row.GetComponent<CooldownButton>();
                if (btn != null)
                {
                    CustomCardRecord captured = rec;
                    btn.onClick.RemoveAllListeners();
                    btn.onClick.AddListener(() => LoadCardIntoEditor(captured));
                }
            }
        }

        private void RefreshFormPreview()
        {
            bool hasPhoto = _previewSprite != null && !_imageRemoved;
            if (photoPreviewImage != null)
            {
                photoPreviewImage.rectTransform.localEulerAngles = Vector3.zero;
                photoPreviewImage.rectTransform.localScale = Vector3.one;
                photoPreviewImage.sprite = hasPhoto ? _previewSprite : null;
                photoPreviewImage.enabled = hasPhoto;
            }
            if (photoPlaceholderText != null) photoPlaceholderText.gameObject.SetActive(!hasPhoto);
            if (clearPhotoButton != null) clearPhotoButton.interactable = hasPhoto;

            bool hasVoice = _stagedVoiceClip != null && !_voiceRemoved;
            if (voiceStatusText != null && _recordingTarget != RecordingTarget.Voice)
            {
                voiceStatusText.text = hasVoice
                    ? $"Voz grabada ({_stagedVoiceClip.length:0.0}s)"
                    : "Sin voz (usa TTS del sistema)";
            }
            if (clearVoiceButton != null) clearVoiceButton.interactable = hasVoice;

            bool hasClue = _stagedClueClip != null && !_clueRemoved;
            if (clueStatusText != null && _recordingTarget != RecordingTarget.Clue)
            {
                clueStatusText.text = hasClue
                    ? $"Pista grabada ({_stagedClueClip.length:0.0}s)"
                    : "Sin audio de saludo/pista";
            }
            if (clearClueButton != null) clearClueButton.interactable = hasClue;
            if (playClueButton != null) playClueButton.interactable = hasClue;

            bool eligible = hasPhoto && hasClue;
            if (magicBoxBadgeBackground != null)
            {
                magicBoxBadgeBackground.color = eligible ? SuccessGreen : RewardAmber;
            }
            if (magicBoxBadgeText != null)
            {
                magicBoxBadgeText.text = eligible
                    ? "Aparece en: Tarjetas Vivas + Caja Mágica (2 y 3 estrellas)"
                    : "Solo en Tarjetas Vivas (agrega foto + pista para Caja Mágica)";
                magicBoxBadgeText.color = eligible ? TextLight : TextMain;
            }

            RefreshRecordingButtons();
        }

        private void RefreshRecordingButtons()
        {
            bool recVoice = _recordingTarget == RecordingTarget.Voice;
            bool recClue = _recordingTarget == RecordingTarget.Clue;

            if (recordVoiceLabel != null) recordVoiceLabel.text = recVoice ? "Detener" : "Grabar voz";
            if (recordVoiceButton != null && recordVoiceButton.targetGraphic != null)
            {
                recordVoiceButton.targetGraphic.color = recVoice ? SoftCoral : CalmBlue;
            }

            if (recordClueLabel != null) recordClueLabel.text = recClue ? "Detener" : "Grabar pista";
            if (recordClueButton != null && recordClueButton.targetGraphic != null)
            {
                recordClueButton.targetGraphic.color = recClue ? SoftCoral : CalmBlue;
            }
        }

        public static bool IsMagicBoxEligible(CustomCardRecord record)
        {
            return record != null
                && !string.IsNullOrWhiteSpace(record.imageFileName)
                && !string.IsNullOrWhiteSpace(record.clueAudioFileName);
        }

        private CustomCardRecord FindRecord(string cardId)
        {
            if (_store?.cards == null) return null;
            for (int i = 0; i < _store.cards.Count; i++)
            {
                if (_store.cards[i] != null && _store.cards[i].id == cardId) return _store.cards[i];
            }
            return null;
        }

        private void SetFeedback(string message, Color color)
        {
            if (feedbackText == null) return;
            feedbackText.text = message;
            feedbackText.color = color;
        }

        private void ClearStagedImageOnly()
        {
            DestroyUnityObject(_previewSprite);
            DestroyUnityObject(_stagedImageTex);
            _previewSprite = null;
            _stagedImageTex = null;
        }

        private void ClearStagedAssets()
        {
            ClearStagedImageOnly();
            DeleteTempFileIfAny(_stagedVoiceTempFile);
            DeleteTempFileIfAny(_stagedClueTempFile);
            _stagedVoiceTempFile = null;
            _stagedClueTempFile = null;
            DestroyUnityObject(_stagedVoiceClip);
            DestroyUnityObject(_stagedClueClip);
            _stagedVoiceClip = null;
            _stagedClueClip = null;
        }

        private void DeleteTempFileIfAny(string fileName)
        {
            if (string.IsNullOrEmpty(fileName) || _activeProfile == null || _media == null) return;
            _media.DeleteMediaFile(_activeProfile.id, fileName);
        }

        private void ClearSpawnedRows()
        {
            for (int i = 0; i < _spawnedRows.Count; i++)
            {
                if (_spawnedRows[i] != null) Destroy(_spawnedRows[i]);
            }
            _spawnedRows.Clear();

            for (int i = 0; i < _rowAssets.Count; i++)
            {
                DestroyUnityObject(_rowAssets[i]);
            }
            _rowAssets.Clear();
        }

        private static void DestroyUnityObject(UnityEngine.Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(obj);
            else UnityEngine.Object.DestroyImmediate(obj);
        }
    }
}
