using System;
using System.Collections.Generic;
using UnityEngine;
using LulusanBaru.Stats;

namespace LulusanBaru.Economy
{
    public class EconomyManager : MonoBehaviour
    {
        [SerializeField] private EconomyConfigSO config;
        [SerializeField] private CharacterStatsManager statsManager;

        private readonly List<MoneyTransaction> _ledger = new List<MoneyTransaction>();

        public int BalanceRp { get; private set; } = 500000;
        public int DebtRp { get; private set; }
        public bool IsInSharedRoom { get; private set; }
        public int RentOverdueDays { get; private set; }
        public bool IsRentPending { get; private set; }
        public bool HasBicycle { get; private set; }
        public bool HasLaptop { get; private set; }
        public MealTier TodayMeal { get; private set; } = MealTier.TidakMakan;

        public IReadOnlyList<MoneyTransaction> Ledger => _ledger;

        public event Action<int, int> OnFinanceChanged; // (balanceRp, debtRp)
        public event Action<string> OnRentStatusChanged;

        private void Awake()
        {
            InitializeNewGame();
        }

        public void InitializeNewGame()
        {
            BalanceRp = config != null ? config.startingMoneyRp : 500000;
            DebtRp = 0;
            IsInSharedRoom = false;
            RentOverdueDays = 0;
            IsRentPending = false;
            HasBicycle = false;
            HasLaptop = false;
            TodayMeal = MealTier.TidakMakan;
            _ledger.Clear();
            _ledger.Add(new MoneyTransaction(1, BalanceRp, "Modal Awal", "Bekal dari Ibu (kos bulan 1 lunas)"));
            OnFinanceChanged?.Invoke(BalanceRp, DebtRp);
        }

        public void AddIncome(int day, int amountRp, string category, string note)
        {
            if (amountRp <= 0) return;
            BalanceRp += amountRp;
            _ledger.Add(new MoneyTransaction(day, amountRp, category, note));
            OnFinanceChanged?.Invoke(BalanceRp, DebtRp);
        }

        public bool TrySpend(int day, int amountRp, string category, string note)
        {
            if (amountRp <= 0) return true;
            if (BalanceRp < amountRp) return false;

            BalanceRp -= amountRp;
            _ledger.Add(new MoneyTransaction(day, -amountRp, category, note));
            OnFinanceChanged?.Invoke(BalanceRp, DebtRp);
            return true;
        }

        public bool BuyMeal(int day, MealTier tier)
        {
            int cost = tier == MealTier.Layak
                ? (config != null ? config.mealLayakCostRp : 35000)
                : (tier == MealTier.Hemat ? (config != null ? config.mealHematCostRp : 20000) : 0);

            if (cost > 0 && !TrySpend(day, cost, "Makan", $"Makan {tier}"))
            {
                return false;
            }

            TodayMeal = tier;
            if (statsManager != null)
            {
                if (tier == MealTier.Layak)
                {
                    statsManager.SetMaxEnergyPenaltyForHunger(false);
                    statsManager.ModifyHealth(1f, "Makan layak");
                }
                else if (tier == MealTier.Hemat)
                {
                    statsManager.SetMaxEnergyPenaltyForHunger(false);
                    statsManager.ModifyHealth(-1f, "Makan hemat");
                }
            }
            return true;
        }

        public void ApplyEndOfDayHungerPenaltyIfNeeded()
        {
            if (TodayMeal == MealTier.TidakMakan && statsManager != null)
            {
                statsManager.SetMaxEnergyPenaltyForHunger(true);
                statsManager.ModifyHealth(-8f, "Tidak makan seharian");
            }
            TodayMeal = MealTier.TidakMakan;
        }

        public bool PayDailyTransport(int day)
        {
            int cost = config != null ? config.dailyTransportCostRp : 5000;
            return TrySpend(day, cost, "Transport", "Ongkos perjalanan harian");
        }

