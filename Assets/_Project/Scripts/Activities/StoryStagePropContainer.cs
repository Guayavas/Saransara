using UnityEngine;

namespace HablaConmigo.Activities
{
    public class StoryStagePropContainer : MonoBehaviour
    {
        [SerializeField] private Transform customGlbMount;
        [SerializeField] private SpriteRenderer fallbackSpriteRenderer;
        [SerializeField] private SpriteRenderer highlightRing;

        private GameObject _spawnedPrefab;
        private Vector3 _baseScale = Vector3.one;
        private bool _highlighted;
        private bool _allowMotion = true;
        private float _phase;
        private bool _cached;

        private void Awake()
        {
            CacheDefaults();
        }

        private void CacheDefaults()
        {
            if (_cached) return;
            _baseScale = transform.localScale;
            _cached = true;
        }

        public void BindStepProp(GameObject optionalPrefab, Sprite fallbackSprite, Color accentColor)
        {
            CacheDefaults();
            ClearSpawnedPrefab();

            if (optionalPrefab != null && customGlbMount != null)
            {
                _spawnedPrefab = Instantiate(optionalPrefab, customGlbMount);
                _spawnedPrefab.name = optionalPrefab.name;
                _spawnedPrefab.transform.localPosition = Vector3.zero;
                _spawnedPrefab.transform.localRotation = Quaternion.identity;
                if (fallbackSpriteRenderer != null)
                {
                    fallbackSpriteRenderer.enabled = false;
                }
            }
            else if (fallbackSpriteRenderer != null)
            {
                fallbackSpriteRenderer.sprite = fallbackSprite;
                fallbackSpriteRenderer.enabled = fallbackSprite != null;
            }

            if (highlightRing != null)
            {
                highlightRing.color = new Color(accentColor.r, accentColor.g, accentColor.b, _highlighted ? 0.55f : 0f);
            }
        }

        public void SetHighlighted(bool active, bool allowMotion, Color? accentOverride = null)
        {
            CacheDefaults();
            _highlighted = active;
            _allowMotion = allowMotion;
            if (!active || !allowMotion)
            {
                transform.localScale = _baseScale;
            }

            if (highlightRing != null)
            {
                Color c = accentOverride ?? highlightRing.color;
                highlightRing.color = new Color(c.r, c.g, c.b, active ? 0.55f : 0f);
                highlightRing.enabled = active;
            }
        }

        private void Update()
        {
            if (!_highlighted || !_allowMotion) return;
            _phase += Time.deltaTime * 2.4f;
            float pulse = 1f + Mathf.Sin(_phase) * 0.045f;
            transform.localScale = _baseScale * pulse;
        }

        private void OnDestroy()
        {
            ClearSpawnedPrefab();
        }

        private void ClearSpawnedPrefab()
        {
            if (_spawnedPrefab != null)
            {
                Destroy(_spawnedPrefab);
                _spawnedPrefab = null;
            }
        }
    }
}
