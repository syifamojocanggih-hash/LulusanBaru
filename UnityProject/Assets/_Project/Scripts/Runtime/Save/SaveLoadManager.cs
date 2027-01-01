using System;
using System.IO;
using UnityEngine;
using LulusanBaru.CV;
using LulusanBaru.Economy;
using LulusanBaru.Jobs;
using LulusanBaru.Stats;
using LulusanBaru.TimeSystem;

namespace LulusanBaru.Save
{
    /// <summary>
    /// P13 / F08 — Save/Load berversi (slot 0 = Autosave saat tidur, slot 1-3 = Manual)
    /// dengan atomic write + cadangan otomatis (.bak) anti-korup.
    /// </summary>
    public class SaveLoadManager : MonoBehaviour
    {
        public const int AutosaveSlot = 0;
        public const int MaxManualSlots = 3;

        [SerializeField] private GameTimeManager timeManager;
        [SerializeField] private CharacterStatsManager statsManager;
        [SerializeField] private EconomyManager economyManager;
        [SerializeField] private WorkShiftManager shiftManager;
        [SerializeField] private AutoCVManager cvManager;
        [SerializeField] private bool autosaveOnSleep = true;

        public event Action<int, bool> OnSaveCompleted; // (slot, success)
        public event Action<int, bool> OnLoadCompleted; // (slot, success)

        private string _saveRootOverride;
        private string SaveRootDir => string.IsNullOrEmpty(_saveRootOverride)
            ? Path.Combine(Application.persistentDataPath, "Saves")
            : _saveRootOverride;

        public void SetSaveRootDirectory(string path)
        {
            _saveRootOverride = path;
        }

        public bool AutosaveOnSleep => autosaveOnSleep;

        public void SetAutosaveOnSleep(bool enabled)
        {
            if (autosaveOnSleep == enabled) return;
            autosaveOnSleep = enabled;
            if (!isActiveAndEnabled || timeManager == null) return;

            timeManager.OnSleepCompleted -= HandleSleepCompleted;
            if (autosaveOnSleep)
            {
                timeManager.OnSleepCompleted += HandleSleepCompleted;
            }
        }

        private void OnEnable()
        {
            if (timeManager != null && autosaveOnSleep)
            {
                timeManager.OnSleepCompleted += HandleSleepCompleted;
            }
        }

        private void OnDisable()
        {
            if (timeManager != null)
            {
                timeManager.OnSleepCompleted -= HandleSleepCompleted;
            }
        }

        public string GetSlotPath(int slotIndex) => Path.Combine(SaveRootDir, $"save_slot_{slotIndex}.json");
        public string GetBackupPath(int slotIndex) => Path.Combine(SaveRootDir, $"save_slot_{slotIndex}.bak");

        public bool SlotExists(int slotIndex)
        {
            return File.Exists(GetSlotPath(slotIndex)) || File.Exists(GetBackupPath(slotIndex));
        }

        public bool SaveSlot(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex > MaxManualSlots)
            {
                Debug.LogError($"[SaveLoad] Slot tidak valid: {slotIndex}");
                return false;
            }

            string targetPath = GetSlotPath(slotIndex);
            string tempPath = targetPath + ".tmp";
            try
            {
                Directory.CreateDirectory(SaveRootDir);
                SaveGameData data = CaptureCurrentState(slotIndex);
                string json = JsonUtility.ToJson(data, prettyPrint: true);

                string backupPath = GetBackupPath(slotIndex);

                File.WriteAllText(tempPath, json);

                if (File.Exists(targetPath))
                {
                    File.Copy(targetPath, backupPath, overwrite: true);
                    File.Delete(targetPath);
                }

                File.Move(tempPath, targetPath);
                OnSaveCompleted?.Invoke(slotIndex, true);
                return true;
            }
            catch (Exception ex)
            {
                if (File.Exists(tempPath))
                {
                    try { File.Delete(tempPath); } catch { /* ignore cleanup error */ }
                }
                Debug.LogError($"[SaveLoad] Gagal menyimpan slot {slotIndex}: {ex.Message}");
                OnSaveCompleted?.Invoke(slotIndex, false);
                return false;
            }
        }

