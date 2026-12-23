using HablaConmigo.Core;
using HablaConmigo.Data;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HablaConmigo.Audio
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Optional Soft SFX Clips (generated procedurally if empty)")]
        [SerializeField] private AudioClip tapClip;
        [SerializeField] private AudioClip successClip;
        [SerializeField] private AudioClip openClip;

        private AudioSource _voiceSource;
        private AudioSource _sfxSource;
        private float _voiceVolume = 1f;
        private float _sfxVolume = 0.42f;
        private SensoryMode _currentMode = SensoryMode.Dinamico;

        public SensoryMode CurrentSensoryMode => _currentMode;

        public bool IsVoicePlaying => (_voiceSource != null && _voiceSource.isPlaying) || NativeTTSBridge.IsSpeaking;

        public static AudioManager EnsureInstance()
        {
            if (Instance != null) return Instance;

            var existing = FindObjectOfType<AudioManager>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            var go = new GameObject("AudioManager");
            return go.AddComponent<AudioManager>();
        }

        public static float ComputeSfxVolume(SensoryMode mode) => mode switch
        {
            SensoryMode.CalmaTotal => 0f,
            SensoryMode.Equilibrado => 0.24f,
            _ => 0.42f
        };

        public static float ComputeVoiceVolume(SensoryMode mode) => mode switch
        {
            SensoryMode.CalmaTotal => 0.90f,
            SensoryMode.Equilibrado => 0.96f,
            _ => 1f
        };

        public static float ComputeClueVolume(SensoryMode mode) => mode switch
        {
            SensoryMode.CalmaTotal => 0.52f,
            SensoryMode.Equilibrado => 0.60f,
            _ => 0.72f
        };

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            _voiceSource = gameObject.AddComponent<AudioSource>();
            _voiceSource.playOnAwake = false;
            _voiceSource.spatialBlend = 0f;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;

            EnsureFallbackClips();
            ApplySensoryMode(_currentMode);
            SceneManager.activeSceneChanged += HandleActiveSceneChanged;
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            SceneManager.activeSceneChanged -= HandleActiveSceneChanged;
            StopVoice();
            Instance = null;
        }

        private void OnApplicationQuit()
        {
            if (Instance == this) StopVoice();
        }

        private void HandleActiveSceneChanged(Scene oldScene, Scene newScene)
        {
            if (oldScene.IsValid())
            {
                StopVoice();
            }
        }

        public void ApplySensoryPreset(SensoryPreset preset)
        {
            ApplySensoryMode(preset.mode);
        }

        public void ApplySensoryMode(SensoryMode mode)
        {
            _currentMode = mode;
            _voiceVolume = ComputeVoiceVolume(mode);
            _sfxVolume = ComputeSfxVolume(mode);
            if (_voiceSource != null) _voiceSource.volume = _voiceVolume;
            if (_sfxSource != null) _sfxSource.volume = _sfxVolume;
        }

        public void SpeakCard(WordCardSO card)
        {
            if (card == null) return;
            SpeakText(card.GetSpokenText(), card.voiceClip);
        }

        public void SpeakText(string text, AudioClip clip = null)
        {
            StopVoice();

            if (clip != null && _voiceSource != null)
            {
                _voiceSource.volume = _voiceVolume;
                _voiceSource.clip = clip;
                _voiceSource.Play();
                return;
            }

            if (!string.IsNullOrWhiteSpace(text))
            {
                NativeTTSBridge.Speak(text);
            }
        }

        public void PlayClueClip(AudioClip clueClip)
        {
            StopVoice();
            if (clueClip == null || _voiceSource == null) return;

            _voiceSource.volume = ComputeClueVolume(_currentMode);
            _voiceSource.clip = clueClip;
            _voiceSource.Play();
        }

        public void StopVoice()
        {
            if (_voiceSource != null && _voiceSource.isPlaying)
            {
                _voiceSource.Stop();
            }
            NativeTTSBridge.Stop();
        }

        public void PlayTap() => PlaySfx(tapClip);
        public void PlaySuccess() => PlaySfx(successClip);
        public void PlayOpen() => PlaySfx(openClip);

        private void PlaySfx(AudioClip clip)
        {
            if (clip == null || _sfxSource == null || _sfxVolume <= 0.001f) return;
            _sfxSource.PlayOneShot(clip, _sfxVolume);
        }

        private void EnsureFallbackClips()
        {
            if (tapClip == null) tapClip = CreateSoftTone("HC_Tap", new[] { 523.25f }, 0.09f);
            if (successClip == null) successClip = CreateSoftTone("HC_Success", new[] { 523.25f, 659.25f, 783.99f }, 0.36f);
            if (openClip == null) openClip = CreateSoftTone("HC_Open", new[] { 392.00f, 523.25f, 659.25f }, 0.42f);
        }

        private static AudioClip CreateSoftTone(string name, float[] frequencies, float totalDuration)
        {
            const int sampleRate = 22050;
            int totalSamples = Mathf.Max(1, Mathf.RoundToInt(sampleRate * totalDuration));
            var samples = new float[totalSamples];
            int noteCount = frequencies.Length;
            float noteDuration = totalDuration / noteCount;

            for (int n = 0; n < noteCount; n++)
            {
                float freq = frequencies[n];
                int start = Mathf.RoundToInt(n * noteDuration * sampleRate);
                int end = n == noteCount - 1 ? totalSamples : Mathf.Min(totalSamples, Mathf.RoundToInt((n + 1) * noteDuration * sampleRate));
                int len = Mathf.Max(1, end - start);

                for (int i = 0; i < len; i++)
                {
                    float t = (float)i / sampleRate;
                    float progress = (float)i / len;
                    float attack = Mathf.Clamp01(progress / 0.08f);
                    float release = Mathf.Clamp01((1f - progress) / 0.45f);
                    float env = attack * release * release;
                    float wave = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.8f + Mathf.Sin(4f * Mathf.PI * freq * t) * 0.12f;
                    samples[start + i] = Mathf.Clamp(samples[start + i] + wave * env * 0.55f, -0.95f, 0.95f);
                }
            }

            AudioClip clip = AudioClip.Create(name, totalSamples, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
