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

        [Header("Grammar & Semantic Compatibility")]
        [Tooltip("Conector opcional solo cuando hay objeto activo (ej. 'con').")]
        public string objectConnector;
        [Tooltip("IDs de objetos lógicamente compatibles con esta acción.")]
        public string[] sensibleObjectIds;
        [Tooltip("IDs de lugares/emociones positivos y coherentes con esta acción (nivel ★★★).")]
        public string[] compatibleExtraIds;
        public bool isFeminineSubject;
        [Tooltip("Forma femenina opcional para concordancia (ej. 'muy tranquila').")]
        public string feminineSpokenPhrase;

        public string GetSpokenPhrase(bool feminineSubject = false)
        {
            if (feminineSubject && !string.IsNullOrWhiteSpace(feminineSpokenPhrase))
            {
                return feminineSpokenPhrase.Trim();
            }
            return string.IsNullOrWhiteSpace(spokenPhrase) ? displayWord : spokenPhrase.Trim();
        }

        public string GetCleanVerbPhrase()
        {
            string phrase = GetSpokenPhrase();
            if (string.IsNullOrWhiteSpace(objectConnector)
                && phrase.EndsWith(" con", StringComparison.OrdinalIgnoreCase))
            {
                return phrase.Substring(0, phrase.Length - 4).TrimEnd();
            }
            return phrase;
        }

        public string GetEffectiveObjectConnector()
        {
            if (!string.IsNullOrWhiteSpace(objectConnector))
            {
                return objectConnector.Trim();
            }

            string phrase = GetSpokenPhrase();
            return phrase.EndsWith(" con", StringComparison.OrdinalIgnoreCase) ? "con" : string.Empty;
        }

        public bool IsCompatibleObject(string objectId)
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

        public bool IsSensibleObject(string objectId) => IsCompatibleObject(objectId);

        public bool IsCompatibleExtra(string extraId)
        {
            if (string.IsNullOrEmpty(extraId)) return false;

            if (compatibleExtraIds != null && compatibleExtraIds.Length > 0)
            {
                for (int i = 0; i < compatibleExtraIds.Length; i++)
                {
                    if (compatibleExtraIds[i] == extraId)
                    {
                        return true;
                    }
                }
                return false;
            }

            // Legacy fallback before re-generating BuildActionCatalog.asset.
            return !IsNegativeExtraId(extraId);
        }

        public static bool IsNegativeExtraId(string extraId) =>
            extraId == "ext_triste" || extraId == "ext_enojado" || extraId == "ext_asustado";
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
