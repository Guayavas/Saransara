using UnityEngine;

namespace HablaConmigo.Characters
{
    public class FaceExpressionController : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer faceRenderer;
        [SerializeField] private SpriteRenderer mouthRenderer;
        [SerializeField] private FaceExpressionSetSO expressionSet;

        public FaceExpression CurrentExpression { get; private set; } = FaceExpression.Neutral;
        public SpriteRenderer MouthRenderer => mouthRenderer;

        public void SetMouthRenderer(SpriteRenderer renderer)
        {
            mouthRenderer = renderer;
            SetExpression(CurrentExpression);
        }

        public void SetExpressionSet(FaceExpressionSetSO set)
        {
            expressionSet = set;
            SetExpression(CurrentExpression);
        }

        public bool SetExpression(FaceExpression expression)
        {
            CurrentExpression = expression;
            if (faceRenderer == null || expressionSet == null)
            {
                if (mouthRenderer != null)
                {
                    mouthRenderer.sprite = null;
                    mouthRenderer.enabled = false;
                }
                return false;
            }

            Sprite sprite = expressionSet.GetSprite(expression);
            faceRenderer.sprite = sprite;

            if (mouthRenderer != null)
            {
                Sprite mouth = expressionSet.GetMouthSprite(expression);
                mouthRenderer.sprite = mouth;
                mouthRenderer.enabled = mouth != null;
            }

            return sprite != null;
        }
    }
}
