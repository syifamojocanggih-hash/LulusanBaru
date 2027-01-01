using System;
using System.Collections.Generic;
using UnityEngine;
using LulusanBaru.Jobs;

namespace LulusanBaru.TimeSystem
{
    public enum AgendaCategory
    {
        Shift = 0,
        Janji = 1,
        JobDadakan = 2,
        Tagihan = 3
    }

    [Serializable]
    public class AgendaEntry
    {
        public string entryId;
        public int day;
        public int startHour;
        public int durationHours;
        public string title;
        public string workplaceName;
        public AgendaCategory category;
        public int estimatedCostRp;
        public float estimatedEnergyCost;
        public bool reminderSent;
        public bool isCompleted;
        public bool isMissed;

        public int StartTotalMinutes => (day * 1440) + (startHour * 60);
        public int ReminderTotalMinutes => StartTotalMinutes - 60;
        public int EndTotalMinutes => StartTotalMinutes + (Mathf.Max(1, durationHours) * 60);
    }

    /// <summary>
    /// P36 / GDD 3 & 12 — Agenda harian & pengingat otomatis 1 jam game sebelumnya.
    /// Menampilkan shift, janji, job dadakan, dan tagihan beserta perkiraan biaya & energi.
    /// </summary>
    public class AgendaManager : MonoBehaviour
    {
        [SerializeField] private GameTimeManager timeManager;
        [SerializeField] private SideJobManager sideJobManager;
        [SerializeField] private WorkShiftManager shiftManager;
        [SerializeField] private float lateReputationPenalty = -3f;

        private readonly List<AgendaEntry> _entries = new List<AgendaEntry>();
        private readonly List<string> _notifications = new List<string>();

        public IReadOnlyList<AgendaEntry> Entries => _entries;
        public IReadOnlyList<string> Notifications => _notifications;

        public event Action<AgendaEntry, string> OnReminderTriggered;
        public event Action<AgendaEntry> OnAgendaMissed;

        public void ConfigureDependencies(GameTimeManager time, SideJobManager sideJobs, WorkShiftManager shifts)
        {
            UnsubscribeEvents();
            timeManager = time;
            sideJobManager = sideJobs;
            shiftManager = shifts;
            SubscribeEvents();
        }

        private void OnEnable()
        {
            SubscribeEvents();
        }

        private void OnDisable()
        {
            UnsubscribeEvents();
        }

        private void SubscribeEvents()
        {
            if (timeManager != null)
            {
                timeManager.OnTimeChanged -= HandleTimeChanged;
                timeManager.OnTimeChanged += HandleTimeChanged;
            }
            if (sideJobManager != null)
            {
                sideJobManager.OnSideJobSpawned -= HandleSideJobSpawned;
                sideJobManager.OnSideJobSpawned += HandleSideJobSpawned;
            }
        }

        private void UnsubscribeEvents()
        {
            if (timeManager != null)
            {
                timeManager.OnTimeChanged -= HandleTimeChanged;
            }
            if (sideJobManager != null)
            {
                sideJobManager.OnSideJobSpawned -= HandleSideJobSpawned;
            }
        }

        public AgendaEntry AddEntry(
            string id,
            int day,
            int startHour,
            int durationHours,
            string title,
            AgendaCategory category,
            int estimatedCostRp = 0,
            float estimatedEnergyCost = 0f,
            string workplaceName = "")
        {
            var entry = new AgendaEntry
            {
                entryId = string.IsNullOrWhiteSpace(id) ? Guid.NewGuid().ToString("N") : id,
                day = Mathf.Max(1, day),
                startHour = Mathf.Clamp(startHour, 0, 23),
                durationHours = Mathf.Max(1, durationHours),
                title = title,
                workplaceName = workplaceName,
                category = category,
                estimatedCostRp = estimatedCostRp,
                estimatedEnergyCost = estimatedEnergyCost
            };

            _entries.Add(entry);
            return entry;
        }

        public bool MarkCompleted(string entryId)
        {
            AgendaEntry entry = _entries.Find(e => e.entryId == entryId);
            if (entry == null) return false;
            entry.isCompleted = true;
            return true;
        }

        public List<AgendaEntry> GetEntriesForDay(int day)
        {
            var list = new List<AgendaEntry>();
            for (int i = 0; i < _entries.Count; i++)
            {
                if (_entries[i].day == day) list.Add(_entries[i]);
            }
            list.Sort((a, b) => a.startHour.CompareTo(b.startHour));
            return list;
        }

        public void EvaluateAtTime(int day, int hour, int minute)
        {
            int nowTotal = (day * 1440) + (hour * 60) + minute;

            for (int i = 0; i < _entries.Count; i++)
            {
                AgendaEntry entry = _entries[i];
                if (entry.isCompleted || entry.isMissed) continue;

                if (!entry.reminderSent && nowTotal >= entry.ReminderTotalMinutes && nowTotal < entry.StartTotalMinutes)
                {
                    entry.reminderSent = true;
                    string msg = $"Pengingat (1 jam lagi): {entry.title} pukul {entry.startHour:00}:00";
                    _notifications.Add(msg);
                    OnReminderTriggered?.Invoke(entry, msg);
                }

                if (nowTotal >= entry.EndTotalMinutes && entry.category != AgendaCategory.Tagihan)
                {
                    entry.isMissed = true;
                    if (shiftManager != null && !string.IsNullOrWhiteSpace(entry.workplaceName))
                    {
                        shiftManager.AdjustWorkplaceReputation(entry.workplaceName, lateReputationPenalty);
                    }
                    string msg = $"Terlambat/terlewat: {entry.title}";
                    _notifications.Add(msg);
                    OnAgendaMissed?.Invoke(entry);
                }
            }
        }

        private void HandleTimeChanged(int day, int hour, int minute)
        {
            EvaluateAtTime(day, hour, minute);
        }

        private void HandleSideJobSpawned(SideJobOffer offer)
        {
            if (offer == null || timeManager == null) return;
            AddEntry(
                $"side_{offer.sideJobId}_{timeManager.CurrentDay}_{timeManager.CurrentHour}",
                timeManager.CurrentDay,
                Mathf.Clamp(timeManager.CurrentHour + 1, 0, 23),
                Mathf.Max(1, Mathf.RoundToInt(offer.durationHours)),
                $"Job Dadakan: {offer.title} (+Rp{offer.wageRp:N0})",
                AgendaCategory.JobDadakan,
                0,
                offer.energyCost);
        }
    }
}
