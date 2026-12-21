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
        [SerializeField] private bool useRealModels = true;

        private Vector3 _baseLocalPosition;
        private Vector3 _baseLocalScale = Vector3.one;
        private float _breathPhase;
        private float _animationSpeed = 1f;
        private float _motionFactor = 1f;
        private float _clipPlaybackSpeed = 1f;
        private float _reactionTimer;
        private float _hopTimer;
        private bool _baseCached;
        private Animation _legacyAnimation;
        private Animator _animator;
        private CharacterMotionController _motionController;
        private SensoryPreset _currentPreset = new SensoryPreset { mode = SensoryMode.Dinamico, animationSpeed = 1f };
        private CharacterAction _followUpAction = CharacterAction.Idle;
        private float _followUpDuration;
        private FaceExpression _followUpExpression = FaceExpression.Neutral;
        private bool _hasFollowUp;
        private string _idleClipName;
        private string _happyClipName;
        private bool _hasModelClips;

        public CharacterDefinitionSO CurrentCharacter { get; private set; }
        public Transform ModelRoot => modelRoot;
        public FaceExpressionController FaceController => faceController;
        public CharacterMotionController MotionController => _motionController;
        public bool UseRealModels => useRealModels;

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

        public static float ComputeClipPlaybackSpeed(SensoryPreset preset)
        {
            return preset.mode switch
            {
                SensoryMode.CalmaTotal => 0f,
                SensoryMode.Equilibrado => Mathf.Clamp(preset.animationSpeed * 0.7f, 0.25f, 0.85f),
                _ => Mathf.Max(0.25f, preset.animationSpeed)
            };
        }

        public void ApplySensoryPreset(SensoryPreset preset)
        {
            CacheBaseTransform();
            _currentPreset = preset;
            _animationSpeed = Mathf.Max(0.25f, preset.animationSpeed);
            _motionFactor = ComputeMotionFactor(preset);
            _clipPlaybackSpeed = ComputeClipPlaybackSpeed(preset);

            if (_motionFactor <= 0f && visualBounceRoot != null)
            {
                _hopTimer = 0f;
                visualBounceRoot.localPosition = _baseLocalPosition;
                visualBounceRoot.localScale = _baseLocalScale;
            }

            if (_motionController != null)
            {
                _motionController.ApplySensoryPreset(preset);
            }

            ApplyClipPlaybackState(false);
        }

        public void SetCharacter(CharacterDefinitionSO definition, FaceExpression initialExpression = FaceExpression.Neutral)
        {
            CurrentCharacter = definition;
            if (definition == null || modelRoot == null)
            {
                return;
            }

            // Keep the shared face and optional mouth overlays safe while clearing ModelRoot.
            Transform safeParent = visualBounceRoot != null ? visualBounceRoot : transform;
            if (faceController != null)
            {
                faceController.transform.SetParent(safeParent, false);
                if (faceController.MouthRenderer != null)
                {
                    faceController.MouthRenderer.transform.SetParent(safeParent, false);
                }
            }

            for (int i = modelRoot.childCount - 1; i >= 0; i--)
            {
                Destroy(modelRoot.GetChild(i).gameObject);
            }

            bool useReal = useRealModels && definition.HasActiveRealModel;
            GameObject prefab = useReal ? definition.realModelPrefab : definition.modelPrefab;
            GameObject spawnedModel = null;
            if (prefab != null)
            {
                spawnedModel = Instantiate(prefab, modelRoot);
                spawnedModel.name = prefab.name;
                spawnedModel.transform.localPosition = useReal ? definition.realModelLocalOffset : definition.modelLocalOffset;
                spawnedModel.transform.localRotation = useReal ? Quaternion.Euler(definition.realModelLocalRotation) : Quaternion.identity;
                spawnedModel.transform.localScale = useReal ? definition.realModelLocalScale : definition.modelLocalScale;
            }

            FaceExpressionSetSO activeSet = useReal && definition.realExpressionSet != null
                ? definition.realExpressionSet
                : definition.expressionSet;

            AttachFaceToModel(spawnedModel, definition, useReal, activeSet);
            InitializeModelAnimations(spawnedModel);

            _motionController = spawnedModel != null ? spawnedModel.GetComponentInChildren<CharacterMotionController>() : null;
            if (useReal && spawnedModel != null && _motionController == null)
            {
                _motionController = spawnedModel.AddComponent<CharacterMotionController>();
                bool enableEars = FindChildRecursiveIgnoreCase(spawnedModel.transform, "snout") != null;
                _motionController.BindRig(enableEars);
            }

            if (_motionController != null)
            {
                _motionController.RefreshBasePose();
                _motionController.ApplySensoryPreset(_currentPreset);
                _motionController.PlayAction(CharacterAction.Idle);
            }

            if (faceController != null)
            {
                faceController.SetExpressionSet(activeSet);
                faceController.SetExpression(initialExpression);
            }

            _hasFollowUp = false;
            _reactionTimer = 0f;
            _hopTimer = 0f;
        }

        public void PlayAction(CharacterAction action, float duration = 0f)
        {
            PlayAction(action, duration, DefaultExpressionFor(action));
        }

        public void PlayAction(CharacterAction action, float duration, FaceExpression expression)
        {
            _hasFollowUp = false;
            if (faceController != null)
            {
                faceController.SetExpression(expression);
            }

            _reactionTimer = duration > 0f ? duration : 0f;

            if (_motionController != null)
            {
                _motionController.PlayAction(action, duration);
                return;
            }

            if (action == CharacterAction.Celebrate || action == CharacterAction.Encourage || action == CharacterAction.Surprised)
            {
                TriggerLegacyOrBounceReaction();
            }
        }

        public void PlayActionSequence(
            CharacterAction firstAction,
            float firstDuration,
            FaceExpression firstExpression,
            CharacterAction nextAction,
            float nextDuration,
            FaceExpression nextExpression)
        {
            PlayAction(firstAction, firstDuration, firstExpression);
            _hasFollowUp = true;
            _followUpAction = nextAction;
            _followUpDuration = nextDuration;
            _followUpExpression = nextExpression;
        }

        public void PlayReaction(FaceExpression expression, float durationSeconds = 2.4f)
        {
            PlayAction(CharacterAction.Encourage, Mathf.Max(0.1f, durationSeconds), expression);
        }

        private void TriggerLegacyOrBounceReaction()
        {
            if (_hasModelClips)
            {
                if (_clipPlaybackSpeed > 0f && !string.IsNullOrEmpty(_happyClipName))
                {
                    if (_legacyAnimation != null)
                    {
                        AnimationState happyState = _legacyAnimation[_happyClipName];
                        if (happyState != null) happyState.speed = _clipPlaybackSpeed;
                        _legacyAnimation.CrossFade(_happyClipName, 0.15f);
                        if (!string.IsNullOrEmpty(_idleClipName))
                        {
                            _legacyAnimation.CrossFadeQueued(_idleClipName, 0.2f);
                        }
                    }
                    else if (_animator != null && _animator.runtimeAnimatorController != null)
                    {
                        _animator.speed = _clipPlaybackSpeed;
                        _animator.CrossFade(_happyClipName, 0.15f);
                    }
                }
                return;
            }

            if (_motionFactor > 0f)
            {
                _hopTimer = HopDurationSeconds;
            }
        }

        private static FaceExpression DefaultExpressionFor(CharacterAction action) => action switch
        {
            CharacterAction.Celebrate => FaceExpression.Feliz,
            CharacterAction.Encourage => FaceExpression.Animo,
            CharacterAction.Talk => FaceExpression.Feliz,
            CharacterAction.Surprised => FaceExpression.Sorpresa,
            CharacterAction.Sad => FaceExpression.Pensando,
            _ => FaceExpression.Neutral
        };

        private void Update()
        {
            float dt = Time.deltaTime;

            if (_reactionTimer > 0f)
            {
                _reactionTimer -= dt;
                if (_reactionTimer <= 0f)
                {
                    if (_hasFollowUp)
                    {
                        _hasFollowUp = false;
                        PlayAction(_followUpAction, _followUpDuration, _followUpExpression);
                    }
                    else
                    {
                        if (faceController != null)
                        {
                            faceController.SetExpression(FaceExpression.Neutral);
                        }

                        if (_motionController != null)
                        {
                            _motionController.PlayAction(CharacterAction.Idle);
                        }

                        if (_clipPlaybackSpeed > 0f && _animator != null && _animator.runtimeAnimatorController != null && !string.IsNullOrEmpty(_idleClipName))
                        {
                            _animator.CrossFade(_idleClipName, 0.2f);
                        }
                    }
                }
            }

            if (_motionController != null || _hasModelClips || visualBounceRoot == null || _motionFactor <= 0f)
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

        private void InitializeModelAnimations(GameObject spawnedModel)
        {
            _legacyAnimation = null;
            _animator = null;
            _idleClipName = null;
            _happyClipName = null;
            _hasModelClips = false;

            if (spawnedModel == null) return;

            _legacyAnimation = spawnedModel.GetComponentInChildren<Animation>();
            if (_legacyAnimation != null)
            {
                foreach (AnimationState state in _legacyAnimation)
                {
                    if (state == null || string.IsNullOrEmpty(state.name)) continue;
                    string lower = state.name.ToLowerInvariant();
                    if (lower.Contains("idle") && string.IsNullOrEmpty(_idleClipName))
                    {
                        _idleClipName = state.name;
                        state.wrapMode = WrapMode.Loop;
                    }
                    else if (lower.Contains("happy") && string.IsNullOrEmpty(_happyClipName))
                    {
                        _happyClipName = state.name;
                        state.wrapMode = WrapMode.Once;
                    }
                }

                _hasModelClips = !string.IsNullOrEmpty(_idleClipName) || !string.IsNullOrEmpty(_happyClipName);
                ApplyClipPlaybackState(true);
                return;
            }

            _animator = spawnedModel.GetComponentInChildren<Animator>();
            if (_animator != null && _animator.runtimeAnimatorController != null)
            {
                AnimationClip[] clips = _animator.runtimeAnimatorController.animationClips;
                if (clips != null)
                {
                    for (int i = 0; i < clips.Length; i++)
                    {
                        if (clips[i] == null || string.IsNullOrEmpty(clips[i].name)) continue;
                        string lower = clips[i].name.ToLowerInvariant();
                        if (lower.Contains("idle") && string.IsNullOrEmpty(_idleClipName))
                        {
                            _idleClipName = clips[i].name;
                        }
                        else if (lower.Contains("happy") && string.IsNullOrEmpty(_happyClipName))
                        {
                            _happyClipName = clips[i].name;
                        }
                    }
                }

                _hasModelClips = !string.IsNullOrEmpty(_idleClipName) || !string.IsNullOrEmpty(_happyClipName);
                ApplyClipPlaybackState(true);
            }
        }

        private void ApplyClipPlaybackState(bool forceRestartIdle)
        {
            if (!_hasModelClips) return;

            if (_legacyAnimation != null)
            {
                foreach (AnimationState state in _legacyAnimation)
                {
                    if (state != null) state.speed = _clipPlaybackSpeed;
                }

                if (_clipPlaybackSpeed <= 0f)
                {
                    if (!string.IsNullOrEmpty(_idleClipName))
                    {
                        _legacyAnimation.Play(_idleClipName);
                        AnimationState idleState = _legacyAnimation[_idleClipName];
                        if (idleState != null)
                        {
                            idleState.time = 0f;
                            idleState.speed = 0f;
                        }
                        _legacyAnimation.Sample();
                    }
                    else
                    {
                        _legacyAnimation.Stop();
                    }
                    return;
                }

                if (!string.IsNullOrEmpty(_idleClipName) && (forceRestartIdle || !_legacyAnimation.isPlaying))
                {
                    _legacyAnimation.Play(_idleClipName);
                }
                return;
            }

            if (_animator != null && _animator.runtimeAnimatorController != null)
            {
                _animator.speed = _clipPlaybackSpeed;
                if (forceRestartIdle && !string.IsNullOrEmpty(_idleClipName))
                {
                    _animator.Play(_idleClipName, 0, 0f);
                }
            }
        }

        private void AttachFaceToModel(GameObject spawnedModel, CharacterDefinitionSO definition, bool useReal, FaceExpressionSetSO activeSet)
        {
            if (faceController == null) return;

            float scale = useReal ? definition.realFaceScale : definition.faceScale;
            Transform faceTransform = faceController.transform;
            Transform anchor = spawnedModel != null ? FindChildRecursiveIgnoreCase(spawnedModel.transform, FaceAnchorName) : null;
            if (anchor == null && useReal && spawnedModel != null)
            {
                Transform head = FindChildRecursiveIgnoreCase(spawnedModel.transform, "head");
                if (head != null)
                {
                    var generatedAnchor = new GameObject(FaceAnchorName);
                    generatedAnchor.transform.SetParent(head, false);
                    generatedAnchor.transform.localPosition = definition.realFaceLocalOffset;
                    generatedAnchor.transform.localRotation = Quaternion.identity;
                    anchor = generatedAnchor.transform;
                }
            }

            if (anchor != null)
            {
                faceTransform.SetParent(anchor, false);
                faceTransform.localPosition = Vector3.zero;
                faceTransform.localRotation = Quaternion.identity;
                faceTransform.localScale = Vector3.one * scale;
            }
            else
            {
                faceTransform.SetParent(modelRoot, false);
                faceTransform.localPosition = useReal ? definition.realFaceLocalOffset : definition.faceLocalOffset;
                faceTransform.localRotation = Quaternion.identity;
                faceTransform.localScale = Vector3.one * scale;
            }

            bool hasSplitMouth = activeSet != null && activeSet.GetMouthSprite(FaceExpression.Neutral) != null;
            if (!hasSplitMouth)
            {
                if (faceController.MouthRenderer != null)
                {
                    faceController.MouthRenderer.enabled = false;
                }
                return;
            }

            SpriteRenderer mouthRenderer = faceController.MouthRenderer;
            if (mouthRenderer == null)
            {
                var mouthGo = new GameObject("MouthPlane");
                mouthRenderer = mouthGo.AddComponent<SpriteRenderer>();
                mouthRenderer.sortingOrder = 6;
                faceController.SetMouthRenderer(mouthRenderer);
            }

            Transform mouthTransform = mouthRenderer.transform;
            Transform mouthAnchor = spawnedModel != null ? FindChildRecursiveIgnoreCase(spawnedModel.transform, "MouthAnchor") : null;
            if (mouthAnchor != null)
            {
                mouthTransform.SetParent(mouthAnchor, false);
                mouthTransform.localPosition = Vector3.zero;
                mouthTransform.localRotation = Quaternion.identity;
                mouthTransform.localScale = Vector3.one * definition.realMouthScale;
                return;
            }

            Transform snout = spawnedModel != null ? FindChildRecursiveIgnoreCase(spawnedModel.transform, "snout") : null;
            if (snout != null)
            {
                mouthTransform.SetParent(snout, false);
                mouthTransform.localPosition = definition.realMouthLocalOffset;
                mouthTransform.localRotation = Quaternion.identity;
                mouthTransform.localScale = Vector3.one * definition.realMouthScale;
                return;
            }

            mouthTransform.SetParent(faceTransform.parent, false);
            mouthTransform.localPosition = definition.realMouthLocalOffset;
            mouthTransform.localRotation = Quaternion.identity;
            mouthTransform.localScale = Vector3.one * definition.realMouthScale;
        }

        private void CacheBaseTransform()
        {
            if (_baseCached || visualBounceRoot == null) return;
            _baseLocalPosition = visualBounceRoot.localPosition;
            _baseLocalScale = visualBounceRoot.localScale;
            _baseCached = true;
        }

        public static Transform FindChildRecursiveIgnoreCase(Transform root, string targetName)
        {
            if (string.Equals(root.name, targetName, System.StringComparison.OrdinalIgnoreCase)) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindChildRecursiveIgnoreCase(root.GetChild(i), targetName);
                if (found != null) return found;
            }
            return null;
        }
    }
}
