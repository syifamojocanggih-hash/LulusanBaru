using System;
using System.Collections.Generic;
using LulusanBaru.Stats;

namespace LulusanBaru.CV
{
    public enum WorkExitType
    {
        Aktif = 0,
        KeluarBaik = 1,
        KeluarMendadak = 2,
        Dipecat = 3
    }

    [Serializable]
    public class CVWorkEntry
    {
        public string jobId;
        public string positionTitle;
        public string workplaceName;
        public int totalShifts;
        public float averagePerformance;
        public WorkExitType exitType = WorkExitType.Aktif;
    }

    [Serializable]
    public class CVProfile
    {
        public string playerName = "Raka";
        public EducationBackground education = EducationBackground.SMA_IPS;
        public List<CVWorkEntry> workHistory = new List<CVWorkEntry>();
        public List<string> evidenceTags = new List<string>();
        public List<string> certificates = new List<string>();
        public List<string> recommendations = new List<string>();
    }
}
