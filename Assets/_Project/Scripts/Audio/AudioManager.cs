using HablaConmigo.Core;
using HablaConmigo.Data;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HablaConmigo.Audio
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        public const string DefaultPaletteResourcePath = "AudioPalette";
        private const float DefaultBaseMusicVolume = 0.22f;
        private const float DefaultDuckMultiplier = 0.28f;
        private const float DefaultCrossfadeSeconds = 0.85f;
        private const float DuckDownSpeed = 7.5f;
        private const float DuckUpSpeed = 2.6f;

        [Header("Centralized Audio Palette (auto-loaded from Resources/AudioPalette if empty)")]
        [SerializeField] private AudioPaletteSO audioPalette;

        [Header("Optional Soft SFX Clips (generated procedurally if empty)")]
        [SerializeField] private AudioClip tapClip;
        [SerializeField] private AudioClip successClip;
        [SerializeField] private AudioClip openClip;

        private AudioSource _voiceSource;
        private AudioSource _sfxSource;
        private AudioSource _musicSourceA;
        private AudioSource _musicSourceB;
        private AudioSource _activeMusicSource;
        private AudioSource _outgoingMusicSource;

        private float _voiceVolume = 1f;
        private float _sfxVolume = 0.42f;
        private float _buttonSfxVolume = 0.36f;
        private float _musicTargetBaseVolume = DefaultBaseMusicVolume;
        private float _duckFactor = 1f;
        private float _crossfadeProgress = 1f;
        private float _crossfadeDuration = DefaultCrossfadeSeconds;
        private float _lastUiClickTime = float.NegativeInfinity;
        private AudioClip _currentMusicClip;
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

        public static float ComputeButtonSfxVolume(SensoryMode mode) => mode switch
        {
            SensoryMode.CalmaTotal => 0f,
            SensoryMode.Equilibrado => 0.20f,
            _ => 0.36f
        };

        public static float ComputeMusicVolume(SensoryMode mode, float baseVolume) => mode switch
        {
            SensoryMode.CalmaTotal => 0f,
            SensoryMode.Equilibrado => Mathf.Max(0f, baseVolume) * 0.48f,
            _ => Mathf.Max(0f, baseVolume)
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

            _musicSourceA = CreateMusicSource();
            _musicSourceB = CreateMusicSource();
            _activeMusicSource = _musicSourceA;
            _outgoingMusicSource = _musicSourceB;

            if (audioPalette == null)
            {
                audioPalette = Resources.Load<AudioPaletteSO>(DefaultPaletteResourcePath);
            }

            EnsureFallbackClips();
            ApplySensoryMode(_currentMode);
            SceneManager.activeSceneChanged += HandleActiveSceneChanged;
        }

        private void Start()
        {
            PlayMusicForScene(SceneManager.GetActiveScene().name);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            float duckTarget = IsVoicePlaying
                ? (audioPalette != null ? audioPalette.duckedMusicMultiplier : DefaultDuckMultiplier)
                : 1f;
            float duckSpeed = IsVoicePlaying ? DuckDownSpeed : DuckUpSpeed;
            _duckFactor = Mathf.MoveTowards(_duckFactor, duckTarget, dt * duckSpeed);

            if (_crossfadeProgress < 1f)
            {
                _crossfadeProgress = Mathf.Clamp01(_crossfadeProgress + dt / Mathf.Max(0.05f, _crossfadeDuration));
                if (_crossfadeProgress >= 1f && _outgoingMusicSource != null && _outgoingMusicSource.isPlaying)
                {
                    _outgoingMusicSource.Stop();
                    _outgoingMusicSource.clip = null;
                }
            }

            float targetMusicVol = _musicTargetBaseVolume * _duckFactor;
            if (_activeMusicSource != null)
            {
                _activeMusicSource.volume = targetMusicVol * _crossfadeProgress;
            }
            if (_outgoingMusicSource != null && _outgoingMusicSource.isPlaying)
            {
                _outgoingMusicSource.volume = targetMusicVol * (1f - _crossfadeProgress);
            }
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
            PlayMusicForScene(newScene.name);
        }

        private AudioSource CreateMusicSource()
        {
            var src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = true;
            src.spatialBlend = 0f;
            src.volume = 0f;
            return src;
        }

        public void SetPalette(AudioPaletteSO palette)
        {
            audioPalette = palette;
            ApplySensoryMode(_currentMode);
            PlayMusicForScene(SceneManager.GetActiveScene().name);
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
            _buttonSfxVolume = ComputeButtonSfxVolume(mode);

            float paletteBase = audioPalette != null ? audioPalette.baseMusicVolume : DefaultBaseMusicVolume;
            _musicTargetBaseVolume = ComputeMusicVolume(mode, paletteBase);
            _crossfadeDuration = audioPalette != null ? Mathf.Max(0.1f, audioPalette.crossfadeSeconds) : DefaultCrossfadeSeconds;

            if (_voiceSource != null) _voiceSource.volume = _voiceVolume;
            if (_sfxSource != null) _sfxSource.volume = _sfxVolume;

            if (_musicTargetBaseVolume <= 0.0001f)
            {
                if (_activeMusicSource != null) _activeMusicSource.volume = 0f;
                if (_outgoingMusicSource != null) _outgoingMusicSource.volume = 0f;
            }
        }

        public void PlayMusicForScene(string sceneName)
        {
            AudioClip nextClip = audioPalette != null ? audioPalette.GetMusicForScene(sceneName) : null;
            if (nextClip == _currentMusicClip && _activeMusicSource != null && (_activeMusicSource.isPlaying || nextClip == null))
            {
                return;
            }

            _currentMusicClip = nextClip;
            _crossfadeDuration = audioPalette != null ? Mathf.Max(0.1f, audioPalette.crossfadeSeconds) : DefaultCrossfadeSeconds;

            AudioSource prevActive = _activeMusicSource;
            _activeMusicSource = _outgoingMusicSource;
            _outgoingMusicSource = prevActive;
            _crossfadeProgress = 0f;

            if (_activeMusicSource != null)
            {
                _activeMusicSource.clip = nextClip;
                _activeMusicSource.volume = 0f;
                if (nextClip != null)
                {
                    _activeMusicSource.Play();
                }
                else
                {
                    _activeMusicSource.Stop();
                }
            }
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

        public void PlayButtonClick()
        {
            AudioClip clip = audioPalette != null && audioPalette.buttonClickClip != null
                ? audioPalette.buttonClickClip
                : tapClip;
            if (clip == null || _sfxSource == null || _buttonSfxVolume <= 0.001f) return;

            _lastUiClickTime = Time.unscaledTime;
            _sfxSource.PlayOneShot(clip, _buttonSfxVolume);
        }

        public void PlayTap()
        {
            if (Time.unscaledTime - _lastUiClickTime < 0.06f) return;
            PlaySfx(audioPalette != null && audioPalette.buttonClickClip != null ? audioPalette.buttonClickClip : tapClip);
        }

        public void PlaySuccess() =>
            PlaySfx(audioPalette != null && audioPalette.successClip != null ? audioPalette.successClip : successClip);

        public void PlayOpen() =>
            PlaySfx(audioPalette != null && audioPalette.openClip != null ? audioPalette.openClip : openClip);

        public void PlayCelebrationFanfare() =>
            PlaySfx(audioPalette != null && audioPalette.celebrationFanfareClip != null ? audioPalette.celebrationFanfareClip : successClip);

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
