using HablaConmigo.Core;
using HablaConmigo.Data;
using UnityEngine;

namespace HablaConmigo.UI
{
    public class AmbientSceneryController : MonoBehaviour
    {
        private static readonly Color WarmCream = new Color(0.969f, 0.957f, 0.925f, 1f); // #F7F4EC

        [SerializeField] private Transform[] driftingClouds;
        [SerializeField] private float cloudDriftSpeed = 0.22f;
        [SerializeField] private float cloudWrapX = 11.5f;
        [SerializeField] private Transform[] swayingProps;
        [SerializeField] private SpriteRenderer[] paletteRenderers;

        private Quaternion[] _baseSwayRotations;
        private Color[] _baseColors;
        private float _animationSpeed = 1f;
        private float _motionFactor = 1f;
        private float _swayPhase;
        private bool _cached;

        private void Awake()
        {
            CacheDefaults();
        }

        public void ApplySensoryPreset(SensoryPreset preset)
        {
            CacheDefaults();
            _animationSpeed = Mathf.Max(0.25f, preset.animationSpeed);
            _motionFactor = preset.mode switch
            {
                SensoryMode.CalmaTotal => 0f,
                SensoryMode.Equilibrado => 0.5f,
                _ => 1f
            };

            if (_motionFactor <= 0f && swayingProps != null && _baseSwayRotations != null)
            {
                for (int i = 0; i < swayingProps.Length; i++)
                {
                    if (swayingProps[i] != null)
                    {
                        swayingProps[i].localRotation = _baseSwayRotations[i];
                    }
                }
            }

            if (paletteRenderers != null && _baseColors != null)
            {
                for (int i = 0; i < paletteRenderers.Length; i++)
                {
                    if (paletteRenderers[i] == null) continue;
                    Color baseColor = _baseColors[i];
                    paletteRenderers[i].color = preset.useSoftPalette
                        ? Color.Lerp(baseColor, WarmCream, 0.22f)
                        : baseColor;
                }
            }
        }

        private void Update()
        {
            if (_motionFactor <= 0f)
            {
                return;
            }

            float dt = Time.deltaTime;
            float speed = _animationSpeed * _motionFactor;

            if (driftingClouds != null)
            {
                for (int i = 0; i < driftingClouds.Length; i++)
                {
                    Transform cloud = driftingClouds[i];
                    if (cloud == null) continue;

                    Vector3 pos = cloud.localPosition;
                    pos.x += cloudDriftSpeed * (0.85f + (i % 3) * 0.15f) * speed * dt;
                    if (pos.x > cloudWrapX)
                    {
                        pos.x = -cloudWrapX;
                    }
                    cloud.localPosition = pos;
                }
            }

            if (swayingProps != null && _baseSwayRotations != null)
            {
                _swayPhase += dt * 1.15f * _animationSpeed;
                for (int i = 0; i < swayingProps.Length; i++)
                {
                    Transform prop = swayingProps[i];
                    if (prop == null) continue;

                    float angle = Mathf.Sin(_swayPhase + i * 1.3f) * 1.8f * _motionFactor;
                    prop.localRotation = _baseSwayRotations[i] * Quaternion.Euler(0f, 0f, angle);
                }
            }
        }

        private void CacheDefaults()
        {
            if (_cached) return;
            _cached = true;

            if (swayingProps != null)
            {
                _baseSwayRotations = new Quaternion[swayingProps.Length];
                for (int i = 0; i < swayingProps.Length; i++)
                {
                    _baseSwayRotations[i] = swayingProps[i] != null ? swayingProps[i].localRotation : Quaternion.identity;
                }
            }

            if (paletteRenderers != null)
            {
                _baseColors = new Color[paletteRenderers.Length];
                for (int i = 0; i < paletteRenderers.Length; i++)
                {
                    _baseColors[i] = paletteRenderers[i] != null ? paletteRenderers[i].color : WarmCream;
                }
            }
        }
    }
}
