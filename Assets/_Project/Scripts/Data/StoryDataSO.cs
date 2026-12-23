using System;
using System.Collections.Generic;
using HablaConmigo.Characters;
using HablaConmigo.Core;
using UnityEngine;

namespace HablaConmigo.Data
{
    public enum StoryBackdropTheme
    {
        KitchenDining,
        NeighborhoodStore
    }

    public enum StoryHotspotTarget
    {
        Prop,
        PrimaryCharacter,
        SecondaryCharacter
    }

    [Serializable]
    public class StoryChoiceOption
    {
        public string id;
        public string displayWord;
        public Sprite icon;
        public bool isCorrect;
        public string gentleFeedback;
    }

    [Serializable]
    public class StoryStepData
    {
        public string stepId;
        public string stepTitle;
        public WordCategory logCategory = WordCategory.Emociones;

        [TextArea(2, 4)]
        public string narrationText;
        [Tooltip("Audio .ogg opcional; si está vacío usa NativeTTSBridge automáticamente.")]
        public AudioClip narrationAudio;

        [Header("Characters")]
        public string primaryCharacterId = "nina";
        public CharacterAction primaryAction = CharacterAction.Talk;
        public FaceExpression primaryExpression = FaceExpression.Feliz;

        public string secondaryCharacterId = "perrito";
        public CharacterAction secondaryAction = CharacterAction.Idle;
        public FaceExpression secondaryExpression = FaceExpression.Neutral;

        [Header("Replaceable Prop Container (2.5D fallback or .glb prefab)")]
        public string propId;
        public string propLabel;
        public Sprite propSprite;
        [Tooltip("Asigna aquí un prefab de Prefabs/Props/ (ej. .glb) para reemplazar el sprite sin tocar scripts.")]
        public GameObject optionalPropPrefab;

        [Header("★ Reto (Toque directo)")]
        public StoryHotspotTarget oneStarTarget = StoryHotspotTarget.Prop;
        public string oneStarPrompt = "Toca el objeto clave";
        public Sprite oneStarIcon;

        [Header("★★ Reto (3 opciones: emoción o solución)")]
        public string twoStarPrompt = "¿Cómo se siente?";
        public List<StoryChoiceOption> twoStarOptions = new List<StoryChoiceOption>();

        [Header("★★★ Reto (Secuencia de 2 pasos o frase corta)")]
        public string threeStarPrompt = "Ordena los 2 pasos";
        public string firstSlotLabel = "1º";
        public string secondSlotLabel = "2º";
        public string expectedFirstId;
        public string expectedSecondId;
        public List<StoryChoiceOption> threeStarOptions = new List<StoryChoiceOption>();

        public string GetExpectedSequenceSummary()
        {
            return $"{expectedFirstId}->{expectedSecondId}";
        }

        public string GetPositiveFeedback(string fallback = "¡Muy bien!")
        {
            if (twoStarOptions != null)
            {
                for (int i = 0; i < twoStarOptions.Count; i++)
                {
                    StoryChoiceOption opt = twoStarOptions[i];
                    if (opt != null && opt.isCorrect && !string.IsNullOrWhiteSpace(opt.gentleFeedback))
                    {
                        return opt.gentleFeedback.Trim();
                    }
                }
            }
            return fallback;
        }
    }

    [CreateAssetMenu(fileName = "StoryData", menuName = "HablaConmigo/Story Data")]
    public class StoryDataSO : ScriptableObject
    {
        public string storyId;
        public string title;
        public string subtitle;
        public Sprite coverSprite;
        public Color themeColor = new Color(0.949f, 0.549f, 0.490f, 1f); // #F28C7D

        [Header("2.5D Layered Stage Palette")]
        public StoryBackdropTheme backdropTheme = StoryBackdropTheme.KitchenDining;
        public Color skyTint = new Color(0.969f, 0.925f, 0.855f, 1f);
        public Color midTint = new Color(0.910f, 0.851f, 0.761f, 1f);
        public Color groundTint = new Color(0.835f, 0.761f, 0.655f, 1f);

        public List<StoryStepData> steps = new List<StoryStepData>();
    }
}
