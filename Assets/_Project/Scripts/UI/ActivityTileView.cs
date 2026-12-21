using System;
using HablaConmigo.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HablaConmigo.UI
{
    public class ActivityTileView : MonoBehaviour
    {
        [SerializeField] private CooldownButton button;
        [SerializeField] private Image backgroundImage;
        [SerializeField] private Image iconImage;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI subtitleText;

        public void Bind(HubModuleDefinition module, Action<HubModuleDefinition> onClick)
        {
            if (module == null) return;

            if (backgroundImage != null)
            {
                backgroundImage.color = module.cardColor;
            }
            if (iconImage != null)
            {
                bool hasIcon = module.iconSprite != null;
                iconImage.gameObject.SetActive(hasIcon);
                if (hasIcon)
                {
                    iconImage.sprite = module.iconSprite;
                }
            }
            if (titleText != null)
            {
                titleText.text = module.title;
            }
            if (subtitleText != null)
            {
                subtitleText.text = module.subtitle;
            }

            if (button != null)
            {
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() => onClick?.Invoke(module));
            }
        }
    }
}
