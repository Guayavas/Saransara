using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace HablaConmigo.Audio
{
    public static class NativeTTSBridge
    {
        public const string DefaultLanguageTag = "es-MX";

#if UNITY_ANDROID && !UNITY_EDITOR
        private const int QueueFlush = 0;
        private static AndroidJavaObject _ttsInstance;
        private static bool _isInitializing;
        private static bool _isReady;
        private static string _pendingText;
        private static string _pendingLanguage;

        private sealed class InitListener : AndroidJavaProxy
        {
            public InitListener() : base("android.speech.tts.TextToSpeech$OnInitListener") { }

            // Called by Android TextToSpeech via JNI.
            public void onInit(int status)
            {
                _isInitializing = false;
                _isReady = status == 0; // TextToSpeech.SUCCESS
                if (!_isReady)
                {
                    Debug.LogWarning($"[NativeTTSBridge] Android TextToSpeech no pudo inicializarse (status={status}).");
                    return;
                }

                ApplyAndroidLanguage(_pendingLanguage ?? DefaultLanguageTag);
                if (!string.IsNullOrWhiteSpace(_pendingText))
                {
                    string toSpeak = _pendingText;
                    _pendingText = null;
                    SpeakAndroidInternal(toSpeak);
                }
            }
        }

        private static void EnsureAndroidTts()
        {
            if (_ttsInstance != null || _isInitializing) return;
            _isInitializing = true;

            try
            {
                using var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                _ttsInstance = new AndroidJavaObject("android.speech.tts.TextToSpeech", activity, new InitListener());
            }
            catch (System.Exception ex)
            {
                _isInitializing = false;
                Debug.LogWarning($"[NativeTTSBridge] Error iniciando Android TTS: {ex.Message}");
            }
        }

        private static void ApplyAndroidLanguage(string languageTag)
        {
            if (_ttsInstance == null || !_isReady) return;
            string[] parts = (languageTag ?? DefaultLanguageTag).Split('-');
            string lang = parts.Length > 0 && !string.IsNullOrWhiteSpace(parts[0]) ? parts[0] : "es";
            string region = parts.Length > 1 && !string.IsNullOrWhiteSpace(parts[1]) ? parts[1] : "MX";
            using var locale = new AndroidJavaObject("java.util.Locale", lang, region);
            _ttsInstance.Call<int>("setLanguage", locale);
            _ttsInstance.Call<int>("setSpeechRate", 0.92f);
        }

        private static void SpeakAndroidInternal(string text)
        {
            if (_ttsInstance == null || !_isReady) return;
            _ttsInstance.Call<int>("speak", text, QueueFlush, null, "hc_tts");
        }
#elif UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void _HablaConmigo_TTSSpeak(string text, string lang);

        [DllImport("__Internal")]
        private static extern void _HablaConmigo_TTSStop();
#endif

        public static void Speak(string text, string languageTag = DefaultLanguageTag)
        {
            if (string.IsNullOrWhiteSpace(text)) return;

            string safeText = text.Trim();
            string safeLang = string.IsNullOrWhiteSpace(languageTag) ? DefaultLanguageTag : languageTag.Trim();

#if UNITY_ANDROID && !UNITY_EDITOR
            _pendingLanguage = safeLang;
            if (_isReady && _ttsInstance != null)
            {
                ApplyAndroidLanguage(safeLang);
                SpeakAndroidInternal(safeText);
            }
            else
            {
                _pendingText = safeText;
                EnsureAndroidTts();
            }
#elif UNITY_IOS && !UNITY_EDITOR
            _HablaConmigo_TTSSpeak(safeText, safeLang);
#else
            Debug.Log($"[NativeTTSBridge] (Fallback Editor) [{safeLang}]: {safeText}");
#endif
        }

        public static void Stop()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            _pendingText = null;
            if (_ttsInstance != null && _isReady)
            {
                _ttsInstance.Call<int>("stop");
            }
#elif UNITY_IOS && !UNITY_EDITOR
            _HablaConmigo_TTSStop();
#endif
        }
    }
}
