using System;
using System.Collections.Generic;
using UnityEngine;
using LulusanBaru.Stats;
using LulusanBaru.TimeSystem;

namespace LulusanBaru.Jobs
{
    public class WorkShiftManager : MonoBehaviour
    {
        public const int MaxShiftsPerDay = 2;
        public const int FastShiftUnlockCount = 5;
        public const float FastShiftDefaultScore = 75f;

        [SerializeField] private GameTimeManager timeManager;
        [SerializeField] private CharacterStatsManager statsManager;

        private int _shiftsWorkedToday;
        private readonly Dictionary<string, int> _highScoreCounts = new Dictionary<string, int>();
        private readonly Dictionary<string, float> _workplaceReputations = new Dictionary<string, float>();

        public int ShiftsWorkedToday => _shiftsWorkedToday;
        public event Action<ShiftOutcome> OnShiftCompleted;

        public void ResetDailyShiftCount()
        {
            _shiftsWorkedToday = 0;
        }

        public void RestoreDailyShiftCount(int count)
        {
            _shiftsWorkedToday = Mathf.Clamp(count, 0, MaxShiftsPerDay);
        }

        public float GetWorkplaceReputation(string workplaceName)
        {
            return _workplaceReputations.TryGetValue(workplaceName, out float rep) ? rep : 50f;
        }

        public float AdjustWorkplaceReputation(string workplaceName, float delta)
        {
            if (string.IsNullOrWhiteSpace(workplaceName)) return 50f;
            float updated = Mathf.Clamp(GetWorkplaceReputation(workplaceName) + delta, 0f, 100f);
            _workplaceReputations[workplaceName] = updated;
            return updated;
        }

        public bool CanFastCompleteJob(string jobId)
        {
            return _highScoreCounts.TryGetValue(jobId, out int count) && count >= FastShiftUnlockCount;
        }

        public bool CanMeetAdvancedRequirements(
            JobDefinitionSO job,
            int completedCategoryShifts,
            bool hasRecommendation,
            bool hasBicycle,
            bool hasLaptop,
            out string blockReason)
        {
            if (job == null)
            {
                blockReason = "Data pekerjaan belum dipilih.";
                return false;
            }

            if (statsManager != null)
            {
                if (statsManager.GetSkill(job.mainSkill).level < job.minMainSkillLevel)
                {
                    blockReason = $"Butuh {job.mainSkill} minimal {job.minMainSkillLevel}.";
                    return false;
                }
                if (statsManager.Physique < job.minPhysique)
                {
                    blockReason = $"Butuh Fisik minimal {job.minPhysique}.";
                    return false;
                }
                if (job.jobId == "tutor_les" && statsManager.GetSkill(SkillType.Komunikasi).level < 10)
                {
                    blockReason = "Butuh Komunikasi minimal 10 untuk Tutor Les.";
                    return false;
                }
            }

            if (job.requiresBicycle && !hasBicycle)
            {
                blockReason = "Wajib punya sepeda bekas.";
                return false;
            }
            if (job.requiresLaptop && !hasLaptop)
            {
                blockReason = "Wajib punya laptop bekas.";
                return false;
            }
            if (job.minCategoryShiftsRequired > 0 && completedCategoryShifts < job.minCategoryShiftsRequired)
            {
                blockReason = $"Butuh minimal {job.minCategoryShiftsRequired} shift {job.jobCategory} (saat ini {completedCategoryShifts}).";
                return false;
            }
            if (job.requiresRecommendation && !hasRecommendation)
            {
                blockReason = "Butuh surat rekomendasi dari bos.";
                return false;
            }

            blockReason = string.Empty;
            return true;
        }

        public bool CanStartShift(JobDefinitionSO job, out string blockReason)
        {
            if (job == null)
            {
                blockReason = "Data pekerjaan belum dipilih.";
                return false;
            }

            if (_shiftsWorkedToday >= MaxShiftsPerDay)
            {
                blockReason = "Maksimal 2 shift per hari (GDD 6.1).";
                return false;
            }

            bool isSecond = _shiftsWorkedToday == 1;
            ShiftType currentShift = timeManager != null ? timeManager.CurrentShift : ShiftType.Pagi;
            ShiftDefinition shiftDef = timeManager != null ? timeManager.GetShiftDefinition(currentShift) : new ShiftDefinition { energyCostMultiplier = 1f, wageMultiplier = 1f };

            if (statsManager != null)
            {
                float reqEnergy = statsManager.CalculateWorkEnergyCost(job.baseEnergyCost, isSecond, shiftDef.energyCostMultiplier);
                if (statsManager.Energy < reqEnergy)
                {
                    blockReason = $"Energi tidak cukup (butuh {reqEnergy:0}, tersedia {statsManager.Energy:0}).";
                    return false;
                }

                if (statsManager.Physique < job.minPhysique)
                {
                    blockReason = $"Butuh Fisik minimal {job.minPhysique}.";
                    return false;
                }

                if (statsManager.GetSkill(job.mainSkill).level < job.minMainSkillLevel)
                {
                    blockReason = $"Butuh {job.mainSkill} minimal {job.minMainSkillLevel}.";
                    return false;
                }
            }

            blockReason = string.Empty;
            return true;
        }

