using System;
using System.Collections.Generic;
using UnityEngine;
using LulusanBaru.CV;
using LulusanBaru.Economy;
using LulusanBaru.Jobs;
using LulusanBaru.Save;
using LulusanBaru.Stats;
using LulusanBaru.TimeSystem;

namespace LulusanBaru.Core
{
    /// <summary>
    /// Penghubung utama siklus permainan (P07-P15, P20, P21, P25, P36) agar setiap event
    /// berjalan dalam urutan deterministik (upah shift -> bayar, tidur -> lapar -> end-of-day -> reset -> kos -> autosave).
    /// </summary>
    public class GameLoopCoordinator : MonoBehaviour
    {
        [SerializeField] private GameTimeManager timeManager;
        [SerializeField] private CharacterStatsManager statsManager;
        [SerializeField] private EconomyManager economyManager;
        [SerializeField] private WorkShiftManager shiftManager;
        [SerializeField] private DishwashingMinigameController dishwashingMinigame;
        [SerializeField] private SideJobManager sideJobManager;
        [SerializeField] private AutoCVManager cvManager;
        [SerializeField] private JobApplicationManager applicationManager;
        [SerializeField] private SimplePhoneController phoneController;
        [SerializeField] private SaveLoadManager saveLoadManager;
        [SerializeField] private CourseAndExamManager courseManager;
        [SerializeField] private AgendaManager agendaManager;
        [SerializeField] private JobDefinitionSO defaultDishwashingJob;

        private bool _exercisedToday;
        private int _lastRentCheckedDay = -1;
        private bool _processingSleep;
        private readonly List<StatChangeRecord> _lastDailySummary = new List<StatChangeRecord>();
        private string _lastStatusMessage = "Selamat datang di Kota Sumberasri!";

        public bool ExercisedToday => _exercisedToday;
        public string LastStatusMessage => _lastStatusMessage;
        public IReadOnlyList<StatChangeRecord> LastDailySummary => _lastDailySummary;
        public GameTimeManager TimeManager => timeManager;
        public CharacterStatsManager StatsManager => statsManager;
        public EconomyManager EconomyManager => economyManager;
        public WorkShiftManager ShiftManager => shiftManager;
        public DishwashingMinigameController DishwashingMinigame => dishwashingMinigame;
        public SideJobManager SideJobManager => sideJobManager;
        public AutoCVManager CVManager => cvManager;
        public JobApplicationManager ApplicationManager => applicationManager;
        public SimplePhoneController PhoneController => phoneController;
        public SaveLoadManager SaveLoadManager => saveLoadManager;
        public CourseAndExamManager CourseManager => courseManager;
        public AgendaManager AgendaManager => agendaManager;
        public JobDefinitionSO DefaultDishwashingJob => defaultDishwashingJob;

        public event Action<string> OnStatusMessage;

        private void OnEnable()
        {
            if (saveLoadManager != null)
            {
                saveLoadManager.SetAutosaveOnSleep(false);
            }
            if (shiftManager != null)
            {
                shiftManager.OnShiftCompleted += HandleShiftCompleted;
            }
            if (timeManager != null)
            {
                timeManager.OnNewDayStarted += HandleNewDayStarted;
                timeManager.OnSleepCompleted += HandleSleepCompleted;
            }
            if (dishwashingMinigame != null)
            {
                dishwashingMinigame.OnMinigameFinished += HandleDishwashingFinished;
            }
            if (agendaManager != null)
            {
                agendaManager.OnReminderTriggered += HandleReminderTriggered;
            }
            if (economyManager != null)
            {
                economyManager.OnRentStatusChanged += SetStatus;
            }
        }

