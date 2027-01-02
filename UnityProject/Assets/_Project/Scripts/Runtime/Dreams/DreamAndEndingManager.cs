using System;
using System.Collections.Generic;
using UnityEngine;
using LulusanBaru.CV;
using LulusanBaru.Economy;
using LulusanBaru.Stats;
using LulusanBaru.TimeSystem;

namespace LulusanBaru.Dreams
{
    /// <summary>
    /// P29 (4 mimpi, evaluasi Hari 30 & 55, ending Hari 60), fondasi P30 (usaha 3 tahap),
    /// dan P35 (Mode Bebas setelah tamat). Mengikuti GDD 7.
    /// </summary>
    public class DreamAndEndingManager : MonoBehaviour
    {
        public const int FirstEvaluationDay = 30;
        public const int SecondEvaluationDay = 55;
        public const int EndingDay = 60;
        public const float CollegeTestPassScore = 70f;
        public const int WarungTotalCostRp = 900000;
        public const int BengkelTotalCostRp = 900000;
        public const int StudioTotalCostRp = 300000;
        public const int CollegeSavingsTargetRp = 900000;

        [SerializeField] private GameTimeManager timeManager;
        [SerializeField] private CharacterStatsManager statsManager;
        [SerializeField] private EconomyManager economyManager;
        [SerializeField] private AutoCVManager cvManager;
        [SerializeField] private DreamType activeDream = DreamType.WarungSendiri;

        private readonly Dictionary<BusinessType, int> _businessStage = new Dictionary<BusinessType, int>();
        private readonly Dictionary<BusinessType, int> _businessPaidRp = new Dictionary<BusinessType, int>();
        private readonly Dictionary<string, int> _highPerfProjectsByClient = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        private int _totalFreelanceProjects;
        private bool _collegeTestPassed;
        private bool _endingTriggered;
        private bool _isFreeModeActive;
        private EndingReport _lastEnding;

        public DreamType ActiveDream => activeDream;
        public bool EndingTriggered => _endingTriggered;
        public bool IsFreeModeActive => _isFreeModeActive;
        public bool CollegeTestPassed => _collegeTestPassed;
        public int TotalFreelanceProjects => _totalFreelanceProjects;
        public EndingReport LastEnding => _lastEnding;

        public event Action<DreamType> OnDreamChanged;
        public event Action<BusinessType, int, int> OnBusinessStageUp; // (type, newStage, totalPaid)
        public event Action<MilestoneEvaluationReport> OnMilestoneEvaluation;
        public event Action<EndingReport> OnEndingReached;
        public event Action OnFreeModeEntered;

        private void Awake()
        {
            InitializeBusinesses();
        }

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
            InitializeBusinesses();
        }

        private void InitializeBusinesses()
        {
            foreach (BusinessType bt in Enum.GetValues(typeof(BusinessType)))
            {
                if (!_businessStage.ContainsKey(bt)) _businessStage[bt] = 0;
                if (!_businessPaidRp.ContainsKey(bt)) _businessPaidRp[bt] = 0;
            }
        }

        public void SetActiveDream(DreamType dream)
        {
            activeDream = dream;
            OnDreamChanged?.Invoke(activeDream);
        }

        public int GetBusinessStage(BusinessType type) => _businessStage.TryGetValue(type, out int s) ? s : 0;
        public int GetBusinessPaidRp(BusinessType type) => _businessPaidRp.TryGetValue(type, out int p) ? p : 0;

        public static int GetBusinessTotalCost(BusinessType type)
        {
            switch (type)
            {
                case BusinessType.Warung: return WarungTotalCostRp;
                case BusinessType.Bengkel: return BengkelTotalCostRp;
                case BusinessType.StudioDesain: return StudioTotalCostRp;
                default: return WarungTotalCostRp;
            }
        }

