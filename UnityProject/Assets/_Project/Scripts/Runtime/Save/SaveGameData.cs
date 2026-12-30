using System;
using System.Collections.Generic;
using LulusanBaru.CV;
using LulusanBaru.Stats;

namespace LulusanBaru.Save
{
    [Serializable]
    public class SaveGameData
    {
        public const int CurrentSchemaVersion = 1;

        public int schemaVersion = CurrentSchemaVersion;
        public int slotIndex;
        public string savedAtIso;

        // Time
        public int day = 1;
        public int minuteOfDay = 360;
        public bool workedNightShift;

        // Economy
        public int balanceRp = 500000;
        public int debtRp;
        public bool isInSharedRoom;
        public bool hasBicycle;
        public bool hasLaptop;

        // Stats
        public float energy = 100f;
        public float health = 80f;
        public float physique = 30f;
        public float stress = 10f;
        public int cumulativeFatigue;
        public int consecutiveWorkDays;
        public List<SkillRuntimeState> skills = new List<SkillRuntimeState>();

        // CV
        public CVProfile cvProfile = new CVProfile();
    }
}
