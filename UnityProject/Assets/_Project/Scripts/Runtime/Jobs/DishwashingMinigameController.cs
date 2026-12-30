using System;
using UnityEngine;

namespace LulusanBaru.Jobs
{
    public enum DishCategory
    {
        PiringBerminyak = 0, // Bak kanan (sabun ekstra)
        GelasKaca = 1,       // Bak kiri (hati-hati pecah)
        MangkokKuah = 2,     // Bak tengah
        AlatMasak = 3        // Rendam dulu
    }

    [Serializable]
    public struct DishTaskItem
    {
        public int waveIndex;
        public DishCategory category;
        public bool isRushOrder;
        public float timeLimitSeconds;
    }

    /// <summary>
    /// P10 — Minigame Cuci Piring (~5 menit nyata / 300 detik, pola Sortir, 5 gelombang tugas).
    /// Mendukung mode pelonggaran timer untuk aksesibilitas (P39 / GDD 12).
    /// </summary>
    public class DishwashingMinigameController : MonoBehaviour
    {
        [Header("Durasi & Gelombang (GDD 6.3: ~5 menit, 4-6 tugas)")]
        [SerializeField] private float shiftRealDurationSeconds = 300f;
        [SerializeField] private int totalWaves = 5;
        [SerializeField] private int itemsPerWave = 6;
        [SerializeField] private float baseItemTimerSeconds = 10f;
        [SerializeField] private bool relaxedTimerAccessibility;

        private bool _isRunning;
        private float _elapsedSeconds;
        private int _currentWave;
        private int _itemIndexInWave;
        private int _correctCount;
        private int _mistakeCount;
        private float _currentItemRemaining;
        private DishTaskItem _activeItem;

        public bool IsRunning => _isRunning;
        public int CurrentWave => _currentWave;
        public int TotalWaves => totalWaves;
        public float RemainingShiftSeconds => Mathf.Max(0f, shiftRealDurationSeconds - _elapsedSeconds);
        public DishTaskItem ActiveItem => _activeItem;
        public float CurrentScore0To100 => CalculateScore();

        public event Action<DishTaskItem> OnItemSpawned;
        public event Action<int, int> OnWaveChanged;
        public event Action<bool, float> OnItemResolved; // (wasCorrect, currentScore)
        public event Action<float> OnMinigameFinished;   // finalScore (0..100)

        public void SetRelaxedTimer(bool enabled)
        {
            relaxedTimerAccessibility = enabled;
        }

        public void StartMinigame()
        {
            _isRunning = true;
            _elapsedSeconds = 0f;
            _currentWave = 1;
            _itemIndexInWave = 0;
            _correctCount = 0;
            _mistakeCount = 0;

            OnWaveChanged?.Invoke(_currentWave, totalWaves);
            SpawnNextItem();
        }

        private void Update()
        {
            if (!_isRunning) return;

            _elapsedSeconds += Time.deltaTime;
            if (_elapsedSeconds >= shiftRealDurationSeconds)
            {
                FinishMinigame();
                return;
            }

            _currentItemRemaining -= Time.deltaTime;
            if (_currentItemRemaining <= 0f)
            {
                _mistakeCount++;
                OnItemResolved?.Invoke(false, CalculateScore());
                AdvanceItem();
            }
        }

        public void SubmitSortChoice(DishCategory chosenBin)
        {
            if (!_isRunning) return;

            bool correct = chosenBin == _activeItem.category;
            if (correct) _correctCount++;
            else _mistakeCount++;

            OnItemResolved?.Invoke(correct, CalculateScore());
            AdvanceItem();
        }

        private void AdvanceItem()
        {
            _itemIndexInWave++;
            if (_itemIndexInWave >= itemsPerWave)
            {
                _currentWave++;
                _itemIndexInWave = 0;
                if (_currentWave > totalWaves)
                {
                    FinishMinigame();
                    return;
                }
                OnWaveChanged?.Invoke(_currentWave, totalWaves);
            }
            SpawnNextItem();
        }

        private void SpawnNextItem()
        {
            int catCount = Enum.GetValues(typeof(DishCategory)).Length;
            var category = (DishCategory)UnityEngine.Random.Range(0, catCount);
            bool rush = _currentWave >= 3 && UnityEngine.Random.value < 0.25f;

            float timer = baseItemTimerSeconds * (rush ? 0.75f : 1.0f) * (relaxedTimerAccessibility ? 1.5f : 1.0f);
            _activeItem = new DishTaskItem
            {
                waveIndex = _currentWave,
                category = category,
                isRushOrder = rush,
                timeLimitSeconds = timer
            };
            _currentItemRemaining = timer;
            OnItemSpawned?.Invoke(_activeItem);
        }

        private float CalculateScore()
        {
            int total = _correctCount + _mistakeCount;
            if (total == 0) return 75f;
            float accuracy = (float)_correctCount / total;
            return Mathf.Clamp(accuracy * 100f, 0f, 100f);
        }

        private void FinishMinigame()
        {
            _isRunning = false;
            OnMinigameFinished?.Invoke(CalculateScore());
        }
    }
}
