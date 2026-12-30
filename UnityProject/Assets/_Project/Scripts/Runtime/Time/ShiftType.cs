using System;

namespace LulusanBaru.TimeSystem
{
    public enum ShiftType
    {
        None = 0,
        Pagi = 1,   // 06:00 - 10:00 (Normal)
        Siang = 2,  // 11:00 - 15:00 (Normal, energy +10%)
        Sore = 3,   // 16:00 - 20:00 (+10% wage)
        Malam = 4   // 21:00 - 01:00 (+25% wage, sleep recovery 60%)
    }

    [Serializable]
    public struct ShiftDefinition
    {
        public ShiftType type;
        public int startHour;
        public int endHour;
        public float wageMultiplier;
        public float energyCostMultiplier;
        public float sleepRecoveryMultiplier;

        public bool ContainsHour(int hour)
        {
            if (startHour < endHour)
            {
                return hour >= startHour && hour < endHour;
            }
            // Wraps past midnight (e.g., 21:00 - 01:00)
            return hour >= startHour || hour < endHour;
        }
    }

    [Serializable]
    public struct SleepResult
    {
        public int previousDay;
        public int newDay;
        public bool wasAfterNightShift;
        public float sleepRecoveryMultiplier;
    }
}
