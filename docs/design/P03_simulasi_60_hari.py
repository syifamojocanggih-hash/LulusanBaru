#!/usr/bin/env python3
"""
P03 — Simulator Balancing 60 Hari (Lulusan Baru)
Mengimplementasikan rumus GDD Bagian 3, 4, 5, 6, 7, dan 16 untuk 4 jalur mimpi
dengan 3 pola bermain: seimbang, rajin_2shift, dan santai.

Menghasilkan:
- docs/design/P03_Simulasi_60_Hari.csv
- docs/design/P03_Laporan_Balancing.md
"""

from __future__ import annotations

import csv
import math
from dataclasses import dataclass, field
from pathlib import Path
from typing import Dict, List, Tuple


@dataclass
class DreamConfig:
    id: str
    name: str
    background: str
    main_skill: str
    start_skill: int
    entry_job_wage: int
    entry_job_energy: int
    mid_job_wage: int
    mid_job_req_skill: int
    mid_job_req_shifts: int
    adv_job_wage: int
    adv_job_req_skill: int
    adv_job_req_shifts: int
    target_skill: int
    target_shifts: int
    target_business_cost: int  # total Rp for 3 stages (or savings target for kuliah)
    extra_equipment_cost: int  # e.g., laptop Rp600.000
    requires_business: bool
    requires_mentor_rel: int


DREAMS: List[DreamConfig] = [
    DreamConfig(
        id="warung",
        name="Punya Warung Sendiri",
        background="SMK Tata Boga",
        main_skill="Memasak",
        start_skill=10,
        entry_job_wage=70_000,
        entry_job_energy=30,
        mid_job_wage=100_000,
        mid_job_req_skill=25,
        mid_job_req_shifts=10,
        adv_job_wage=150_000,
        adv_job_req_skill=40,
        adv_job_req_shifts=20,
        target_skill=40,
        target_shifts=30,
        target_business_cost=900_000,
        extra_equipment_cost=0,
        requires_business=True,
        requires_mentor_rel=60,
    ),
    DreamConfig(
        id="bengkel",
        name="Buka Bengkel Kecil",
        background="SMK Otomotif",
        main_skill="Mekanik",
        start_skill=10,
        entry_job_wage=65_000,
        entry_job_energy=35,
        mid_job_wage=100_000,
        mid_job_req_skill=25,
        mid_job_req_shifts=0,
        adv_job_wage=150_000,
        adv_job_req_skill=40,
        adv_job_req_shifts=20,
        target_skill=40,
        target_shifts=30,
        target_business_cost=900_000,
        extra_equipment_cost=0,
        requires_business=True,
        requires_mentor_rel=0,
    ),
    DreamConfig(
        id="desainer",
        name="Jadi Desainer Lepas",
        background="SMK Multimedia",
        main_skill="Desain & Komputer",
        start_skill=10,
        entry_job_wage=65_000,
        entry_job_energy=25,
        mid_job_wage=100_000,
        mid_job_req_skill=25,
        mid_job_req_shifts=0,
        adv_job_wage=170_000,  # rata-rata proyek lepas 90k-250k
        adv_job_req_skill=35,
        adv_job_req_shifts=0,
        target_skill=40,
        target_shifts=4,  # 4 proyek desain
        target_business_cost=300_000,
        extra_equipment_cost=600_000,  # laptop bekas
        requires_business=True,
        requires_mentor_rel=0,
    ),
    DreamConfig(
        id="kuliah",
        name="Kuliah Biaya Sendiri",
        background="SMA IPA",
        main_skill="Akademik",
        start_skill=10,
        entry_job_wage=60_000,
        entry_job_energy=20,
        mid_job_wage=110_000,
        mid_job_req_skill=25,
        mid_job_req_shifts=0,
        adv_job_wage=130_000,
        adv_job_req_skill=40,
        adv_job_req_shifts=0,
        target_skill=40,
        target_shifts=0,
        target_business_cost=900_000,  # tabungan target
        extra_equipment_cost=0,
        requires_business=False,
        requires_mentor_rel=0,
    ),
]


def xp_per_point(skill_level: int) -> int:
    if skill_level < 25:
        return 20
    if skill_level < 50:
        return 35
    if skill_level < 75:
        return 60
    return 100


