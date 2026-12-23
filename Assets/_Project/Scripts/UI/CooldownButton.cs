using HablaConmigo.Audio;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HablaConmigo.UI
{
    public class CooldownButton : Button
    {
        [SerializeField] private float cooldownSeconds = 0.35f;
        [SerializeField] private bool playClickSfx = true;

        private float _lastTriggerTime = float.NegativeInfinity;

        public override void OnPointerClick(PointerEventData eventData)
        {
            if (!IsActive() || !IsInteractable() || !TryConsumeCooldown())
            {
                return;
            }

            PlaySoftClick();
            base.OnPointerClick(eventData);
        }

        public override void OnSubmit(BaseEventData eventData)
        {
            if (!IsActive() || !IsInteractable() || !TryConsumeCooldown())
            {
                return;
            }

            PlaySoftClick();
            base.OnSubmit(eventData);
        }

        private void PlaySoftClick()
        {
            if (playClickSfx && Application.isPlaying)
            {
                AudioManager.EnsureInstance().PlayButtonClick();
            }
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