        private void OnDisable()
        {
            if (shiftManager != null)
            {
                shiftManager.OnShiftCompleted -= HandleShiftCompleted;
            }
            if (timeManager != null)
            {
                timeManager.OnNewDayStarted -= HandleNewDayStarted;
                timeManager.OnSleepCompleted -= HandleSleepCompleted;
            }
            if (dishwashingMinigame != null)
            {
                dishwashingMinigame.OnMinigameFinished -= HandleDishwashingFinished;
            }
            if (agendaManager != null)
            {
                agendaManager.OnReminderTriggered -= HandleReminderTriggered;
            }
            if (economyManager != null)
            {
                economyManager.OnRentStatusChanged -= SetStatus;
            }
        }

        public void SetStatus(string msg)
        {
            _lastStatusMessage = msg;
            OnStatusMessage?.Invoke(msg);
        }

        public void DoEat(MealTier tier)
        {
            if (economyManager == null || timeManager == null) return;
            if (economyManager.BuyMeal(timeManager.CurrentDay, tier))
            {
                SetStatus($"Makan ({tier}) selesai.");
            }
            else
            {
                SetStatus($"Saldo tidak cukup untuk makan {tier}.");
            }
        }

        public void DoSelfPractice(SkillType skill)
        {
            if (statsManager == null || timeManager == null) return;
            if (statsManager.Energy < 20f)
            {
                SetStatus("Energi tidak cukup untuk latihan mandiri (butuh 20).");
                return;
            }

            statsManager.ModifyEnergy(-20f, $"Latihan mandiri {skill}");
            float gained = statsManager.AddSkillXp(skill, XpSourceType.SelfPractice, 10f, $"Latihan mandiri {skill}");
            timeManager.AdvanceHours(4f);
            SetStatus(gained > 0f
                ? $"Latihan {skill} selesai (+{gained:0.#} XP)."
                : $"Latihan mandiri {skill} tidak menambah XP di atas level 50 (ikut kerja/kursus).");
        }

        public void DoExercise()
        {
            if (statsManager == null || timeManager == null) return;
            if (statsManager.Energy < 25f)
            {
                SetStatus("Energi tidak cukup untuk olahraga (butuh 25).");
                return;
            }

            float physGain = statsManager.Physique < 50f ? 3f : (statsManager.Physique < 75f ? 2f : 1f);
            statsManager.ModifyEnergy(-25f, "Olahraga");
            statsManager.ModifyPhysique(physGain, "Olahraga");
            statsManager.ModifyStress(-3f, "Olahraga");
            _exercisedToday = true;
            timeManager.AdvanceHours(4f);
            SetStatus($"Olahraga selesai (Fisik +{physGain:0}, Stres -3).");
        }

        public void DoRestOrHobby()
        {
            if (statsManager == null || timeManager == null) return;
            statsManager.ModifyEnergy(15f, "Istirahat / hobi");
            statsManager.ModifyStress(-8f, "Istirahat / hobi");
            timeManager.AdvanceHours(4f);
            SetStatus("Istirahat selesai (Energi +15, Stres -8).");
        }

        public void DoSleep()
        {
            if (timeManager == null) return;
            _processingSleep = true;
            try
            {
                timeManager.SleepUntilMorning();
            }
            finally
            {
                _processingSleep = false;
            }
        }

        public void DoWaitUntilHour(int targetHour)
        {
            if (timeManager == null) return;
            timeManager.WaitUntilHour(targetHour);
            SetStatus($"Menunggu sampai pukul {timeManager.FormattedTime}.");
        }

        public void DoPayRent()
        {
            if (economyManager == null || timeManager == null) return;
            if (economyManager.TryPayRent(timeManager.CurrentDay))
            {
                SetStatus("Sewa kos berhasil dibayar.");
            }
            else
            {
                SetStatus("Saldo belum cukup untuk membayar kos.");
            }
        }

        public void DoBuyBicycle()
        {
            if (economyManager == null || timeManager == null) return;
            SetStatus(economyManager.TryBuyBicycle(timeManager.CurrentDay)
                ? "Sepeda bekas dibeli! Energi perjalanan berkurang setengah."
                : "Saldo belum cukup untuk sepeda bekas (Rp400.000).");
        }