        public static SkillType GetBusinessSkill(BusinessType type)
        {
            switch (type)
            {
                case BusinessType.Warung: return SkillType.Memasak;
                case BusinessType.Bengkel: return SkillType.Mekanik;
                case BusinessType.StudioDesain: return SkillType.DesainKomputer;
                default: return SkillType.Memasak;
            }
        }

        public bool GetNextBusinessStageRequirement(BusinessType type, out int nextStage, out int costRp, out int requiredSkill)
        {
            int cur = GetBusinessStage(type);
            if (cur >= 3)
            {
                nextStage = 3;
                costRp = 0;
                requiredSkill = 0;
                return false;
            }

            nextStage = cur + 1;
            int total = GetBusinessTotalCost(type);
            // GDD 7: tahap 1 = 30% & skill 25, tahap 2 = 40% & skill 30, tahap 3 = 30% & skill 35
            float pct = nextStage == 1 ? 0.30f : (nextStage == 2 ? 0.40f : 0.30f);
            costRp = Mathf.RoundToInt(total * pct);
            requiredSkill = nextStage == 1 ? 25 : (nextStage == 2 ? 30 : 35);
            return true;
        }

        public bool TryUpgradeBusinessStage(BusinessType type, out string message)
        {
            if (!GetNextBusinessStageRequirement(type, out int nextStage, out int costRp, out int reqSkill))
            {
                message = $"{type} sudah mencapai tahap 3!";
                return false;
            }

            SkillType skill = GetBusinessSkill(type);
            int curSkill = statsManager != null ? statsManager.GetSkill(skill).level : 0;
            if (curSkill < reqSkill)
            {
                message = $"Butuh {skill} minimal {reqSkill} untuk tahap {nextStage} (saat ini {curSkill}).";
                return false;
            }

            int day = timeManager != null ? timeManager.CurrentDay : 1;
            if (economyManager == null || !economyManager.TrySpend(day, costRp, "Modal Usaha", $"{type} Tahap {nextStage}"))
            {
                message = $"Saldo belum cukup untuk {type} tahap {nextStage} (butuh Rp{costRp:N0}).";
                return false;
            }

            _businessStage[type] = nextStage;
            _businessPaidRp[type] = GetBusinessPaidRp(type) + costRp;
            OnBusinessStageUp?.Invoke(type, nextStage, _businessPaidRp[type]);
            message = $"{type} berhasil naik ke tahap {nextStage}! Total modal disetor: Rp{_businessPaidRp[type]:N0}.";
            return true;
        }

        public void RecordFreelanceProject(string clientId, float performance0To100)
        {
            _totalFreelanceProjects++;
            if (performance0To100 >= 80f && !string.IsNullOrWhiteSpace(clientId))
            {
                _highPerfProjectsByClient[clientId] = (_highPerfProjectsByClient.TryGetValue(clientId, out int c) ? c : 0) + 1;
            }
        }

        public int GetRegularClientCount()
        {
            int count = 0;
            foreach (var kv in _highPerfProjectsByClient)
            {
                if (kv.Value >= 2) count++; // GDD 7: klien tetap = 2 proyek berkinerja >= 80
            }
            return count;
        }

        public bool SubmitCollegeEntranceTest(float score0To100)
        {
            if (score0To100 >= CollegeTestPassScore)
            {
                _collegeTestPassed = true;
            }
            return _collegeTestPassed;
        }

        public int CountCategoryShiftsFromCV(params string[] jobIds)
        {
            if (cvManager == null || cvManager.Profile == null || jobIds == null) return 0;
            var idSet = new HashSet<string>(jobIds, StringComparer.OrdinalIgnoreCase);
            int total = 0;
            foreach (var w in cvManager.Profile.workHistory)
            {
                if (idSet.Contains(w.jobId)) total += w.totalShifts;
            }
            return total;
        }

