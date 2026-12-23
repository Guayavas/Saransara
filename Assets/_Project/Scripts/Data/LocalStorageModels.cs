using System;
using System.Collections.Generic;
using HablaConmigo.Core;

namespace HablaConmigo.Data
{
    [Serializable]
    public class ChildProfileData
    {
        public string id;
        public string displayName;
        public StarLevel starLevel = StarLevel.OneStar;
        public SensoryMode sensoryMode = SensoryMode.Dinamico;
        public string selectedCharacterId = "perrito";
        public int sessionLimitMinutes = 0; // 0 = Desactivado (allowed: 0, 10, 15, 20, 30)
        public string createdAtUtc;
    }

    [Serializable]
    public class ProfilesStoreData
    {
        public int schemaVersion = 1;
        public string lastSelectedProfileId = string.Empty;
        public List<ChildProfileData> profiles = new List<ChildProfileData>();
    }

    [Serializable]
    public class ParentalConfigData
    {
        public const string DefaultQuestion1 = "¿Cuál es el nombre de tu primera mascota o juguete favorito?";
        public const string DefaultQuestion2 = "¿En qué ciudad naciste?";

        public int schemaVersion = 1;
        public bool hasSeenCaregiverGuide;
        public bool hasCompletedHomeTour;
        public bool hasCompletedCaregiverTour;
        public bool hasPinConfigured;
        public string salt = string.Empty;
        public string pinHash = string.Empty;
        public string question1 = DefaultQuestion1;
        public string answer1Hash = string.Empty;
        public string question2 = DefaultQuestion2;
        public string answer2Hash = string.Empty;
        public bool hasQualityOverride;
        public GraphicQualityTier qualityTier = GraphicQualityTier.Medio;
    }

    [Serializable]
    public class ActivityAttemptEntry
    {
        public string profileId;
        public ActivityModuleId activity;
        public WordCategory category;
        public string cardId;
        public StarLevel starLevel;
        public bool isCorrect;
        public string timestampUtc;
    }

    [Serializable]
    public class ActivityProgressStoreData
    {
        public int schemaVersion = 1;
        public List<ActivityAttemptEntry> attempts = new List<ActivityAttemptEntry>();
    }

    [Serializable]
    public class CustomCardRecord
    {
        public string id;
        public string profileId;
        public string displayWord;
        public WordCategory category = WordCategory.Familia;
        public string imageFileName = string.Empty;
        public string voiceAudioFileName = string.Empty;
        public string clueAudioFileName = string.Empty;
        public string replacesBaseCardId = string.Empty;
        public string createdAtUtc;
        public string updatedAtUtc;
    }

    [Serializable]
    public class CustomCardsStoreData
    {
        public int schemaVersion = 1;
        public List<CustomCardRecord> cards = new List<CustomCardRecord>();
    }

    [Serializable]
    public class CaregiverNoteEntry
    {
        public string id;
        public string profileId;
        public string text;
        public string createdAtUtc;
    }

    [Serializable]
    public class CaregiverNotesStoreData
    {
        public int schemaVersion = 1;
        public List<CaregiverNoteEntry> notes = new List<CaregiverNoteEntry>();
    }
}
