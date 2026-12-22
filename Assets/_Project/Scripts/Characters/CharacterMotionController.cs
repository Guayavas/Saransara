using HablaConmigo.Core;
using HablaConmigo.Data;
using UnityEngine;

namespace HablaConmigo.Characters
{
    public enum CharacterAction
    {
        Idle,
        Talk,
        Walk,
        Celebrate,
        Encourage,
        Surprised,
        Sad
    }

    public class CharacterMotionController : MonoBehaviour
    {
        private const float BlendResponsiveness = 10f;

        [Header("Shared Base Rig Pivots")]
        [SerializeField] private Transform rigRoot;
        [SerializeField] private Transform body;
        [SerializeField] private Transform head;
        [SerializeField] private Transform armL;
        [SerializeField] private Transform armR;
        [SerializeField] private Transform legL;
        [SerializeField] private Transform legR;

        [Header("Optional Animal Pivots (Perrito)")]
        [SerializeField] private Transform earL;
        [SerializeField] private Transform earR;
        [SerializeField] private Transform tail;
        [SerializeField] private bool animateEars;

        private Vector3 _rootBasePos, _bodyBasePos, _headBasePos, _armLBasePos, _armRBasePos, _legLBasePos, _legRBasePos, _earLBasePos, _earRBasePos, _tailBasePos;
        private Quaternion _rootBaseRot, _bodyBaseRot, _headBaseRot, _armLBaseRot, _armRBaseRot, _legLBaseRot, _legRBaseRot, _earLBaseRot, _earRBaseRot, _tailBaseRot;
        private Vector3 _bodyBaseScale = Vector3.one;
        private float _armLSign = -1f;
        private float _armRSign = 1f;
        private float _earLSign = -1f;
        private float _earRSign = 1f;
        private bool _baseCached;

        private float _amplitude = 1f;
        private float _speed = 1f;
        private bool _suppressSuddenHops;
        private float _actionTime;
        private float _actionTimer;

        public CharacterAction CurrentAction { get; private set; } = CharacterAction.Idle;
        public bool HasCompleteBaseRig => rigRoot != null && body != null && head != null && armL != null && armR != null && legL != null && legR != null;
        public bool AnimatesEars => animateEars && earL != null && earR != null;
        public bool HasTail => tail != null;

        private void Awake()
        {
            CacheBasePose();
        }

        public static void ComputeSensoryScales(SensoryPreset preset, out float amplitude, out float speed)
        {
            switch (preset.mode)
            {
                case SensoryMode.CalmaTotal:
                    // Slow, gentle gestures remain visible; only sudden hops and fast motion are removed.
                    amplitude = 0.38f;
                    speed = 0.42f;
                    break;
                case SensoryMode.Equilibrado:
                    amplitude = 0.65f;
                    speed = Mathf.Clamp(preset.animationSpeed * 0.75f, 0.35f, 0.70f);
                    break;
                default:
                    amplitude = 1f;
                    speed = Mathf.Max(0.25f, preset.animationSpeed);
                    break;
            }
        }

        public bool BindRig(bool enableEars)
        {
            rigRoot = CharacterPresenter.FindChildRecursiveIgnoreCase(transform, "root") ?? transform;
            body = CharacterPresenter.FindChildRecursiveIgnoreCase(transform, "body");
            head = CharacterPresenter.FindChildRecursiveIgnoreCase(transform, "head");
            armL = CharacterPresenter.FindChildRecursiveIgnoreCase(transform, "arm_L");
            armR = CharacterPresenter.FindChildRecursiveIgnoreCase(transform, "arm_R");
            legL = CharacterPresenter.FindChildRecursiveIgnoreCase(transform, "leg_L");
            legR = CharacterPresenter.FindChildRecursiveIgnoreCase(transform, "leg_R");
            earL = CharacterPresenter.FindChildRecursiveIgnoreCase(transform, "ear_L");
            earR = CharacterPresenter.FindChildRecursiveIgnoreCase(transform, "ear_R");
            tail = CharacterPresenter.FindChildRecursiveIgnoreCase(transform, "tail");

            animateEars = enableEars && earL != null && earR != null;
            _baseCached = false;
            return HasCompleteBaseRig;
        }

