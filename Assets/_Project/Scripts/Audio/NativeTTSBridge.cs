using System;
using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#elif UNITY_EDITOR_WIN
using System.Diagnostics;
using UnityEditor;
#endif

namespace HablaConmigo.Audio
{
    public static class NativeTTSBridge
    {
        public const string DefaultLanguageTag = "es-MX";

        public static event Action OnSpeechFinished;

        private static int _utteranceCounter;
        private static volatile int _activeUtteranceId;
        private static volatile bool _isSpeaking;
        private static float _fallbackDeadlineRealtime;

        public static bool IsSpeaking
        {
            get
            {
                if (!_isSpeaking) return false;
                if (Time.realtimeSinceStartup >= _fallbackDeadlineRealtime)
                {
                    _isSpeaking = false;
                    OnSpeechFinished?.Invoke();
                    return false;
                }
                return true;
            }
        }

        public static float EstimateSpeechDurationSeconds(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return 0f;
            return Mathf.Clamp(0.5f + text.Trim().Length / 11f, 1.0f, 18f);
        }

        private static void MarkUtteranceCompleted(int utteranceId)
        {
            if (utteranceId <= 0 || utteranceId != _activeUtteranceId) return;
            _isSpeaking = false;
            OnSpeechFinished?.Invoke();
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private const int QueueFlush = 0;
        private static AndroidJavaObject _ttsInstance;
        private static AndroidJavaObject _ttsListener;
        private static bool _isInitializing;
        private static bool _isReady;
        private static string _pendingText;
        private static string _pendingLanguage;
        private static int _pendingUtteranceId;
        private static string _activeUtteranceKey;

        private static void MarkUtteranceCompletedByKey(string utteranceKey)
        {
            if (string.IsNullOrEmpty(utteranceKey)) return;
            if (string.Equals(utteranceKey, _activeUtteranceKey, StringComparison.Ordinal))
            {
                _isSpeaking = false;
                OnSpeechFinished?.Invoke();
            }
        }

        private sealed class UtteranceCallbackProxy : AndroidJavaProxy
        {
            public UtteranceCallbackProxy() : base("com.hablaconmigo.nativebridge.HablaConmigoTTSListener$Callback") { }

            // Called by HablaConmigoTTSListener via JNI.
            public void onDone(string utteranceId)
            {
                MarkUtteranceCompletedByKey(utteranceId);
            }

            // Called by HablaConmigoTTSListener via JNI.
            public void onError(string utteranceId)
            {
                MarkUtteranceCompletedByKey(utteranceId);
            }
        }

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
                    _pendingText = null;
                    _isSpeaking = false;
                    Debug.LogWarning($"[NativeTTSBridge] Android TextToSpeech no pudo inicializarse (status={status}).");
                    return;
                }

                try
                {
                    _ttsListener = new AndroidJavaObject(
                        "com.hablaconmigo.nativebridge.HablaConmigoTTSListener",
                        new UtteranceCallbackProxy());
                    _ttsInstance.Call<int>("setOnUtteranceProgressListener", _ttsListener);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[NativeTTSBridge] No se pudo registrar UtteranceProgressListener: {ex.Message}");
                }

                ApplyAndroidLanguage(_pendingLanguage ?? DefaultLanguageTag);
                if (!string.IsNullOrWhiteSpace(_pendingText))
                {
                    string toSpeak = _pendingText;
                    int utteranceId = _pendingUtteranceId;
                    _pendingText = null;
                    _pendingUtteranceId = 0;
                    SpeakAndroidInternal(toSpeak, utteranceId);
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
            catch (Exception ex)
            {
                _isInitializing = false;
                _isSpeaking = false;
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

        private static void SpeakAndroidInternal(string text, int utteranceId)
        {
            if (_ttsInstance == null || !_isReady) return;
            string utteranceKey = "hc_tts_" + utteranceId;
            _activeUtteranceKey = utteranceKey;
            int result = _ttsInstance.Call<int>("speak", text, QueueFlush, null, utteranceKey);
            if (result < 0)
            {
                MarkUtteranceCompleted(utteranceId);
            }
        }
#elif UNITY_IOS && !UNITY_EDITOR
        private delegate void NativeTtsCallback(int utteranceId);

        [DllImport("__Internal")]
        private static extern void _HablaConmigo_TTSSetCallback(NativeTtsCallback callback);

        [DllImport("__Internal")]
        private static extern void _HablaConmigo_TTSSpeak(string text, string lang, int utteranceId);

        [DllImport("__Internal")]
        private static extern void _HablaConmigo_TTSStop();

        private static bool _iosCallbackRegistered;

        [AOT.MonoPInvokeCallback(typeof(NativeTtsCallback))]
        private static void OnIosTtsCompleted(int utteranceId)
        {
            MarkUtteranceCompleted(utteranceId);
        }

        private static void EnsureIosCallbackRegistered()
        {
            if (_iosCallbackRegistered) return;
            _iosCallbackRegistered = true;
            _HablaConmigo_TTSSetCallback(OnIosTtsCompleted);
        }
#elif UNITY_EDITOR_WIN
        private static readonly object EditorTtsLock = new object();
        private static Process _editorTtsProcess;

        private const string WindowsTtsPsCommand =
            "$ErrorActionPreference='SilentlyContinue';" +
            "$t=$env:HC_TTS_TEXT; $l=$env:HC_TTS_LANG;" +
            "if([string]::IsNullOrWhiteSpace($t)){exit 0};" +
            "try{" +
            "Add-Type -AssemblyName System.Speech;" +
            "$s=New-Object System.Speech.Synthesis.SpeechSynthesizer;" +
            "$vs=$s.GetInstalledVoices()|Where-Object{$_.Enabled};" +
            "$m=$vs|Where-Object{$_.VoiceInfo.Culture.Name -ieq $l}|Select-Object -First 1;" +
            "if(-not $m){$m=$vs|Where-Object{$_.VoiceInfo.Culture.Name -like 'es*'}|Select-Object -First 1};" +
            "if($m){$s.SelectVoice($m.VoiceInfo.Name)};" +
            "$s.Rate=-1; $s.Speak($t); $s.Dispose();" +
            "}catch{" +
            "try{$v=New-Object -ComObject SAPI.SpVoice; $v.Rate=-1; [void]$v.Speak($t)}catch{}" +
            "}";

        [InitializeOnLoadMethod]
        private static void RegisterEditorCleanup()
        {
            EditorApplication.playModeStateChanged -= OnEditorPlayModeChanged;
            EditorApplication.playModeStateChanged += OnEditorPlayModeChanged;
            EditorApplication.quitting -= Stop;
            EditorApplication.quitting += Stop;
        }

        private static void OnEditorPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingPlayMode || state == PlayModeStateChange.EnteredEditMode)
            {
                Stop();
            }
        }

