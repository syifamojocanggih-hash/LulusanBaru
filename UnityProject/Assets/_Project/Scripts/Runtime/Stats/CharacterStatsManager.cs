using System;
using System.Collections.Generic;
using UnityEngine;

namespace LulusanBaru.Stats
{
    public class CharacterStatsManager : MonoBehaviour
    {
        [SerializeField] private StatsBalanceConfigSO config;

        private readonly Dictionary<SkillType, SkillRuntimeState> _skills = new Dictionary<SkillType, SkillRuntimeState>();
        private readonly List<StatChangeRecord> _dailyChanges = new List<StatChangeRecord>();

        public float Energy { get; private set; } = 100f;
        public float MaxEnergy { get; private set; } = 100f;
        public float Health { get; private set; } = 80f;
        public float Physique { get; private set; } = 30f;
        public float Stress { get; private set; } = 10f;
        public int CumulativeFatigue { get; private set; }
        public int ConsecutiveWorkDays { get; private set; }
        public int DaysWithoutExercise { get; private set; }
        public bool IsInSharedRoom { get; set; }

        public BodyShapeTier BodyShape =>
            Physique >= 70f ? BodyShapeTier.Berotot :
            Physique >= 35f ? BodyShapeTier.Biasa : BodyShapeTier.Kurus;

        public IReadOnlyList<StatChangeRecord> DailyChanges => _dailyChanges;

        public event Action OnStatsChanged;
        public event Action<SkillType, int> OnSkillLevelUp;

        private void Awake()
        {
            InitializeNewCharacter(EducationBackground.SMA_IPS);
        }

        public void InitializeNewCharacter(EducationBackground background)
        {
            Energy = config != null ? config.initialEnergy : 100f;
            MaxEnergy = 100f;
            Health = config != null ? config.initialHealth : 80f;
            Physique = config != null ? config.initialPhysique : 30f;
            Stress = config != null ? config.initialStress : 10f;
            CumulativeFatigue = 0;
            ConsecutiveWorkDays = 0;
            DaysWithoutExercise = 0;
            IsInSharedRoom = false;

            _skills.Clear();
            foreach (SkillType st in Enum.GetValues(typeof(SkillType)))
            {
                _skills[st] = new SkillRuntimeState { skillType = st };
            }

            // Bonus latar belakang SMA/SMK (GDD 2.4)
            switch (background)
            {
                case EducationBackground.SMA_IPA:
                    _skills[SkillType.Akademik].level = 10;
                    _skills[SkillType.Ketelitian].level = 5;
                    break;
                case EducationBackground.SMA_IPS:
                    _skills[SkillType.Akademik].level = 5;
                    _skills[SkillType.Komunikasi].level = 5;
                    break;
                case EducationBackground.SMK_TataBoga:
                    _skills[SkillType.Memasak].level = 10;
                    break;
                case EducationBackground.SMK_Otomotif:
                    _skills[SkillType.Mekanik].level = 10;
                    break;
                case EducationBackground.SMK_Multimedia:
                    _skills[SkillType.DesainKomputer].level = 10;
                    break;
            }

            _dailyChanges.Clear();
            OnStatsChanged?.Invoke();
        }

        public SkillRuntimeState GetSkill(SkillType skillType) => _skills[skillType];

        public float CalculateWorkEnergyCost(float baseCost, bool isSecondShift, float shiftEnergyMult = 1f)
        {
            float physiqueMult = 1.3f - (Physique / 200f);
            float secondShiftMult = isSecondShift ? 1.5f : 1f;
            return baseCost * physiqueMult * secondShiftMult * shiftEnergyMult;
        }

        public float CalculateWorkPerformance(SkillType mainSkill, float minigameScore0To100)
        {
            float skillScore = _skills[mainSkill].level;
            float perf = (0.40f * skillScore) + (0.25f * minigameScore0To100) + (0.20f * Health) + (0.15f * Energy);
            if (Stress > 70f)
            {
                perf -= 10f;
            }
            return Mathf.Clamp(perf, 0f, 100f);
        }

