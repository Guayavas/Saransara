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
        public AudioClip clueAudioClip;
        public string ttsText;
        [TextArea(1, 3)] public string audioHint;
        public bool includeInMagicBoxQuiz;
        public bool isCustom;

        public string GetSpokenText() => string.IsNullOrWhiteSpace(ttsText) ? displayWord : ttsText;

        public AudioClip GetMagicBoxClueClip()
        {
            return clueAudioClip;
        }

        public bool IsEligibleForMagicBoxQuiz()
        {
            // Family and custom cards strictly require a real recorded clue/greeting audio clip (no TTS-only guessing).
            if (isCustom || category == WordCategory.Familia)
            {
                bool hasVisual = !isCustom || image != null;
                return hasVisual && clueAudioClip != null;
            }

            // Base non-family cards follow explicit CSV curation (magic_box_quiz); audioHint serves as temporary fallback until <id>_clue is added.
            return includeInMagicBoxQuiz;
        }

        public string GetAudioHint()
        {
            if (!string.IsNullOrWhiteSpace(audioHint))
            {
                return audioHint.Trim();
            }

            return category switch
            {
                WordCategory.Familia => "Es una persona cercana que queremos y compartimos con ella.",
                WordCategory.Objetos => "Es algo que podemos ver, tocar o usar en casa.",
                WordCategory.Animales => "Es un ser vivo simpático que encontramos en la naturaleza o en casa.",
                WordCategory.Comida => "Es algo rico que comemos o bebemos para tener energía.",
                WordCategory.Acciones => "Es algo divertido que hacemos con nuestro cuerpo.",
                WordCategory.Emociones => "Es una forma en la que nos podemos sentir en el corazón.",
                _ => "Escucha con calma y descubre qué sorpresa se esconde."
            };
        }

        public string GetDetailedHint()
        {
            string baseHint = GetAudioHint();
            string cat = category switch
            {
                WordCategory.Familia => "Familia",
                WordCategory.Objetos => "Objetos",
                WordCategory.Animales => "Animales",
                WordCategory.Comida => "Comida",
                WordCategory.Acciones => "Acciones",
                WordCategory.Emociones => "Emociones",
                _ => "Sorpresas"
            };
            return $"Pista de {cat}: {baseHint} ¿Cuál crees que está escondida?";
        }
    }
}
