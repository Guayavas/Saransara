using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HablaConmigo.UI
{
    public class CooldownButton : Button
    {
        [SerializeField] private float cooldownSeconds = 0.35f;

        private float _lastTriggerTime = float.NegativeInfinity;

        public override void OnPointerClick(PointerEventData eventData)
        {
            if (!TryConsumeCooldown())
            {
                return;
            }

            base.OnPointerClick(eventData);
        }

        public override void OnSubmit(BaseEventData eventData)
        {
            if (!TryConsumeCooldown())
            {
                return;
            }

            base.OnSubmit(eventData);
        }

        private bool TryConsumeCooldown()
        {
            float now = Time.unscaledTime;
            if (now - _lastTriggerTime < cooldownSeconds)
            {
                return false;
            }

            _lastTriggerTime = now;
            return true;
        }
    }
}
