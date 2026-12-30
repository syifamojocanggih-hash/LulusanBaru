using System;
using System.Text;
using UnityEngine;
using LulusanBaru.Jobs;
using LulusanBaru.Stats;

namespace LulusanBaru.CV
{
    /// <summary>
    /// P12 / F05 — CV Otomatis: terisi otomatis dari tindakan pemain (shift, kinerja, sertifikat, rekomendasi).
    /// </summary>
    public class AutoCVManager : MonoBehaviour
    {
        [SerializeField] private WorkShiftManager shiftManager;

        private CVProfile _profile = new CVProfile();
        private int _onTimeShiftsStreak;

        public CVProfile Profile => _profile;
        public event Action<CVProfile> OnCVUpdated;

        private void OnEnable()
        {
            if (shiftManager != null)
            {
                shiftManager.OnShiftCompleted += HandleShiftCompleted;
            }
        }

        private void OnDisable()
        {
            if (shiftManager != null)
            {
                shiftManager.OnShiftCompleted -= HandleShiftCompleted;
            }
        }

        public void InitializeProfile(string playerName, EducationBackground education)
        {
            _profile = new CVProfile
            {
                playerName = string.IsNullOrWhiteSpace(playerName) ? "Raka" : playerName,
                education = education
            };
            _onTimeShiftsStreak = 0;
            OnCVUpdated?.Invoke(_profile);
        }

        public void RecordShift(ShiftOutcome outcome, bool arrivedOnTime = true)
        {
            CVWorkEntry entry = _profile.workHistory.Find(e =>
                e.jobId == outcome.jobId && e.workplaceName == outcome.workplaceName && e.exitType == WorkExitType.Aktif);

            if (entry == null)
            {
                entry = new CVWorkEntry
                {
                    jobId = outcome.jobId,
                    positionTitle = outcome.jobTitle,
                    workplaceName = outcome.workplaceName,
                    totalShifts = 0,
                    averagePerformance = 0f,
                    exitType = WorkExitType.Aktif
                };
                _profile.workHistory.Add(entry);
            }

            float totalPerf = (entry.averagePerformance * entry.totalShifts) + outcome.finalPerformance;
            entry.totalShifts++;
            entry.averagePerformance = totalPerf / entry.totalShifts;

            if (arrivedOnTime)
            {
                _onTimeShiftsStreak++;
                if (_onTimeShiftsStreak >= 10) AddTag("Disiplin");
            }
            else
            {
                _onTimeShiftsStreak = 0;
            }

            if (outcome.shiftNumberToday >= 2 || outcome.jobId == "kuli_angkut")
            {
                AddTag("Tahan Banting");
            }
            if (entry.totalShifts >= 5 && entry.averagePerformance >= 80f)
            {
                AddTag("Teliti");
            }

            OnCVUpdated?.Invoke(_profile);
        }

        public void MarkJobExited(string jobId, string workplaceName, WorkExitType exitType)
        {
            CVWorkEntry entry = _profile.workHistory.Find(e =>
                e.jobId == jobId && e.workplaceName == workplaceName && e.exitType == WorkExitType.Aktif);
            if (entry != null)
            {
                entry.exitType = exitType;
                OnCVUpdated?.Invoke(_profile);
            }
        }

        public void AddTag(string tag)
        {
            if (!string.IsNullOrWhiteSpace(tag) && !_profile.evidenceTags.Contains(tag))
            {
                _profile.evidenceTags.Add(tag);
                OnCVUpdated?.Invoke(_profile);
            }
        }

        public void AddCertificate(string certName)
        {
            if (!string.IsNullOrWhiteSpace(certName) && !_profile.certificates.Contains(certName))
            {
                _profile.certificates.Add(certName);
                OnCVUpdated?.Invoke(_profile);
            }
        }

        public void AddRecommendation(string recommenderName)
        {
            if (!string.IsNullOrWhiteSpace(recommenderName) && !_profile.recommendations.Contains(recommenderName))
            {
                _profile.recommendations.Add(recommenderName);
                OnCVUpdated?.Invoke(_profile);
            }
        }

        public string BuildFormattedSummary()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"=== CV: {_profile.playerName} ({_profile.education}) ===");
            sb.AppendLine("Pengalaman Kerja:");
            if (_profile.workHistory.Count == 0)
            {
                sb.AppendLine("  (Belum ada pengalaman kerja)");
            }
            else
            {
                foreach (var w in _profile.workHistory)
                {
                    sb.AppendLine($"  - {w.positionTitle}, {w.workplaceName} | {w.totalShifts} shift | Kinerja {w.averagePerformance:0} | {w.exitType}");
                }
            }

            sb.AppendLine("Tag Bukti: " + (_profile.evidenceTags.Count > 0 ? string.Join(", ", _profile.evidenceTags) : "-"));
            sb.AppendLine("Sertifikat: " + (_profile.certificates.Count > 0 ? string.Join(", ", _profile.certificates) : "-"));
            sb.AppendLine("Rekomendasi: " + (_profile.recommendations.Count > 0 ? string.Join(", ", _profile.recommendations) : "-"));
            return sb.ToString();
        }

        public void RestoreProfile(CVProfile savedProfile)
        {
            _profile = savedProfile ?? new CVProfile();
            OnCVUpdated?.Invoke(_profile);
        }

        private void HandleShiftCompleted(ShiftOutcome outcome)
        {
            RecordShift(outcome, arrivedOnTime: true);
        }
    }
}