@dataclass
class SimState:
    money: int = 500_000
    debt: int = 0
    energy: float = 100.0
    health: float = 80.0
    physique: float = 30.0
    stress: float = 10.0
    fatigue: int = 0
    reputation: float = 50.0
    mentor_rel: int = 10
    skill: int = 10
    skill_xp: float = 0.0
    passed_tier: int = 0  # 0, 25, 50, 75
    days_without_skill: int = 0
    days_without_exercise: int = 0
    consecutive_work_days: int = 0
    total_shifts: int = 0
    dream_shifts: int = 0
    freelance_projects: int = 0
    has_laptop: bool = False
    business_stage: int = 0
    business_paid: int = 0
    in_shared_room: bool = False
    sick_days_left: int = 0
    sick_count: int = 0
    hospital_count: int = 0
    courses_taken: int = 0
    side_jobs_done: int = 0
    remittance_sent: int = 0
    exam_25_passed: bool = False
    exam_50_passed: bool = False
    illness_risk_accum: float = 0.0


def add_skill_xp(state: SimState, raw_xp: float, same_skill_count_today: int) -> float:
    if same_skill_count_today == 0:
        mult = 1.0
    elif same_skill_count_today == 1:
        mult = 0.5
    else:
        mult = 0.0

    if state.energy < 40 or state.stress > 60:
        mult *= 0.5

    gained = raw_xp * mult
    state.skill_xp += gained
    state.days_without_skill = 0

    while True:
        cap = 24 if not state.exam_25_passed else (49 if not state.exam_50_passed else 74)
        if state.skill >= cap:
            state.skill_xp = 0.0
            break
        need = xp_per_point(state.skill)
        if state.skill_xp >= need:
            state.skill_xp -= need
            state.skill += 1
        else:
            break
    return gained