        public ShiftOutcome CompleteShift(JobDefinitionSO job, float minigameScore0To100, bool fastCompleted = false)
        {
            bool isSecond = _shiftsWorkedToday == 1;
            ShiftType shiftType = timeManager != null ? timeManager.CurrentShift : ShiftType.Pagi;
            ShiftDefinition shiftDef = timeManager != null
                ? timeManager.GetShiftDefinition(shiftType)
                : new ShiftDefinition { wageMultiplier = 1f, energyCostMultiplier = 1f };

            float score = fastCompleted ? FastShiftDefaultScore : Mathf.Clamp(minigameScore0To100, 0f, 100f);
            float perf = statsManager != null
                ? statsManager.CalculateWorkPerformance(job.mainSkill, score)
                : score;

            float energyCost = statsManager != null
                ? statsManager.CalculateWorkEnergyCost(job.baseEnergyCost, isSecond, shiftDef.energyCostMultiplier)
                : job.baseEnergyCost;

            if (statsManager != null)
            {
                statsManager.ModifyEnergy(-energyCost, $"Kerja {job.displayName}");
                if (isSecond)
                {
                    statsManager.ModifyStress(12f, "Shift kedua di hari yang sama");
                }
                if (job.physiqueGainPerShift > 0f)
                {
                    statsManager.ModifyPhysique(job.physiqueGainPerShift, $"Kerja lapangan {job.displayName}");
                }
                if (Mathf.Abs(job.healthDeltaPerShift) > 0.001f)
                {
                    statsManager.ModifyHealth(job.healthDeltaPerShift, $"Efek kerja {job.displayName}");
                }
            }

            // Upah (range untuk proyek lepas seperti Desainer Lepas Rp90k-250k) + bonus kinerja & pengali shift
            float basePay = job.maxWageRp > job.baseWageRp
                ? Mathf.Lerp(job.baseWageRp, job.maxWageRp, Mathf.Clamp01(perf / 100f))
                : job.baseWageRp;
            float perfWageMult = perf >= 80f ? 1.15f : 1.0f;
            int wageEarned = Mathf.RoundToInt(basePay * shiftDef.wageMultiplier * perfWageMult);

            int repDelta = perf >= 80f ? 3 : (perf >= 50f ? 1 : -2);
            float curRep = GetWorkplaceReputation(job.workplaceName);
            _workplaceReputations[job.workplaceName] = Mathf.Clamp(curRep + repDelta, 0f, 100f);

            if (!fastCompleted && score >= 80f)
            {
                _highScoreCounts[job.jobId] = (_highScoreCounts.TryGetValue(job.jobId, out int c) ? c : 0) + 1;
            }

            float mainXp = statsManager != null
                ? statsManager.AddSkillXp(job.mainSkill, XpSourceType.WorkMain, 12f, $"Shift {job.displayName}")
                : 12f;
            float subXp = statsManager != null
                ? statsManager.AddSkillXp(job.subSkill, XpSourceType.WorkSub, 4f, $"Shift {job.displayName}")
                : 4f;

            _shiftsWorkedToday++;

            if (timeManager != null)
            {
                if (shiftType == ShiftType.Malam)
                {
                    timeManager.MarkNightShiftWorked();
                }
                timeManager.AdvanceHours(job.shiftDurationHours);
            }

            var outcome = new ShiftOutcome
            {
                jobId = job.jobId,
                jobTitle = job.displayName,
                workplaceName = job.workplaceName,
                shiftNumberToday = _shiftsWorkedToday,
                minigameScore = score,
                finalPerformance = perf,
                wageEarnedRp = wageEarned,
                reputationDelta = repDelta,
                mainXpGained = mainXp,
                subXpGained = subXp,
                wasFastCompleted = fastCompleted
            };

            OnShiftCompleted?.Invoke(outcome);
            return outcome;
        }
    }
}
