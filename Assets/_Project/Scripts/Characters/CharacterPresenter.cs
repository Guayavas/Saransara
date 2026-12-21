using HablaConmigo.Core;
using HablaConmigo.Data;
using UnityEngine;

namespace HablaConmigo.Characters
{
    public class CharacterPresenter : MonoBehaviour
    {
        private const string FaceAnchorName = "FaceAnchor";
        private const float HopDurationSeconds = 0.55f;

        [SerializeField] private Transform visualBounceRoot;
        [SerializeField] private Transform modelRoot;
        [SerializeField] private FaceExpressionController faceController;

        private Vector3 _baseLocalPosition;
        private Vector3 _baseLocalScale = Vector3.one;
        private float _breathPhase;
        private float _animationSpeed = 1f;
        private float _motionFactor = 1f;
        private float _reactionTimer;
        private float _hopTimer;
        private bool _baseCached;

        public CharacterDefinitionSO CurrentCharacter { get; private set; }
        public Transform ModelRoot => modelRoot;
        public FaceExpressionController FaceController => faceController;

        private void Awake()
        {
            CacheBaseTransform();
        }

        public static float ComputeMotionFactor(SensoryPreset preset)
        {
            return preset.mode switch
            {
                SensoryMode.CalmaTotal => 0f,
                SensoryMode.Equilibrado => 0.5f,
                _ => 1f
            };
        }

        public void ApplySensoryPreset(SensoryPreset preset)
        {
            CacheBaseTransform();
            _animationSpeed = Mathf.Max(0.25f, preset.animationSpeed);
            _motionFactor = ComputeMotionFactor(preset);

            if (_motionFactor <= 0f && visualBounceRoot != null)
            {
                _hopTimer = 0f;
                visualBounceRoot.localPosition = _baseLocalPosition;
                visualBounceRoot.localScale = _baseLocalScale;
            }
        }

        public void SetCharacter(CharacterDefinitionSO definition, FaceExpression initialExpression = FaceExpression.Neutral)
        {
            CurrentCharacter = definition;
            if (definition == null || modelRoot == null)
            {
                return;
            }

            // Keep the shared face overlay safe while clearing the previous model under ModelRoot.
            if (faceController != null)
            {
                Transform safeParent = visualBounceRoot != null ? visualBounceRoot : transform;
                faceController.transform.SetParent(safeParent, false);
            }

            for (int i = modelRoot.childCount - 1; i >= 0; i--)
            {
                Destroy(modelRoot.GetChild(i).gameObject);
            }

            GameObject spawnedModel = null;
            if (definition.modelPrefab != null)
            {
                spawnedModel = Instantiate(definition.modelPrefab, modelRoot);
                spawnedModel.name = definition.modelPrefab.name;
                spawnedModel.transform.localPosition = definition.modelLocalOffset;
                spawnedModel.transform.localRotation = Quaternion.identity;
                spawnedModel.transform.localScale = definition.modelLocalScale;
            }

            AttachFaceToModel(spawnedModel, definition);

            if (faceController != null)
            {
                faceController.SetExpressionSet(definition.expressionSet);
                faceController.SetExpression(initialExpression);
            }

            _reactionTimer = 0f;
            _hopTimer = 0f;
        }

        public void PlayReaction(FaceExpression expression, float durationSeconds = 2.4f)
        {
            if (faceController != null)
            {
                faceController.SetExpression(expression);
            }

            _reactionTimer = Mathf.Max(0.1f, durationSeconds);
            if (_motionFactor > 0f)
            {
                _hopTimer = HopDurationSeconds;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            if (_reactionTimer > 0f)
            {
                _reactionTimer -= dt;
                if (_reactionTimer <= 0f && faceController != null)
                {
                    faceController.SetExpression(FaceExpression.Neutral);
                }
            }

            if (visualBounceRoot == null || _motionFactor <= 0f)
            {
                return;
            }

            _breathPhase += dt * 2.1f * _animationSpeed;
            float breath = Mathf.Sin(_breathPhase);

            float hopOffset = 0f;
            if (_hopTimer > 0f)
            {
                _hopTimer = Mathf.Max(0f, _hopTimer - dt * _animationSpeed);
                float normalized = 1f - (_hopTimer / HopDurationSeconds);
                hopOffset = Mathf.Sin(normalized * Mathf.PI) * 0.22f * _motionFactor;
            }

            float scaleY = 1f + breath * 0.025f * _motionFactor;
            float scaleX = 1f - breath * 0.012f * _motionFactor;
            visualBounceRoot.localScale = new Vector3(
                _baseLocalScale.x * scaleX,
                _baseLocalScale.y * scaleY,
                _baseLocalScale.z);

            visualBounceRoot.localPosition = new Vector3(
                _baseLocalPosition.x,
                _baseLocalPosition.y + breath * 0.03f * _motionFactor + hopOffset,
                _baseLocalPosition.z);
        }

        private void AttachFaceToModel(GameObject spawnedModel, CharacterDefinitionSO definition)
        {
            if (faceController == null) return;

            Transform faceTransform = faceController.transform;
            Transform anchor = spawnedModel != null ? FindChildRecursive(spawnedModel.transform, FaceAnchorName) : null;
            if (anchor != null)
            {
                faceTransform.SetParent(anchor, false);
                faceTransform.localPosition = Vector3.zero;
                faceTransform.localRotation = Quaternion.identity;
                faceTransform.localScale = Vector3.one * definition.faceScale;
                return;
            }

            faceTransform.SetParent(modelRoot, false);
            faceTransform.localPosition = definition.faceLocalOffset;
            faceTransform.localRotation = Quaternion.identity;
            faceTransform.localScale = Vector3.one * definition.faceScale;
        }

        private void CacheBaseTransform()
        {
            if (_baseCached || visualBounceRoot == null) return;
            _baseLocalPosition = visualBounceRoot.localPosition;
            _baseLocalScale = visualBounceRoot.localScale;
            _baseCached = true;
        }

        private static Transform FindChildRecursive(Transform root, string targetName)
        {
            if (root.name == targetName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindChildRecursive(root.GetChild(i), targetName);
                if (found != null) return found;
            }
            return null;
        }
    }
}