def simulate(dream: DreamConfig, playstyle: str) -> Tuple[List[Dict[str, object]], Dict[str, object]]:
    """
    Playstyles:
    - seimbang: 1 shift/hari, libur hari ke-6 (istirahat/olahraga), kursus tiap 4-5 hari, makan layak bila mampu.
    - rajin_2shift: 2 shift hampir setiap hari, makan hemat, jarang libur (uji GDD 16.2).
    - santai: 1 shift 4 hari/minggu, banyak istirahat/santai/latihan mandiri, jarang kursus.
    """
    state = SimState(skill=dream.start_skill)
    rows: List[Dict[str, object]] = []

    for day in range(1, 61):
        actions: List[str] = []
        same_skill_today = 0
        shifts_today = 0
        daily_income = 0
        daily_expense = 0

        # 1. Jika sedang sakit / rawat inap
        if state.sick_days_left > 0:
            state.sick_days_left -= 1
            state.consecutive_work_days = 0
            state.fatigue = max(0, state.fatigue - 1)
            state.stress = max(0.0, state.stress - 5.0)
            state.health = min(100.0, state.health + 8.0)
            actions.append("Pemulihan Sakit")
        else:
            # 2. Evaluasi ujian naik tingkat di skill 24
            if state.skill == 24 and not state.exam_25_passed and state.money >= 100_000:
                state.money -= 100_000
                daily_expense += 100_000
                state.exam_25_passed = True
                state.passed_tier = 25
                state.skill = 25
                actions.append("Ujian Tingkat Dasar (Rp100k)")

            # 3. Beli laptop untuk jalur desainer jika uang cukup
            if dream.extra_equipment_cost > 0 and not state.has_laptop and state.money >= dream.extra_equipment_cost + 150_000:
                state.money -= dream.extra_equipment_cost
                daily_expense += dream.extra_equipment_cost
                state.has_laptop = True
                actions.append("Beli Laptop Bekas (Rp600k)")

            # 4. Investasi tahap usaha (jika mimpi membutuhkan usaha)
            if dream.requires_business and state.business_stage < 3:
                stage_specs = [
                    (1, 0.30, 25),
                    (2, 0.40, 30),
                    (3, 0.30, 35),
                ]
                nxt_stage, ratio, req_skill = stage_specs[state.business_stage]
                cost = int(dream.target_business_cost * ratio)
                reserve = 120_000 if day < 55 else 30_000
                if state.skill >= req_skill and state.money >= cost + reserve:
                    state.money -= cost
                    daily_expense += cost
                    state.business_paid += cost
                    state.business_stage = nxt_stage
                    actions.append(f"Bangun Usaha Tahap {nxt_stage} (Rp{cost//1000}k)")

            # 5. Pilih jadwal kerja & aktivitas sesuai playstyle
            is_rest_day = (
                (playstyle == "seimbang" and day % 6 == 0)
                or (playstyle == "santai" and day % 3 == 0)
            )

            # Tentukan pekerjaan aktif
            if dream.id == "desainer" and state.skill >= dream.adv_job_req_skill and state.has_laptop:
                wage, base_e, is_freelance = dream.adv_job_wage, 30, True
            elif state.skill >= dream.adv_job_req_skill and state.dream_shifts >= dream.adv_job_req_shifts:
                wage, base_e, is_freelance = dream.adv_job_wage, dream.entry_job_energy, False
            elif state.skill >= dream.mid_job_req_skill and state.dream_shifts >= dream.mid_job_req_shifts:
                wage, base_e, is_freelance = dream.mid_job_wage, dream.entry_job_energy, False
            else:
                wage, base_e, is_freelance = dream.entry_job_wage, dream.entry_job_energy, False

            energy_mult = 1.3 - (state.physique / 200.0)

            if not is_rest_day:
                target_shifts_today = 2 if (playstyle == "rajin_2shift" and day >= 4) else 1
                for s_idx in range(target_shifts_today):
                    shift_e = base_e * energy_mult * (1.5 if s_idx == 1 else 1.0)
                    if state.energy < shift_e:
                        break
                    # Hitung kinerja (GDD 4.1)
                    minigame_score = 78.0 if playstyle != "rajin_2shift" else 70.0
                    perf = (
                        0.40 * state.skill
                        + 0.25 * minigame_score
                        + 0.20 * state.health
                        + 0.15 * state.energy
                        - (10.0 if state.stress > 70 else 0.0)
                    )
                    perf = max(0.0, min(100.0, perf))
                    earned = int(wage * (1.15 if perf >= 80 else 1.0))
                    if perf >= 80:
                        state.reputation = min(100.0, state.reputation + 3)
                    elif perf >= 50:
                        state.reputation = min(100.0, state.reputation + 1)
                    else:
                        state.reputation = max(0.0, state.reputation - 2)

                    state.energy = max(0.0, state.energy - shift_e)
                    if s_idx == 1:
                        state.stress = min(100.0, state.stress + 12.0)

                    state.money += earned
                    daily_income += earned
                    shifts_today += 1
                    state.total_shifts += 1
                    if is_freelance:
                        state.freelance_projects += 1
                    state.dream_shifts += 1
                    add_skill_xp(state, 12.0, same_skill_today)
                    same_skill_today += 1
                    actions.append(f"Shift {s_idx+1} (Rp{earned//1000}k)")

                # Transport harian jika keluar kerja
                if shifts_today > 0:
                    state.money -= 5_000
                    daily_expense += 5_000

            # 6. Aktivitas tambahan (kursus / latihan / job dadakan / santai / relasi)
            if playstyle == "seimbang":
                # Ngobrol mentor sekali sehari (+2 relasi)
                if dream.requires_mentor_rel > 0 and state.mentor_rel < dream.requires_mentor_rel:
                    state.mentor_rel = min(100, state.mentor_rel + 2)
                # Kursus tiap 4 hari bila skill < target & uang cukup
                if day % 4 == 0 and state.skill < dream.target_skill and state.money >= 150_000 and state.energy >= 25:
                    state.money -= 75_000
                    daily_expense += 75_000
                    state.energy -= 25
                    add_skill_xp(state, 40.0, same_skill_today)
                    same_skill_today += 1
                    state.courses_taken += 1
                    actions.append("Kursus (Rp75k)")
                elif is_rest_day:
                    # Hari libur: olahraga + istirahat
                    if state.energy >= 25:
                        state.energy -= 25
                        phys_gain = 3 if state.physique < 50 else (2 if state.physique < 75 else 1)
                        state.physique = min(100.0, state.physique + phys_gain)
                        state.stress = max(0.0, state.stress - 3.0)
                        state.days_without_exercise = 0
                        actions.append("Olahraga")
                    state.energy = min(100.0, state.energy + 15)
                    state.stress = max(0.0, state.stress - 8.0)
                    actions.append("Istirahat/Hobi")
                elif day >= 4 and day % 5 == 0 and state.energy >= 20:
                    # Job dadakan berpola (rata-rata Rp50k, +4 XP)
                    state.money += 50_000
                    daily_income += 50_000
                    state.energy = max(0.0, state.energy - 18)
                    add_skill_xp(state, 4.0, same_skill_today)
                    same_skill_today += 1
                    state.side_jobs_done += 1
                    actions.append("Job Dadakan (+Rp50k)")
                elif state.skill < dream.target_skill and state.energy >= 25 and state.stress < 50:
                    state.energy -= 20
                    add_skill_xp(state, 10.0, same_skill_today)
                    same_skill_today += 1
                    actions.append("Latihan Mandiri")
                else:
                    state.energy = min(100.0, state.energy + 15)
                    state.stress = max(0.0, state.stress - 8.0)
                    actions.append("Santai")

            elif playstyle == "santai":
                if dream.requires_mentor_rel > 0 and state.mentor_rel < dream.requires_mentor_rel:
                    state.mentor_rel = min(100, state.mentor_rel + 2)
                if day % 8 == 0 and state.skill < dream.target_skill and state.money >= 180_000 and state.energy >= 25:
                    state.money -= 75_000
                    daily_expense += 75_000
                    state.energy -= 25
                    add_skill_xp(state, 40.0, same_skill_today)
                    same_skill_today += 1
                    state.courses_taken += 1
                    actions.append("Kursus (Rp75k)")
                else:
                    state.energy = min(100.0, state.energy + 15)
                    state.stress = max(0.0, state.stress - 8.0)
                    actions.append("Santai/Memancing")

            elif playstyle == "rajin_2shift":
                if dream.requires_mentor_rel > 0 and day % 2 == 0:
                    state.mentor_rel = min(100, state.mentor_rel + 2)

            # 7. Update kerja beruntun & lelah menumpuk
            if shifts_today > 0:
                state.consecutive_work_days += 1
            else:
                state.consecutive_work_days = 0

            if shifts_today >= 2:
                state.fatigue = min(5, state.fatigue + 1)
            else:
                state.fatigue = max(0, state.fatigue - 1)

            if state.consecutive_work_days > 5:
                state.stress = min(100.0, state.stress + 6.0)

            if state.fatigue >= 3:
                state.health = max(0.0, state.health - 3.0)

            # 8. Efek stres ke kesehatan
            if state.stress >= 75:
                state.health = max(0.0, state.health - 5.0)
            elif state.stress >= 50:
                state.health = max(0.0, state.health - 2.0)

            # 9. Makan harian
            if playstyle == "rajin_2shift" or state.money < 60_000:
                # Makan hemat
                state.money -= 20_000
                daily_expense += 20_000
                state.health = max(0.0, state.health - 1.0)
            else:
                # Makan layak
                state.money -= 35_000
                daily_expense += 35_000
                state.health = min(100.0, state.health + 1.0)

            # 10. Kejadian kunci cerita (GDD 2.3): Kiriman rumah hari 15 & Ibu sakit hari 40
            if day == 15 and state.money >= 150_000:
                send = 100_000
                state.money -= send
                daily_expense += send
                state.remittance_sent += send
                state.stress = max(0.0, state.stress - 5.0)
                actions.append("Kirim Uang ke Rumah (Rp100k)")
            if day == 40:
                if state.money >= 250_000:
                    send = 150_000
                    state.money -= send
                    daily_expense += send
                    state.remittance_sent += send
                    actions.append("Bantu Obat Ibu (Rp150k)")
                else:
                    state.stress = min(100.0, state.stress + 10.0)
                    actions.append("Jujur Belum Bisa Kirim Obat Ibu")

            # 11. Tagihan kos hari ke-30 & 60 (bulan 1 sudah dibayar di awal)
            if day == 30:
                rent = 350_000 if state.in_shared_room else 600_000
                if state.money >= rent:
                    state.money -= rent
                    daily_expense += rent
                    actions.append(f"Bayar Kos (Rp{rent//1000}k)")
                else:
                    state.in_shared_room = True
                    state.money -= 350_000
                    daily_expense += 350_000
                    actions.append("Pindah Kamar Bersama (Rp350k)")

            # 12. Penurunan fisik (7 hari tanpa aktivitas fisik) & keahlian (14 hari tidak dipakai)
            if "Olahraga" not in actions:
                state.days_without_exercise += 1
                if state.days_without_exercise >= 7:
                    state.physique = max(0.0, state.physique - 2.0)
                    state.days_without_exercise = 0
            if same_skill_today == 0:
                state.days_without_skill += 1
                if state.days_without_skill >= 14 and (state.days_without_skill - 14) % 7 == 0:
                    if state.skill > state.passed_tier:
                        state.skill -= 1

            # 13. Risiko sakit deterministik (akumulasi ekspektasi agar konsisten untuk spreadsheet)
            if state.health <= 0:
                state.hospital_count += 1
                state.sick_days_left = 5
                state.debt += 750_000
                state.health = 40.0
                actions.append("RAWAT INAP 5 Hari (Utang Rp750k)")
            else:
                risk = 0.0 if state.health >= 60 else (0.05 if state.health >= 40 else 0.20)
                state.illness_risk_accum += risk
                if state.illness_risk_accum >= 1.0:
                    state.illness_risk_accum -= 1.0
                    state.sick_count += 1
                    if state.money >= 150_000:
                        state.money -= 150_000
                        daily_expense += 150_000
                        state.sick_days_left = 1
                        actions.append("Sakit + Berobat Klinik (Rp150k, 1 hari)")
                    else:
                        state.sick_days_left = 2
                        actions.append("Sakit Tanpa Berobat (2 hari)")

        # 14. Tidur -> pemulihan energi (GDD 4.1)
        base_sleep = 55.0 if state.in_shared_room else 70.0
        if state.health < 40:
            base_sleep -= 15.0
        if state.stress >= 75:
            base_sleep -= 30.0
        elif state.stress >= 50:
            base_sleep -= 15.0
        base_sleep -= 6.0 * state.fatigue
        state.energy = max(10.0, min(100.0, state.energy + max(10.0, base_sleep)))

        rows.append(
            {
                "mimpi": dream.id,
                "pola": playstyle,
                "hari": day,
                "uang": state.money,
                "utang": state.debt,
                "energi": round(state.energy, 1),
                "kesehatan": round(state.health, 1),
                "fisik": round(state.physique, 1),
                "stres": round(state.stress, 1),
                "lelah_menumpuk": state.fatigue,
                "keahlian_utama": state.skill,
                "shift_mimpi": state.dream_shifts,
                "tahap_usaha": state.business_stage,
                "relasi_mentor": state.mentor_rel,
                "pemasukan": daily_income,
                "pengeluaran": daily_expense,
                "aksi": " | ".join(actions),
            }
        )

    # Hitung progres akhir hari ke-60 (GDD Bagian 7)
    checks: List[float] = [min(1.0, state.skill / dream.target_skill)]
    if dream.target_shifts > 0:
        actual_s = state.freelance_projects if dream.id == "desainer" else state.dream_shifts
        checks.append(min(1.0, actual_s / dream.target_shifts))
    if dream.requires_business:
        checks.append(min(1.0, state.business_paid / dream.target_business_cost))
    else:
        checks.append(min(1.0, max(0, state.money) / dream.target_business_cost))
    if dream.extra_equipment_cost > 0:
        checks.append(1.0 if state.has_laptop else 0.0)
    if dream.requires_mentor_rel > 0:
        checks.append(min(1.0, state.mentor_rel / dream.requires_mentor_rel))

    progress_pct = round((sum(checks) / len(checks)) * 100.0, 1)
    if all(c >= 1.0 for c in checks):
        ending = "Mimpi Tercapai"
    elif progress_pct >= 70.0:
        ending = "Selangkah Lagi"
    elif state.reputation >= 60.0:
        ending = "Arah Baru"
    else:
        ending = "Pulang Sebentar"

    summary = {
        "mimpi": dream.name,
        "pola": playstyle,
        "uang_akhir": state.money,
        "utang": state.debt,
        "keahlian_akhir": state.skill,
        "shift_mimpi": state.freelance_projects if dream.id == "desainer" else state.dream_shifts,
        "tahap_usaha": state.business_stage,
        "kursus": state.courses_taken,
        "kali_sakit": state.sick_count,
        "rawat_inap": state.hospital_count,
        "progres_pct": progress_pct,
        "ending": ending,
    }
    return rows, summary


