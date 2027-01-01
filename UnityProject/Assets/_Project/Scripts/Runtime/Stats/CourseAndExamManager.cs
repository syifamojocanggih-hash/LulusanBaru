using System;
using System.Collections.Generic;
using UnityEngine;
using LulusanBaru.CV;
using LulusanBaru.Economy;
using LulusanBaru.TimeSystem;

namespace LulusanBaru.Stats
{
    [Serializable]
    public struct CourseSessionOutcome
    {
        public SkillType skillType;
        public int sessionNumber;
        public float xpGained;
        public bool certificateAwarded;
        public string certificateName;
    }

    [Serializable]
    public struct SkillExamOutcome
    {
        public SkillType skillType;
        public int feePaidRp;
        public float examScore0To100;
        public bool passed;
        public int newLevel;
        public string message;
    }

    /// <summary>
    /// P25 / GDD 4.2 & 5.1 — Kursus & Ujian di Balai Kursus.
    /// Kursus 4 jam: Rp75.000, -25 energi, +40 XP (diizinkan di atas level 50), sertifikat setelah 6 sesi.
    /// Ujian naik tingkat di level 24/49/74 dengan jeda 7 hari bila gagal.
    /// </summary>
    public class CourseAndExamManager : MonoBehaviour
    {
        public const int CourseCostRp = 75000;
        public const float CourseEnergyCost = 25f;
        public const float CourseDurationHours = 4f;
        public const float CourseRawXp = 40f;
        public const int SessionsPerCertificate = 6;
        public const float ExamDurationHours = 2f;
        public const float ExamPassScoreThreshold = 70f;

        [SerializeField] private GameTimeManager timeManager;
        [SerializeField] private CharacterStatsManager statsManager;
        [SerializeField] private EconomyManager economyManager;
        [SerializeField] private AutoCVManager cvManager;

        private readonly Dictionary<SkillType, int> _courseSessions = new Dictionary<SkillType, int>();

        public event Action<CourseSessionOutcome> OnCourseCompleted;
        public event Action<SkillExamOutcome> OnExamCompleted;

        public void ConfigureDependencies(
            GameTimeManager time,
            CharacterStatsManager stats,
            EconomyManager economy,
            AutoCVManager cv)
        {
            timeManager = time;
            statsManager = stats;
            economyManager = economy;
            cvManager = cv;
        }

        public int GetCourseSessionCount(SkillType skillType)
        {
            return _courseSessions.TryGetValue(skillType, out int count) ? count : 0;
        }

        public bool HasCertificate(SkillType skillType)
        {
            return GetCourseSessionCount(skillType) >= SessionsPerCertificate;
        }

        public bool TryTakeCourseSession(SkillType skillType, out CourseSessionOutcome outcome, out string failReason)
        {
            outcome = default;

            if (statsManager == null || economyManager == null)
            {
                failReason = "Sistem stat atau ekonomi belum terhubung.";
                return false;
            }

            if (statsManager.Energy < CourseEnergyCost)
            {
                failReason = $"Energi tidak cukup (butuh {CourseEnergyCost:0}, tersedia {statsManager.Energy:0}).";
                return false;
            }

            int day = timeManager != null ? timeManager.CurrentDay : 1;
            if (!economyManager.TrySpend(day, CourseCostRp, "Kursus", $"Kursus {skillType} (Balai Kursus)"))
            {
                failReason = $"Saldo tidak cukup (butuh Rp{CourseCostRp:N0}).";
                return false;
            }

            statsManager.ModifyEnergy(-CourseEnergyCost, $"Kursus {skillType}");
            float xpGained = statsManager.AddSkillXp(skillType, XpSourceType.Course, CourseRawXp, $"Kursus {skillType}");

            int newCount = GetCourseSessionCount(skillType) + 1;
            _courseSessions[skillType] = newCount;

            bool awardCert = newCount == SessionsPerCertificate;
            string certName = GetCertificateName(skillType);
            if (awardCert && cvManager != null)
            {
                cvManager.AddCertificate(certName);
            }

            if (timeManager != null)
            {
                timeManager.AdvanceHours(CourseDurationHours);
            }

            outcome = new CourseSessionOutcome
            {
                skillType = skillType,
                sessionNumber = newCount,
                xpGained = xpGained,
                certificateAwarded = awardCert,
                certificateName = awardCert ? certName : string.Empty
            };

            OnCourseCompleted?.Invoke(outcome);
            failReason = string.Empty;
            return true;
        }

        public bool TryTakeSkillExam(SkillType skillType, float examScore0To100, out SkillExamOutcome outcome, out string failReason)
        {
            outcome = default;

            if (statsManager == null || economyManager == null)
            {
                failReason = "Sistem stat atau ekonomi belum terhubung.";
                return false;
            }

            int day = timeManager != null ? timeManager.CurrentDay : 1;
            if (!statsManager.CanTakeSkillExam(skillType, day, out int examFeeRp, out string blockReason))
            {
                failReason = blockReason;
                return false;
            }

            if (!economyManager.TrySpend(day, examFeeRp, "Ujian", $"Ujian {skillType} (Balai Kursus)"))
            {
                failReason = $"Saldo tidak cukup untuk biaya ujian Rp{examFeeRp:N0}.";
                return false;
            }

            float score = Mathf.Clamp(examScore0To100, 0f, 100f);
            bool passed = score >= ExamPassScoreThreshold;
            statsManager.CompleteSkillExam(skillType, day, passed);

            if (timeManager != null)
            {
                timeManager.AdvanceHours(ExamDurationHours);
            }

            int newLevel = statsManager.GetSkill(skillType).level;
            outcome = new SkillExamOutcome
            {
                skillType = skillType,
                feePaidRp = examFeeRp,
                examScore0To100 = score,
                passed = passed,
                newLevel = newLevel,
                message = passed
                    ? $"Lulus ujian {skillType}! Level sekarang {newLevel}."
                    : $"Belum lulus ujian {skillType} (skor {score:0} < {ExamPassScoreThreshold:0}). Bisa mengulang 7 hari lagi."
            };

            OnExamCompleted?.Invoke(outcome);
            failReason = string.Empty;
            return true;
        }

        public static string GetCertificateName(SkillType skillType)
        {
            switch (skillType)
            {
                case SkillType.Memasak: return "Kursus Masak Dasar";
                case SkillType.Mekanik: return "Kursus Mekanik Dasar";
                case SkillType.DesainKomputer: return "Kursus Desain & Komputer Dasar";
                case SkillType.Akademik: return "Kursus Akademik Dasar";
                case SkillType.Komunikasi: return "Kursus Komunikasi Dasar";
                case SkillType.Ketelitian: return "Kursus Ketelitian Dasar";
                default: return $"Kursus {skillType} Dasar";
            }
        }
    }
}