        public bool TryBuyBicycle(int day)
        {
            if (HasBicycle) return true;
            int cost = config != null ? config.usedBicycleCostRp : 400000;
            if (!TrySpend(day, cost, "Peralatan", "Beli sepeda bekas")) return false;
            HasBicycle = true;
            return true;
        }

        public bool TryBuyLaptop(int day)
        {
            if (HasLaptop) return true;
            int cost = config != null ? config.usedLaptopCostRp : 600000;
            if (!TrySpend(day, cost, "Peralatan", "Beli laptop bekas")) return false;
            HasLaptop = true;
            return true;
        }

        public int CurrentRentAmountRp => IsInSharedRoom
            ? (config != null ? config.sharedRoomRentRp : 350000)
            : (config != null ? config.privateRoomRentRp : 600000);

        public void CheckRentDueOnNewDay(int currentDay)
        {
            int interval = config != null ? config.rentIntervalDays : 30;
            int grace = config != null ? config.rentGraceDays : 7;

            if (currentDay > 1 && (currentDay % interval) == 0)
            {
                IsRentPending = true;
                RentOverdueDays = 0;
                OnRentStatusChanged?.Invoke($"Tagihan kos jatuh tempo hari ini: Rp{CurrentRentAmountRp:N0}.");
            }
            else if (IsRentPending)
            {
                RentOverdueDays++;
                if (RentOverdueDays > grace)
                {
                    IsInSharedRoom = true;
                    IsRentPending = false;
                    RentOverdueDays = 0;
                    if (statsManager != null) statsManager.IsInSharedRoom = true;
                    OnRentStatusChanged?.Invoke("Tenggang 7 hari lewat — pindah ke kamar bersama (Rp350.000/30 hari, tidur +55).");
                }
            }
        }

        public bool TryPayRent(int currentDay)
        {
            if (!IsRentPending) return true;
            if (!TrySpend(currentDay, CurrentRentAmountRp, "Kos", IsInSharedRoom ? "Sewa kamar bersama" : "Sewa kamar kos Bu Ratmi"))
            {
                return false;
            }
            IsRentPending = false;
            RentOverdueDays = 0;
            OnRentStatusChanged?.Invoke("Sewa kos bulan ini lunas!");
            return true;
        }

        public bool TryPayClinic(int day)
        {
            int cost = config != null ? config.clinicCostRp : 150000;
            return TrySpend(day, cost, "Kesehatan", "Berobat di Klinik (sakit 1 hari)");
        }

        public void AddHospitalDebt(int day)
        {
            int bill = config != null ? config.hospitalDebtRp : 750000;
            DebtRp += bill;
            _ledger.Add(new MoneyTransaction(day, 0, "Utang Rawat Inap", $"Tagihan rawat inap Rp{bill:N0} (boleh dicicil)"));
            OnFinanceChanged?.Invoke(BalanceRp, DebtRp);
        }

        public bool PayDebtInstallment(int day, int amountRp)
        {
            if (DebtRp <= 0 || amountRp <= 0) return false;
            int pay = Mathf.Min(amountRp, DebtRp);
            if (!TrySpend(day, pay, "Cicilan Utang", "Bayar cicilan utang")) return false;
            DebtRp -= pay;
            OnFinanceChanged?.Invoke(BalanceRp, DebtRp);
            return true;
        }

        public void RestoreFinanceState(int balanceRp, int debtRp, bool sharedRoom, bool hasBike, bool hasLaptop)
        {
            BalanceRp = balanceRp;
            DebtRp = Mathf.Max(0, debtRp);
            IsInSharedRoom = sharedRoom;
            HasBicycle = hasBike;
            HasLaptop = hasLaptop;
            if (statsManager != null) statsManager.IsInSharedRoom = sharedRoom;
            OnFinanceChanged?.Invoke(BalanceRp, DebtRp);
        }

        public void RestoreRentState(bool isRentPending, int rentOverdueDays)
        {
            IsRentPending = isRentPending;
            RentOverdueDays = Mathf.Max(0, rentOverdueDays);
        }
    }
}
