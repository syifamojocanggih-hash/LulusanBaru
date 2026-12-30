using System;
using UnityEngine;

namespace LulusanBaru.Stats
{
    [Serializable]
    public struct SkillTierRule
    {
        public int minLevel;
        public int maxLevel;
        public int xpPerPoint;
        public int examTargetLevel;
        public int examFeeRp;
        public bool allowSelfPractice;
    }

    [CreateAssetMenu(fileName = "StatsBalanceConfig", menuName = "Lulusan Baru/Stats/Stats Balance Config")]
    public class StatsBalanceConfigSO : ScriptableObject
    {
        [Header("Initial Stats (GDD 4)")]
        public float initialEnergy = 100f;
        public float initialHealth = 80f;
        public float initialPhysique = 30f;
        public float initialStress = 10f;

        [Header("Energy & Sleep Formulas (GDD 4.1)")]
        public float baseSleepRecovery = 70f;
        public float sharedRoomSleepRecovery = 55f;
        public float lowHealthSleepPenalty = 15f;
        public float midStressSleepPenalty = 15f;
        public float highStressSleepPenalty = 30f;
        public float fatigueSleepPenaltyPerPoint = 6f;

        [Header("Fatigue, Stress & Decay (GDD 4.1 & 5.1)")]
        public int maxCumulativeFatigue = 5;
        public int consecutiveWorkStressThresholdDays = 5;
        public float consecutiveWorkStressGain = 6f;
        public int physiqueDecayIntervalDays = 7;
        public float physiqueDecayAmount = 2f;
        public int skillDecayGraceDays = 14;
        public int skillDecayIntervalDays = 7;
        public int examRetryCooldownDays = 7;

        [Header("XP Rules (GDD 5.1)")]
        public float tiredEnergyThreshold = 40f;
        public float stressedXpThreshold = 60f;
        public float tiredOrStressedXpMultiplier = 0.5f;
        public float secondSameSkillMultiplier = 0.5f;
        public float thirdSameSkillMultiplier = 0.0f;

        public SkillTierRule[] skillTiers = new SkillTierRule[]
        {
            new SkillTierRule { minLevel = 0,  maxLevel = 24,  xpPerPoint = 20,  examTargetLevel = 25, examFeeRp = 100000, allowSelfPractice = true },
            new SkillTierRule { minLevel = 25, maxLevel = 49,  xpPerPoint = 35,  examTargetLevel = 50, examFeeRp = 250000, allowSelfPractice = true },
            new SkillTierRule { minLevel = 50, maxLevel = 74,  xpPerPoint = 60,  examTargetLevel = 75, examFeeRp = 500000, allowSelfPractice = false },
            new SkillTierRule { minLevel = 75, maxLevel = 100, xpPerPoint = 100, examTargetLevel = -1, examFeeRp = 0,      allowSelfPractice = false }
        };

        public SkillTierRule GetTierRule(int level)
        {
            if (skillTiers != null)
            {
                for (int i = 0; i < skillTiers.Length; i++)
                {
                    if (level >= skillTiers[i].minLevel && level <= skillTiers[i].maxLevel)
                    {
                        return skillTiers[i];
                    }
                }
            }
            return new SkillTierRule { minLevel = 0, maxLevel = 100, xpPerPoint = 20, examTargetLevel = -1, examFeeRp = 0, allowSelfPractice = true };
        }
    }
}
