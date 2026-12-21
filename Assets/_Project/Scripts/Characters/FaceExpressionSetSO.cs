using System;
using UnityEngine;

namespace HablaConmigo.Characters
{
    public enum FaceExpression
    {
        Neutral,
        Feliz,
        Sorpresa,
        Pensando,
        Animo
    }

    [Serializable]
    public struct FaceExpressionEntry
    {
        public FaceExpression expression;
        public Sprite sprite;
        public Sprite mouthSprite;
    }

    [CreateAssetMenu(fileName = "FaceExpressionSet", menuName = "HablaConmigo/Face Expression Set")]
    public class FaceExpressionSetSO : ScriptableObject
    {
        public FaceExpressionEntry[] entries;

        public Sprite GetSprite(FaceExpression expression)
        {
            if (entries == null || entries.Length == 0)
            {
                return null;
            }

            Sprite neutralFallback = null;
            for (int i = 0; i < entries.Length; i++)
            {
                if (entries[i].expression == expression && entries[i].sprite != null)
                {
                    return entries[i].sprite;
                }
                if (entries[i].expression == FaceExpression.Neutral && entries[i].sprite != null)
                {
                    neutralFallback = entries[i].sprite;
                }
            }

            return neutralFallback;
        }

        public Sprite GetMouthSprite(FaceExpression expression)
        {
            if (entries == null || entries.Length == 0)
            {
                return null;
            }

            Sprite neutralFallback = null;
            for (int i = 0; i < entries.Length; i++)
            {
                if (entries[i].expression == expression && entries[i].mouthSprite != null)
                {
                    return entries[i].mouthSprite;
                }
                if (entries[i].expression == FaceExpression.Neutral && entries[i].mouthSprite != null)
                {
                    neutralFallback = entries[i].mouthSprite;
                }
            }

            return neutralFallback;
        }
    }
}