        public bool LoadSlot(int slotIndex)
        {
            string primaryPath = GetSlotPath(slotIndex);
            string backupPath = GetBackupPath(slotIndex);

            SaveGameData data = TryReadAndValidate(primaryPath);
            if (data == null && File.Exists(backupPath))
            {
                Debug.LogWarning($"[SaveLoad] File utama slot {slotIndex} rusak/hilang, memuat cadangan (.bak).");
                data = TryReadAndValidate(backupPath);
            }

            if (data == null)
            {
                OnLoadCompleted?.Invoke(slotIndex, false);
                return false;
            }

            ApplyState(data);
            OnLoadCompleted?.Invoke(slotIndex, true);
            return true;
        }

        private SaveGameData CaptureCurrentState(int slotIndex)
        {
            var data = new SaveGameData
            {
                schemaVersion = SaveGameData.CurrentSchemaVersion,
                slotIndex = slotIndex,
                savedAtIso = DateTime.UtcNow.ToString("o")
            };

            if (timeManager != null)
            {
                data.day = timeManager.CurrentDay;
                data.minuteOfDay = timeManager.CurrentMinuteOfDay;
                data.workedNightShift = timeManager.WorkedNightShiftToday;
            }

            if (economyManager != null)
            {
                data.balanceRp = economyManager.BalanceRp;
                data.debtRp = economyManager.DebtRp;
                data.isInSharedRoom = economyManager.IsInSharedRoom;
                data.isRentPending = economyManager.IsRentPending;
                data.rentOverdueDays = economyManager.RentOverdueDays;
                data.hasBicycle = economyManager.HasBicycle;
                data.hasLaptop = economyManager.HasLaptop;
            }

            if (statsManager != null)
            {
                data.energy = statsManager.Energy;
                data.maxEnergy = statsManager.MaxEnergy;
                data.health = statsManager.Health;
                data.physique = statsManager.Physique;
                data.stress = statsManager.Stress;
                data.cumulativeFatigue = statsManager.CumulativeFatigue;
                data.consecutiveWorkDays = statsManager.ConsecutiveWorkDays;
                data.daysWithoutExercise = statsManager.DaysWithoutExercise;
                foreach (SkillType st in Enum.GetValues(typeof(SkillType)))
                {
                    data.skills.Add(statsManager.GetSkill(st));
                }
            }

            if (shiftManager != null)
            {
                data.shiftsWorkedToday = shiftManager.ShiftsWorkedToday;
            }

            if (cvManager != null)
            {
                data.cvProfile = cvManager.Profile;
            }

            return data;
        }

        private void ApplyState(SaveGameData data)
        {
            if (timeManager != null)
            {
                timeManager.RestoreTimeState(data.day, data.minuteOfDay, data.workedNightShift);
            }

            if (statsManager != null)
            {
                statsManager.RestoreStatsState(
                    data.energy,
                    data.maxEnergy,
                    data.health,
                    data.physique,
                    data.stress,
                    data.cumulativeFatigue,
                    data.consecutiveWorkDays,
                    data.daysWithoutExercise,
                    data.isInSharedRoom,
                    data.skills);
            }

            if (economyManager != null)
            {
                economyManager.RestoreFinanceState(data.balanceRp, data.debtRp, data.isInSharedRoom, data.hasBicycle, data.hasLaptop);
                economyManager.RestoreRentState(data.isRentPending, data.rentOverdueDays);
            }

            if (shiftManager != null)
            {
                shiftManager.RestoreDailyShiftCount(data.shiftsWorkedToday);
            }

            if (cvManager != null && data.cvProfile != null)
            {
                cvManager.RestoreProfile(data.cvProfile);
            }
        }

        private static SaveGameData TryReadAndValidate(string path)
        {
            if (!File.Exists(path)) return null;
            try
            {
                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json)) return null;
                var data = JsonUtility.FromJson<SaveGameData>(json);
                if (data == null || data.schemaVersion <= 0 || data.day < 1) return null;
                return data;
            }
            catch
            {
                return null;
            }
        }

        private void HandleSleepCompleted(SleepResult result)
        {
            SaveSlot(AutosaveSlot);
        }
    }
}
