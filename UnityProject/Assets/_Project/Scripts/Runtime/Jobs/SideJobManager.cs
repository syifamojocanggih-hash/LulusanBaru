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
        SetelahHujan = 3,
        HujanDeras = 4,
        SetelahHujanDeras = 5
    }

    public enum SeasonCondition
    {
        Normal = 0,
        MusimPanen = 1
    }

    [Serializable]
    public struct SideJobContext
    {
        public int day;
        public string dayOfWeek;
        public int hour;
        public WeatherCondition weather;
        public SeasonCondition season;
        public int generalRelation;
        public int buTiniRelation;
        public int mechanicSkill;
        public int designSkill;
        public int academicSkill;

        public bool IsEndOfMonth => day >= 27 && ((day % 30) >= 27 || (day % 30) == 0);
        public bool IsMorning => hour >= 6 && hour < 11;
        public bool IsHotMidday => hour >= 11 && hour < 15 && weather == WeatherCondition.Panas;
        public bool IsAfternoon => hour >= 15 && hour < 20;
        public bool IsEveningNight => hour >= 18 && hour <= 23;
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
        public int expiresAtTotalMinutes;
        public bool isCompleted;
    }

    /// <summary>
    /// P21 (memperluas P15) — Seluruh 12 Job Dadakan berpola (GDD 6.4 & PRD F14/F20).
    /// Aktif mulai Hari ke-4, maks 2/hari, hangus setelah 2 jam game, +4 XP.
    /// </summary>
    public class SideJobManager : MonoBehaviour
    {
        public const int FirstSideJobDay = 4;
        public const int MaxSideJobsPerDay = 2;
        public const int OfferLifetimeMinutes = 120;
        public const int TotalPatternedSideJobs = 12;

        private const int MinutesPerDay = 1440;

        [SerializeField] private GameTimeManager timeManager;
        [SerializeField] private CharacterStatsManager statsManager;
        [SerializeField] private EconomyManager economyManager;

        private readonly List<SideJobOffer> _activeOffers = new List<SideJobOffer>();
        private readonly HashSet<string> _spawnedIdsToday = new HashSet<string>();
        private int _spawnedToday;
        private WeatherCondition _currentWeather = WeatherCondition.Cerah;
        private SeasonCondition _currentSeason = SeasonCondition.Normal;
        private int _generalRelation;
        private int _buTiniRelation;

        public WeatherCondition CurrentWeather => _currentWeather;
        public SeasonCondition CurrentSeason => _currentSeason;
        public int SpawnedToday => _spawnedToday;
        public IReadOnlyList<SideJobOffer> ActiveOffers => _activeOffers;

        public event Action<SideJobOffer> OnSideJobSpawned;
        public event Action<SideJobOffer> OnSideJobCompleted;
        public event Action<SideJobOffer> OnSideJobExpired;

        public void ConfigureDependencies(GameTimeManager time, CharacterStatsManager stats, EconomyManager economy)
        {
            timeManager = time;
            statsManager = stats;
            economyManager = economy;
        }

        public void SetWeather(WeatherCondition weather) => _currentWeather = weather;
        public void SetSeason(SeasonCondition season) => _currentSeason = season;

        public void SetRelations(int generalRelation, int buTiniRelation)
        {
            _generalRelation = Mathf.Clamp(generalRelation, 0, 100);
            _buTiniRelation = Mathf.Clamp(buTiniRelation, 0, 100);
        }

        public void ResetDailySideJobs()
        {
            _activeOffers.Clear();
            _spawnedIdsToday.Clear();
            _spawnedToday = 0;
        }

        public SideJobContext BuildCurrentContext()
        {
            return new SideJobContext
            {
                day = timeManager != null ? timeManager.CurrentDay : 1,
                dayOfWeek = timeManager != null ? timeManager.DayOfWeekName : "Senin",
                hour = timeManager != null ? timeManager.CurrentHour : 8,
                weather = _currentWeather,
                season = _currentSeason,
                generalRelation = _generalRelation,
                buTiniRelation = _buTiniRelation,
                mechanicSkill = statsManager != null ? statsManager.GetSkill(SkillType.Mekanik).level : 0,
                designSkill = statsManager != null ? statsManager.GetSkill(SkillType.DesainKomputer).level : 0,
                academicSkill = statsManager != null ? statsManager.GetSkill(SkillType.Akademik).level : 0
            };
        }

        public List<SideJobOffer> GetEligibleSideJobs(SideJobContext ctx)
        {
            var eligible = new List<SideJobOffer>();
            if (ctx.day < FirstSideJobDay) return eligible;

            int nowMin = ctx.hour * 60;
            int expiresTotal = (ctx.day * MinutesPerDay) + nowMin + OfferLifetimeMinutes;

            // 1. Ojek payung — Hujan
            if (ctx.weather == WeatherCondition.Hujan || ctx.weather == WeatherCondition.HujanDeras)
            {
                eligible.Add(CreateOffer("ojek_payung", "Ojek Payung",
                    "Antar warga yang kehujanan di gang utama.", 20000, 1f, 10f, SkillType.Komunikasi, expiresTotal));
            }

            // 2. Angkat tenda hajatan — Sabtu pagi
            if (ctx.dayOfWeek == "Sabtu" && ctx.IsMorning)
            {
                eligible.Add(CreateOffer("angkat_tenda_hajatan", "Angkat Tenda Hajatan",
                    "Bantu pasang tenda acara warga Sabtu pagi.", 60000, 3f, 28f, SkillType.Ketelitian, expiresTotal));
            }

            // 3. Cuci motor — Setelah hujan
            if (ctx.weather == WeatherCondition.SetelahHujan || ctx.weather == WeatherCondition.SetelahHujanDeras)
            {
                eligible.Add(CreateOffer("cuci_motor", "Cuci Motor",
                    "Cuci motor tetangga yang kotor kena cipratan hujan.", 15000, 1f, 12f, SkillType.Ketelitian, expiresTotal));
            }

            // 4. Bantu panen — Pagi, musim panen
            if (ctx.IsMorning && ctx.season == SeasonCondition.MusimPanen)
            {
                eligible.Add(CreateOffer("bantu_panen", "Bantu Panen",
                    "Ikut bantu panen padi di pinggir kota Sumberasri.", 55000, 3f, 30f, SkillType.Ketelitian, expiresTotal));
            }

            // 5. Jaga parkir pasar malam — Sabtu malam
            if (ctx.dayOfWeek == "Sabtu" && ctx.IsEveningNight)
            {
                eligible.Add(CreateOffer("jaga_parkir_pasar_malam", "Jaga Parkir Pasar Malam",
                    "Atur parkir pengunjung pasar malam alun-alun.", 50000, 3f, 20f, SkillType.Komunikasi, expiresTotal));
            }

            // 6. Antar galon — Siang panas
            if (ctx.IsHotMidday)
            {
                eligible.Add(CreateOffer("antar_galon", "Antar Galon",
                    "Antar galon air ke kos dan rumah warga saat siang panas.", 20000, 1f, 15f, SkillType.Ketelitian, expiresTotal));
            }

            // 7. Potong rumput — Minggu pagi
            if (ctx.dayOfWeek == "Minggu" && ctx.IsMorning)
            {
                eligible.Add(CreateOffer("potong_rumput", "Potong Rumput",
                    "Rapikan halaman warga Minggu pagi.", 35000, 2f, 22f, SkillType.Ketelitian, expiresTotal));
            }

            // 8. Bantu pindahan kos — Akhir bulan
            if (ctx.IsEndOfMonth)
            {
                eligible.Add(CreateOffer("bantu_pindahan_kos", "Bantu Pindahan Kos",
                    "Angkut kardus dan lemari penghuni kos akhir bulan.", 60000, 3f, 28f, SkillType.Komunikasi, expiresTotal));
            }

            // 9. Betulkan genteng — Setelah hujan deras, Mekanik 25
            if (ctx.weather == WeatherCondition.SetelahHujanDeras && ctx.mechanicSkill >= 25)
            {
                eligible.Add(CreateOffer("betulkan_genteng", "Betulkan Genteng",
                    "Tambal dan geser genteng bocor setelah hujan deras.", 50000, 2f, 22f, SkillType.Mekanik, expiresTotal));
            }

            // 10. Desain spanduk warung — Relasi 30, Desain 25
            if (ctx.generalRelation >= 30 && ctx.designSkill >= 25)
            {
                eligible.Add(CreateOffer("desain_spanduk_warung", "Desain Spanduk Warung",
                    "Buat spanduk promosi baru untuk warung langganan.", 75000, 2f, 16f, SkillType.DesainKomputer, expiresTotal));
            }

            // 11. Les anak tetangga — Sore, Akademik 25
            if (ctx.IsAfternoon && ctx.academicSkill >= 25)
            {
                eligible.Add(CreateOffer("les_anak_tetangga", "Les Anak Tetangga",
                    "Bimbing PR sore anak-anak sekitar kos.", 50000, 2f, 15f, SkillType.Akademik, expiresTotal));
            }

            // 12. Bantu masak hajatan — Relasi Bu Tini 60
            if (ctx.buTiniRelation >= 60)
            {
                eligible.Add(CreateOffer("bantu_masak_hajatan", "Bantu Masak Hajatan",
                    "Bantu dapur besar Bu Tini menyiapkan nasi kotak acara.", 80000, 3f, 25f, SkillType.Memasak, expiresTotal));
            }

            return eligible;
        }

        public SideJobOffer TrySpawnPrototypeSideJob()
        {
            return TrySpawnSideJob(BuildCurrentContext(), allowFallbackAntarGalon: true);
        }

        public SideJobOffer TrySpawnSideJob(SideJobContext ctx, bool allowFallbackAntarGalon = false)
        {
            if (ctx.day < FirstSideJobDay || _spawnedToday >= MaxSideJobsPerDay)
            {
                return null;
            }

            List<SideJobOffer> eligible = GetEligibleSideJobs(ctx);
            eligible.RemoveAll(o => _spawnedIdsToday.Contains(o.sideJobId));

            SideJobOffer chosen = null;
            if (eligible.Count > 0)
            {
                chosen = eligible[UnityEngine.Random.Range(0, eligible.Count)];
            }
            else if (allowFallbackAntarGalon && !_spawnedIdsToday.Contains("antar_galon"))
            {
                int expiresTotal = (ctx.day * MinutesPerDay) + (ctx.hour * 60) + OfferLifetimeMinutes;
                chosen = CreateOffer("antar_galon", "Antar Galon",
                    "Antar galon air ke kos dan rumah warga.", 20000, 1f, 15f, SkillType.Ketelitian, expiresTotal);
            }

            if (chosen == null) return null;

            int nowMinOfDay = timeManager != null ? timeManager.CurrentMinuteOfDay : ctx.hour * 60;
            int nowDay = timeManager != null ? timeManager.CurrentDay : ctx.day;
            chosen.expiresAtTotalMinutes = (nowDay * MinutesPerDay) + nowMinOfDay + OfferLifetimeMinutes;
            chosen.expiresAtMinuteOfDay = chosen.expiresAtTotalMinutes % MinutesPerDay;

            _activeOffers.Add(chosen);
            _spawnedIdsToday.Add(chosen.sideJobId);
            _spawnedToday++;
            OnSideJobSpawned?.Invoke(chosen);
            return chosen;
        }

        public void PruneExpiredOffers()
        {
            if (timeManager == null) return;
            int nowTotal = (timeManager.CurrentDay * MinutesPerDay) + timeManager.CurrentMinuteOfDay;
            for (int i = _activeOffers.Count - 1; i >= 0; i--)
            {
                SideJobOffer offer = _activeOffers[i];
                int expiry = offer.expiresAtTotalMinutes > 0
                    ? offer.expiresAtTotalMinutes
                    : (timeManager.CurrentDay * MinutesPerDay) + offer.expiresAtMinuteOfDay;

                if (nowTotal > expiry)
                {
                    _activeOffers.RemoveAt(i);
                    OnSideJobExpired?.Invoke(offer);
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

        private static SideJobOffer CreateOffer(
            string id,
            string title,
            string description,
            int wageRp,
            float durationHours,
            float energyCost,
            SkillType bonusSkill,
            int expiresAtTotalMinutes)
        {
            return new SideJobOffer
            {
                sideJobId = id,
                title = title,
                description = description,
                wageRp = wageRp,
                durationHours = durationHours,
                energyCost = energyCost,
                bonusSkill = bonusSkill,
                expiresAtTotalMinutes = expiresAtTotalMinutes,
                expiresAtMinuteOfDay = expiresAtTotalMinutes % MinutesPerDay
            };
        }
    }
}