        public float GetDailyIllnessRisk()
        {
            if (Health >= 60f) return 0f;
            if (Health >= 40f) return 0.05f;
            return 0.20f;
        }

        public void ModifyEnergy(float delta, string reason)
        {
            float prev = Energy;
            Energy = Mathf.Clamp(Energy + delta, 0f, MaxEnergy);
            RecordChange("Energi", Energy - prev, reason);
            OnStatsChanged?.Invoke();
        }

        public void ModifyHealth(float delta, string reason)
        {
            float prev = Health;
            Health = Mathf.Clamp(Health + delta, 0f, 100f);
            RecordChange("Kesehatan", Health - prev, reason);
            OnStatsChanged?.Invoke();
        }

        public void ModifyPhysique(float delta, string reason)
        {
            float prev = Physique;
            Physique = Mathf.Clamp(Physique + delta, 0f, 100f);
            if (delta > 0f) DaysWithoutExercise = 0;
            RecordChange("Fisik", Physique - prev, reason);
            OnStatsChanged?.Invoke();
        }

        public void ModifyStress(float delta, string reason)
        {
            float prev = Stress;
            Stress = Mathf.Clamp(Stress + delta, 0f, 100f);
            RecordChange("Stres", Stress - prev, reason);
            OnStatsChanged?.Invoke();
        }

        public void SetMaxEnergyPenaltyForHunger(bool skippedMeal)
        {
            MaxEnergy = skippedMeal ? 70f : 100f;
            Energy = Mathf.Min(Energy, MaxEnergy);
        }

        public float AddSkillXp(SkillType skillType, XpSourceType source, float rawXp, string reason)
        {
            SkillRuntimeState state = _skills[skillType];
            SkillTierRule tier = GetTierRule(state.level);

            if (source == XpSourceType.SelfPractice && !tier.allowSelfPractice)
            {
                return 0f; // Di atas 50, latihan mandiri tidak lagi memberi XP (GDD 5.1)
            }

            float mult = state.dailyUsesToday == 0 ? 1f :
                         state.dailyUsesToday == 1 ? (config != null ? config.secondSameSkillMultiplier : 0.5f) :
                         (config != null ? config.thirdSameSkillMultiplier : 0f);

            float tiredThreshold = config != null ? config.tiredEnergyThreshold : 40f;
            float stressThreshold = config != null ? config.stressedXpThreshold : 60f;
            if (Energy < tiredThreshold || Stress > stressThreshold)
            {
                mult *= (config != null ? config.tiredOrStressedXpMultiplier : 0.5f);
            }

            float gained = rawXp * mult;
            state.dailyUsesToday++;
            state.daysUnused = 0;

            if (gained <= 0f)
            {
                return 0f;
            }

            state.currentXp += gained;
            RecordChange($"XP {skillType}", gained, reason);

            while (state.level < 100)
            {
                if (state.IsBlockedByExam)
                {
                    state.currentXp = 0f;
                    break;
                }

                int xpNeeded = GetTierRule(state.level).xpPerPoint;
                if (state.currentXp >= xpNeeded)
                {
                    state.currentXp -= xpNeeded;
                    state.level++;
                    OnSkillLevelUp?.Invoke(skillType, state.level);
                }
                else
                {
                    break;
                }
            }

            OnStatsChanged?.Invoke();
            return gained;
        }

        public bool CanTakeSkillExam(SkillType skillType, int currentDay, out int examFeeRp, out string blockReason)
        {
            SkillRuntimeState state = _skills[skillType];
            examFeeRp = 0;

            if (!state.IsBlockedByExam)
            {
                blockReason = "Belum mencapai batas ujian (24, 49, atau 74).";
                return false;
            }

            int cooldown = config != null ? config.examRetryCooldownDays : 7;
            if (currentDay - state.lastFailedExamDay < cooldown)
            {
                int remaining = cooldown - (currentDay - state.lastFailedExamDay);
                blockReason = $"Baru gagal ujian. Bisa mengulang dalam {remaining} hari.";
                return false;
            }

            examFeeRp = GetTierRule(state.level).examFeeRp;
            blockReason = string.Empty;
            return true;
        }

