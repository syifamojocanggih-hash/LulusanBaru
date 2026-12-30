# P04 — Prototipe Kertas (Lulusan Baru)

> **Tujuan (Gerbang Tahap 1):** Menguji apakah **30 hari di kertas** memiliki pilihan yang menarik, konsekuensi nyata antar-stat, dan **tidak ada satu strategi dominan** yang selalu menang untuk semua mimpi.

---

## 1. Perlengkapan Main
- 1 lembar **Kartu Karakter & Stat** (Uang, Energi, Kesehatan, Fisik, Stres, Lelah Menumpuk, Keahlian, Reputasi, Relasi).
- 1 lembar **Kalender 30 Hari** dengan 4 slot shift per hari: **Pagi (06–10)**, **Siang (11–15)**, **Sore (16–20)**, **Malam (21–01)**.
- 1 dadu 6 sisi (d6) untuk simulasi kinerja minigame & risiko sakit/job dadakan.
- 12 kartu **Job Dadakan** (mulai Hari ke-4) dan 10 kartu **Kejadian Acak**.

## 2. Kondisi Awal (Hari 1)
- **Uang:** Rp500.000 (Kos bulan 1 sudah lunas; jatuh tempo berikutnya Hari ke-30: Rp600.000)
- **Stat:** Energi `100`, Kesehatan `80`, Fisik `30`, Stres `10`, Lelah Menumpuk `0`, Reputasi `50`
- **Latar Pendidikan (pilih 1):**
  - SMA IPA: Akademik `+10`, Ketelitian `+5`
  - SMA IPS: Akademik `+5`, Komunikasi `+5`
  - SMK Tata Boga: Memasak `+10`
  - SMK Otomotif: Mekanik `+10`
  - SMK Multimedia: Desain & Komputer `+10`
- **Mimpi Aktif (pilih 1):** Warung Sendiri / Bengkel Kecil / Desainer Lepas / Kuliah Biaya Sendiri.

## 3. Alur 1 Hari di Kertas (4 Langkah Cepat)
1. **Pagi (Cek Kondisi & Agenda):**
   - Mulai Hari ke-4, kocok 1–2 kartu **Job Dadakan** (cek syarat hari/cuaca/relasi; hangus jika tidak diambil).
   - Catat jika ada tagihan, ujian, atau kejadian bab.
2. **Pilih Kegiatan di 4 Slot Shift (maksimal 2 shift kerja/hari):**
   - **Kerja Shift 1:** bayar energi `biaya_dasar × (1,3 - Fisik/200)`, transport `-Rp5.000`. Lempar d6 untuk nilai minigame (`1–2 = 60`, `3–4 = 75`, `5–6 = 90`), hitung kinerja, terima upah & `+12 XP` keahlian utama.
   - **Kerja Shift 2 (opsional):** biaya energi `1,5×`, Stres `+12`, Lelah Menumpuk `+1`, XP keahlian sama jadi `50%`.
   - **Kursus (1 slot):** `-Rp75.000`, Energi `-25`, `+40 XP` (cek batas ujian di level 24/49).
   - **Latihan Mandiri (1 slot):** Gratis, Energi `-20`, `+10 XP` (berhenti di level 50).
   - **Olahraga (1 slot):** Gratis, Energi `-25`, Fisik `+3/+2/+1`, Stres `-3`.
   - **Istirahat / Memancing / Santai (1 slot):** Gratis, Energi `+15`, Stres `-8`.
   - **Job Dadakan (1–3 jam):** Upah Rp15k–Rp80k, `+4 XP`.
3. **Malam (Makan & Konsekuensi):**
   - Pilih makan: **Layak** (`-Rp35.000`, Kesehatan `+1`), **Hemat** (`-Rp20.000`, Kesehatan `-1`), atau **Tidak Makan** (`Rp0`, Kesehatan `-8`, Energi maks `-30`).
   - Cek **Kerja > 5 hari beruntun** (`Stres +6`), **Lelah Menumpuk >= 3** (`Kesehatan -3`), **Stres >= 50 / >= 75** (`Kesehatan -2 / -5`).
   - Cek **Risiko Sakit** bila Kesehatan `< 60` (40–59: sakit jika lempar d20 = 1; < 40: sakit jika d6 = 1). Sakit: hilang 2 hari (atau 1 hari + `-Rp150.000` klinik).
   - Hari 15: opsi kirim uang ke rumah (`Rp100.000`). Hari 30: bayar kos `Rp600.000` (atau pindah kamar bersama `Rp350.000`, tidur `+55`) + Evaluasi Diri pertama.
4. **Tidur (Reset ke 06.00):**
   - Pulihkan Energi `+70` (`+42` jika habis shift malam), kurangi penalti kesehatan/stres/lelah sesuai GDD 4.1.

## 4. Lembar Evaluasi Uji Kertas (Isi Setelah 30 Hari)
| Pertanyaan Uji Gerbang Tahap 1 | Hasil Pengamatan |
| :--- | :--- |
| Apakah pemain sempat dilema antara uang cepat (2 shift) vs kesehatan/kursus? | `[ ] Ya / [ ] Belum` |
| Apakah ada satu jadwal "paling benar" untuk semua 4 mimpi? | `[ ] Tidak (Lulus) / [ ] Ada (Perlu Tuning)` |
| Di hari ke berapa pemain mulai merasa rutinitas repetitif tanpa job dadakan? | `Hari ke-___` |
| Apakah kos Hari ke-30 terasa menantang tapi masih adil? | `[ ] Ya / [ ] Terlalu berat / [ ] Terlalu mudah` |
