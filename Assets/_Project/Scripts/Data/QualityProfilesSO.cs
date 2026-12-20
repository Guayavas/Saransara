using System;
using HablaConmigo.Core;
using UnityEngine;

namespace HablaConmigo.Data
{
    [Serializable]
    public struct QualityProfile
    {
        public GraphicQualityTier tier;
        [Range(0.5f, 1f)] public float renderScale;
        public int targetFrameRate;
        public int msaaSamples;
        public bool enableParticles;
        public bool enableSoftShadows;
    }

    [CreateAssetMenu(fileName = "QualityProfiles", menuName = "HablaConmigo/Quality Profiles")]
    public class QualityProfilesSO : ScriptableObject
    {
        public QualityProfile[] profiles =
        {
            new QualityProfile
            {
                tier = GraphicQualityTier.Bajo,
                renderScale = 0.75f,
                targetFrameRate = 30,
                msaaSamples = 0,
                enableParticles = false,
                enableSoftShadows = false
            },
            new QualityProfile
            {
                tier = GraphicQualityTier.Medio,
                renderScale = 0.9f,
                targetFrameRate = 60,
                msaaSamples = 2,
                enableParticles = true,
                enableSoftShadows = false
            },
            new QualityProfile
            {
                tier = GraphicQualityTier.Alto,
                renderScale = 1f,
                targetFrameRate = 60,
                msaaSamples = 4,
                enableParticles = true,
                enableSoftShadows = true
            }
        };

        public QualityProfile GetProfile(GraphicQualityTier tier)
        {
            if (profiles == null || profiles.Length == 0)
            {
                return GetDefaultProfile(tier);
            }

            foreach (var profile in profiles)
            {
                if (profile.tier == tier)
                {
                    return profile;
                }
            }

            return profiles[0];
        }

        public static QualityProfile GetDefaultProfile(GraphicQualityTier tier) => tier switch
        {
            GraphicQualityTier.Bajo => new QualityProfile
            {
                tier = GraphicQualityTier.Bajo,
                renderScale = 0.75f,
                targetFrameRate = 30,
                msaaSamples = 0,
                enableParticles = false,
                enableSoftShadows = false
            },
            GraphicQualityTier.Medio => new QualityProfile
            {
                tier = GraphicQualityTier.Medio,
                renderScale = 0.9f,
                targetFrameRate = 60,
                msaaSamples = 2,
                enableParticles = true,
                enableSoftShadows = false
            },
            _ => new QualityProfile
            {
                tier = GraphicQualityTier.Alto,
                renderScale = 1f,
                targetFrameRate = 60,
                msaaSamples = 4,
                enableParticles = true,
                enableSoftShadows = true
            }
        };

        public static GraphicQualityTier DetectDefaultTier(int systemMemoryMb)
        {
            if (systemMemoryMb <= 3072) return GraphicQualityTier.Bajo;
            if (systemMemoryMb <= 4096) return GraphicQualityTier.Medio;
            return GraphicQualityTier.Alto;
        }
    }
}
