using System;
using System.Collections.Generic;

namespace LulusanBaru.Dreams
{
    public enum DreamType
    {
        BelumTahu = 0,
        WarungSendiri = 1,
        BengkelKecil = 2,
        DesainerLepas = 3,
        KuliahMandiri = 4
    }

    public enum EndingType
    {
        MimpiTercapai = 0,
        SelangkahLagi = 1,
        ArahBaru = 2,
        PulangSebentar = 3
    }

    public enum BusinessType
    {
        Warung = 0,
        Bengkel = 1,
        StudioDesain = 2
    }

    [Serializable]
    public struct DreamRequirementCheck
    {
        public string label;
        public float currentValue;
        public float targetValue;
        public float progress0To100;

        public DreamRequirementCheck(string label, float current, float target)
        {
            this.label = label;
            this.currentValue = current;
            this.targetValue = target;
            this.progress0To100 = target <= 0f ? (current > 0f ? 100f : 0f) : Math.Min(100f, Math.Max(0f, (current / target) * 100f));
        }
    }

    [Serializable]
    public class DreamProgressReport
    {
        public DreamType dream;
        public string mentorName;
        public float overallPercent;
        public bool allRequirementsMet;
        public List<DreamRequirementCheck> checks = new List<DreamRequirementCheck>();
    }

    [Serializable]
    public class MilestoneEvaluationReport
    {
        public int evaluationDay;
        public DreamProgressReport dreamProgress;
        public bool canSwitchDream;
        public string headline;
        public string recommendation;
    }

    [Serializable]
    public class EndingReport
    {
        public EndingType endingType;
        public DreamType activeDream;
        public float progressPercent;
        public string title;
        public string epilogue;
        public string healthNote;
        public string relationNote;
        public bool freeModeUnlocked;
    }

    [Serializable]
    public class BusinessProgressState
    {
        public BusinessType businessType;
        public int stage; // 0..3
        public int totalCostRp;
        public int totalPaidRp;
        public SkillSummary skillRequirement;
    }

    [Serializable]
    public struct SkillSummary
    {
        public int stage1Skill;
        public int stage2Skill;
        public int stage3Skill;

        public SkillSummary(int s1, int s2, int s3)
        {
            stage1Skill = s1;
            stage2Skill = s2;
            stage3Skill = s3;
        }
    }
}
