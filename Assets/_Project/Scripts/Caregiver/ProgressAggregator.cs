using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using HablaConmigo.Core;
using HablaConmigo.Data;
using HablaConmigo.UI;

namespace HablaConmigo.Caregiver
{
    public struct ActivityProgressStat
    {
        public ActivityModuleId activity;
        public string label;
        public int totalAttempts;
        public int correctAttempts;
        public float accuracy;
        public string statusLabel;
        public int statusTier; // 2 = green (Consolidado), 1 = amber (En práctica), 0 = blue (Iniciando)
    }

    public class ProfileProgressSummary
    {
        public int totalSessions;
        public int approximateMinutes;
        public int totalAttempts;
        public int totalCorrect;
        public bool hasLastSession;
        public DateTime lastSessionLocal;
        public string lastSessionDisplay = "Sin sesiones registradas";
        public ActivityProgressStat[] activities = Array.Empty<ActivityProgressStat>();
    }

    public static class ProgressAggregator
    {
        public const double SessionGapMinutes = 15.0;

        private static readonly (ActivityModuleId id, string label)[] TrackedActivities =
        {
            (ActivityModuleId.TarjetasVivas, "Tarjetas Vivas"),
            (ActivityModuleId.CajaMagica, "Caja Mágica"),
            (ActivityModuleId.ArmaLaAccion, "Arma la Acción"),
            (ActivityModuleId.Cuentos, "Cuentos")
        };

        public static ProfileProgressSummary Aggregate(ActivityProgressStoreData store, string profileId)
        {
            var summary = new ProfileProgressSummary
            {
                activities = new ActivityProgressStat[TrackedActivities.Length]
            };

            var totals = new int[TrackedActivities.Length];
            var corrects = new int[TrackedActivities.Length];
            var timestamps = new List<DateTime>();

            if (store?.attempts != null && !string.IsNullOrWhiteSpace(profileId))
            {
                for (int i = 0; i < store.attempts.Count; i++)
                {
                    ActivityAttemptEntry entry = store.attempts[i];
                    if (entry == null || entry.profileId != profileId) continue;

                    summary.totalAttempts++;
                    if (entry.isCorrect) summary.totalCorrect++;

                    for (int a = 0; a < TrackedActivities.Length; a++)
                    {
                        if (TrackedActivities[a].id == entry.activity)
                        {
                            totals[a]++;
                            if (entry.isCorrect) corrects[a]++;
                            break;
                        }
                    }

                    if (TryParseUtcTimestamp(entry.timestampUtc, out DateTime parsedUtc))
                    {
                        timestamps.Add(parsedUtc);
                    }
                }
            }

            if (timestamps.Count > 0)
            {
                timestamps.Sort();
                int sessions = 1;
                double totalMinutes = 0.0;
                DateTime sessionStart = timestamps[0];
                DateTime sessionEnd = timestamps[0];

                for (int i = 1; i < timestamps.Count; i++)
                {
                    double gap = (timestamps[i] - sessionEnd).TotalMinutes;
                    if (gap > SessionGapMinutes)
                    {
                        totalMinutes += Math.Max(1.0, (sessionEnd - sessionStart).TotalMinutes + 1.0);
                        sessions++;
                        sessionStart = timestamps[i];
                        sessionEnd = timestamps[i];
                    }
                    else
                    {
                        sessionEnd = timestamps[i];
                    }
                }

                totalMinutes += Math.Max(1.0, (sessionEnd - sessionStart).TotalMinutes + 1.0);
                summary.totalSessions = sessions;
                summary.approximateMinutes = Math.Max(1, (int)Math.Round(totalMinutes));
                summary.hasLastSession = true;
                summary.lastSessionLocal = timestamps[timestamps.Count - 1].ToLocalTime();
                summary.lastSessionDisplay = summary.lastSessionLocal.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
            }
            else if (summary.totalAttempts > 0)
            {
                summary.totalSessions = 1;
                summary.approximateMinutes = 1;
            }

            for (int a = 0; a < TrackedActivities.Length; a++)
            {
                int total = totals[a];
                int correct = corrects[a];
                float acc = total > 0 ? (float)correct / total : 0f;

                int tier;
                string status;
                if (total == 0)
                {
                    tier = 0;
                    status = "Iniciando";
                }
                else if (acc >= 0.75f)
                {
                    tier = 2;
                    status = "Consolidado";
                }
                else if (acc >= 0.40f)
                {
                    tier = 1;
                    status = "En práctica";
                }
                else
                {
                    tier = 0;
                    status = "Iniciando";
                }

                summary.activities[a] = new ActivityProgressStat
                {
                    activity = TrackedActivities[a].id,
                    label = TrackedActivities[a].label,
                    totalAttempts = total,
                    correctAttempts = correct,
                    accuracy = acc,
                    statusLabel = status,
                    statusTier = tier
                };
            }

            return summary;
        }

        public static string BuildPlainTextSummary(
            ChildProfileData profile,
            ProfileProgressSummary summary,
            List<CaregiverNoteEntry> notes)
        {
            var sb = new StringBuilder();
            string name = profile != null && !string.IsNullOrWhiteSpace(profile.displayName)
                ? profile.displayName
                : "Sin perfil";
            string level = profile != null ? ProfileCardView.FormatStarLabel(profile.starLevel) : "-";

            sb.AppendLine($"Resumen Habla Conmigo - {name} ({level})");
            sb.AppendLine($"Fecha: {DateTime.Now:dd/MM/yyyy}");

            if (summary != null)
            {
                sb.AppendLine($"Sesiones totales: {summary.totalSessions}");
                sb.AppendLine($"Tiempo aproximado: {summary.approximateMinutes} min");
                sb.AppendLine($"Última sesión: {summary.lastSessionDisplay}");
                sb.AppendLine();
                sb.AppendLine("Por actividad:");

                if (summary.activities != null)
                {
                    for (int i = 0; i < summary.activities.Length; i++)
                    {
                        ActivityProgressStat stat = summary.activities[i];
                        sb.AppendLine($"- {stat.label}: {stat.correctAttempts}/{stat.totalAttempts} aciertos ({stat.statusLabel})");
                    }
                }
            }

            if (notes != null && notes.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("Observaciones del cuidador:");
                int start = Math.Max(0, notes.Count - 5);
                for (int i = notes.Count - 1; i >= start; i--)
                {
                    CaregiverNoteEntry note = notes[i];
                    if (note == null || string.IsNullOrWhiteSpace(note.text)) continue;
                    string date = FormatLocalDate(note.createdAtUtc);
                    sb.AppendLine($"- [{date}] {note.text.Trim()}");
                }
            }

            return sb.ToString().TrimEnd();
        }

        public static string FormatLocalDate(string isoUtc)
        {
            if (TryParseUtcTimestamp(isoUtc, out DateTime dt))
            {
                return dt.ToLocalTime().ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
            }
            return "-";
        }

        public static bool TryParseUtcTimestamp(string raw, out DateTime utcResult)
        {
            utcResult = DateTime.MinValue;
            if (string.IsNullOrWhiteSpace(raw)) return false;

            if (DateTime.TryParse(
                raw,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal,
                out utcResult))
            {
                return true;
            }

            return false;
        }
    }
}