        public void ApplySensoryPreset(SensoryPreset preset)
        {
            CacheBasePose();
            ComputeSensoryScales(preset, out _amplitude, out _speed);
            _suppressSuddenHops = preset.mode == SensoryMode.CalmaTotal;
        }

        public void PlayAction(CharacterAction action, float duration = 0f)
        {
            CacheBasePose();
            CurrentAction = action;
            _actionTime = 0f;
            _actionTimer = duration > 0f ? duration : 0f;
        }

        private void Update()
        {
            if (!_baseCached)
            {
                CacheBasePose();
            }

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (_actionTimer > 0f)
            {
                _actionTimer -= dt;
                if (_actionTimer <= 0f)
                {
                    CurrentAction = CharacterAction.Idle;
                    _actionTime = 0f;
                }
            }

            float responsiveness = _suppressSuddenHops ? 5f : BlendResponsiveness;
            float blend = 1f - Mathf.Exp(-responsiveness * dt);
            if (_amplitude <= 0.001f)
            {
                BlendAllToBase(blend);
                return;
            }

            _actionTime += dt * _speed;
            float t = _actionTime;
            float a = _amplitude;

            Vector3 rootPos = _rootBasePos;
            Quaternion rootRot = _rootBaseRot;
            Vector3 bodyPos = _bodyBasePos;
            Quaternion bodyRot = _bodyBaseRot;
            Vector3 bodyScale = _bodyBaseScale;
            Quaternion headRot = _headBaseRot;
            Quaternion armLRot = _armLBaseRot;
            Quaternion armRRot = _armRBaseRot;
            Quaternion legLRot = _legLBaseRot;
            Quaternion legRRot = _legRBaseRot;
            Quaternion earLRot = _earLBaseRot;
            Quaternion earRRot = _earRBaseRot;
            Quaternion tailRot = _tailBaseRot;

            switch (CurrentAction)
            {
                case CharacterAction.Talk:
                {
                    float nod = Mathf.Sin(t * 5.2f);
                    float gesture = Mathf.Sin(t * 3.8f);
                    float breath = Mathf.Sin(t * 2.2f);
                    bodyPos.y += breath * 0.015f * a;
                    bodyScale.y *= 1f + breath * 0.018f * a;
                    headRot = _headBaseRot * Quaternion.Euler(nod * 6f * a, Mathf.Sin(t * 2.1f) * 5f * a, Mathf.Sin(t * 2.6f) * 3f * a);
                    armLRot = _armLBaseRot * Quaternion.Euler(-16f * a - gesture * 10f * a, 0f, _armLSign * (14f + gesture * 10f) * a);
                    armRRot = _armRBaseRot * Quaternion.Euler(-18f * a + gesture * 12f * a, 0f, _armRSign * (18f - gesture * 10f) * a);
                    tailRot = _tailBaseRot * Quaternion.Euler(0f, Mathf.Sin(t * 4.2f) * 14f * a, 0f);
                    earLRot = _earLBaseRot * Quaternion.Euler(0f, 0f, _earLSign * (3f + nod * 3f) * a);
                    earRRot = _earRBaseRot * Quaternion.Euler(0f, 0f, _earRSign * (3f - nod * 3f) * a);
                    break;
                }

                case CharacterAction.Walk:
                {
                    float cycle = t * 5.4f;
                    float swing = Mathf.Sin(cycle);
                    float bob = Mathf.Abs(Mathf.Cos(cycle));
                    rootPos.y += _suppressSuddenHops ? 0f : bob * 0.06f * a;
                    bodyRot = _bodyBaseRot * Quaternion.Euler(3f * a, swing * 5f * a, swing * 3f * a);
                    headRot = _headBaseRot * Quaternion.Euler(-2f * a, -swing * 4f * a, -swing * 2f * a);
                    legLRot = _legLBaseRot * Quaternion.Euler(swing * 24f * a, 0f, 0f);
                    legRRot = _legRBaseRot * Quaternion.Euler(-swing * 24f * a, 0f, 0f);
                    armLRot = _armLBaseRot * Quaternion.Euler(-swing * 22f * a, 0f, _armLSign * 8f * a);
                    armRRot = _armRBaseRot * Quaternion.Euler(swing * 22f * a, 0f, _armRSign * 8f * a);
                    tailRot = _tailBaseRot * Quaternion.Euler(0f, swing * 18f * a, 0f);
                    earLRot = _earLBaseRot * Quaternion.Euler(bob * 4f * a, 0f, _earLSign * 4f * a);
                    earRRot = _earRBaseRot * Quaternion.Euler(bob * 4f * a, 0f, _earRSign * 4f * a);
                    break;
                }

                case CharacterAction.Celebrate:
                {
                    float hop = Mathf.Abs(Mathf.Sin(t * 5.2f));
                    float wiggle = Mathf.Sin(t * 8.0f);
                    rootPos.y += _suppressSuddenHops ? 0f : hop * 0.16f * a;
                    bodyScale.y *= 1f + (hop - 0.5f) * 0.06f * a;
                    bodyRot = _bodyBaseRot * Quaternion.Euler(0f, 0f, wiggle * 3.5f * a);
                    headRot = _headBaseRot * Quaternion.Euler(-6f * a, 0f, wiggle * 5f * a);
                    armLRot = _armLBaseRot * Quaternion.Euler(-12f * a, 0f, _armLSign * (108f + wiggle * 10f) * a);
                    armRRot = _armRBaseRot * Quaternion.Euler(-12f * a, 0f, _armRSign * (108f - wiggle * 10f) * a);
                    legLRot = _legLBaseRot * Quaternion.Euler(hop * 8f * a, 0f, 0f);
                    legRRot = _legRBaseRot * Quaternion.Euler(hop * 8f * a, 0f, 0f);
                    earLRot = _earLBaseRot * Quaternion.Euler(0f, 0f, _earLSign * (14f + hop * 6f) * a);
                    earRRot = _earRBaseRot * Quaternion.Euler(0f, 0f, _earRSign * (14f + hop * 6f) * a);
                    tailRot = _tailBaseRot * Quaternion.Euler(0f, wiggle * 24f * a, 0f);
                    break;
                }

                case CharacterAction.Encourage:
                {
                    float wave = Mathf.Sin(t * 6.0f);
                    float sway = Mathf.Sin(t * 2.4f);
                    bodyPos.y += Mathf.Abs(sway) * 0.025f * a;
                    bodyRot = _bodyBaseRot * Quaternion.Euler(0f, 0f, sway * 3f * a);
                    headRot = _headBaseRot * Quaternion.Euler(-4f * a, sway * 5f * a, 7f * a);
                    armLRot = _armLBaseRot * Quaternion.Euler(-6f * a, 0f, _armLSign * 14f * a);
                    armRRot = _armRBaseRot * Quaternion.Euler(-20f * a, 0f, _armRSign * (86f + wave * 16f) * a);
                    earLRot = _earLBaseRot * Quaternion.Euler(0f, 0f, _earLSign * (8f + sway * 3f) * a);
                    earRRot = _earRBaseRot * Quaternion.Euler(0f, 0f, _earRSign * (8f - sway * 3f) * a);
                    tailRot = _tailBaseRot * Quaternion.Euler(0f, wave * 18f * a, 0f);
                    break;
                }

                case CharacterAction.Surprised:
                {
                    float pop = Mathf.Exp(-t * 2.6f);
                    float lift = Mathf.Sin(Mathf.Clamp01(t * 4.5f) * Mathf.PI * 0.5f) * (0.45f + 0.55f * pop);
                    rootPos.y += _suppressSuddenHops ? 0f : lift * 0.085f * a;
                    bodyScale.y *= 1f + lift * 0.035f * a;
                    headRot = _headBaseRot * Quaternion.Euler(-8f * lift * a, 0f, 0f);
                    armLRot = _armLBaseRot * Quaternion.Euler(-10f * lift * a, 0f, _armLSign * 38f * lift * a);
                    armRRot = _armRBaseRot * Quaternion.Euler(-10f * lift * a, 0f, _armRSign * 38f * lift * a);
                    earLRot = _earLBaseRot * Quaternion.Euler(0f, 0f, _earLSign * 14f * lift * a);
                    earRRot = _earRBaseRot * Quaternion.Euler(0f, 0f, _earRSign * 14f * lift * a);
                    tailRot = _tailBaseRot * Quaternion.Euler(-10f * lift * a, 0f, 0f);
                    break;
                }

                case CharacterAction.Sad:
                {
                    float slowBreath = Mathf.Sin(t * 1.4f);
                    bodyPos.y += (-0.03f + slowBreath * 0.008f) * a;
                    bodyRot = _bodyBaseRot * Quaternion.Euler(6f * a, 0f, 0f);
                    headRot = _headBaseRot * Quaternion.Euler(14f * a, 0f, Mathf.Sin(t * 1.2f) * 3f * a);
                    armLRot = _armLBaseRot * Quaternion.Euler(8f * a, 0f, -_armLSign * 6f * a);
                    armRRot = _armRBaseRot * Quaternion.Euler(8f * a, 0f, -_armRSign * 6f * a);
                    earLRot = _earLBaseRot * Quaternion.Euler(0f, 0f, -_earLSign * 10f * a);
                    earRRot = _earRBaseRot * Quaternion.Euler(0f, 0f, -_earRSign * 10f * a);
                    tailRot = _tailBaseRot * Quaternion.Euler(16f * a, 0f, 0f);
                    break;
                }

                default: // Idle
                {
                    float breath = Mathf.Sin(t * 2.0f);
                    float sway = Mathf.Sin(t * 1.15f);
                    bodyPos.y += breath * 0.018f * a;
                    bodyScale.y *= 1f + breath * 0.022f * a;
                    bodyScale.x *= 1f - breath * 0.01f * a;
                    bodyRot = _bodyBaseRot * Quaternion.Euler(0f, 0f, sway * 1.6f * a);
                    headRot = _headBaseRot * Quaternion.Euler(breath * -2.2f * a, sway * 2.5f * a, sway * 1.8f * a);
                    armLRot = _armLBaseRot * Quaternion.Euler(0f, 0f, _armLSign * (3f + breath * 2.5f) * a);
                    armRRot = _armRBaseRot * Quaternion.Euler(0f, 0f, _armRSign * (3f + breath * 2.5f) * a);
                    earLRot = _earLBaseRot * Quaternion.Euler(0f, 0f, _earLSign * (2.5f + breath * 2f) * a);
                    earRRot = _earRBaseRot * Quaternion.Euler(0f, 0f, _earRSign * (2.5f + breath * 2f) * a);
                    tailRot = _tailBaseRot * Quaternion.Euler(0f, Mathf.Sin(t * 2.3f) * 10f * a, 0f);
                    break;
                }
            }

            ApplyTargets(blend, rootPos, rootRot, bodyPos, bodyRot, bodyScale, headRot, armLRot, armRRot, legLRot, legRRot, earLRot, earRRot, tailRot);
        }

