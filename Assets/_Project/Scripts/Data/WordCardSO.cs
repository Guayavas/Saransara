using HablaConmigo.Core;
using UnityEngine;

namespace HablaConmigo.Data
{
    [CreateAssetMenu(fileName = "WordCard", menuName = "HablaConmigo/Word Card")]
    public class WordCardSO : ScriptableObject
    {
        public string id;
        public string displayWord;
        public WordCategory category;
        public StarLevel minStarLevel = StarLevel.OneStar;
        public Sprite image;
        public AudioClip voiceClip;
        public string ttsText;

        public string GetSpokenText() => string.IsNullOrWhiteSpace(ttsText) ? displayWord : ttsText;
    }
}
