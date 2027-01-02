using System;
using System.Collections.Generic;
using UnityEngine;
using LulusanBaru.Economy;
using LulusanBaru.Jobs;
using LulusanBaru.Stats;
using LulusanBaru.TimeSystem;

namespace LulusanBaru.NPC
{
    /// <summary>
    /// P23 / GDD 2.3, 9, & 13 — Sistem dialog & 10 kejadian berpilihan dengan jeda anti-ulang 14 hari.
    /// </summary>
    public class StoryEventManager : MonoBehaviour
    {
        public const int RepeatCooldownDays = 14;

        [SerializeField] private GameTimeManager timeManager;
        [SerializeField] private CharacterStatsManager statsManager;
        [SerializeField] private EconomyManager economyManager;
        [SerializeField] private WorkShiftManager shiftManager;
        [SerializeField] private NpcRelationManager npcManager;

        private readonly List<StoryEventDefinition> _events = new List<StoryEventDefinition>();
        private readonly Dictionary<string, int> _lastTriggeredDay = new Dictionary<string, int>();

        public IReadOnlyList<StoryEventDefinition> AllEvents
        {
            get
            {
                EnsureEventsInitialized();
                return _events;
            }
        }

        public event Action<StoryEventDefinition, EventChoiceEffect> OnEventChoiceApplied;

        public void ConfigureDependencies(
            GameTimeManager time,
            CharacterStatsManager stats,
            EconomyManager economy,
            WorkShiftManager shifts,
            NpcRelationManager npcs)
        {
            timeManager = time;
            statsManager = stats;
            economyManager = economy;
            shiftManager = shifts;
            npcManager = npcs;
            EnsureEventsInitialized();
        }

        public static StoryChapter GetChapterForDay(int day)
        {
            if (day <= 5) return StoryChapter.Merantau;
            if (day <= 15) return StoryChapter.GajianPertama;
            if (day <= 30) return StoryChapter.PilihArah;
            if (day <= 48) return StoryChapter.Ujian;
            return StoryChapter.Langkahku;
        }

        public bool CanTriggerEvent(StoryEventDefinition ev, int currentDay, float currentStress)
        {
            if (ev == null) return false;
            if (currentDay < ev.minDay || currentDay > ev.maxDay) return false;
            if (ev.requiresHighStress && currentStress < 50f) return false;
            if (_lastTriggeredDay.TryGetValue(ev.eventId, out int lastDay) && (currentDay - lastDay) < RepeatCooldownDays)
            {
                return false;
            }
            return true;
        }

        public StoryEventDefinition GetNextAvailableEvent()
        {
            EnsureEventsInitialized();
            int day = timeManager != null ? timeManager.CurrentDay : 1;
            float stress = statsManager != null ? statsManager.Stress : 10f;

            for (int i = 0; i < _events.Count; i++)
            {
                if (CanTriggerEvent(_events[i], day, stress))
                {
                    return _events[i];
                }
            }
            return null;
        }

        public StoryEventDefinition GetEventById(string eventId)
        {
            EnsureEventsInitialized();
            return _events.Find(e => e.eventId == eventId);
        }

        public bool ApplyChoice(StoryEventDefinition ev, int choiceIndex, out string outcomeText)
        {
            if (ev == null || choiceIndex < 0 || choiceIndex >= ev.choices.Count)
            {
                outcomeText = "Pilihan tidak valid.";
                return false;
            }

            int day = timeManager != null ? timeManager.CurrentDay : 1;
            EventChoiceEffect choice = ev.choices[choiceIndex];

            if (choice.moneyDeltaRp < 0 && economyManager != null)
            {
                int cost = -choice.moneyDeltaRp;
                if (!economyManager.TrySpend(day, cost, "Kejadian", ev.title))
                {
                    outcomeText = $"Saldo tidak cukup (butuh Rp{cost:N0}). Pilih opsi lain.";
                    return false;
                }
            }
            else if (choice.moneyDeltaRp > 0 && economyManager != null)
            {
                economyManager.AddIncome(day, choice.moneyDeltaRp, "Kejadian", ev.title);
            }

            if (statsManager != null)
            {
                if (Mathf.Abs(choice.energyDelta) > 0.001f) statsManager.ModifyEnergy(choice.energyDelta, ev.title);
                if (Mathf.Abs(choice.healthDelta) > 0.001f) statsManager.ModifyHealth(choice.healthDelta, ev.title);
                if (Mathf.Abs(choice.stressDelta) > 0.001f) statsManager.ModifyStress(choice.stressDelta, ev.title);
            }

            if (npcManager != null && !string.IsNullOrWhiteSpace(choice.targetNpcId) && choice.relationDelta != 0)
            {
                npcManager.ModifyRelation(choice.targetNpcId, choice.relationDelta);
            }

            if (shiftManager != null && !string.IsNullOrWhiteSpace(choice.targetWorkplace) && Mathf.Abs(choice.reputationDelta) > 0.001f)
            {
                shiftManager.AdjustWorkplaceReputation(choice.targetWorkplace, choice.reputationDelta);
            }

            _lastTriggeredDay[ev.eventId] = day;
            outcomeText = choice.responseText;
            OnEventChoiceApplied?.Invoke(ev, choice);
            return true;
        }

