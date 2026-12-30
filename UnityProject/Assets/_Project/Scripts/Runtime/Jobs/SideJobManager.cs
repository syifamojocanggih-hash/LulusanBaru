using System;
using System.Collections.Generic;
using UnityEngine;
using LulusanBaru.Economy;
using LulusanBaru.Stats;
using LulusanBaru.TimeSystem;

namespace LulusanBaru.Jobs
{
    public enum WeatherCondition
    {
        Cerah = 0,
        Panas = 1,
        Hujan = 2,
        SetelahHujan = 3
    }

    [Serializable]
    public class SideJobOffer
    {
        public string sideJobId;
        public string title;
        public string description;
        public int wageRp;
        public float durationHours;
        public float energyCost;
        public SkillType bonusSkill;
        public int expiresAtMinuteOfDay;
        public bool isCompleted;
    }

    /// <summary>
    /// P15 — 3 Job Dadakan Percobaan (Ojek Payung, Antar Galon, Cuci Motor).
    /// Aturan GDD 6.4 & PRD F14/F20: baru muncul mulai Hari ke-4, maks 2/hari, hangus dalam 2 jam game, +4 XP.
    /// </summary>
    public class SideJobManager : MonoBehaviour
    {
        public const int FirstSideJobDay = 4;
        public const int MaxSideJobsPerDay = 2;
        public const int OfferLifetimeMinutes = 120; // hangus jika tidak diambil dalam 2 jam game

        [SerializeField] private GameTimeManager timeManager;
        [SerializeField] private CharacterStatsManager statsManager;
        [SerializeField] private EconomyManager economyManager;

        private readonly List<SideJobOffer> _activeOffers = new List<SideJobOffer>();
        private int _spawnedToday;
        private WeatherCondition _currentWeather = WeatherCondition.Cerah;

        public WeatherCondition CurrentWeather => _currentWeather;
        public IReadOnlyList<SideJobOffer> ActiveOffers => _activeOffers;

        public event Action<SideJobOffer> OnSideJobSpawned;
        public event Action<SideJobOffer> OnSideJobCompleted;
        public event Action<SideJobOffer> OnSideJobExpired;

        public void SetWeather(WeatherCondition weather)
        {
            _currentWeather = weather;
        }

        public void ResetDailySideJobs()
        {
            _activeOffers.Clear();
            _spawnedToday = 0;
        }

        public SideJobOffer TrySpawnPrototypeSideJob()
        {
            int day = timeManager != null ? timeManager.CurrentDay : 1;
            if (day < FirstSideJobDay || _spawnedToday >= MaxSideJobsPerDay)
            {
                return null;
            }

            int nowMin = timeManager != null ? timeManager.CurrentMinuteOfDay : 480;
            SideJobOffer offer = CreateOfferForWeather(_currentWeather, nowMin + OfferLifetimeMinutes);
            if (offer == null) return null;

            _activeOffers.Add(offer);
            _spawnedToday++;
            OnSideJobSpawned?.Invoke(offer);
            return offer;
        }

        public void PruneExpiredOffers()
        {
            if (timeManager == null) return;
            int nowMin = timeManager.CurrentMinuteOfDay;
            for (int i = _activeOffers.Count - 1; i >= 0; i--)
            {
                if (nowMin > _activeOffers[i].expiresAtMinuteOfDay)
                {
                    var expired = _activeOffers[i];
                    _activeOffers.RemoveAt(i);
                    OnSideJobExpired?.Invoke(expired);
                }
            }
        }

        public bool TryAcceptAndComplete(SideJobOffer offer, out string reason)
        {
            PruneExpiredOffers();
            if (offer == null || !_activeOffers.Contains(offer))
            {
                reason = "Job dadakan sudah hangus atau tidak tersedia.";
                return false;
            }

            if (statsManager != null && statsManager.Energy < offer.energyCost)
            {
                reason = $"Energi tidak cukup (butuh {offer.energyCost:0}).";
                return false;
            }

            int day = timeManager != null ? timeManager.CurrentDay : 1;
            if (statsManager != null)
            {
                statsManager.ModifyEnergy(-offer.energyCost, $"Job Dadakan: {offer.title}");
                statsManager.AddSkillXp(offer.bonusSkill, XpSourceType.SideJob, 4f, $"Job Dadakan: {offer.title}");
            }

            if (economyManager != null)
            {
                economyManager.AddIncome(day, offer.wageRp, "Job Dadakan", offer.title);
            }

            if (timeManager != null)
            {
                timeManager.AdvanceHours(offer.durationHours);
            }

            offer.isCompleted = true;
            _activeOffers.Remove(offer);
            OnSideJobCompleted?.Invoke(offer);
            reason = string.Empty;
            return true;
        }

        private static SideJobOffer CreateOfferForWeather(WeatherCondition weather, int expiresAtMinute)
        {
            switch (weather)
            {
                case WeatherCondition.Hujan:
                    return new SideJobOffer
                    {
                        sideJobId = "ojek_payung",
                        title = "Ojek Payung",
                        description = "Antar warga yang kehujanan di gang utama.",
                        wageRp = 20000,
                        durationHours = 1f,
                        energyCost = 10f,
                        bonusSkill = SkillType.Komunikasi,
                        expiresAtMinuteOfDay = expiresAtMinute
                    };
                case WeatherCondition.SetelahHujan:
                    return new SideJobOffer
                    {
                        sideJobId = "cuci_motor",
                        title = "Cuci Motor",
                        description = "Cuci motor tetangga yang kotor kena cipratan hujan.",
                        wageRp = 15000,
                        durationHours = 1f,
                        energyCost = 12f,
                        bonusSkill = SkillType.Ketelitian,
                        expiresAtMinuteOfDay = expiresAtMinute
                    };
                default: // Panas / Cerah -> Antar Galon
                    return new SideJobOffer
                    {
                        sideJobId = "antar_galon",
                        title = "Antar Galon",
                        description = "Antar galon air ke kos dan rumah warga saat siang panas.",
                        wageRp = 20000,
                        durationHours = 1f,
                        energyCost = 15f,
                        bonusSkill = SkillType.Ketelitian,
                        expiresAtMinuteOfDay = expiresAtMinute
                    };
            }
        }
    }
}
