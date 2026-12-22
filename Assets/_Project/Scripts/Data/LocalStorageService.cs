using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace HablaConmigo.Data
{
    public class LocalStorageService
    {
        private const string FolderName = "habla_conmigo_data";
        private const string ProfilesFileName = "profiles.json";
        private const string ParentalConfigFileName = "parental_config.json";
        private const string ActivityProgressFileName = "activity_progress.json";

        private static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(false);

        public string DataDirectory { get; }

        private string ProfilesPath => Path.Combine(DataDirectory, ProfilesFileName);
        private string ParentalConfigPath => Path.Combine(DataDirectory, ParentalConfigFileName);
        private string ActivityProgressPath => Path.Combine(DataDirectory, ActivityProgressFileName);

        public LocalStorageService(string baseDirectory = null)
        {
            DataDirectory = string.IsNullOrWhiteSpace(baseDirectory)
                ? Path.Combine(Application.persistentDataPath, FolderName)
                : baseDirectory;
        }

        public ProfilesStoreData LoadProfiles()
        {
            var data = LoadJson<ProfilesStoreData>(ProfilesPath);
            if (data.profiles == null)
            {
                data.profiles = new List<ChildProfileData>();
            }
            if (data.lastSelectedProfileId == null)
            {
                data.lastSelectedProfileId = string.Empty;
            }
            return data;
        }

        public void SaveProfiles(ProfilesStoreData data)
        {
            SaveJson(ProfilesPath, data ?? new ProfilesStoreData());
        }

        public ParentalConfigData LoadParentalConfig()
        {
            var data = LoadJson<ParentalConfigData>(ParentalConfigPath);
            if (string.IsNullOrWhiteSpace(data.question1))
            {
                data.question1 = ParentalConfigData.DefaultQuestion1;
            }
            if (string.IsNullOrWhiteSpace(data.question2))
            {
                data.question2 = ParentalConfigData.DefaultQuestion2;
            }
            return data;
        }

        public void SaveParentalConfig(ParentalConfigData data)
        {
            SaveJson(ParentalConfigPath, data ?? new ParentalConfigData());
        }

        public ActivityProgressStoreData LoadActivityProgress()
        {
            var data = LoadJson<ActivityProgressStoreData>(ActivityProgressPath);
            if (data.attempts == null)
            {
                data.attempts = new List<ActivityAttemptEntry>();
            }
            return data;
        }

        public void SaveActivityProgress(ActivityProgressStoreData data)
        {
            SaveJson(ActivityProgressPath, data ?? new ActivityProgressStoreData());
        }

        public CustomCardsStoreData LoadCustomCards(string profileId)
        {
            if (string.IsNullOrWhiteSpace(profileId)) return new CustomCardsStoreData();
            var data = LoadJson<CustomCardsStoreData>(GetCustomCardsPath(profileId));
            if (data.cards == null)
            {
                data.cards = new List<CustomCardRecord>();
            }
            return data;
        }

        public void SaveCustomCards(string profileId, CustomCardsStoreData data)
        {
            if (string.IsNullOrWhiteSpace(profileId)) return;
            SaveJson(GetCustomCardsPath(profileId), data ?? new CustomCardsStoreData());
        }

        public CaregiverNotesStoreData LoadCaregiverNotes(string profileId)
        {
            if (string.IsNullOrWhiteSpace(profileId)) return new CaregiverNotesStoreData();
            var data = LoadJson<CaregiverNotesStoreData>(GetCaregiverNotesPath(profileId));
            if (data.notes == null)
            {
                data.notes = new List<CaregiverNoteEntry>();
            }
            return data;
        }

        public void SaveCaregiverNotes(string profileId, CaregiverNotesStoreData data)
        {
            if (string.IsNullOrWhiteSpace(profileId)) return;
            SaveJson(GetCaregiverNotesPath(profileId), data ?? new CaregiverNotesStoreData());
        }

        public void DeleteProfileAssociatedData(string profileId)
        {
            if (string.IsNullOrWhiteSpace(profileId)) return;

            TryDeleteFile(GetCustomCardsPath(profileId));
            TryDeleteFile(GetCaregiverNotesPath(profileId));

            ActivityProgressStoreData progress = LoadActivityProgress();
            if (progress.attempts != null && progress.attempts.Count > 0)
            {
                int removed = progress.attempts.RemoveAll(a => a != null && a.profileId == profileId);
                if (removed > 0)
                {
                    SaveActivityProgress(progress);
                }
            }
        }

        public static string SanitizeFileToken(string rawId)
        {
            if (string.IsNullOrWhiteSpace(rawId)) return "default";
            var sb = new StringBuilder(rawId.Length);
            for (int i = 0; i < rawId.Length; i++)
            {
                char c = rawId[i];
                if ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || c == '-')
                {
                    sb.Append(c);
                }
            }
            return sb.Length > 0 ? sb.ToString() : "default";
        }

        private string GetCustomCardsPath(string profileId) =>
            Path.Combine(DataDirectory, $"custom_cards_{SanitizeFileToken(profileId)}.json");

        private string GetCaregiverNotesPath(string profileId) =>
            Path.Combine(DataDirectory, $"caregiver_notes_{SanitizeFileToken(profileId)}.json");

        private static void TryDeleteFile(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[LocalStorageService] No se pudo borrar '{path}': {ex.Message}");
            }
        }

        private static T LoadJson<T>(string path) where T : class, new()
        {
            if (!File.Exists(path))
            {
                return new T();
            }

            try
            {
                string json = File.ReadAllText(path, Utf8NoBom);
                if (string.IsNullOrWhiteSpace(json))
                {
                    return new T();
                }

                T parsed = JsonUtility.FromJson<T>(json);
                if (parsed == null)
                {
                    BackupCorruptFile(path);
                    return new T();
                }

                return parsed;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[LocalStorageService] No se pudo leer '{path}': {ex.Message}");
                BackupCorruptFile(path);
                return new T();
            }
        }

        private void SaveJson<T>(string path, T data) where T : class
        {
            Directory.CreateDirectory(DataDirectory);
            string tmpPath = path + ".tmp";
            string json = JsonUtility.ToJson(data, true);

            File.WriteAllText(tmpPath, json, Utf8NoBom);
            File.Copy(tmpPath, path, true);
            File.Delete(tmpPath);
        }

        private static void BackupCorruptFile(string path)
        {
            try
            {
                File.Copy(path, path + ".bak", true);
            }
            catch (Exception)
            {
                // Best-effort backup; never crash startup over backup failure.
            }
        }
    }
}
