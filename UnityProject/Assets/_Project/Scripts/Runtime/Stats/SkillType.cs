using System;

namespace LulusanBaru.Stats
{
    public enum SkillType
    {
        Memasak = 0,
        Mekanik = 1,
        DesainKomputer = 2,
        Akademik = 3,
        Komunikasi = 4,
        Ketelitian = 5
    }

    public enum EducationBackground
    {
        SMA_IPA = 0,
        SMA_IPS = 1,
        SMK_TataBoga = 2,
        SMK_Otomotif = 3,
        SMK_Multimedia = 4
    }

    public enum XpSourceType
    {
        WorkMain = 0,
        WorkSub = 1,
        SelfPractice = 2,
        Course = 3,
        SideJob = 4
    }

    public enum BodyShapeTier
    {
        Kurus = 0,   // Fisik < 35
        Biasa = 1,   // Fisik 35..69
        Berotot = 2  // Fisik >= 70
    }

    [Serializable]
    public struct StatChangeRecord
    {
        public string statName;
        public float delta;
        public string reason;

        public StatChangeRecord(string statName, float delta, string reason)
        {
            this.statName = statName;
            this.delta = delta;
            this.reason = reason;
        }
    }

    [Serializable]
    public class SkillRuntimeState
    {
        public SkillType skillType;
        public int level;
        public float currentXp;
        public int passedExamTier;      // 0, 25, 50, 75
        public int daysUnused;
        public int dailyUsesToday;
        public int lastFailedExamDay = -999;

        public bool IsBlockedByExam =>
            (level == 24 && passedExamTier < 25) ||
            (level == 49 && passedExamTier < 50) ||
            (level == 74 && passedExamTier < 75);

        public int NextExamTargetLevel =>
            passedExamTier < 25 ? 25 :
            passedExamTier < 50 ? 50 :
            passedExamTier < 75 ? 75 : -1;
    }
}
