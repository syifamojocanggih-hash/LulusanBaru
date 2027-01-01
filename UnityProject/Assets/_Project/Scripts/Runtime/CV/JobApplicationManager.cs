using System;
using System.Collections.Generic;
using UnityEngine;
using LulusanBaru.Economy;
using LulusanBaru.Jobs;
using LulusanBaru.Stats;
using LulusanBaru.TimeSystem;

namespace LulusanBaru.CV
{
    /// <summary>
    /// P20 / GDD 5.3 — Lamaran, wawancara, sorotan CV, rekomendasi, dan melebih-lebihkan CV.
    /// Skor = 40% sorotan + 25% keahlian + 15% Komunikasi + 20% jawaban (+10 rekomendasi, -10 keluar mendadak).
    /// Lulus >= 60. Ditolak -> tunggu 5 hari. Melebih-lebihkan gagal tes praktik -> reputasi -10, tutup 10 hari.
    /// </summary>
    public class JobApplicationManager : MonoBehaviour
    {
        public const float PassScoreThreshold = 60f;
        public const float RecommendationBonus = 10f;
        public const float SuddenExitPenalty = 10f;
        public const float ExaggerationBonus = 10f;
        public const float ExaggerationFailReputationPenalty = -10f;
        public const int NormalRejectionCooldownDays = 5;
        public const int ExaggerationLockoutDays = 10;
        public const int MaxHighlights = 3;

        [SerializeField] private GameTimeManager timeManager;
        [SerializeField] private CharacterStatsManager statsManager;
        [SerializeField] private EconomyManager economyManager;
        [SerializeField] private WorkShiftManager shiftManager;
        [SerializeField] private AutoCVManager cvManager;
        [SerializeField] private bool allowDay1TutorialAutoAccept = true;

        private readonly Dictionary<string, int> _jobCooldownUntilDay = new Dictionary<string, int>();
        private readonly Dictionary<string, int> _workplaceLockoutUntilDay = new Dictionary<string, int>();
        private readonly Dictionary<string, string[]> _preferredTagsByJobId = new Dictionary<string, string[]>
        {
            { "cuci_piring", new[] { "Disiplin", "Teliti", "Tahan Banting", "Memasak" } },
            { "kurir", new[] { "Disiplin", "Tahan Banting", "Teliti", "Ketelitian" } },
            { "kuli_angkut", new[] { "Tahan Banting", "Disiplin", "Fisik" } },
            { "penjaga_toko", new[] { "Ramah", "Teliti", "Dipercaya Pegang Kas", "Komunikasi" } },
            { "sebar_brosur", new[] { "Ramah", "Tahan Banting", "Komunikasi" } },
            { "bantu_bengkel", new[] { "Disiplin", "Teliti", "Tahan Banting", "Mekanik" } },
            { "jaga_fotokopi", new[] { "Teliti", "Disiplin", "DesainKomputer" } },
            { "jaga_taman_baca", new[] { "Ramah", "Teliti", "Akademik" } }
        };

        public event Action<JobApplicationResult> OnApplicationResolved;

        public void ConfigureDependencies(
            GameTimeManager time,
            CharacterStatsManager stats,
            EconomyManager economy,
            WorkShiftManager shifts,
            AutoCVManager cv)
        {
            timeManager = time;
            statsManager = stats;
            economyManager = economy;
            shiftManager = shifts;
            cvManager = cv;
        }

        public bool CheckMandatoryRequirements(JobDefinitionSO job, out List<string> missingReasons)
        {
            missingReasons = new List<string>();
            if (job == null)
            {
                missingReasons.Add("Lowongan tidak ditemukan.");
                return false;
            }

            if (statsManager != null)
            {
                int currentSkill = statsManager.GetSkill(job.mainSkill).level;
                if (currentSkill < job.minMainSkillLevel)
                {
                    missingReasons.Add($"Butuh {job.mainSkill} minimal {job.minMainSkillLevel} (saat ini {currentSkill}).");
                }

                if (statsManager.Physique < job.minPhysique)
                {
                    missingReasons.Add($"Butuh Fisik minimal {job.minPhysique} (saat ini {statsManager.Physique:0}).");
                }
            }

            if (job.requiresBicycle && (economyManager == null || !economyManager.HasBicycle))
            {
                missingReasons.Add("Wajib punya sepeda bekas (Rp400.000).");
            }

            if (job.requiresLaptop && (economyManager == null || !economyManager.HasLaptop))
            {
                missingReasons.Add("Wajib punya laptop bekas (Rp600.000).");
            }

            return missingReasons.Count == 0;
        }

