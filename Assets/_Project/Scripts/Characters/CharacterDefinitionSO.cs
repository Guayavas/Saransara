using UnityEngine;

namespace HablaConmigo.Characters
{
    [CreateAssetMenu(fileName = "CharacterDefinition", menuName = "HablaConmigo/Character Definition")]
    public class CharacterDefinitionSO : ScriptableObject
    {
        public string characterId = "perrito";
        public string displayName = "Perrito";
        public Color accentColor = new Color(0.965f, 0.722f, 0.298f, 1f); // #F6B84C

        [Header("Model (Blockbench .glb/.fbx or placeholder prefab)")]
        public GameObject modelPrefab;
        public Vector3 modelLocalOffset = Vector3.zero;
        public Vector3 modelLocalScale = Vector3.one;

        [Header("Blockbench Pilot Model (Optional)")]
        public bool useRealModel;
        public GameObject realModelPrefab;
        public Vector3 realModelLocalOffset = Vector3.zero;
        public Vector3 realModelLocalRotation = Vector3.zero;
        public Vector3 realModelLocalScale = Vector3.one;
        public Vector3 realFaceLocalOffset = new Vector3(0f, 0.51f, -0.495f);
        public float realFaceScale = 0.86f;
        public FaceExpressionSetSO realExpressionSet;
        public Vector3 realMouthLocalOffset = new Vector3(0f, -0.045f, -0.215f);
        public float realMouthScale = 0.42f;

        public bool HasActiveRealModel => useRealModel && realModelPrefab != null;

        [Header("2D Face Overlay")]
        public Vector3 faceLocalOffset = new Vector3(0f, 1.55f, -0.52f);
        public float faceScale = 0.62f;
        public FaceExpressionSetSO expressionSet;

        [Header("Calm Spanish Lines (no filler sounds)")]
        [TextArea(2, 4)]
        public string[] greetings =
        {
            "Hola, {name}. Me alegra verte hoy. Podemos jugar con calma.",
            "Qué bien que llegaste, {name}. Elige la actividad que te apetezca."
        };

        [TextArea(1, 3)]
        public string activitySoonTemplate = "¡Qué buena elección! {activity} estará disponible pronto.";

        public string FormatGreeting(string childName, int index = 0)
        {
            string safeName = string.IsNullOrWhiteSpace(childName) ? "amigo" : childName.Trim();
            if (greetings == null || greetings.Length == 0)
            {
                return $"Hola, {safeName}. Me alegra verte hoy.";
            }

            int safeIndex = Mathf.Abs(index) % greetings.Length;
            string template = greetings[safeIndex];
            if (string.IsNullOrWhiteSpace(template))
            {
                return $"Hola, {safeName}. Me alegra verte hoy.";
            }

            return template.Replace("{name}", safeName);
        }

        public string FormatActivitySoon(string activityTitle)
        {
            string safeTitle = string.IsNullOrWhiteSpace(activityTitle) ? "Esta actividad" : activityTitle.Trim();
            if (string.IsNullOrWhiteSpace(activitySoonTemplate))
            {
                return $"¡Qué buena elección! {safeTitle} estará disponible pronto.";
            }

            return activitySoonTemplate.Replace("{activity}", safeTitle);
        }
    }
}
