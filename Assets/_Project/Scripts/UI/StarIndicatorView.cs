using HablaConmigo.Core;
using UnityEngine;
using UnityEngine.UI;

namespace HablaConmigo.UI
{
    public class StarIndicatorView : MonoBehaviour
    {
        [SerializeField] private Image[] starSlots;
        [SerializeField] private Sprite filledStarSprite;
        [SerializeField] private Sprite emptyStarSprite;
        [SerializeField] private Color activeColor = new Color(0.965f, 0.722f, 0.298f, 1f); // #F6B84C
        [SerializeField] private Color inactiveColor = new Color(0.784f, 0.749f, 0.690f, 1f); // #C8BFB0
        [SerializeField] private bool hideEmptyStars;

        public int CurrentStars { get; private set; }

        public void SetLevel(StarLevel level)
        {
            SetStars((int)level);
        }

        public void SetStars(int count)
        {
            if (starSlots == null || starSlots.Length == 0)
            {
                CurrentStars = 0;
                return;
            }

            CurrentStars = Mathf.Clamp(count, 0, starSlots.Length);
            for (int i = 0; i < starSlots.Length; i++)
            {
                Image slot = starSlots[i];
                if (slot == null) continue;

                bool active = i < CurrentStars;
                slot.gameObject.SetActive(!hideEmptyStars || active);

                Sprite targetSprite = active
                    ? filledStarSprite
                    : (emptyStarSprite != null ? emptyStarSprite : filledStarSprite);
                if (targetSprite != null)
                {
                    slot.sprite = targetSprite;
                }

                slot.color = active ? activeColor : inactiveColor;
            }
        }
    }
}
