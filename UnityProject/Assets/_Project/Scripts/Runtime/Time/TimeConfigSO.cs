using UnityEngine;

namespace LulusanBaru.TimeSystem
{
    [CreateAssetMenu(fileName = "TimeConfig", menuName = "Lulusan Baru/Time/Time Config")]
    public class TimeConfigSO : ScriptableObject
    {
        [Header("Clock Scale (PRD F01 & GDD 3)")]
        [Tooltip("1 jam game = 15 menit nyata saat bebas (1 hari game = 6 jam nyata).")]
        public float realMinutesPerGameHour = 15f;
        public int wakeUpHour = 6;
        public int startDay = 1;
        public int rentDueIntervalDays = 30;

        [Header("Shift Definitions (GDD 3)")]
        public ShiftDefinition[] shifts = new ShiftDefinition[]
        {
            new ShiftDefinition
            {
                type = ShiftType.Pagi,
                startHour = 6,
                endHour = 10,
                wageMultiplier = 1.00f,
                energyCostMultiplier = 1.00f,
                sleepRecoveryMultiplier = 1.00f
            },
            new ShiftDefinition
            {
                type = ShiftType.Siang,
                startHour = 11,
                endHour = 15,
                wageMultiplier = 1.00f,
                energyCostMultiplier = 1.10f,
                sleepRecoveryMultiplier = 1.00f
            },
            new ShiftDefinition
            {
                type = ShiftType.Sore,
                startHour = 16,
                endHour = 20,
                wageMultiplier = 1.10f,
                energyCostMultiplier = 1.00f,
                sleepRecoveryMultiplier = 1.00f
            },
            new ShiftDefinition
            {
                type = ShiftType.Malam,
                startHour = 21,
                endHour = 1,
                wageMultiplier = 1.25f,
                energyCostMultiplier = 1.00f,
                sleepRecoveryMultiplier = 0.60f
            }
        };

        public ShiftDefinition GetShiftDefinition(ShiftType type)
        {
            if (shifts != null)
            {
                for (int i = 0; i < shifts.Length; i++)
                {
                    if (shifts[i].type == type)
                    {
                        return shifts[i];
                    }
                }
            }

            return new ShiftDefinition
            {
                type = ShiftType.None,
                wageMultiplier = 1f,
                energyCostMultiplier = 1f,
                sleepRecoveryMultiplier = 1f
            };
        }

        public ShiftType GetShiftAtHour(int hour)
        {
            if (shifts == null) return ShiftType.None;
            int normalized = ((hour % 24) + 24) % 24;
            for (int i = 0; i < shifts.Length; i++)
            {
                if (shifts[i].ContainsHour(normalized))
                {
                    return shifts[i].type;
                }
            }
            return ShiftType.None;
        }
    }
}
