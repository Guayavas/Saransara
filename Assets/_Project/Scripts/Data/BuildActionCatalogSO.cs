using System;
using System.Collections.Generic;
using HablaConmigo.Characters;
using UnityEngine;

namespace HablaConmigo.Data
{
    public enum BuildActionSlotRole
    {
        Who = 0,
        Action = 1,
        Object = 2,
        PlaceOrEmotion = 3
    }

    [Serializable]
    public class BuildActionTileEntry
    {
        public string id;
        public string displayWord;
        public string spokenPhrase;
        public BuildActionSlotRole role;
        public Sprite icon;
        public Color accentColor = new Color(0.290f, 0.565f, 0.886f, 1f);

        [Header("Who / Character Mapping")]
        public string characterId;

        [Header("Action / Emotion Mapping")]
        public CharacterAction characterAction = CharacterAction.Talk;
        public FaceExpression expression = FaceExpression.Feliz;
        public bool isEmotionModifier;

        [Header("Expected Object IDs (for funny vs normal reactions)")]
        public string[] sensibleObjectIds;

        public string GetSpokenPhrase() => string.IsNullOrWhiteSpace(spokenPhrase) ? displayWord : spokenPhrase;

        public bool IsSensibleObject(string objectId)
        {
            if (string.IsNullOrEmpty(objectId) || sensibleObjectIds == null || sensibleObjectIds.Length == 0)
            {
                return true;
            }

            for (int i = 0; i < sensibleObjectIds.Length; i++)
            {
                if (sensibleObjectIds[i] == objectId)
                {
                    return true;
                }
            }
            return false;
        }
    }

    [CreateAssetMenu(fileName = "BuildActionCatalog", menuName = "HablaConmigo/Build Action Catalog")]
    public class BuildActionCatalogSO : ScriptableObject
    {
        public List<BuildActionTileEntry> entries = new List<BuildActionTileEntry>();

        public List<BuildActionTileEntry> GetByRole(BuildActionSlotRole role)
        {
            var result = new List<BuildActionTileEntry>();
            if (entries == null) return result;

            for (int i = 0; i < entries.Count; i++)
            {
                BuildActionTileEntry e = entries[i];
                if (e != null && !string.IsNullOrEmpty(e.id) && e.role == role)
                {
                    result.Add(e);
                }
            }
            return result;
        }

        public BuildActionTileEntry FindById(string id)
        {
            if (string.IsNullOrEmpty(id) || entries == null) return null;
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i] != null && entries[i].id == id)
                {
                    return entries[i];
                }
            }
            return null;
        }
    }
}