        private void BlendAllToBase(float blend)
        {
            ApplyTargets(blend, _rootBasePos, _rootBaseRot, _bodyBasePos, _bodyBaseRot, _bodyBaseScale,
                _headBaseRot, _armLBaseRot, _armRBaseRot, _legLBaseRot, _legRBaseRot, _earLBaseRot, _earRBaseRot, _tailBaseRot);
        }

        private void ApplyTargets(
            float blend,
            Vector3 rootPos, Quaternion rootRot,
            Vector3 bodyPos, Quaternion bodyRot, Vector3 bodyScale,
            Quaternion headRot,
            Quaternion armLRot, Quaternion armRRot,
            Quaternion legLRot, Quaternion legRRot,
            Quaternion earLRot, Quaternion earRRot,
            Quaternion tailRot)
        {
            if (rigRoot != null)
            {
                rigRoot.localPosition = Vector3.Lerp(rigRoot.localPosition, rootPos, blend);
                rigRoot.localRotation = Quaternion.Slerp(rigRoot.localRotation, rootRot, blend);
            }
            if (body != null)
            {
                body.localPosition = Vector3.Lerp(body.localPosition, bodyPos, blend);
                body.localRotation = Quaternion.Slerp(body.localRotation, bodyRot, blend);
                body.localScale = Vector3.Lerp(body.localScale, bodyScale, blend);
            }
            if (head != null) head.localRotation = Quaternion.Slerp(head.localRotation, headRot, blend);
            if (armL != null) armL.localRotation = Quaternion.Slerp(armL.localRotation, armLRot, blend);
            if (armR != null) armR.localRotation = Quaternion.Slerp(armR.localRotation, armRRot, blend);
            if (legL != null) legL.localRotation = Quaternion.Slerp(legL.localRotation, legLRot, blend);
            if (legR != null) legR.localRotation = Quaternion.Slerp(legR.localRotation, legRRot, blend);

            if (animateEars)
            {
                if (earL != null) earL.localRotation = Quaternion.Slerp(earL.localRotation, earLRot, blend);
                if (earR != null) earR.localRotation = Quaternion.Slerp(earR.localRotation, earRRot, blend);
            }

            if (tail != null) tail.localRotation = Quaternion.Slerp(tail.localRotation, tailRot, blend);
        }

