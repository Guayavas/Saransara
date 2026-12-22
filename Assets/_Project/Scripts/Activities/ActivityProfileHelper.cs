using HablaConmigo.Characters;
using HablaConmigo.Core;
using HablaConmigo.Data;
using UnityEngine;

namespace HablaConmigo.Activities
{
    public static class ActivityProfileHelper
    {
        public static readonly WordCategory[] AllCategories =
        {
            WordCategory.Familia,
            WordCategory.Objetos,
            WordCategory.Animales,
            WordCategory.Comida,
            WordCategory.Acciones,
            WordCategory.Emociones
        };

        public static LocalStorageService ResolveStorage()
        {
            return AppBootstrap.Instance != null && AppBootstrap.Instance.Storage != null
                ? AppBootstrap.Instance.Storage
                : new LocalStorageService();
        }

        public static ChildProfileData ResolveActiveProfile(LocalStorageService storage)
        {
            ChildProfileData bootstrapProfile = AppBootstrap.Instance != null ? AppBootstrap.Instance.ActiveProfile : null;
            if (bootstrapProfile != null)
            {
                return bootstrapProfile;
            }

            if (storage != null)
            {
                ProfilesStoreData store = storage.LoadProfiles();
                if (store.profiles != null && store.profiles.Count > 0)
                {
                    if (!string.IsNullOrEmpty(store.lastSelectedProfileId))
                    {
                        for (int i = 0; i < store.profiles.Count; i++)
                        {
                            if (store.profiles[i].id == store.lastSelectedProfileId)
                            {
                                return store.profiles[i];
                            }
                        }
                    }
                    return store.profiles[0];
                }
            }

            return new ChildProfileData
            {
                id = string.Empty,
                displayName = "Invitado",
                starLevel = StarLevel.OneStar,
                sensoryMode = SensoryMode.Dinamico,
                selectedCharacterId = "perrito"
            };
        }

        public static SensoryPreset ResolveSensoryPreset(SensoryMode mode, SensoryPresetsSO fallback)
        {
            SensoryPresetsSO presets = AppBootstrap.Instance != null && AppBootstrap.Instance.SensoryPresets != null
                ? AppBootstrap.Instance.SensoryPresets
                : fallback;

            if (presets != null)
            {
                return presets.GetPreset(mode);
            }

            return new SensoryPreset
            {
                mode = mode,
                enableParticles = mode != SensoryMode.CalmaTotal,
                enableBackgroundMusic = mode == SensoryMode.Dinamico,
                musicVolume = mode == SensoryMode.Dinamico ? 0.15f : 0f,
                animationSpeed = mode == SensoryMode.CalmaTotal ? 0.5f : (mode == SensoryMode.Equilibrado ? 0.75f : 1f),
                useSoftPalette = mode == SensoryMode.CalmaTotal
            };
        }

        public static CharacterDefinitionSO ResolveCharacter(CharacterDefinitionSO[] available, string characterId)
        {
            if (available == null || available.Length == 0) return null;

            for (int i = 0; i < available.Length; i++)
            {
                if (available[i] != null && available[i].characterId == characterId)
                {
                    return available[i];
                }
            }

            return available[0];
        }

        public static string FormatCategoryLabel(WordCategory category) => category switch
        {
            WordCategory.Familia => "Familia",
            WordCategory.Objetos => "Objetos",
            WordCategory.Animales => "Animales",
            WordCategory.Comida => "Comida",
            WordCategory.Acciones => "Acciones",
            WordCategory.Emociones => "Emociones",
            _ => category.ToString()
        };

        // Soft warm palette aligned with GuiaInicial.md (no pure white, no neon).
        public static Color GetCategoryColor(WordCategory category) => category switch
        {
            WordCategory.Familia => new Color(0.949f, 0.549f, 0.490f, 1f),   // #F28C7D Coral suave
            WordCategory.Objetos => new Color(0.290f, 0.565f, 0.886f, 1f),   // #4A90E2 Azul calma
            WordCategory.Animales => new Color(0.361f, 0.769f, 0.537f, 1f),  // #5CC489 Verde acierto
            WordCategory.Comida => new Color(0.965f, 0.722f, 0.298f, 1f),    // #F6B84C Ámbar
            WordCategory.Acciones => new Color(0.494f, 0.608f, 0.769f, 1f),  // #7E9BC4 Azul sereno
            WordCategory.Emociones => new Color(0.757f, 0.588f, 0.780f, 1f), // #C196C7 Lavanda suave
            _ => new Color(0.290f, 0.565f, 0.886f, 1f)
        };
    }
}
