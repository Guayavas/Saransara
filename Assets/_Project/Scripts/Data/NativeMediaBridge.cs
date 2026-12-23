using System;
using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace HablaConmigo.Data
{
    /// <summary>
    /// Thread-safe bridge for native Gallery and Camera pickers on iOS and Android.
    /// Results are queued and consumed on the Unity main thread via TryConsumePendingResult.
    /// </summary>
    public static class NativeMediaBridge
    {
        private static readonly object QueueLock = new object();
        private static bool _hasPendingResult;
        private static string _pendingFilePath;
        private static string _pendingErrorCode;
        private static Action<string, string> _pendingCallback;

#if UNITY_ANDROID && !UNITY_EDITOR
        private static AndroidCallbackProxy _activeAndroidCallback;

        private sealed class AndroidCallbackProxy : AndroidJavaProxy
        {
            private readonly Action<string, string> _onCompleted;

            public AndroidCallbackProxy(Action<string, string> onCompleted)
                : base("com.hablaconmigo.nativebridge.HablaConmigoMediaActivity$Callback")
            {
                _onCompleted = onCompleted;
            }

            // Called by HablaConmigoMediaActivity via JNI.
            public void onResult(string filePath, string errorCode)
            {
                _activeAndroidCallback = null;
                EnqueueResult(filePath, errorCode, _onCompleted);
            }
        }
#elif UNITY_IOS && !UNITY_EDITOR
        private delegate void NativeMediaCallback(string filePath, string errorCode);

        [DllImport("__Internal")]
        private static extern void _HablaConmigo_MediaPickFromGallery(int maxDimension, NativeMediaCallback callback);

        [DllImport("__Internal")]
        private static extern void _HablaConmigo_MediaCaptureFromCamera(int maxDimension, NativeMediaCallback callback);

        private static Action<string, string> _activeIosCallback;

        [AOT.MonoPInvokeCallback(typeof(NativeMediaCallback))]
        private static void OnIosMediaResult(string filePath, string errorCode)
        {
            Action<string, string> cb = _activeIosCallback;
            _activeIosCallback = null;
            EnqueueResult(filePath, errorCode, cb);
        }
#endif

        public static bool SupportsNativeMedia
        {
            get
            {
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
                return true;
#else
                return false;
#endif
            }
        }

        public static bool TryConsumePendingResult(out string filePath, out string errorCode, out Action<string, string> callback)
        {
            lock (QueueLock)
            {
                if (!_hasPendingResult)
                {
                    filePath = null;
                    errorCode = null;
                    callback = null;
                    return false;
                }

                filePath = _pendingFilePath;
                errorCode = _pendingErrorCode;
                callback = _pendingCallback;
                _hasPendingResult = false;
                _pendingFilePath = null;
                _pendingErrorCode = null;
                _pendingCallback = null;
                return true;
            }
        }

        public static void PickPhotoFromGallery(int maxDimension, Action<string, string> onCompleted)
        {
            int safeMax = Mathf.Max(64, maxDimension);
#if UNITY_ANDROID && !UNITY_EDITOR
            InvokeAndroid("openGallery", safeMax, onCompleted);
#elif UNITY_IOS && !UNITY_EDITOR
            _activeIosCallback = onCompleted;
            _HablaConmigo_MediaPickFromGallery(safeMax, OnIosMediaResult);
#else
            onCompleted?.Invoke(string.Empty, "UNSUPPORTED");
#endif
        }

        public static void CapturePhotoWithNativeCamera(int maxDimension, Action<string, string> onCompleted)
        {
            int safeMax = Mathf.Max(64, maxDimension);
#if UNITY_ANDROID && !UNITY_EDITOR
            InvokeAndroid("openCamera", safeMax, onCompleted);
#elif UNITY_IOS && !UNITY_EDITOR
            _activeIosCallback = onCompleted;
            _HablaConmigo_MediaCaptureFromCamera(safeMax, OnIosMediaResult);
#else
            onCompleted?.Invoke(string.Empty, "NO_CAMERA");
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static void InvokeAndroid(string methodName, int maxDimension, Action<string, string> onCompleted)
        {
            try
            {
                using var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                using var bridgeClass = new AndroidJavaClass("com.hablaconmigo.nativebridge.HablaConmigoMediaActivity");
                _activeAndroidCallback = new AndroidCallbackProxy(onCompleted);
                bridgeClass.CallStatic(methodName, activity, maxDimension, _activeAndroidCallback);
            }
            catch (Exception ex)
            {
                _activeAndroidCallback = null;
                Debug.LogWarning($"[NativeMediaBridge] Error Android ({methodName}): {ex.Message}");
                EnqueueResult(string.Empty, "FALLBACK_WEBCAM", onCompleted);
            }
        }
#endif

        private static void EnqueueResult(string filePath, string errorCode, Action<string, string> callback)
        {
            lock (QueueLock)
            {
                _pendingFilePath = filePath ?? string.Empty;
                _pendingErrorCode = errorCode ?? string.Empty;
                _pendingCallback = callback;
                _hasPendingResult = true;
            }
        }
    }
}
