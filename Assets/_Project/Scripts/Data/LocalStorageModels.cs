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
        public bool hasPinConfigured;
        public string salt = string.Empty;
        public string pinHash = string.Empty;
        public string question1 = DefaultQuestion1;
        public string answer1Hash = string.Empty;
        public string question2 = DefaultQuestion2;
        public string answer2Hash = string.Empty;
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
}