        public void CompleteSkillExam(SkillType skillType, int currentDay, bool passed)
        {
            SkillRuntimeState state = _skills[skillType];
            if (passed)
            {
                int nextTier = state.NextExamTargetLevel;
                if (nextTier > 0)
                {
                    state.passedExamTier = nextTier;
                    if (state.level < nextTier)
                    {
                        state.level = nextTier;
                        OnSkillLevelUp?.Invoke(skillType, state.level);
                    }
                    RecordChange($"Ujian {skillType}", 1f, $"Lulus ujian tingkat {nextTier}");
                }
            }
            else
            {
                state.lastFailedExamDay = currentDay;
                ModifyStress(5f, $"Gagal ujian {skillType}");
            }

            OnStatsChanged?.Invoke();
        }

        public void ProcessEndOfDay(int shiftsWorkedToday, bool exercisedToday, float sleepRecoveryMultiplier)
        {
            int maxFatigue = config != null ? config.maxCumulativeFatigue : 5;
            if (shiftsWorkedToday > 0) ConsecutiveWorkDays++;
            else ConsecutiveWorkDays = 0;

            if (shiftsWorkedToday >= 2) CumulativeFatigue = Mathf.Min(maxFatigue, CumulativeFatigue + 1);
            else CumulativeFatigue = Mathf.Max(0, CumulativeFatigue - 1);

            int stressThresholdDays = config != null ? config.consecutiveWorkStressThresholdDays : 5;
            if (ConsecutiveWorkDays > stressThresholdDays)
            {
                ModifyStress(config != null ? config.consecutiveWorkStressGain : 6f, "Kerja > 5 hari beruntun");
            }

            if (CumulativeFatigue >= 3)
            {
                ModifyHealth(-3f, "Lelah menumpuk tinggi");
            }

            if (Stress >= 75f) ModifyHealth(-5f, "Stres sangat tinggi (>= 75)");
            else if (Stress >= 50f) ModifyHealth(-2f, "Stres tinggi (>= 50)");

            // Penurunan fisik (7 hari tanpa aktivitas fisik)
            int physInterval = config != null ? config.physiqueDecayIntervalDays : 7;
            if (!exercisedToday)
            {
                DaysWithoutExercise++;
                if (DaysWithoutExercise >= physInterval)
                {
                    ModifyPhysique(-(config != null ? config.physiqueDecayAmount : 2f), "7 hari tanpa aktivitas fisik");
                    DaysWithoutExercise = 0;
                }
            }

            // Penurunan keahlian (14 hari tidak dipakai -> -1 per 7 hari, tidak di bawah tingkat ujian lulus)
            int graceDays = config != null ? config.skillDecayGraceDays : 14;
            int decayInterval = config != null ? config.skillDecayIntervalDays : 7;
            foreach (var kv in _skills)
            {
                SkillRuntimeState s = kv.Value;
                if (s.dailyUsesToday == 0)
                {
                    s.daysUnused++;
                    if (s.daysUnused >= graceDays && ((s.daysUnused - graceDays) % decayInterval == 0))
                    {
                        if (s.level > s.passedExamTier)
                        {
                            s.level--;
                            RecordChange($"Keahlian {s.skillType}", -1f, "Tidak dipakai 14+ hari");
                        }
                    }
                }
                s.dailyUsesToday = 0;
            }

            // Pemulihan tidur (GDD 4.1)
            float baseSleep = IsInSharedRoom
                ? (config != null ? config.sharedRoomSleepRecovery : 55f)
                : (config != null ? config.baseSleepRecovery : 70f);

            float sleepGain = baseSleep * sleepRecoveryMultiplier;
            if (Health < 40f) sleepGain -= (config != null ? config.lowHealthSleepPenalty : 15f);
            if (Stress >= 75f) sleepGain -= (config != null ? config.highStressSleepPenalty : 30f);
            else if (Stress >= 50f) sleepGain -= (config != null ? config.midStressSleepPenalty : 15f);
            sleepGain -= CumulativeFatigue * (config != null ? config.fatigueSleepPenaltyPerPoint : 6f);

            ModifyEnergy(Mathf.Max(10f, sleepGain), "Pemulihan tidur");
        }

