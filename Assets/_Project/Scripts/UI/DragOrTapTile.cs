using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HablaConmigo.UI
{
    public class DragOrTapTile : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private static readonly Color DefaultSurface = new Color(0.984f, 0.976f, 0.957f, 1f); // #FBF9F4
        private static readonly Color DimmedSurface = new Color(0.86f, 0.84f, 0.80f, 1f);
        private static readonly Color RewardAmber = new Color(0.965f, 0.722f, 0.298f, 1f); // #F6B84C

        [SerializeField] private Image backgroundImage;
        [SerializeField] private Image highlightFrame;
        [SerializeField] private Image iconImage;
        [SerializeField] private TextMeshProUGUI wordLabel;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private float cooldownSeconds = 0.35f;
        [SerializeField] private float magneticMarginUnits = 72f;

        private ActionTileVisual _data;
        private IReadOnlyList<ActionSlot> _dropTargets;
        private Action<DragOrTapTile> _onTap;
        private Action<DragOrTapTile, ActionSlot> _onDropOnSlot;
        private Action<DragOrTapTile, bool> _onDragStateChanged;

        private Canvas _rootCanvas;
        private GameObject _dragGhost;
        private RectTransform _dragGhostRect;
        private ActionSlot _hoveredSlot;
        private Vector3 _baseScale = Vector3.one;
        private float _lastClickTime = float.NegativeInfinity;
        private bool _isDragging;
        private bool _isInteractable = true;
        private bool _isSelected;
        private bool _allowMotion = true;
        private bool _cached;

        public ActionTileVisual Data => _data;
        public bool IsSelected => _isSelected;

        private void Awake()
        {
            CacheDefaults();
        }

        private void OnDisable()
        {
            DestroyGhost();
            ClearHoveredSlot();
            _isDragging = false;
        }

        private void CacheDefaults()
        {
            if (_cached) return;
            _baseScale = transform.localScale;
            Canvas c = GetComponentInParent<Canvas>();
            _rootCanvas = c != null ? c.rootCanvas : null;
            _cached = true;
        }

        public void Bind(
            ActionTileVisual data,
            IReadOnlyList<ActionSlot> dropTargets,
            Action<DragOrTapTile> onTap,
            Action<DragOrTapTile, ActionSlot> onDropOnSlot,
            Action<DragOrTapTile, bool> onDragStateChanged = null)
        {
            CacheDefaults();
            DestroyGhost();
            ClearHoveredSlot();

            _data = data;
            _dropTargets = dropTargets;
            _onTap = onTap;
            _onDropOnSlot = onDropOnSlot;
            _onDragStateChanged = onDragStateChanged;
            _isDragging = false;
            _isSelected = false;

            if (!data.IsValid)
            {
                gameObject.SetActive(false);
                return;
            }

            gameObject.SetActive(true);
            transform.localScale = _baseScale;

            if (iconImage != null)
            {
                iconImage.sprite = data.sprite;
                iconImage.enabled = data.sprite != null;
            }
            if (wordLabel != null)
            {
                wordLabel.text = data.displayWord;
                wordLabel.enabled = true;
            }

            SetGentleDimmed(false);
            SetSelected(false);
            SetInteractable(true);
        }

        public void SetAllowMotion(bool allowMotion)
        {
            _allowMotion = allowMotion;
            if (!_allowMotion)
            {
                transform.localScale = _baseScale;
            }
        }

        public void SetSelected(bool selected)
        {
            CacheDefaults();
            _isSelected = selected;
            Color accent = _data.accentColor.a > 0.01f ? _data.accentColor : RewardAmber;

            if (highlightFrame != null)
            {
                highlightFrame.color = selected
                    ? new Color(accent.r, accent.g, accent.b, 1f)
                    : new Color(accent.r, accent.g, accent.b, 0f);
            }
            if (backgroundImage != null)
            {
                backgroundImage.color = selected
                    ? Color.Lerp(DefaultSurface, accent, 0.16f)
                    : DefaultSurface;
            }
            transform.localScale = (selected && _allowMotion) ? _baseScale * 1.05f : _baseScale;
        }

        public void SetGentleDimmed(bool dimmed)
        {
            if (canvasGroup != null)
            {
                canvasGroup.alpha = dimmed ? 0.42f : 1f;
            }
            if (backgroundImage != null && dimmed)
            {
                backgroundImage.color = DimmedSurface;
            }
            SetInteractable(!dimmed);
        }

        public void SetInteractable(bool interactable)
        {
            _isInteractable = interactable;
            if (!interactable && _isDragging)
            {
                DestroyGhost();
                ClearHoveredSlot();
                _isDragging = false;
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!_isInteractable || _isDragging || !_data.IsValid) return;
            float now = Time.unscaledTime;
            if (now - _lastClickTime < cooldownSeconds) return;
            _lastClickTime = now;
            _onTap?.Invoke(this);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (!_isInteractable || !_data.IsValid || _onDropOnSlot == null || _dropTargets == null || _dropTargets.Count == 0)
            {
                return;
            }

            CacheDefaults();
            if (_rootCanvas == null)
            {
                Canvas c = GetComponentInParent<Canvas>();
                _rootCanvas = c != null ? c.rootCanvas : null;
            }
            if (_rootCanvas == null) return;

            _isDragging = true;
            CreateGhost(eventData);
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0.55f;
            }
            _onDragStateChanged?.Invoke(this, true);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_isDragging || _dragGhostRect == null || _rootCanvas == null) return;

            Camera uiCam = GetCanvasCamera(_rootCanvas, eventData);
            RectTransform canvasRect = _rootCanvas.transform as RectTransform;
            if (canvasRect != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, eventData.position, uiCam, out Vector2 localPos))
            {
                _dragGhostRect.localPosition = localPos;
            }

            ActionSlot best = FindBestMagneticSlot(eventData.position, uiCam, _dropTargets, magneticMarginUnits, _data.slotRoleIndex);
            if (best != _hoveredSlot)
            {
                ClearHoveredSlot();
                _hoveredSlot = best;
                if (_hoveredSlot != null)
                {
                    _hoveredSlot.SetTargetGlow(true, _data.accentColor.a > 0.01f ? _data.accentColor : RewardAmber);
                }
            }
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!_isDragging) return;

            _isDragging = false;
            Camera uiCam = GetCanvasCamera(_rootCanvas, eventData);
            ActionSlot target = FindBestMagneticSlot(eventData.position, uiCam, _dropTargets, magneticMarginUnits, _data.slotRoleIndex);

            DestroyGhost();
            ClearHoveredSlot();
            if (canvasGroup != null && _isInteractable)
            {
                canvasGroup.alpha = 1f;
            }

            _onDragStateChanged?.Invoke(this, false);

            if (target != null)
            {
                _onDropOnSlot?.Invoke(this, target);
            }
        }

        public static ActionSlot FindBestMagneticSlot(
            Vector2 screenPoint,
            Camera uiCamera,
            IReadOnlyList<ActionSlot> candidates,
            float marginUnits,
            int tileRoleIndex = -1)
        {
            if (candidates == null || candidates.Count == 0) return null;

            ActionSlot bestSlot = null;
            float bestDistance = float.MaxValue;

            for (int i = 0; i < candidates.Count; i++)
            {
                ActionSlot slot = candidates[i];
                if (slot == null || !slot.isActiveAndEnabled || slot.IsLocked) continue;
                if (!slot.AcceptsRole(tileRoleIndex)) continue;
                if (!slot.ContainsScreenPointWithMargin(screenPoint, uiCamera, marginUnits)) continue;

                float dist = slot.DistanceToScreenPoint(screenPoint, uiCamera);
                if (dist < bestDistance)
                {
                    bestDistance = dist;
                    bestSlot = slot;
                }
            }

            return bestSlot;
        }

        private void CreateGhost(PointerEventData eventData)
        {
            DestroyGhost();

            RectTransform sourceRect = transform as RectTransform;
            _dragGhost = new GameObject("DragTileGhost", typeof(RectTransform), typeof(CanvasGroup));
            _dragGhost.transform.SetParent(_rootCanvas.transform, false);
            _dragGhost.transform.SetAsLastSibling();

            var ghostCg = _dragGhost.GetComponent<CanvasGroup>();
            ghostCg.blocksRaycasts = false;
            ghostCg.interactable = false;
            ghostCg.alpha = 0.92f;

            _dragGhostRect = _dragGhost.GetComponent<RectTransform>();
            _dragGhostRect.sizeDelta = sourceRect != null ? sourceRect.rect.size : new Vector2(220f, 180f);
            _dragGhostRect.localScale = _allowMotion ? Vector3.one * 1.05f : Vector3.one;

            var bg = _dragGhost.AddComponent<Image>();
            if (backgroundImage != null)
            {
                bg.sprite = backgroundImage.sprite;
                bg.type = backgroundImage.type;
                bg.color = Color.Lerp(DefaultSurface, _data.accentColor.a > 0.01f ? _data.accentColor : RewardAmber, 0.14f);
            }
            bg.raycastTarget = false;

            if (iconImage != null && iconImage.sprite != null)
            {
                var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                iconGo.transform.SetParent(_dragGhost.transform, false);
                var ir = iconGo.GetComponent<RectTransform>();
                ir.anchorMin = new Vector2(0.12f, 0.28f);
                ir.anchorMax = new Vector2(0.88f, 0.94f);
                ir.offsetMin = Vector2.zero;
                ir.offsetMax = Vector2.zero;
                var img = iconGo.GetComponent<Image>();
                img.sprite = iconImage.sprite;
                img.preserveAspect = true;
                img.raycastTarget = false;
            }

            if (wordLabel != null)
            {
                var lblGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
                lblGo.transform.SetParent(_dragGhost.transform, false);
                var lr = lblGo.GetComponent<RectTransform>();
                lr.anchorMin = new Vector2(0.06f, 0.04f);
                lr.anchorMax = new Vector2(0.94f, 0.26f);
                lr.offsetMin = Vector2.zero;
                lr.offsetMax = Vector2.zero;
                var tmp = lblGo.GetComponent<TextMeshProUGUI>();
                tmp.font = wordLabel.font;
                tmp.text = _data.displayWord;
                tmp.fontSize = wordLabel.fontSize;
                tmp.fontStyle = wordLabel.fontStyle;
                tmp.color = wordLabel.color;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.enableAutoSizing = wordLabel.enableAutoSizing;
                tmp.fontSizeMin = wordLabel.fontSizeMin;
                tmp.fontSizeMax = wordLabel.fontSizeMax;
                tmp.raycastTarget = false;
            }

            Camera uiCam = GetCanvasCamera(_rootCanvas, eventData);
            RectTransform canvasRect = _rootCanvas.transform as RectTransform;
            if (canvasRect != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, eventData.position, uiCam, out Vector2 localPos))
            {
                _dragGhostRect.localPosition = localPos;
            }
        }

        private void DestroyGhost()
        {
            if (_dragGhost != null)
            {
                Destroy(_dragGhost);
                _dragGhost = null;
                _dragGhostRect = null;
            }
        }

        private void ClearHoveredSlot()
        {
            if (_hoveredSlot != null)
            {
                _hoveredSlot.SetTargetGlow(false, Color.clear);
                _hoveredSlot = null;
            }
        }

        private static Camera GetCanvasCamera(Canvas rootCanvas, PointerEventData eventData)
        {
            if (rootCanvas == null || rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay)
            {
                return null;
            }
            return eventData != null && eventData.pressEventCamera != null
                ? eventData.pressEventCamera
                : rootCanvas.worldCamera;
        }
    }
}