        public bool IsOnCooldown(string jobId, string workplaceName, int currentDay, out int remainingDays, out string reason)
        {
            remainingDays = 0;
            reason = string.Empty;

            if (!string.IsNullOrWhiteSpace(workplaceName) &&
                _workplaceLockoutUntilDay.TryGetValue(workplaceName, out int lockUntil) &&
                currentDay < lockUntil)
            {
                remainingDays = lockUntil - currentDay;
                reason = $"{workplaceName} menutup lamaran selama {remainingDays} hari lagi (gagal tes praktik).";
                return true;
            }

            if (!string.IsNullOrWhiteSpace(jobId) &&
                _jobCooldownUntilDay.TryGetValue(jobId, out int coolUntil) &&
                currentDay < coolUntil)
            {
                remainingDays = coolUntil - currentDay;
                reason = $"Lowongan ini baru bisa dicoba lagi dalam {remainingDays} hari.";
                return true;
            }

            return false;
        }

        public string[] GetPreferredTagsForJob(JobDefinitionSO job)
        {
            if (job == null) return Array.Empty<string>();
            if (_preferredTagsByJobId.TryGetValue(job.jobId, out string[] tags))
            {
                return tags;
            }
            return new[] { "Disiplin", "Teliti", job.mainSkill.ToString() };
        }

        public bool HasLastSuddenExit()
        {
            if (cvManager == null || cvManager.Profile == null || cvManager.Profile.workHistory.Count == 0)
            {
                return false;
            }

            var history = cvManager.Profile.workHistory;
            return history[history.Count - 1].exitType == WorkExitType.KeluarMendadak;
        }

        public List<InterviewQuestion> BuildInterviewQuestions(JobDefinitionSO job)
        {
            var questions = new List<InterviewQuestion>(3);

            if (HasLastSuddenExit())
            {
                questions.Add(new InterviewQuestion(
                    "Kamu keluar mendadak dari tempat lama. Kenapa?",
                    new InterviewOption("Saya salah atur waktu. Sekarang saya catat jadwal.", 100f, "Jujur dan mau memperbaiki diri."),
                    new InterviewOption("Bosnya yang salah.", 20f, "Terlalu menyalahkan tempat lama."),
                    new InterviewOption("Lupa, Pak/Bu.", 10f, "Kurang bertanggung jawab.")
                ));
            }
            else
            {
                questions.Add(new InterviewQuestion(
                    $"Pernah kerja sebagai {job?.displayName ?? "posisi ini"}?",
                    new InterviewOption("Belum, tapi saya mau belajar dan mencatat arahan.", 90f, "Sikap belajar bagus."),
                    new InterviewOption("Pernah lihat sedikit, pasti gampang.", 55f, "Agak meremehkan tugas."),
                    new InterviewOption("Yang penting digaji tepat waktu.", 30f, "Kurang menunjukkan niat kerja.")
                ));
            }

            questions.Add(new InterviewQuestion(
                "Kalau shift ramai dan ada pesanan salah, kamu lakukan apa dulu?",
                new InterviewOption("Minta maaf, perbaiki cepat, lalu lapor ke bos.", 100f, "Tenang dan bertanggung jawab."),
                new InterviewOption("Kerjakan yang baru dulu biar cepat.", 50f, "Bisa bikin pelanggan kecewa."),
                new InterviewOption("Tunggu saja sampai disuruh.", 20f, "Kurang inisiatif.")
            ));

            questions.Add(new InterviewQuestion(
                "Bisa diandalkan datang tepat waktu sesuai jadwal?",
                new InterviewOption("Bisa, saya pasang pengingat di HP 1 jam sebelumnya.", 100f, "Siap disiplin."),
                new InterviewOption("Usahakan kalau tidak capek.", 45f, "Jadwal berisiko bolong."),
                new InterviewOption("Lihat kondisi nanti.", 15f, "Tidak meyakinkan.")
            ));

            return questions;
        }

