using System;
using System.Collections.Generic;
using HablaConmigo.Core;
using HablaConmigo.Data;
using UnityEngine;

namespace HablaConmigo.Activities
{
    public class ActivitySessionLogger
    {
        private const int MaxStoredAttempts = 2000;

        private readonly LocalStorageService _storage;

        public ActivitySessionLogger(LocalStorageService storage = null)
        {
            _storage = storage ?? ActivityProfileHelper.ResolveStorage();
        }

        public bool RecordAttempt(
            string profileId,
            ActivityModuleId activity,
            WordCategory category,
            string cardId,
            StarLevel starLevel,
            bool isCorrect)
        {
            if (string.IsNullOrWhiteSpace(profileId))
            {
                Debug.Log($"[ActivitySessionLogger] Modo invitado (sin guardar): {activity}/{category}/{cardId} correcto={isCorrect}");
                return false;
            }

            if (_storage == null) return false;

            ActivityProgressStoreData store = _storage.LoadActivityProgress();
            if (store.attempts == null)
            {
                store.attempts = new List<ActivityAttemptEntry>();
            }

            store.attempts.Add(new ActivityAttemptEntry
            {
                profileId = profileId,
                activity = activity,
                category = category,
                cardId = cardId ?? string.Empty,
                starLevel = starLevel,
                isCorrect = isCorrect,
                timestampUtc = DateTime.UtcNow.ToString("o")
            });

            if (store.attempts.Count > MaxStoredAttempts)
            {
                int removeCount = store.attempts.Count - MaxStoredAttempts;
                store.attempts.RemoveRange(0, removeCount);
            }

            _storage.SaveActivityProgress(store);
            return true;
        }

        public void GetCategorySummary(string profileId, WordCategory category, out int correctCount, out int incorrectCount)
        {
            correctCount = 0;
            incorrectCount = 0;

            if (string.IsNullOrWhiteSpace(profileId) || _storage == null) return;

            ActivityProgressStoreData store = _storage.LoadActivityProgress();
            if (store.attempts == null) return;

            for (int i = 0; i < store.attempts.Count; i++)
            {
                ActivityAttemptEntry entry = store.attempts[i];
                if (entry == null) continue;
                if (entry.profileId != profileId || entry.category != category) continue;

                if (entry.isCorrect) correctCount++;
                else incorrectCount++;
            }
        }
    }
}