        public void RefreshBasePose()
        {
            _baseCached = false;
            CacheBasePose();
        }

        private void CacheBasePose()
        {
            if (_baseCached) return;

            if (rigRoot == null) rigRoot = transform;
            if (rigRoot != null) { _rootBasePos = rigRoot.localPosition; _rootBaseRot = rigRoot.localRotation; }
            if (body != null) { _bodyBasePos = body.localPosition; _bodyBaseRot = body.localRotation; _bodyBaseScale = body.localScale; }
            if (head != null) { _headBasePos = head.localPosition; _headBaseRot = head.localRotation; }
            if (armL != null) { _armLBasePos = armL.localPosition; _armLBaseRot = armL.localRotation; _armLSign = armL.localPosition.x >= 0f ? 1f : -1f; }
            if (armR != null) { _armRBasePos = armR.localPosition; _armRBaseRot = armR.localRotation; _armRSign = armR.localPosition.x >= 0f ? 1f : -1f; }
            if (legL != null) { _legLBasePos = legL.localPosition; _legLBaseRot = legL.localRotation; }
            if (legR != null) { _legRBasePos = legR.localPosition; _legRBaseRot = legR.localRotation; }
            if (earL != null) { _earLBasePos = earL.localPosition; _earLBaseRot = earL.localRotation; _earLSign = earL.localPosition.x >= 0f ? 1f : -1f; }
            if (earR != null) { _earRBasePos = earR.localPosition; _earRBaseRot = earR.localRotation; _earRSign = earR.localPosition.x >= 0f ? 1f : -1f; }
            if (tail != null) { _tailBasePos = tail.localPosition; _tailBaseRot = tail.localRotation; }

            _baseCached = true;
        }
    }
}