        public JobApplicationResult ApplyAndEvaluate(
            JobDefinitionSO job,
            IReadOnlyList<string> selectedHighlights,
            float interviewAnswerScore0To100,
            bool hasBossRecommendation,
            bool exaggerateCV = false,
            bool practicalTestPassed = true)
        {
            int currentDay = timeManager != null ? timeManager.CurrentDay : 1;
            var result = new JobApplicationResult
            {
                jobId = job != null ? job.jobId : string.Empty,
                workplaceName = job != null ? job.workplaceName : string.Empty,
                usedExaggeration = exaggerateCV
            };

            if (job == null)
            {
                result.accepted = false;
                result.summaryMessage = "Lowongan tidak valid.";
                result.reasons.Add(result.summaryMessage);
                OnApplicationResolved?.Invoke(result);
                return result;
            }

            // GDD 14 Tutorial: Hari 1 lamar cuci piring pasti diterima
            if (allowDay1TutorialAutoAccept && currentDay == 1 && job.jobId == "cuci_piring")
            {
                result.accepted = true;
                result.wasTutorialAutoAccept = true;
                result.finalScore = 100f;
                result.summaryMessage = "Diterima! (Hari 1 — Piring di belakang tidak peduli ijazahmu.)";
                OnApplicationResolved?.Invoke(result);
                return result;
            }

            if (IsOnCooldown(job.jobId, job.workplaceName, currentDay, out _, out string cooldownReason))
            {
                result.accepted = false;
                result.summaryMessage = cooldownReason;
                result.reasons.Add(cooldownReason);
                OnApplicationResolved?.Invoke(result);
                return result;
            }

            if (!CheckMandatoryRequirements(job, out List<string> missingReqs))
            {
                result.accepted = false;
                result.reasons.AddRange(missingReqs);
                result.summaryMessage = "Syarat wajib belum terpenuhi.";
                OnApplicationResolved?.Invoke(result);
                return result;
            }

            float highlightScore = CalculateHighlightMatchScore(job, selectedHighlights);
            float mainSkillScore = statsManager != null ? statsManager.GetSkill(job.mainSkill).level : 0f;
            float commScore = statsManager != null ? statsManager.GetSkill(SkillType.Komunikasi).level : 0f;
            float answerScore = Mathf.Clamp(interviewAnswerScore0To100, 0f, 100f);

            float rawScore = (0.40f * highlightScore)
                           + (0.25f * mainSkillScore)
                           + (0.15f * commScore)
                           + (0.20f * answerScore);

            if (hasBossRecommendation)
            {
                rawScore += RecommendationBonus;
            }

            bool suddenExitPenalty = HasLastSuddenExit();
            if (suddenExitPenalty)
            {
                rawScore -= SuddenExitPenalty;
            }

            if (exaggerateCV)
            {
                rawScore += ExaggerationBonus;
            }

            result.highlightMatchScore = highlightScore;
            result.skillScore = mainSkillScore;
            result.communicationScore = commScore;
            result.interviewAnswerScore = answerScore;
            result.finalScore = Mathf.Clamp(rawScore, 0f, 120f);

            // Jika melebih-lebihkan CV, wajib lolos tes praktik
            if (exaggerateCV && !practicalTestPassed)
            {
                result.accepted = false;
                result.practicalTestFailed = true;
                result.cooldownDaysApplied = ExaggerationLockoutDays;
                _workplaceLockoutUntilDay[job.workplaceName] = currentDay + ExaggerationLockoutDays;

                if (shiftManager != null)
                {
                    shiftManager.AdjustWorkplaceReputation(job.workplaceName, ExaggerationFailReputationPenalty);
                }

                result.reasons.Add("Gagal tes praktik setelah melebih-lebihkan CV.");
                result.reasons.Add($"Reputasi di {job.workplaceName} turun 10 dan lamaran ditutup {ExaggerationLockoutDays} hari.");
                result.summaryMessage = "Ditolak — gagal tes praktik.";
                OnApplicationResolved?.Invoke(result);
                return result;
            }

            if (result.finalScore >= PassScoreThreshold)
            {
                result.accepted = true;
                result.summaryMessage = $"Diterima di {job.workplaceName} sebagai {job.displayName} (Skor {result.finalScore:0}).";
            }
            else
            {
                result.accepted = false;
                result.cooldownDaysApplied = NormalRejectionCooldownDays;
                _jobCooldownUntilDay[job.jobId] = currentDay + NormalRejectionCooldownDays;

                if (highlightScore < 60f) result.reasons.Add("Sorotan CV kurang cocok dengan preferensi bos.");
                if (mainSkillScore < 25f) result.reasons.Add($"Keahlian {job.mainSkill} masih rendah ({mainSkillScore:0}).");
                if (commScore < 20f) result.reasons.Add($"Komunikasi perlu dilatih ({commScore:0}).");
                if (answerScore < 60f) result.reasons.Add("Jawaban wawancara kurang meyakinkan.");
                if (suddenExitPenalty) result.reasons.Add("Riwayat keluar mendadak mengurangi nilai (-10).");
                if (!hasBossRecommendation) result.reasons.Add("Belum ada surat rekomendasi (+10 jika ada).");
                result.summaryMessage = $"Ditolak (Skor {result.finalScore:0} < {PassScoreThreshold:0}). Bisa coba lagi dalam {NormalRejectionCooldownDays} hari.";
            }

            OnApplicationResolved?.Invoke(result);
            return result;
        }

        public float CalculateHighlightMatchScore(JobDefinitionSO job, IReadOnlyList<string> selectedHighlights)
        {
            if (selectedHighlights == null || selectedHighlights.Count == 0) return 0f;

            string[] preferred = GetPreferredTagsForJob(job);
            int countToCheck = Mathf.Min(selectedHighlights.Count, MaxHighlights);
            int matches = 0;
            var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < countToCheck; i++)
            {
                string pick = selectedHighlights[i];
                if (string.IsNullOrWhiteSpace(pick) || !used.Add(pick.Trim())) continue;

                for (int j = 0; j < preferred.Length; j++)
                {
                    if (string.Equals(pick.Trim(), preferred[j], StringComparison.OrdinalIgnoreCase))
                    {
                        matches++;
                        break;
                    }
                }
            }

            return (matches / (float)MaxHighlights) * 100f;
        }
    }
}
