using System;
using System.Collections.Generic;
using UnityEngine;

namespace LulusanBaru.Jobs
{
    [Serializable]
    public class RouteLoadItem
    {
        public string itemName;
        public string targetZone;
        public float weightKg;
        public bool fragile;

        public RouteLoadItem(string itemName, string targetZone, float weightKg, bool fragile = false)
        {
            this.itemName = itemName;
            this.targetZone = targetZone;
            this.weightKg = weightKg;
            this.fragile = fragile;
        }
    }

    /// <summary>
    /// P18 / GDD 6.3 — Pola minigame Rute dan Beban (Kurir, Kuli Angkut Pasar, Sebar Brosur).
    /// Pemain menyusun muatan di bawah batas beban lalu mengurutkan pengantaran sesuai rute.
    /// </summary>
    public class RouteAndLoadMinigameController : MonoBehaviour
    {
        [SerializeField] private float shiftRealDurationSeconds = 300f;
        [SerializeField] private float maxLoadKg = 30f;
        [SerializeField] private bool relaxedTimerAccessibility;

        private readonly List<RouteLoadItem> _pendingItems = new List<RouteLoadItem>();
        private readonly List<RouteLoadItem> _loadedItems = new List<RouteLoadItem>();
        private readonly List<string> _routeOrder = new List<string>();

        private bool _isRunning;
        private float _elapsedSeconds;
        private int _routeStepIndex;
        private int _correctActions;
        private int _mistakeActions;
        private float _currentLoadKg;

        public bool IsRunning => _isRunning;
        public float MaxLoadKg => maxLoadKg;
        public float CurrentLoadKg => _currentLoadKg;
        public IReadOnlyList<RouteLoadItem> PendingItems => _pendingItems;
        public IReadOnlyList<RouteLoadItem> LoadedItems => _loadedItems;
        public float CurrentScore0To100 => CalculateScore();

        public event Action<RouteLoadItem, bool> OnLoadEvaluated;
        public event Action<string, bool> OnDeliveryEvaluated;
        public event Action<float> OnMinigameFinished;

        public void SetRelaxedTimer(bool enabled) => relaxedTimerAccessibility = enabled;

        public void StartJob(string jobId)
        {
            _pendingItems.Clear();
            _loadedItems.Clear();
            _routeOrder.Clear();
            _elapsedSeconds = 0f;
            _routeStepIndex = 0;
            _correctActions = 0;
            _mistakeActions = 0;
            _currentLoadKg = 0f;
            _isRunning = true;

            switch (jobId)
            {
                case "kuli_angkut":
                    maxLoadKg = 45f;
                    _routeOrder.AddRange(new[] { "Gudang Barat", "Kios Sayur", "Los Ikan", "Parkiran Truk" });
                    _pendingItems.AddRange(new[]
                    {
                        new RouteLoadItem("Karung Beras 20kg", "Gudang Barat", 20f),
                        new RouteLoadItem("Peti Cabai 10kg", "Kios Sayur", 10f),
                        new RouteLoadItem("Boks Telur 8kg", "Los Ikan", 8f, fragile: true),
                        new RouteLoadItem("Kardus Minyak 15kg", "Parkiran Truk", 15f)
                    });
                    break;
                case "sebar_brosur":
                    maxLoadKg = 10f;
                    _routeOrder.AddRange(new[] { "Kos Bu Ratmi", "Gang Warung", "Minimarket", "Lapangan" });
                    _pendingItems.AddRange(new[]
                    {
                        new RouteLoadItem("Bundel Brosur A", "Kos Bu Ratmi", 2f),
                        new RouteLoadItem("Bundel Brosur B", "Gang Warung", 2f),
                        new RouteLoadItem("Bundel Brosur C", "Minimarket", 2f),
                        new RouteLoadItem("Bundel Brosur D", "Lapangan", 2f)
                    });
                    break;
                default: // kurir
                    maxLoadKg = 25f;
                    _routeOrder.AddRange(new[] { "Gang Utama", "Warung Bu Tini", "Bengkel", "Balai Kursus" });
                    _pendingItems.AddRange(new[]
                    {
                        new RouteLoadItem("Paket Sepatu", "Gang Utama", 5f),
                        new RouteLoadItem("Paket Bumbu", "Warung Bu Tini", 7f),
                        new RouteLoadItem("Suku Cadang", "Bengkel", 8f),
                        new RouteLoadItem("Buku Paket", "Balai Kursus", 4f, fragile: true)
                    });
                    break;
            }
        }

        private void Update()
        {
            if (!_isRunning) return;
            float limit = shiftRealDurationSeconds * (relaxedTimerAccessibility ? 1.5f : 1f);
            _elapsedSeconds += Time.deltaTime;
            if (_elapsedSeconds >= limit)
            {
                Finish();
            }
        }

        public bool TryLoadItem(int pendingIndex)
        {
            if (!_isRunning || pendingIndex < 0 || pendingIndex >= _pendingItems.Count) return false;
            RouteLoadItem item = _pendingItems[pendingIndex];

            if (_currentLoadKg + item.weightKg > maxLoadKg)
            {
                _mistakeActions++;
                OnLoadEvaluated?.Invoke(item, false);
                return false;
            }

            _pendingItems.RemoveAt(pendingIndex);
            _loadedItems.Add(item);
            _currentLoadKg += item.weightKg;
            _correctActions++;
            OnLoadEvaluated?.Invoke(item, true);
            return true;
        }

        public bool DeliverToZone(string targetZone)
        {
            if (!_isRunning || _loadedItems.Count == 0) return false;

            int idx = _loadedItems.FindIndex(i => string.Equals(i.targetZone, targetZone, StringComparison.OrdinalIgnoreCase));
            if (idx < 0)
            {
                _mistakeActions++;
                OnDeliveryEvaluated?.Invoke(targetZone, false);
                return false;
            }

            bool optimalOrder = _routeStepIndex < _routeOrder.Count &&
                                string.Equals(_routeOrder[_routeStepIndex], targetZone, StringComparison.OrdinalIgnoreCase);

            RouteLoadItem delivered = _loadedItems[idx];
            _loadedItems.RemoveAt(idx);
            _currentLoadKg = Mathf.Max(0f, _currentLoadKg - delivered.weightKg);

            if (optimalOrder) _correctActions++;
            else _mistakeActions++;

            _routeStepIndex++;
            OnDeliveryEvaluated?.Invoke(targetZone, optimalOrder);

            if (_pendingItems.Count == 0 && _loadedItems.Count == 0)
            {
                Finish();
            }
            return optimalOrder;
        }

        public void FinishShiftEarly()
        {
            if (_isRunning) Finish();
        }

        private float CalculateScore()
        {
            int total = _correctActions + _mistakeActions;
            return total == 0 ? 75f : Mathf.Clamp(((float)_correctActions / total) * 100f, 0f, 100f);
        }

        private void Finish()
        {
            _isRunning = false;
            OnMinigameFinished?.Invoke(CalculateScore());
        }
    }
}