def main() -> None:
    out_dir = Path(__file__).resolve().parent
    csv_path = out_dir / "P03_Simulasi_60_Hari.csv"
    md_path = out_dir / "P03_Laporan_Balancing.md"

    all_rows: List[Dict[str, object]] = []
    summaries: List[Dict[str, object]] = []

    for dream in DREAMS:
        for style in ("seimbang", "rajin_2shift", "santai"):
            rows, summary = simulate(dream, style)
            all_rows.extend(rows)
            summaries.append(summary)

    fieldnames = list(all_rows[0].keys())
    with csv_path.open("w", newline="", encoding="utf-8") as f:
        writer = csv.DictWriter(f, fieldnames=fieldnames)
        writer.writeheader()
        writer.writerows(all_rows)

    lines = [
        "# P03 — Laporan Simulasi & Balancing 60 Hari (Lulusan Baru)",
        "",
        "Dihasilkan otomatis oleh `docs/design/P03_simulasi_60_hari.py` berdasarkan rumus **GDD Bagian 3–7 & 16**.",
        "File harian lengkap (720 baris: 4 mimpi × 3 pola × 60 hari) tersedia di `docs/design/P03_Simulasi_60_Hari.csv` (siap impor ke Google Sheets).",
        "",
        "## Ringkasan Hasil Hari ke-60",
        "",
        "| Mimpi | Pola Bermain | Uang Akhir | Utang | Keahlian | Shift/Proyek | Usaha | Kursus | Sakit | Rawat Inap | Progres | Ending |",
        "| :--- | :--- | ---: | ---: | ---: | ---: | :---: | ---: | ---: | ---: | ---: | :--- |",
    ]
    for s in summaries:
        lines.append(
            f"| {s['mimpi']} | `{s['pola']}` | Rp{s['uang_akhir']:,} | Rp{s['utang']:,} | "
            f"{s['keahlian_akhir']} | {s['shift_mimpi']} | {s['tahap_usaha']}/3 | {s['kursus']} | "
            f"{s['kali_sakit']} | {s['rawat_inap']} | {s['progres_pct']}% | **{s['ending']}** |"
        )

    lines.extend(
        [
            "",
            "## Validasi Gerbang Tahap 1 (GDD Bagian 16)",
            "- **Uji 1 (Pola Seimbang):** Keempat mimpi harus bisa mencapai **Mimpi Tercapai** tanpa keberuntungan, dengan kursus tiap ~4 hari, ujian tingkat, kiriman rumah, dan biaya usaha.",
            "- **Uji 2 (Pola 2 Shift Tanpa Henti):** Uang lebih besar di awal, namun mengalami sakit/rawat inap lebih sering dan keahlian akhir lebih rendah dibanding pola seimbang.",
            "- **Uji 3 (Pola Santai):** Tidak bangkrut permanen, tetap sehat, tetapi progres lebih rendah (**Selangkah Lagi** / **Arah Baru**).",
            "- **Catatan Tuning:** Jika ada jalur yang belum mencapai 100% di pola `seimbang` (mis. `desainer` karena biaya laptop + proyek), jadikan bahan penyetelan angka awal sebelum masuk Tahap 2 (`P09`/`P11`).",
            "",
        ]
    )
    md_path.write_text("\n".join(lines), encoding="utf-8")
    print(f"Wrote {csv_path} ({len(all_rows)} rows) and {md_path}")


if __name__ == "__main__":
    main()
