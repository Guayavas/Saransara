using System.Collections.Generic;
using HablaConmigo.Core;
using UnityEngine;

namespace HablaConmigo.Data
{
    [CreateAssetMenu(fileName = "WordCardCatalog", menuName = "HablaConmigo/Word Card Catalog")]
    public class WordCardCatalogSO : ScriptableObject
    {
        public List<WordCardSO> cards = new List<WordCardSO>();

        public List<WordCardSO> GetByCategory(WordCategory category)
        {
            var result = new List<WordCardSO>();
            if (cards == null) return result;

            for (int i = 0; i < cards.Count; i++)
            {
                WordCardSO card = cards[i];
                if (card != null && card.category == category)
                {
                    result.Add(card);
                }
            }

            return result;
        }

        public List<WordCardSO> GetAllValid()
        {
            var result = new List<WordCardSO>();
            if (cards == null) return result;

            for (int i = 0; i < cards.Count; i++)
            {
                if (cards[i] != null)
                {
                    result.Add(cards[i]);
                }
            }

            return result;
        }
    }
}
