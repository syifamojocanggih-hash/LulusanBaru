using System;
using UnityEngine;

namespace LulusanBaru.TimeSystem
{
    public class GameTimeManager : MonoBehaviour
    {
        private const int MinutesPerDay = 1440;
        private static readonly string[] DayNames =
        {
            "Senin", "Selasa", "Rabu", "Kamis", "Jumat", "Sabtu", "Minggu"
        };

        [SerializeField] private TimeConfigSO config;
        [SerializeField] private bool startPaused;

        private float _minuteAccumulator;
        private int _currentDay = 1;
        private int _currentMinuteOfDay = 360; // 06:00
        private bool _workedNightShiftToday;

        public int CurrentDay => _currentDay;
        public int CurrentMinuteOfDay => _currentMinuteOfDay;
        public int CurrentHour => _currentMinuteOfDay / 60;
        public int CurrentMinute => _currentMinuteOfDay % 60;
        public string FormattedTime => $"{CurrentHour:00}:{CurrentMinute:00}";
        public string DayOfWeekName => DayNames[(_currentDay - 1) % DayNames.Length];
        public bool IsWeekend => ((_currentDay - 1) % 7) >= 5;
        public bool IsRentDueDay => _currentDay > 1 && (_currentDay % RentIntervalDays) == 0;
        public bool IsPaused { get; set; }
        public bool WorkedNightShiftToday => _workedNightShiftToday;
        public ShiftType CurrentShift => config != null ? config.GetShiftAtHour(CurrentHour) : GetDefaultShift(CurrentHour);

        private float RealMinutesPerGameHour => config != null && config.realMinutesPerGameHour > 0.01f ? config.realMinutesPerGameHour : 15f;
        private int WakeUpHour => config != null ? Mathf.Clamp(config.wakeUpHour, 0, 23) : 6;
        private int RentIntervalDays => config != null && config.rentDueIntervalDays > 0 ? config.rentDueIntervalDays : 30;

        public event Action<int, int, int> OnTimeChanged; // (day, hour, minute)
        public event Action<int> OnNewDayStarted;         // (newDay)
        public event Action<ShiftType> OnShiftChanged;
        public event Action<SleepResult> OnSleepCompleted;

        private void Awake()
        {
            IsPaused = startPaused;
            _currentDay = config != null ? Mathf.Max(1, config.startDay) : 1;
            _currentMinuteOfDay = WakeUpHour * 60;
        }

        private void Update()
        {
            if (IsPaused)
            {
                return;
            }

            // 1 game hour (60 game min) = RealMinutesPerGameHour * 60 real seconds
            float gameMinutesPerRealSecond = 60f / (RealMinutesPerGameHour * 60f);
            _minuteAccumulator += Time.deltaTime * gameMinutesPerRealSecond;

            if (_minuteAccumulator >= 1f)
            {
                int wholeMinutes = Mathf.FloorToInt(_minuteAccumulator);
                _minuteAccumulator -= wholeMinutes;
                AdvanceMinutes(wholeMinutes);
            }
        }

        public void MarkNightShiftWorked()
        {
            _workedNightShiftToday = true;
        }

        public ShiftDefinition GetShiftDefinition(ShiftType shiftType)
        {
            if (config != null)
            {
                return config.GetShiftDefinition(shiftType);
            }

            return new ShiftDefinition
            {
                type = shiftType,
                wageMultiplier = shiftType == ShiftType.Malam ? 1.25f : (shiftType == ShiftType.Sore ? 1.10f : 1f),
                energyCostMultiplier = shiftType == ShiftType.Siang ? 1.10f : 1f,
                sleepRecoveryMultiplier = shiftType == ShiftType.Malam ? 0.60f : 1f
            };
        }

        public void AdvanceHours(float hours)
        {
            AdvanceMinutes(Mathf.RoundToInt(hours * 60f));
        }

        public void AdvanceMinutes(int minutes)
        {
            if (minutes <= 0)
            {
                return;
            }

            ShiftType prevShift = CurrentShift;
            int totalMinutes = _currentMinuteOfDay + minutes;
            int daysPassed = totalMinutes / MinutesPerDay;
            _currentMinuteOfDay = totalMinutes % MinutesPerDay;

            if (daysPassed > 0)
            {
                _currentDay += daysPassed;
                OnNewDayStarted?.Invoke(_currentDay);
            }

            ShiftType nextShift = CurrentShift;
            if (nextShift != prevShift)
            {
                OnShiftChanged?.Invoke(nextShift);
            }

            OnTimeChanged?.Invoke(_currentDay, CurrentHour, CurrentMinute);
        }

        /// <summary>
        /// F23 — Tunggu Sampai Jam: melompatkan jam tanpa mengubah energi/stres,
        /// berhenti otomatis bila predicate shouldInterrupt mengembalikan true.
        /// </summary>
        public bool WaitUntilHour(int targetHour, Func<int, int, bool> shouldInterruptAtHour = null)
        {
            int normalizedTarget = ((targetHour % 24) + 24) % 24;
            int targetMinuteOfDay = normalizedTarget * 60;

            int deltaMinutes = targetMinuteOfDay - _currentMinuteOfDay;
            if (deltaMinutes <= 0)
            {
                deltaMinutes += MinutesPerDay;
            }

            int remaining = deltaMinutes;
            while (remaining > 0)
            {
                int step = Mathf.Min(remaining, 60);
                AdvanceMinutes(step);
                remaining -= step;

                if (shouldInterruptAtHour != null && shouldInterruptAtHour(_currentDay, CurrentHour))
                {
                    return false; // Interrupted by event
                }
            }

            return true;
        }

        /// <summary>
        /// Tidur melompat ke pukul 06:00. Jika selesai shift malam, pemulihan tidur hanya 60%.
        /// </summary>
        public SleepResult SleepUntilMorning()
        {
            int prevDay = _currentDay;
            int wakeMinute = WakeUpHour * 60;

            if (_currentMinuteOfDay >= wakeMinute)
            {
                _currentDay += 1;
            }

            _currentMinuteOfDay = wakeMinute;
            _minuteAccumulator = 0f;

            var result = new SleepResult
            {
                previousDay = prevDay,
                newDay = _currentDay,
                wasAfterNightShift = _workedNightShiftToday,
                sleepRecoveryMultiplier = _workedNightShiftToday ? 0.60f : 1.00f
            };

            _workedNightShiftToday = false;

            if (_currentDay != prevDay)
            {
                OnNewDayStarted?.Invoke(_currentDay);
            }

            OnShiftChanged?.Invoke(CurrentShift);
            OnTimeChanged?.Invoke(_currentDay, CurrentHour, CurrentMinute);
            OnSleepCompleted?.Invoke(result);
            return result;
        }

        public void RestoreTimeState(int day, int minuteOfDay, bool workedNightShift)
        {
            _currentDay = Mathf.Max(1, day);
            _currentMinuteOfDay = Mathf.Clamp(minuteOfDay, 0, MinutesPerDay - 1);
            _workedNightShiftToday = workedNightShift;
            _minuteAccumulator = 0f;
            OnTimeChanged?.Invoke(_currentDay, CurrentHour, CurrentMinute);
            OnShiftChanged?.Invoke(CurrentShift);
        }

        private static ShiftType GetDefaultShift(int hour)
        {
            if (hour >= 6 && hour < 10) return ShiftType.Pagi;
            if (hour >= 11 && hour < 15) return ShiftType.Siang;
            if (hour >= 16 && hour < 20) return ShiftType.Sore;
            if (hour >= 21 || hour < 1) return ShiftType.Malam;
            return ShiftType.None;
        }
    }
}
