using System;
using UnityEngine;

namespace LulusanBaru.Economy
{
    public enum MealTier
    {
        TidakMakan = 0, // Rp0, Kesehatan -8, Energi maks -30
        Hemat = 1,      // Rp20.000, Kesehatan -1
        Layak = 2       // Rp35.000, Kesehatan +1
    }

    [Serializable]
    public struct MoneyTransaction
    {
        public int day;
        public int amountRp; // positif = masuk, negatif = keluar
        public string category;
        public string note;

        public MoneyTransaction(int day, int amountRp, string category, string note)
        {
            this.day = day;
            this.amountRp = amountRp;
            this.category = category;
            this.note = note;
        }
    }

    [CreateAssetMenu(fileName = "EconomyConfig", menuName = "Lulusan Baru/Economy/Economy Config")]
    public class EconomyConfigSO : ScriptableObject
    {
        [Header("Modal Awal & Makan (GDD 2.2 & 4.3)")]
        public int startingMoneyRp = 500000;
        public int mealHematCostRp = 20000;
        public int mealLayakCostRp = 35000;
        public int dailyTransportCostRp = 5000;

        [Header("Kos & Tagihan (GDD 4.3)")]
        public int rentIntervalDays = 30;
        public int privateRoomRentRp = 600000;
        public int sharedRoomRentRp = 350000;
        public int rentGraceDays = 7;

        [Header("Kesehatan & Peralatan (GDD 4.1 & 6)")]
        public int clinicCostRp = 150000;
        public int hospitalDebtRp = 750000;
        public int usedBicycleCostRp = 400000;
        public int usedLaptopCostRp = 600000;
    }
}
