using System;
using System.Collections.Generic;
using UnityEngine;

namespace LulusanBaru.NPC
{
    /// <summary>
    /// P19 / P31 logic core (GDD 8 & 10) — Jadwal & relasi 8 NPC Kota Sumberasri.
    /// Ngobrol +2 (sekali sehari), bantu +8, janji dilanggar -10.
    /// Ambang akses: 30 info, 60 rekomendasi, 80 cerita pribadi.
    /// </summary>
    public class NpcRelationManager : MonoBehaviour
    {
        public const int TalkRelationBonus = 2;
        public const int HelpRelationBonus = 8;
        public const int BrokenPromisePenalty = -10;

        private readonly Dictionary<string, NpcProfileState> _npcs = new Dictionary<string, NpcProfileState>(StringComparer.OrdinalIgnoreCase);

        public event Action<NpcProfileState, int> OnRelationChanged;

        private void Awake()
        {
            InitializeDefaultNpcs();
        }

        public void InitializeDefaultNpcs()
        {
            if (_npcs.Count > 0) return;

            Register("ibu", "Ibu", "Keluarga (telepon)", "Telepon", "Telepon", "Telepon", 50);
            Register("bu_ratmi", "Bu Ratmi", "Pemilik Kos", "Halaman Kos", "Ruang Tamu Kos", "Kamar Bu Ratmi", 20);
            Register("bu_tini", "Bu Tini", "Pemilik Warung", "Pasar", "Warung Makan", "Warung Makan", 25);
            Register("jono", "Jono", "Minimarket & Kurir", "Pangkalan Kurir", "Minimarket", "Pos Ronda", 20);
            Register("koh_aan", "Koh Aan", "Bos Pasar", "Gudang Pasar", "Kantor Pasar", "Kios Pasar", 15);
            Register("pak_darto", "Pak Darto", "Montir & Pemilik Bengkel", "Bengkel", "Bengkel", "Pos Ronda", 15);
            Register("mbak_sekar", "Mbak Sekar", "Pemilik Percetakan", "Percetakan", "Percetakan", "Studio Lantai 2", 15);
            Register("kak_bimo", "Kak Bimo", "Mentor Balai Kursus", "Balai Kursus", "Taman Baca", "Kamar Kos Kak Bimo", 20);
        }

        private void Register(string id, string name, string role, string m, string n, string night, int initialRel)
        {
            _npcs[id] = new NpcProfileState
            {
                npcId = id,
                displayName = name,
                role = role,
                morningLocation = m,
                noonLocation = n,
                nightLocation = night,
                relation = Mathf.Clamp(initialRel, 0, 100)
            };
        }

        public NpcProfileState GetNpc(string npcId)
        {
            InitializeDefaultNpcs();
            return _npcs.TryGetValue(npcId, out var npc) ? npc : null;
        }

        public List<NpcProfileState> GetAllNpcs()
        {
            InitializeDefaultNpcs();
            return new List<NpcProfileState>(_npcs.Values);
        }

        public int GetRelation(string npcId) => GetNpc(npcId)?.relation ?? 0;

        public float GetAverageRelation()
        {
            InitializeDefaultNpcs();
            if (_npcs.Count == 0) return 0f;
            float sum = 0f;
            foreach (var kv in _npcs) sum += kv.Value.relation;
            return sum / _npcs.Count;
        }

        public bool TalkDaily(string npcId, int currentDay)
        {
            NpcProfileState npc = GetNpc(npcId);
            if (npc == null || npc.lastTalkDay == currentDay) return false;
            npc.lastTalkDay = currentDay;
            ModifyRelation(npcId, TalkRelationBonus);
            return true;
        }

        public void HelpNpc(string npcId) => ModifyRelation(npcId, HelpRelationBonus);
        public void BreakPromise(string npcId) => ModifyRelation(npcId, BrokenPromisePenalty);

        public int ModifyRelation(string npcId, int delta)
        {
            NpcProfileState npc = GetNpc(npcId);
            if (npc == null) return 0;
            npc.relation = Mathf.Clamp(npc.relation + delta, 0, 100);
            OnRelationChanged?.Invoke(npc, delta);
            return npc.relation;
        }

        public bool CanGiveRecommendation(string npcId, float workplaceReputation)
        {
            NpcProfileState npc = GetNpc(npcId);
            return npc != null && npc.UnlockedRecommendation && workplaceReputation >= 70f;
        }
    }
}
