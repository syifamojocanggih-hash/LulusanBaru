using System;
using System.Collections.Generic;
using UnityEngine;

namespace LulusanBaru.Jobs
{
    [Serializable]
    public class SequenceOrderTask
    {
        public string taskName;
        public List<string> requiredSteps = new List<string>();
        public bool isRushOrder;

        public SequenceOrderTask(string taskName, bool isRushOrder, params string[] steps)
        {
            this.taskName = taskName;
            this.isRushOrder = isRushOrder;
            if (steps != null) this.requiredSteps.AddRange(steps);
        }
    }

    /// <summary>
    /// P18 / GDD 6.3 — Pola minigame Urutan (dipakai Dapur, Bengkel, dan Tes Kuliah).
    /// Pemain menyelesaikan 4-6 tugas secara berurutan sesuai langkah pesanan.
    /// </summary>
    public class SequenceMinigameController : MonoBehaviour
    {
        [SerializeField] private float shiftRealDurationSeconds = 300f;
        [SerializeField] private float baseTaskTimerSeconds = 18f;
        [SerializeField] private bool relaxedTimerAccessibility;

        private readonly List<SequenceOrderTask> _tasks = new List<SequenceOrderTask>();
        private bool _isRunning;
        private float _elapsedSeconds;
        private float _currentTaskRemaining;
        private int _taskIndex;
        private int _stepIndex;
        private int _correctSteps;
        private int _mistakeSteps;

        public bool IsRunning => _isRunning;
        public int CurrentTaskIndex => _taskIndex;
        public int CurrentStepIndex => _stepIndex;
        public int TotalTasks => _tasks.Count;
        public float RemainingShiftSeconds => Mathf.Max(0f, shiftRealDurationSeconds - _elapsedSeconds);
        public SequenceOrderTask ActiveTask => (_taskIndex >= 0 && _taskIndex < _tasks.Count) ? _tasks[_taskIndex] : null;
        public float CurrentScore0To100 => CalculateScore();

        public event Action<SequenceOrderTask> OnTaskStarted;
        public event Action<bool, float> OnStepEvaluated;
        public event Action<float> OnMinigameFinished;

        public void SetRelaxedTimer(bool enabled) => relaxedTimerAccessibility = enabled;

        public void StartWithTasks(IReadOnlyList<SequenceOrderTask> tasks)
        {
            _tasks.Clear();
            if (tasks != null) _tasks.AddRange(tasks);
            if (_tasks.Count == 0) _tasks.AddRange(BuildDefaultBengkelTasks());

            _isRunning = true;
            _elapsedSeconds = 0f;
            _taskIndex = 0;
            _stepIndex = 0;
            _correctSteps = 0;
            _mistakeSteps = 0;
            BeginActiveTask();
        }

        private void Update()
        {
            if (!_isRunning) return;
            _elapsedSeconds += Time.deltaTime;
            if (_elapsedSeconds >= shiftRealDurationSeconds)
            {
                Finish();
                return;
            }

            _currentTaskRemaining -= Time.deltaTime;
            if (_currentTaskRemaining <= 0f)
            {
                _mistakeSteps++;
                OnStepEvaluated?.Invoke(false, CalculateScore());
                AdvanceTask();
            }
        }

        public bool SubmitStep(string stepName)
        {
            SequenceOrderTask task = ActiveTask;
            if (!_isRunning || task == null) return false;

            string expected = task.requiredSteps[_stepIndex];
            bool correct = string.Equals(stepName?.Trim(), expected, StringComparison.OrdinalIgnoreCase);

            if (correct)
            {
                _correctSteps++;
                _stepIndex++;
                OnStepEvaluated?.Invoke(true, CalculateScore());
                if (_stepIndex >= task.requiredSteps.Count)
                {
                    AdvanceTask();
                }
            }
            else
            {
                _mistakeSteps++;
                OnStepEvaluated?.Invoke(false, CalculateScore());
            }

            return correct;
        }

        private void AdvanceTask()
        {
            _taskIndex++;
            _stepIndex = 0;
            if (_taskIndex >= _tasks.Count)
            {
                Finish();
                return;
            }
            BeginActiveTask();
        }

        private void BeginActiveTask()
        {
            SequenceOrderTask task = ActiveTask;
            if (task == null) return;
            _currentTaskRemaining = baseTaskTimerSeconds * (task.isRushOrder ? 0.75f : 1f) * (relaxedTimerAccessibility ? 1.5f : 1f);
            OnTaskStarted?.Invoke(task);
        }

        private float CalculateScore()
        {
            int total = _correctSteps + _mistakeSteps;
            return total == 0 ? 75f : Mathf.Clamp(((float)_correctSteps / total) * 100f, 0f, 100f);
        }

        private void Finish()
        {
            _isRunning = false;
            OnMinigameFinished?.Invoke(CalculateScore());
        }

        public static List<SequenceOrderTask> BuildDefaultKitchenTasks() => new List<SequenceOrderTask>
        {
            new SequenceOrderTask("Nasi Goreng Telur", false, "Panaskan Wajan", "Tumis Bumbu", "Masukkan Nasi", "Sajikan"),
            new SequenceOrderTask("Soto Ayam", false, "Siapkan Mangkok", "Isi Kuah Hangat", "Tambah Suwiran", "Tabur Bawang"),
            new SequenceOrderTask("Teh Manis Hangat", false, "Masukkan Teh", "Tuang Air Panas", "Tambah Gula", "Aduk Rata"),
            new SequenceOrderTask("Pesanan Kilat Ayam Geprek", true, "Goreng Ayam", "Ulek Sambal", "Geprek Ayam", "Bungkus Kertas"),
            new SequenceOrderTask("Mi Rebus Telur", false, "Rebus Air", "Masukkan Mi", "Pecah Telur", "Tuang ke Mangkok")
        };

        public static List<SequenceOrderTask> BuildDefaultBengkelTasks() => new List<SequenceOrderTask>
        {
            new SequenceOrderTask("Ganti Oli Motor", false, "Buka Baut Oli", "Kuras Oli Lama", "Tutup Baut", "Isi Oli Baru"),
            new SequenceOrderTask("Tambal Ban Bocor", false, "Lepas Ban", "Cari Titik Bocor", "Tempel Karet", "Pompa Angin"),
            new SequenceOrderTask("Cek Rem Cakram", true, "Periksa Kampas", "Bersihkan Debu", "Setel Kabel", "Uji Putaran"),
            new SequenceOrderTask("Ganti Busi", false, "Lepas Cop Busi", "Putar Busi Lama", "Pasang Busi Baru", "Tes Nyala"),
            new SequenceOrderTask("Rantai Kendur", false, "Kendurkan As", "Setel Ketegangan", "Semprot Pelumas", "Kencangkan Baut")
        };
    }
}