        public DreamProgressReport EvaluateDreamProgress(DreamType dream, int buTiniRelation)
        {
            var report = new DreamProgressReport { dream = dream };

            switch (dream)
            {
                case DreamType.WarungSendiri:
                    report.mentorName = "Bu Tini";
                    report.checks.Add(new DreamRequirementCheck("Memasak 40", GetSkillLevel(SkillType.Memasak), 40f));
                    report.checks.Add(new DreamRequirementCheck("30 shift dapur", CountCategoryShiftsFromCV("cuci_piring", "asisten_dapur", "juru_masak"), 30f));
                    report.checks.Add(new DreamRequirementCheck("Relasi Bu Tini 60", buTiniRelation, 60f));
                    report.checks.Add(new DreamRequirementCheck("Modal Warung Rp900.000", GetBusinessPaidRp(BusinessType.Warung), WarungTotalCostRp));
                    break;

                case DreamType.BengkelKecil:
                    report.mentorName = "Pak Darto";
                    report.checks.Add(new DreamRequirementCheck("Mekanik 40", GetSkillLevel(SkillType.Mekanik), 40f));
                    report.checks.Add(new DreamRequirementCheck("30 shift bengkel", CountCategoryShiftsFromCV("bantu_bengkel", "pembantu_montir", "montir"), 30f));
                    report.checks.Add(new DreamRequirementCheck("Modal Bengkel Rp900.000", GetBusinessPaidRp(BusinessType.Bengkel), BengkelTotalCostRp));
                    break;

                case DreamType.DesainerLepas:
                    report.mentorName = "Mbak Sekar";
                    report.checks.Add(new DreamRequirementCheck("Desain 40", GetSkillLevel(SkillType.DesainKomputer), 40f));
                    report.checks.Add(new DreamRequirementCheck("4 proyek desain", _totalFreelanceProjects, 4f));
                    report.checks.Add(new DreamRequirementCheck("Laptop bekas", (economyManager != null && economyManager.HasLaptop) ? 1f : 0f, 1f));
                    report.checks.Add(new DreamRequirementCheck("2 klien tetap", GetRegularClientCount(), 2f));
                    report.checks.Add(new DreamRequirementCheck("Modal Studio Rp300.000", GetBusinessPaidRp(BusinessType.StudioDesain), StudioTotalCostRp));
                    break;

                case DreamType.KuliahMandiri:
                    report.mentorName = "Kak Bimo";
                    report.checks.Add(new DreamRequirementCheck("Akademik 40", GetSkillLevel(SkillType.Akademik), 40f));
                    report.checks.Add(new DreamRequirementCheck("Tabungan Rp900.000", economyManager != null ? economyManager.BalanceRp : 0f, CollegeSavingsTargetRp));
                    report.checks.Add(new DreamRequirementCheck("Lulus tes kuliah", _collegeTestPassed ? 1f : 0f, 1f));
                    break;

                default: // BelumTahu
                    report.mentorName = "-";
                    report.checks.Add(new DreamRequirementCheck("Mencoba pengalaman kerja", cvManager != null ? cvManager.Profile.workHistory.Count : 0f, 2f));
                    break;
            }

            float sum = 0f;
            bool allMet = report.checks.Count > 0;
            for (int i = 0; i < report.checks.Count; i++)
            {
                sum += report.checks[i].progress0To100;
                if (report.checks[i].progress0To100 < 99.99f) allMet = false;
            }

            report.overallPercent = report.checks.Count > 0 ? sum / report.checks.Count : 0f;
            report.allRequirementsMet = dream != DreamType.BelumTahu && allMet;
            return report;
        }

        public MilestoneEvaluationReport EvaluateMilestone(int day, int buTiniRelation)
        {
            DreamProgressReport progress = EvaluateDreamProgress(activeDream, buTiniRelation);
            bool isDay30 = day <= FirstEvaluationDay;
            var report = new MilestoneEvaluationReport
            {
                evaluationDay = day,
                dreamProgress = progress,
                canSwitchDream = true,
                headline = isDay30
                    ? $"Evaluasi Hari ke-{day}: Progres {activeDream} {progress.overallPercent:0}%"
                    : $"Evaluasi Akhir Hari ke-{day}: Progres {activeDream} {progress.overallPercent:0}%",
                recommendation = progress.overallPercent >= 70f
                    ? "Jalurmu sangat kuat! Pertahankan kesehatan dan selesaikan syarat terakhir."
                    : progress.overallPercent >= 40f
                        ? "Masih sangat terkejar — fokus kursus, ujian tingkat, dan kumpulkan modal usaha."
                        : "Pertimbangkan mengganti mimpi atau menambah shift & job dadakan mulai sekarang."
            };

            OnMilestoneEvaluation?.Invoke(report);
            return report;
        }

