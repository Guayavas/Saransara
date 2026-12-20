using System;
using HablaConmigo.Core;
using UnityEngine;

namespace HablaConmigo.Data
{
    [Serializable]
    public struct SensoryPreset
    {
        public SensoryMode mode;
        public bool enableParticles;
        public bool enableBackgroundMusic;
        [Range(0f, 1f)] public float musicVolume;
        [Range(0.25f, 1.5f)] public float animationSpeed;
        public bool useSoftPalette;
    }

    [CreateAssetMenu(fileName = "SensoryPresets", menuName = "HablaConmigo/Sensory Presets")]
    public class SensoryPresetsSO : ScriptableObject
    {
        public SensoryPreset[] presets =
        {
            new SensoryPreset
            {
                mode = SensoryMode.Dinamico,
                enableParticles = true,
                enableBackgroundMusic = true,
                musicVolume = 0.15f,
                animationSpeed = 1f,
                useSoftPalette = false
            },
            new SensoryPreset
            {
                mode = SensoryMode.Equilibrado,
                enableParticles = true,
                enableBackgroundMusic = false,
                musicVolume = 0f,
                animationSpeed = 0.75f,
                useSoftPalette = false
            },
            new SensoryPreset
            {
                mode = SensoryMode.CalmaTotal,
                enableParticles = false,
                enableBackgroundMusic = false,
                musicVolume = 0f,
                animationSpeed = 0.5f,
                useSoftPalette = true
            }
        };

        public SensoryPreset GetPreset(SensoryMode mode)
        {
            if (presets == null || presets.Length == 0)
            {
                return default;
            }

            foreach (var preset in presets)
            {
                if (preset.mode == mode)
                {
                    return preset;
                }
            }

            return presets[0];
        }
    }
}
