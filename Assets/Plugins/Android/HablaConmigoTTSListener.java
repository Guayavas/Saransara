package com.hablaconmigo.nativebridge;

import android.speech.tts.UtteranceProgressListener;

/**
 * Concrete bridge for Android's abstract UtteranceProgressListener so Unity C#
 * can receive real TTS completion/error callbacks via AndroidJavaProxy.
 */
public class HablaConmigoTTSListener extends UtteranceProgressListener {
    public interface Callback {
        void onDone(String utteranceId);
        void onError(String utteranceId);
    }

    private final Callback callback;

    public HablaConmigoTTSListener(Callback callback) {
        this.callback = callback;
    }

    @Override
    public void onStart(String utteranceId) {
        // No-op: speaking state is already active on the Unity side.
    }

    @Override
    public void onDone(String utteranceId) {
        if (callback != null) {
            callback.onDone(utteranceId != null ? utteranceId : "");
        }
    }

    @Override
    @Deprecated
    public void onError(String utteranceId) {
        if (callback != null) {
            callback.onError(utteranceId != null ? utteranceId : "");
        }
    }

    @Override
    public void onError(String utteranceId, int errorCode) {
        if (callback != null) {
            callback.onError(utteranceId != null ? utteranceId : "");
        }
    }

    @Override
    public void onStop(String utteranceId, boolean interrupted) {
        if (callback != null) {
            callback.onDone(utteranceId != null ? utteranceId : "");
        }
    }
}