        /// <summary>
        /// Urutan cek GDD 7: MimpiTercapai -> SelangkahLagi (>= 70%) -> ArahBaru (BelumTahu / rep >= 60) -> PulangSebentar.
        /// </summary>
        public EndingReport ResolveEnding(int buTiniRelation, float highestAlternateCareerReputation, float avgNpcRelation)
        {
            DreamProgressReport progress = EvaluateDreamProgress(activeDream, buTiniRelation);
            EndingType type;
            string title;
            string epilogue;

            if (progress.allRequirementsMet)
            {
                type = EndingType.MimpiTercapai;
                title = "Mimpi Tercapai";
                epilogue = $"Enam puluh hari di Kota Sumberasri terbayar. Kamu resmi mewujudkan {activeDream} bersama dukungan {progress.mentorName}.";
            }
            else if (activeDream != DreamType.BelumTahu && progress.overallPercent >= 70f)
            {
                type = EndingType.SelangkahLagi;
                title = "Selangkah Lagi";
                epilogue = $"Progresmu sudah {progress.overallPercent:0}%. Rencana lanjutan sudah siap — tinggal beberapa langkah lagi di Mode Bebas.";
            }
            else if (activeDream == DreamType.BelumTahu || highestAlternateCareerReputation >= 60f)
            {
                type = EndingType.ArahBaru;
                title = "Arah Baru";
                epilogue = "Perjalanan ini membuka jalan yang tak terduga. Reputasimu memberi pintu karier baru di Sumberasri.";
            }
            else
            {
                type = EndingType.PulangSebentar;
                title = "Pulang Sebentar";
                epilogue = "\"Coba dulu. Kalau capek, pulang juga tidak apa-apa.\" Kamu pulang sejenak untuk menata ulang — bukan game over.";
            }

            float health = statsManager != null ? statsManager.Health : 80f;
            string healthNote = health >= 70f
                ? "Kondisi fisikmu tetap terjaga sepanjang perantauan."
                : health >= 40f
                    ? "Tubuhmu mulai terasa lelah — ingat istirahat dan makan layak."
                    : "Kesehatanmu menurun drastis karena kerja terlalu keras.";

            string relNote = avgNpcRelation >= 60f
                ? "Warga Sumberasri mengenalmu sebagai pribadi hangat dan bisa dipercaya."
                : "Masih banyak cerita warga Sumberasri yang bisa kamu kenal lebih dekat.";

            _endingTriggered = true;
            _lastEnding = new EndingReport
            {
                endingType = type,
                activeDream = activeDream,
                progressPercent = progress.overallPercent,
                title = title,
                epilogue = epilogue,
                healthNote = healthNote,
                relationNote = relNote,
                freeModeUnlocked = true
            };

            OnEndingReached?.Invoke(_lastEnding);
            return _lastEnding;
        }

        /// <summary>
        /// P35 / GDD 7 — Mode Bebas terbuka setelah ending:
        /// hari terus berjalan melewati 60, keahlian bisa ke 100, dan mimpi lain tetap bisa dikejar.
        /// </summary>
        public bool EnterFreeMode()
        {
            if (!_endingTriggered) return false;
            _isFreeModeActive = true;
            OnFreeModeEntered?.Invoke();
            return true;
        }

        private int GetSkillLevel(SkillType skill) => statsManager != null ? statsManager.GetSkill(skill).level : 0;
    }
}
