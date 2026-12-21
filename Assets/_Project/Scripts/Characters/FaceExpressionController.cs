using UnityEngine;

namespace HablaConmigo.Characters
{
    public class FaceExpressionController : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer faceRenderer;
        [SerializeField] private FaceExpressionSetSO expressionSet;

        public FaceExpression CurrentExpression { get; private set; } = FaceExpression.Neutral;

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
                return false;
            }

            Sprite sprite = expressionSet.GetSprite(expression);
            faceRenderer.sprite = sprite;
            return sprite != null;
        }
    }
}
