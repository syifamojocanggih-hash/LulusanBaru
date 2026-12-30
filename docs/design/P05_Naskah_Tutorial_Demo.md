# P05 — Naskah Tutorial 3 Hari & Dialog Demo 5 Hari (Lulusan Baru)

> **Handoff ke 3D Artist (`A18`):** Dokumen ini menjadi acuan aset tutorial Hari 1–3 (kamar kos, HP, piring/dapur Warung Bu Tini, makanan, sungai) dan 4 NPC Demo (**Bu Tini**, **Bu Ratmi**, **Jono**, **Kak Bimo**).  
> **Aturan Keras (PRD F14 & GDD Bab 14):** Tidak ada *Job Dadakan* selama Hari 1–3. Demo 5 hari ditutup dengan telepon dari Ibu yang suaranya terdengar lemah (GDD 16.5).

---

## 1. Daftar Aset yang Dibutuhkan dari 3D Artist (`A18`)
1. **Kamar Kos MC:** kasur, meja belajar, lemari, kalender dinding (penanda jatuh tempo kos Hari ke-30).
2. **HP Pemain (Prop + UI):** layar lowongan, CV, keuangan, agenda, notifikasi telepon Ibu.
3. **Warung Bu Tini (Dapur & Ruang Makan):** tumpukan piring kotor/bersih, bak cuci, meja makan, menu makanan hemat & layak.
4. **4 NPC Demo:** Bu Tini (pemilik warung), Bu Ratmi (ibu kos), Jono (teman/kurir minimarket), Kak Bimo (senior kos/balai kursus).

---

## 2. Alur & Naskah Tutorial Hari 1–3

### Hari 1 — Tiba di Kos & Kerja Pertama
- **Tujuan Tutorial:** Gerak (`WASD` + `Shift`), putar kamera (mouse), interaksi (`E`), buka HP (`Tab`), lamar kerja **Cuci Piring** (pasti diterima).
- **Kejadian Pembuka (Kamar Kos, 07.00):**
  - **Narasi / Pesan WA Ibu:** *"Raka/Rani, sudah sampai kos? Uang Rp500.000 itu dipakai baik-baik ya. Coba dulu. Kalau capek, pulang juga tidak apa-apa."*
  - **Bu Ratmi (mengetuk pintu):**
    - `Bu Ratmi:` "Sudah beres-beres, Nak? Kos bulan pertama sudah lunas, jadi nanti tagihan berikutnya pas **Hari ke-30**, Rp600.000 ya."
    - `Pilihan MC:`
      1. *"Siap, Bu. Terima kasih banyak."* (Relasi Bu Ratmi +2)
      2. *"Baik Bu, saya langsung cari kerja hari ini."* (Relasi Bu Ratmi +2, Stres +1)
    - `Bu Ratmi:` "Coba buka HP-mu (`Tab`). Di grup warga biasanya ada info lowongan dekat gang. Warung Bu Tini di ujung gang lagi butuh tukang cuci piring."
- **Lamaran di Warung Bu Tini (Pasti Diterima):**
  - `Bu Tini:` "Cari kerja? Pernah kerja sebelumnya?"
  - `Pilihan MC:`
    1. *"Belum, Bu. Tapi saya mau belajar."*
    2. *"Belum, tapi saya kuat kerja lama."*
  - `Bu Tini:` "Ya sudah. Piring di belakang tidak peduli ijazahmu. Besok datang **Shift Pagi jam 06.00** ya. Jangan telat."
  - *(Sistem mencatat jadwal Shift Pagi besok ke Agenda HP).*

### Hari 2 — Shift Pertama, Minigame, Makan, & Ringkasan Harian
- **Tujuan Tutorial:** Datang tepat waktu, main minigame cuci piring (~5 menit, pola Sortir), beli makan, tidur, baca Ringkasan Harian.
- **Pagi (06.00, Dapur Warung Bu Tini):**
  - `Bu Tini:` "Bagus, datang tepat waktu. Piring di kanan yang berminyak, kiri yang cuma gelas. Jangan sampai pecah. Beres jam 10 langsung saya kasih upah **Rp70.000**."
  - *(Pemain menjalankan shift cuci piring → menerima Rp70.000 + 12 XP Memasak + 4 XP Ketelitian).*
- **Siang (10.30, Ruang Makan Warung):**
  - `Bu Tini:` "Jangan lupa makan. Nasi sayur hemat Rp20.000, tapi kalau mau badan tetap kuat, ambil lauk layak Rp35.000. Uang bisa dicari, sakit mahal obatnya."
- **Malam (Tidur di Kos):**
  - Game menampilkan **Ringkasan Harian** (perubahan Uang, Energi, Kesehatan, Stres, XP Memasak + penyebabnya) dan **Autosave**.

### Hari 3 — CV Otomatis, Agenda, & Rencana Masa Depan
- **Tujuan Tutorial:** Buka tab **CV** dan **Agenda** di HP, kenali Kak Bimo (Balai Kursus) & Jono (peluang kerja lain), pahami jatuh tempo kos Hari ke-30.
- **Pagi (Lorong Kos):**
  - `Kak Bimo:` "Wah, sudah mulai kerja di Bu Tini? Coba cek HP bagian **CV** — pengalamanmu otomatis tercatat di sana. Nanti kalau mau naik tingkat keahlian, mampir ke **Balai Kursus** ya."
- **Sore (Depan Minimarket / Gang):**
  - `Jono:` "Eh anak kos baru! Selain cuci piring, di sini banyak kerja lain: jaga toko, sebar brosur, kuli pasar, atau kurir kalau nanti punya sepeda. Mulai besok juga biasanya suka ada **job dadakan** di papan warga."
  - *(Tutorial 3 hari selesai → mulai Hari ke-4, Job Dadakan resmi aktif!).*

---

## 3. Dialog & Penutup Demo (Hari 4–5)

### Hari 4 — Job Dadakan Pertama & Pilihan Bebas
- Pemain bebas memilih dari **5 kerja awal demo** (Cuci Piring, Kurir, Kuli Angkut Pasar, Penjaga Toko, Sebar Brosur), memancing di sungai, atau mencoba **Job Dadakan** pertama.
- **Contoh Kejadian Acak Demo (Jono):**
  - `Jono:` "Bro/Sis, ban motorku bocor pas uang lagi mepet. Boleh pinjam Rp100.000? Janji minggu depan kuganti."
  - `Pilihan:` **Pinjamkan Rp100.000** (Uang -100k, Relasi Jono +10) / **Maaf, uangku juga pas-pasan** (Relasi Jono -2, Uang aman).

### Hari 5 (Malam) — Penutup Demo: Telepon dari Ibu
- **Saat MC kembali ke kamar kos malam Hari ke-5, HP berdering (Ibu menelepon).**
  - `Ibu (suara pelan, agak serak):` "Halo, Nak... sudah makan?"
  - `Pilihan MC:`
    1. *"Sudah, Bu. Ibu sendiri gimana? Kok suaranya agak pelan?"*
    2. *"Belum sempat, Bu. Habis kerja. Ibu sehat?"*
    3. *"Aku agak capek hari ini, Bu..."*
  - `Ibu:` "(batuk kecil) Ibu nggak apa-apa kok, cuma kecapekan sedikit. Kamu jaga kesehatan di sana ya... jangan terlalu dipaksa."
  - *(Layar memudar pelan → Ringkasan CV 5 Hari Demo + tombol "Terima kasih sudah mencoba Demo Lulusan Baru!").*
