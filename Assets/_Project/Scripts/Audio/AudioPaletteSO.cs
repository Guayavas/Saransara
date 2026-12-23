using HablaConmigo.Core;
using UnityEngine;

namespace HablaConmigo.Audio
{
    [CreateAssetMenu(fileName = "AudioPalette", menuName = "HablaConmigo/Audio Palette")]
    public class AudioPaletteSO : ScriptableObject
    {
        [Header("Background Music (looped, crossfaded per scene)")]
        public AudioClip hubMusic;
        public AudioClip cardsMusic;
        public AudioClip magicBoxMusic;
        public AudioClip buildActionMusic;
        public AudioClip storiesMusic;

        [Header("Soft UI & Celebration SFX")]
        public AudioClip buttonClickClip;
        public AudioClip successClip;
        public AudioClip openClip;
        public AudioClip celebrationFanfareClip;

        [Header("Mix Settings")]
        [Range(0f, 0.6f)] public float baseMusicVolume = 0.22f;
        [Range(0.05f, 1f)] public float duckedMusicMultiplier = 0.28f;
        [Range(0.1f, 3f)] public float crossfadeSeconds = 0.85f;

        public AudioClip GetMusicForScene(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName)) return null;

            return sceneName switch
            {
                SceneNames.ProfileSelect => hubMusic,
                SceneNames.KidHub => hubMusic,
                SceneNames.ActivityCards => cardsMusic,
                SceneNames.ActivityMagicBox => magicBoxMusic,
                SceneNames.ActivityBuildAction => buildActionMusic,
                SceneNames.ActivityStories => storiesMusic,
                _ => null
            };
        }
    }
}