        private static void SpeakWindowsEditorAsync(string text, string languageTag, int utteranceId)
        {
            KillEditorProcess();

            try
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = "-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"" + WindowsTtsPsCommand + "\"",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WindowStyle = ProcessWindowStyle.Hidden
                };
                startInfo.EnvironmentVariables["HC_TTS_TEXT"] = text;
                startInfo.EnvironmentVariables["HC_TTS_LANG"] = languageTag;

                var proc = new Process { StartInfo = startInfo, EnableRaisingEvents = true };
                proc.Exited += (_, __) =>
                {
                    ClearEditorProcessIfSame(proc);
                    MarkUtteranceCompleted(utteranceId);
                };

                lock (EditorTtsLock)
                {
                    _editorTtsProcess = proc;
                }

                if (!proc.Start())
                {
                    ClearEditorProcessIfSame(proc);
                    _fallbackDeadlineRealtime = Time.realtimeSinceStartup + Mathf.Min(EstimateSpeechDurationSeconds(text), 2.0f);
                }
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogWarning($"[NativeTTSBridge] Respaldo de voz en Unity Editor falló: {ex.Message}");
                _fallbackDeadlineRealtime = Time.realtimeSinceStartup + Mathf.Min(EstimateSpeechDurationSeconds(text), 2.0f);
            }
        }

        private static void ClearEditorProcessIfSame(Process proc)
        {
            lock (EditorTtsLock)
            {
                if (ReferenceEquals(_editorTtsProcess, proc))
                {
                    _editorTtsProcess = null;
                }
            }
            try { proc?.Dispose(); } catch { }
        }

        private static void KillEditorProcess()
        {
            Process proc;
            lock (EditorTtsLock)
            {
                proc = _editorTtsProcess;
                _editorTtsProcess = null;
            }
            if (proc == null) return;

            try
            {
                if (!proc.HasExited) proc.Kill();
            }
            catch { }
            finally
            {
                try { proc.Dispose(); } catch { }
            }
        }
#endif

        public static void Speak(string text, string languageTag = DefaultLanguageTag)
        {
            if (string.IsNullOrWhiteSpace(text)) return;

            string safeText = text.Trim();
            string safeLang = string.IsNullOrWhiteSpace(languageTag) ? DefaultLanguageTag : languageTag.Trim();
            int utteranceId = ++_utteranceCounter;
            _activeUtteranceId = utteranceId;
            _isSpeaking = true;

#if UNITY_ANDROID && !UNITY_EDITOR
            _pendingLanguage = safeLang;
            _activeUtteranceKey = "hc_tts_" + utteranceId;
            _fallbackDeadlineRealtime = Time.realtimeSinceStartup + EstimateSpeechDurationSeconds(safeText) + (_isReady ? 2.5f : 4.5f);
            if (_isReady && _ttsInstance != null)
            {
                ApplyAndroidLanguage(safeLang);
                SpeakAndroidInternal(safeText, utteranceId);
            }
            else
            {
                _pendingText = safeText;
                _pendingUtteranceId = utteranceId;
                EnsureAndroidTts();
            }
#elif UNITY_IOS && !UNITY_EDITOR
            EnsureIosCallbackRegistered();
            _fallbackDeadlineRealtime = Time.realtimeSinceStartup + EstimateSpeechDurationSeconds(safeText) + 2.5f;
            _HablaConmigo_TTSSpeak(safeText, safeLang, utteranceId);
#elif UNITY_EDITOR_WIN
            _fallbackDeadlineRealtime = Time.realtimeSinceStartup + EstimateSpeechDurationSeconds(safeText) + 4.5f;
            SpeakWindowsEditorAsync(safeText, safeLang, utteranceId);
#else
            _fallbackDeadlineRealtime = Time.realtimeSinceStartup + Mathf.Min(EstimateSpeechDurationSeconds(safeText), 2.0f);
            Debug.Log($"[NativeTTSBridge] (Fallback Editor) [{safeLang}]: {safeText}");
#endif
        }

        public static void Stop()
        {
            _activeUtteranceId = ++_utteranceCounter;
            _isSpeaking = false;
            _fallbackDeadlineRealtime = 0f;

#if UNITY_ANDROID && !UNITY_EDITOR
            _pendingText = null;
            _pendingUtteranceId = 0;
            _activeUtteranceKey = null;
            if (_ttsInstance != null && _isReady)
            {
                _ttsInstance.Call<int>("stop");
            }
#elif UNITY_IOS && !UNITY_EDITOR
            _HablaConmigo_TTSStop();
#elif UNITY_EDITOR_WIN
            KillEditorProcess();
#endif
        }
    }
}