        public void ClearDailyLog()
        {
            _dailyChanges.Clear();
        }

        public void RestoreStatsState(
            float energy,
            float maxEnergy,
            float health,
            float physique,
            float stress,
            int cumulativeFatigue,
            int consecutiveWorkDays,
            int daysWithoutExercise,
            bool isInSharedRoom,
            IReadOnlyList<SkillRuntimeState> savedSkills)
        {
            MaxEnergy = maxEnergy > 1f ? Mathf.Clamp(maxEnergy, 1f, 100f) : 100f;
            Energy = Mathf.Clamp(energy, 0f, MaxEnergy);
            Health = Mathf.Clamp(health, 0f, 100f);
            Physique = Mathf.Clamp(physique, 0f, 100f);
            Stress = Mathf.Clamp(stress, 0f, 100f);
            CumulativeFatigue = Mathf.Max(0, cumulativeFatigue);
            ConsecutiveWorkDays = Mathf.Max(0, consecutiveWorkDays);
            DaysWithoutExercise = Mathf.Max(0, daysWithoutExercise);
            IsInSharedRoom = isInSharedRoom;

            _skills.Clear();
            foreach (SkillType st in Enum.GetValues(typeof(SkillType)))
            {
                _skills[st] = new SkillRuntimeState { skillType = st };
            }

            if (savedSkills != null)
            {
                for (int i = 0; i < savedSkills.Count; i++)
                {
                    SkillRuntimeState src = savedSkills[i];
                    if (src == null) continue;
                    _skills[src.skillType] = new SkillRuntimeState
                    {
                        skillType = src.skillType,
                        level = Mathf.Clamp(src.level, 0, 100),
                        currentXp = Mathf.Max(0f, src.currentXp),
                        passedExamTier = src.passedExamTier,
                        daysUnused = Mathf.Max(0, src.daysUnused),
                        dailyUsesToday = Mathf.Max(0, src.dailyUsesToday),
                        lastFailedExamDay = src.lastFailedExamDay
                    };
                }
            }

            _dailyChanges.Clear();
            OnStatsChanged?.Invoke();
        }

        private SkillTierRule GetTierRule(int level)
        {
            if (config != null) return config.GetTierRule(level);
            if (level < 25) return new SkillTierRule { minLevel = 0, maxLevel = 24, xpPerPoint = 20, examTargetLevel = 25, examFeeRp = 100000, allowSelfPractice = true };
            if (level < 50) return new SkillTierRule { minLevel = 25, maxLevel = 49, xpPerPoint = 35, examTargetLevel = 50, examFeeRp = 250000, allowSelfPractice = true };
            if (level < 75) return new SkillTierRule { minLevel = 50, maxLevel = 74, xpPerPoint = 60, examTargetLevel = 75, examFeeRp = 500000, allowSelfPractice = false };
            return new SkillTierRule { minLevel = 75, maxLevel = 100, xpPerPoint = 100, examTargetLevel = -1, examFeeRp = 0, allowSelfPractice = false };
        }

        private void RecordChange(string statName, float delta, string reason)
        {
            if (Mathf.Abs(delta) > 0.001f)
            {
                _dailyChanges.Add(new StatChangeRecord(statName, delta, reason));
            }
        }
    }
}
