using HablaConmigo.Core;
using HablaConmigo.Data;
using UnityEngine;

namespace HablaConmigo.Activities
{
    public class MagicBoxPropView : MonoBehaviour
    {
        private enum BoxState
        {
            IdleClosed,
            ShakingHint,
            Opened
        }

        [Header("Replaceable 3D Container (.glb-ready)")]
        [SerializeField] private Transform boxVisualContainer;
        [SerializeField] private Transform lidPivot;
        [SerializeField] private ParticleSystem celebrationParticles;

        private Vector3 _containerBasePos;
        private Quaternion _containerBaseRot = Quaternion.identity;
        private Vector3 _containerBaseScale = Vector3.one;
        private Quaternion _lidBaseRot = Quaternion.identity;
        private bool _cached;

        private BoxState _state = BoxState.IdleClosed;
        private float _motionFactor = 1f;
        private float _animationSpeed = 1f;
        private bool _enableParticles = true;
        private float _phase;
        private float _openProgress;

        private void Awake()
        {
            CacheBase();
        }

        public void ApplySensoryPreset(SensoryPreset preset)
        {
            CacheBase();
            _animationSpeed = Mathf.Max(0.25f, preset.animationSpeed);
            _enableParticles = preset.enableParticles;
            _motionFactor = preset.mode switch
            {
                SensoryMode.CalmaTotal => 0f,
                SensoryMode.Equilibrado => 0.5f,
                _ => 1f
            };

            if (!_enableParticles && celebrationParticles != null)
            {
                celebrationParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }

            if (_motionFactor <= 0f && boxVisualContainer != null)
            {
                boxVisualContainer.localPosition = _containerBasePos;
                boxVisualContainer.localRotation = _containerBaseRot;
                boxVisualContainer.localScale = _containerBaseScale;
            }
        }

        public void ResetClosed()
        {
            CacheBase();
            _state = BoxState.IdleClosed;
            _phase = 0f;
            _openProgress = 0f;

            if (boxVisualContainer != null)
            {
                boxVisualContainer.localPosition = _containerBasePos;
                boxVisualContainer.localRotation = _containerBaseRot;
                boxVisualContainer.localScale = _containerBaseScale;
            }

            if (lidPivot != null)
            {
                lidPivot.localRotation = _lidBaseRot;
            }

            if (celebrationParticles != null)
            {
                celebrationParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        public void StartHintWiggle()
        {
            CacheBase();
            _state = BoxState.ShakingHint;
            _phase = 0f;
        }

        public void OpenBox()
        {
            CacheBase();
            _state = BoxState.Opened;
            _openProgress = 0f;

            if (_enableParticles && celebrationParticles != null)
            {
                celebrationParticles.Play(true);
            }
        }

        private void Update()
        {
            if (!_cached || boxVisualContainer == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (_state == BoxState.Opened)
            {
                float speed = _motionFactor <= 0f ? 8f : 3.2f * _animationSpeed;
                _openProgress = Mathf.Clamp01(_openProgress + dt * speed);
                float eased = 1f - Mathf.Pow(1f - _openProgress, 3f);

                if (lidPivot != null)
                {
                    lidPivot.localRotation = _lidBaseRot * Quaternion.Euler(-110f * eased, 0f, 0f);
                }

                float pop = _motionFactor > 0f ? Mathf.Sin(eased * Mathf.PI) * 0.08f * _motionFactor : 0f;
                boxVisualContainer.localPosition = Vector3.Lerp(boxVisualContainer.localPosition, _containerBasePos + Vector3.up * (pop * 1.4f), 10f * dt);
                boxVisualContainer.localRotation = Quaternion.Slerp(boxVisualContainer.localRotation, _containerBaseRot, 10f * dt);
                boxVisualContainer.localScale = _containerBaseScale * (1f + pop);
                return;
            }

            if (lidPivot != null)
            {
                lidPivot.localRotation = Quaternion.Slerp(lidPivot.localRotation, _lidBaseRot, 8f * dt);
            }

            if (_motionFactor <= 0f)
            {
                boxVisualContainer.localPosition = _containerBasePos;
                boxVisualContainer.localRotation = _containerBaseRot;
                boxVisualContainer.localScale = _containerBaseScale;
                return;
            }

            _phase += dt * _animationSpeed;
            if (_state == BoxState.ShakingHint)
            {
                // Gentle playful wiggle (no harsh shaking).
                float sway = Mathf.Sin(_phase * 4.8f);
                float bob = Mathf.Abs(Mathf.Sin(_phase * 2.4f));
                boxVisualContainer.localRotation = _containerBaseRot * Quaternion.Euler(0f, 0f, sway * 5.2f * _motionFactor);
                boxVisualContainer.localPosition = _containerBasePos + Vector3.up * (bob * 0.09f * _motionFactor);
                boxVisualContainer.localScale = _containerBaseScale * (1f + bob * 0.03f * _motionFactor);
            }
            else
            {
                float breath = Mathf.Sin(_phase * 1.9f);
                boxVisualContainer.localRotation = Quaternion.Slerp(boxVisualContainer.localRotation, _containerBaseRot, 6f * dt);
                boxVisualContainer.localPosition = _containerBasePos + Vector3.up * (breath * 0.025f * _motionFactor);
                boxVisualContainer.localScale = _containerBaseScale;
            }
        }

        private void CacheBase()
        {
            if (_cached) return;
            if (boxVisualContainer != null)
            {
                _containerBasePos = boxVisualContainer.localPosition;
                _containerBaseRot = boxVisualContainer.localRotation;
                _containerBaseScale = boxVisualContainer.localScale;
            }
            if (lidPivot != null)
            {
                _lidBaseRot = lidPivot.localRotation;
            }
            _cached = true;
        }
    }
}
