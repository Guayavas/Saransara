using System;
using HablaConmigo.Core;
using HablaConmigo.Data;
using UnityEngine;
using UnityEngine.UI;

namespace HablaConmigo.UI
{
    public class ProfileCardView : MonoBehaviour
    {
        private static readonly Color CardDefaultColor = new Color(0.937f, 0.918f, 0.875f, 1f); // #EFEADF
        private static readonly Color CardSelectedColor = new Color(0.812f, 0.914f, 0.969f, 1f); // #CFE9F7
        private static readonly Color ActiveStarColor = new Color(0.965f, 0.722f, 0.298f, 1f); // #F6B84C
        private static readonly Color InactiveStarColor = new Color(0.867f, 0.839f, 0.780f, 1f); // #DDD6C7
        private static readonly Color PlayButtonColor = new Color(0.290f, 0.565f, 0.886f, 1f); // #4A90E2
        private static readonly Color SelectedButtonColor = new Color(0.361f, 0.769f, 0.537f, 1f); // #5CC489

        [SerializeField] private Image cardBackground;
        [SerializeField] private Text nameText;
        [SerializeField] private Text starSummaryText;
        [SerializeField] private CooldownButton selectButton;
        [SerializeField] private Text selectButtonLabel;
        [SerializeField] private CooldownButton star1Button;
        [SerializeField] private CooldownButton star2Button;
        [SerializeField] private CooldownButton star3Button;

        public void Bind(
            ChildProfileData profile,
            bool isSelected,
            Action<string> onSelect,
            Action<string, StarLevel> onChangeStar)
        {
            string profileId = profile.id;

            if (cardBackground != null) cardBackground.color = isSelected ? CardSelectedColor : CardDefaultColor;
            if (nameText != null) nameText.text = profile.displayName;
            if (starSummaryText != null) starSummaryText.text = FormatStarLabel(profile.starLevel);

            SetButtonColor(selectButton, isSelected ? SelectedButtonColor : PlayButtonColor);
            if (selectButtonLabel != null) selectButtonLabel.text = isSelected ? "Elegido" : "Jugar";

            SetButtonColor(star1Button, profile.starLevel == StarLevel.OneStar ? ActiveStarColor : InactiveStarColor);
            SetButtonColor(star2Button, profile.starLevel == StarLevel.TwoStars ? ActiveStarColor : InactiveStarColor);
            SetButtonColor(star3Button, profile.starLevel == StarLevel.ThreeStars ? ActiveStarColor : InactiveStarColor);

            Rebind(selectButton, () => onSelect?.Invoke(profileId));
            Rebind(star1Button, () => onChangeStar?.Invoke(profileId, StarLevel.OneStar));
            Rebind(star2Button, () => onChangeStar?.Invoke(profileId, StarLevel.TwoStars));
            Rebind(star3Button, () => onChangeStar?.Invoke(profileId, StarLevel.ThreeStars));
        }

        public static string FormatStarLabel(StarLevel level) => level switch
        {
            StarLevel.OneStar => "★ Exploro",
            StarLevel.TwoStars => "★★ Construyo",
            StarLevel.ThreeStars => "★★★ Aventurero",
            _ => "★ Exploro"
        };

        private static void SetButtonColor(Button button, Color color)
        {
            if (button != null && button.targetGraphic != null)
            {
                button.targetGraphic.color = color;
            }
        }

        private static void Rebind(Button button, Action handler)
        {
            if (button == null) return;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => handler());
        }
    }
}
