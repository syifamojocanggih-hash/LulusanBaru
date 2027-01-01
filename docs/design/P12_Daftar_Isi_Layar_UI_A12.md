# Daftar Isi Layar UI (Handoff P12 -> 3D Artist A12)

Dokumen ini mendefinisikan daftar layar, elemen, dan ikon yang dibutuhkan programmer agar UI final (`A12` / `A19` -> `P24`) cocok langsung dengan data sistem yang sudah berjalan.

## 1. HUD Utama
- Hari & nama hari (`Hari 1 • Senin`), jam game (`06:00`), status shift (`Pagi` / `Siang` / `Sore` / `Malam` / `Bebas`)
- Uang (`Rp500.000`) & indikator utang bila `> 0`
- Bar + angka **Energi**, **Kesehatan**, **Stres** (wajib punya ikon selain warna untuk aksesibilitas, GDD 12)
- Banner pengingat tagihan kos (mulai H-3 / jatuh tempo) & notifikasi pengingat agenda 1 jam sebelumnya
- Prompt interaksi konteks (`Tekan [E] untuk ...`) di bagian bawah tengah layar

## 2. HP Sederhana (tombol `Tab`, mengunci gerak & menjeda jam)
- **Tab Lowongan**: daftar 8 kerja awal + 8 lanjutan (nama, tempat, upah, energi, syarat wajib, status cooldown/lockout)
- **Tab CV Otomatis**: pendidikan, daftar pengalaman kerja (posisi, tempat, jumlah shift, rata-rata kinerja, cara keluar), tag bukti (`Disiplin`, `Tahan Banting`, `Teliti`, dll.), sertifikat, rekomendasi
- **Tab Keuangan**: saldo, utang + cicilan, status sewa kos (`Aman` / `Jatuh Tempo` / `Kamar Bersama`), riwayat transaksi (ledger)
- **Tab Agenda (`P36`)**: jadwal shift, janji, job dadakan, tagihan beserta perkiraan biaya & energi
- **Tab Mimpi / Kontak** (Tahap 3–4): progres 4 mimpi & daftar relasi NPC

## 3. Layar Wawancara & Lamaran (`P20`)
- Ringkasan syarat wajib (checklist lolos/belum) + preferensi bos
- Pemilih **3 sorotan CV**
- Opsi **Melebih-lebihkan CV** (+10 skor dengan peringatan risiko tes praktik: reputasi -10, tutup 10 hari)
- 3 kartu pertanyaan wawancara dengan 3 pilihan jawaban
- Panel hasil diterima / ditolak (dengan alasan spesifik & sisa hari cooldown)

## 4. Ringkasan Harian (saat tidur / pagi hari)
- Daftar perubahan tiap stat (`Energi`, `Kesehatan`, `Fisik`, `Stres`, `XP`) beserta penyebabnya
- Catatan khusus bila tidur setelah shift malam (pemulihan 60%), tidak makan, atau jatuh tempo kos

## 5. Balai Kursus (`P25`) & Job Dadakan (`P21`)
- Kartu 6 keahlian: level, XP bar, progres sesi kursus (`0/6` -> sertifikat), biaya `Rp75.000`, tombol **Ikut Kursus** & **Ujian** (muncul saat tertahan di Lv 24/49/74)
- Notifikasi / kartu job dadakan (maks 2/hari, hitung mundur 2 jam game sebelum hangus)

## 6. Pengaturan & Aksesibilitas (`P39`)
- Slider ukuran teks
- Toggle **Longgarkan Timer Minigame** (`1.5×` waktu di `DishwashingMinigameController`)
- Volume Musik, Ambience, SFX + Tombol Simpan/Muat (Slot 0 Autosave, Slot 1–3 Manual)
