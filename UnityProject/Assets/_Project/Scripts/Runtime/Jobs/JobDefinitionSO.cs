using System;
using UnityEngine;
using LulusanBaru.Stats;

namespace LulusanBaru.Jobs
{
    public enum MinigamePattern
    {
        Urutan = 0,       // Dapur, bengkel
        Sortir = 1,       // Cuci piring, toko, admin
        RuteDanBeban = 2, // Kurir, kuli angkut, brosur
        PilihRespons = 3  // Toko, desain, tutor
    }

    [CreateAssetMenu(fileName = "Job_CuciPiring", menuName = "Lulusan Baru/Jobs/Job Definition")]
    public class JobDefinitionSO : ScriptableObject
    {
        public string jobId = "cuci_piring";
        public string displayName = "Cuci Piring";
        public string workplaceName = "Warung Makan Bu Tini";
        public int baseWageRp = 70000;
        public float baseEnergyCost = 30f;
        public float shiftDurationHours = 4f;
        public SkillType mainSkill = SkillType.Memasak;
        public SkillType subSkill = SkillType.Ketelitian;
        public MinigamePattern minigamePattern = MinigamePattern.Sortir;

        [Header("Requirements")]
        public int minMainSkillLevel;
        public int minPhysique;
        public bool requiresBicycle;
        public bool requiresLaptop;
        public bool isAdvancedJob;
    }

    [Serializable]
    public struct ShiftOutcome
    {
        public string jobId;
        public string jobTitle;
        public string workplaceName;
        public int shiftNumberToday;
        public float minigameScore;
        public float finalPerformance;
        public int wageEarnedRp;
        public int reputationDelta;
        public float mainXpGained;
        public float subXpGained;
        public bool wasFastCompleted;
    }
}