        public void DoBuyLaptop()
        {
            if (economyManager == null || timeManager == null) return;
            SetStatus(economyManager.TryBuyLaptop(timeManager.CurrentDay)
                ? "Laptop bekas dibeli! Job desainer lepas siap dikejar."
                : "Saldo belum cukup untuk laptop bekas (Rp600.000).");
        }

        public void DoCompleteQuickShift(JobDefinitionSO job, float score0To100, bool fastComplete = false)
        {
            if (shiftManager == null || job == null) return;
            if (!shiftManager.CanStartShift(job, out string reason))
            {
                SetStatus(reason);
                return;
            }

            ShiftOutcome outcome = shiftManager.CompleteShift(job, score0To100, fastComplete);
            SetStatus($"Shift {outcome.jobTitle} selesai! +Rp{outcome.wageEarnedRp:N0}, Kinerja {outcome.finalPerformance:0}.");
        }

        private void HandleShiftCompleted(ShiftOutcome outcome)
        {
            if (economyManager != null && timeManager != null)
            {
                economyManager.AddIncome(timeManager.CurrentDay, outcome.wageEarnedRp, "Gaji Shift", $"{outcome.jobTitle} ({outcome.workplaceName})");
            }
        }

        private void HandleDishwashingFinished(float score)
        {
            if (defaultDishwashingJob != null && shiftManager != null)
            {
                DoCompleteQuickShift(defaultDishwashingJob, score, fastComplete: false);
            }
        }

        private void HandleNewDayStarted(int newDay)
        {
            if (_processingSleep) return;

            CheckRentOnce(newDay);
            if (shiftManager != null) shiftManager.ResetDailyShiftCount();
            if (sideJobManager != null) sideJobManager.ResetDailySideJobs();
            _exercisedToday = false;
        }

        private void HandleSleepCompleted(SleepResult result)
        {
            int shiftsWorked = shiftManager != null ? shiftManager.ShiftsWorkedToday : 0;

            if (economyManager != null)
            {
                economyManager.ApplyEndOfDayHungerPenaltyIfNeeded();
            }

            if (statsManager != null)
            {
                statsManager.ProcessEndOfDay(shiftsWorked, _exercisedToday, result.sleepRecoveryMultiplier);
                _lastDailySummary.Clear();
                _lastDailySummary.AddRange(statsManager.DailyChanges);
                statsManager.ClearDailyLog();
            }

            if (shiftManager != null) shiftManager.ResetDailyShiftCount();
            if (sideJobManager != null) sideJobManager.ResetDailySideJobs();
            _exercisedToday = false;

            if (result.newDay != result.previousDay)
            {
                CheckRentOnce(result.newDay);
            }

            if (saveLoadManager != null)
            {
                saveLoadManager.SaveSlot(SaveLoadManager.AutosaveSlot);
            }

            string nightNote = result.wasAfterNightShift ? " (setelah shift malam, pemulihan 60%)" : string.Empty;
            SetStatus($"Hari {result.newDay} dimulai{nightNote}. Autosave tersimpan.");
        }

        private void CheckRentOnce(int day)
        {
            if (economyManager == null || _lastRentCheckedDay == day) return;
            _lastRentCheckedDay = day;
            economyManager.CheckRentDueOnNewDay(day);

            if (economyManager.IsRentPending && agendaManager != null)
            {
                agendaManager.AddEntry(
                    $"rent_day_{day}",
                    day,
                    9,
                    1,
                    $"Jatuh Tempo Kos Rp{economyManager.CurrentRentAmountRp:N0}",
                    AgendaCategory.Tagihan,
                    economyManager.CurrentRentAmountRp,
                    0f);
            }
        }

        private void HandleReminderTriggered(AgendaEntry entry, string message)
        {
            SetStatus(message);
        }
    }
}