        private void EnsureEventsInitialized()
        {
            if (_events.Count > 0) return;

            // 1. Pesan awal Ibu (Hari 1)
            _events.Add(new StoryEventDefinition("ibu_hari1_pesan", "Pesan Pertama Ibu", "Ibu",
                "\"Coba dulu. Kalau capek, pulang juga tidak apa-apa.\"", 1, 5, false,
                new EventChoiceEffect("Iya Bu, doakan ya.", "Ibu tersenyum lega lewat telepon.", stressDelta: -5f, targetNpcId: "ibu", relationDelta: 4),
                new EventChoiceEffect("Aku pasti sukses cepat!", "Ibu tertawa kecil: 'Yang penting sehat dulu.'", stressDelta: -2f, targetNpcId: "ibu", relationDelta: 2)));

            // 2. Bu Tini Hari 1 (GDD 13)
            _events.Add(new StoryEventDefinition("butini_wawancara_pertama", "Obrolan Warung Bu Tini", "Bu Tini",
                "\"Pernah kerja?\"", 1, 5, false,
                new EventChoiceEffect("Belum, Bu. Tapi saya mau belajar.", "\"Ya sudah. Piring di belakang tidak peduli ijazahmu.\"", targetNpcId: "bu_tini", relationDelta: 5, targetWorkplace: "Warung Makan Bu Tini", reputationDelta: 3),
                new EventChoiceEffect("Lumayan bisa dikit-dikit, Bu.", "\"Jangan besar kepala dulu, lihat nanti di dapur.\"", targetNpcId: "bu_tini", relationDelta: 1)));

            // 3. Ibu menelepon saat stres tinggi (GDD 13)
            _events.Add(new StoryEventDefinition("ibu_telepon_stres", "Telepon dari Ibu", "Ibu",
                "\"Sudah makan?\"", 2, 999, true,
                new EventChoiceEffect("Sudah, Bu.", "Ibu tenang mendengar suaramu.", stressDelta: -3f, targetNpcId: "ibu", relationDelta: 2),
                new EventChoiceEffect("Belum sempat.", "Ibu mengingatkan jangan sampai sakit di perantauan.", stressDelta: -2f, targetNpcId: "ibu", relationDelta: 3),
                new EventChoiceEffect("Aku capek.", "\"Capek boleh. Cerita ke Ibu.\"", stressDelta: -12f, targetNpcId: "ibu", relationDelta: 8)));

            // 4. Jono pinjam Rp100.000 (GDD 9)
            _events.Add(new StoryEventDefinition("jono_pinjam_100k", "Jono Pinjam Uang", "Jono",
                "\"Boleh pinjam Rp100.000 dulu? Minggu depan kuganti pas gajian.\"", 4, 60, false,
                new EventChoiceEffect("Pinjamkan Rp100.000", "Jono berterima kasih banget dan janji ingat budimu.", moneyDeltaRp: -100000, stressDelta: 3f, targetNpcId: "jono", relationDelta: 10),
                new EventChoiceEffect("Maaf, uangku pas-pasan.", "Jono mengangguk paham walau agak kecewa.", targetNpcId: "jono", relationDelta: -2)));

            // 5. Hujan deras saat antar paket (GDD 9)
            _events.Add(new StoryEventDefinition("hujan_deras_paket", "Hujan Deras Saat Kerja", "Situasi",
                "Hujan deras turun di gang utama saat paket masih banyak.", 4, 60, false,
                new EventChoiceEffect("Terobos hujan", "Paket tepat waktu, tapi badan mulai menggigil.", healthDelta: -6f, stressDelta: 2f, targetWorkplace: "Pangkalan Kurir Jono", reputationDelta: 4),
                new EventChoiceEffect("Berteduh sebentar", "Kesehatan terjaga, tapi pengiriman agak terlambat.", stressDelta: -2f, targetWorkplace: "Pangkalan Kurir Jono", reputationDelta: -2)));

            // 6. Bos minta lembur (GDD 9)
            _events.Add(new StoryEventDefinition("bos_minta_lembur", "Permintaan Lembur", "Bos",
                "\"Pesanan menumpuk. Bisa lembur 2 jam? Ada bonus Rp45.000.\"", 6, 60, false,
                new EventChoiceEffect("Terima lembur", "Dapat tambahan uang dan pujian bos, walau capek.", moneyDeltaRp: 45000, energyDelta: -20f, stressDelta: 5f, targetWorkplace: "Warung Makan Bu Tini", reputationDelta: 5),
                new EventChoiceEffect("Tolak baik-baik", "Energi tetap aman untuk besok pagi.", stressDelta: -2f, targetWorkplace: "Warung Makan Bu Tini", reputationDelta: -1)));

            // 7. Kak Bimo menawarkan arah (Bab 2-3)
            _events.Add(new StoryEventDefinition("kak_bimo_mentor", "Ajakan Belajar Kak Bimo", "Kak Bimo",
                "\"Kalau mau kuliah atau naik level keahlian, mampir saja ke Balai Kursus.\"", 10, 35, false,
                new EventChoiceEffect("Siap Kak, nanti aku mampir!", "Kak Bimo senang dan mencatat namamu.", stressDelta: -4f, targetNpcId: "kak_bimo", relationDelta: 6),
                new EventChoiceEffect("Nanti kalau uang sudah cukup.", "\"Tidak apa-apa, pelan-pelan saja.\"", targetNpcId: "kak_bimo", relationDelta: 2)));

            // 8. Ibu minta bantuan biaya obat (GDD 2.3 & 9 — Hari 40)
            _events.Add(new StoryEventDefinition("ibu_minta_obat_hari40", "Kabar Ibu Sakit", "Ibu",
                "\"Nak, bulan ini biaya obat agak berat (Rp200.000)...\"", 38, 45, false,
                new EventChoiceEffect("Kirim penuh (Rp200.000)", "Ibu terharu dan hatimu terasa jauh lebih ringan.", moneyDeltaRp: -200000, stressDelta: -10f, targetNpcId: "ibu", relationDelta: 15),
                new EventChoiceEffect("Kirim sebagian (Rp100.000)", "Ibu bilang sangat terbantu dan memintamu jaga diri.", moneyDeltaRp: -100000, stressDelta: -3f, targetNpcId: "ibu", relationDelta: 8),
                new EventChoiceEffect("Jujur belum bisa kirim", "Ibu memaklumi, tapi rasa khawatir membuat stres naik.", stressDelta: 8f, targetNpcId: "ibu", relationDelta: 1)));

            // 9. Tawaran gaji besar jam panjang (GDD 2.3 & 9)
            _events.Add(new StoryEventDefinition("tawaran_gaji_besar", "Tawaran Gaji Besar", "Pemberi Kerja",
                "\"Shift ekstra 6 jam, langsung dibayar Rp180.000. Mau ambil?\"", 31, 48, false,
                new EventChoiceEffect("Ambil tawaran", "Uang langsung masuk banyak, tapi tenaga dan stres terkuras.", moneyDeltaRp: 180000, energyDelta: -35f, healthDelta: -8f, stressDelta: 15f),
                new EventChoiceEffect("Tetap jaga ritme", "Kamu menolak kerja berlebih demi kesehatan.", stressDelta: -3f, healthDelta: 2f)));

            // 10. Skema cepat kaya (GDD 9)
            _events.Add(new StoryEventDefinition("skema_cepat_kaya", "Tawaran Cepat Kaya", "Kenalan",
                "\"Modal Rp150.000 saja, katanya minggu depan jadi dua kali lipat!\"", 12, 55, false,
                new EventChoiceEffect("Ikut skema", "Nomornya tidak bisa dihubungi lagi... uang hilang dan stres naik.", moneyDeltaRp: -150000, stressDelta: 15f),
                new EventChoiceEffect("Tolak tegas", "Kamu memilih jalan kerja jujur yang pasti.", stressDelta: -2f, targetNpcId: "pak_darto", relationDelta: 3)));
        }
    }
}
