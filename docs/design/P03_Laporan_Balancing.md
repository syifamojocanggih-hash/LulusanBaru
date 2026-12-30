# P03 — Laporan Simulasi & Balancing 60 Hari (Lulusan Baru)

Dihasilkan otomatis oleh `docs/design/P03_simulasi_60_hari.py` berdasarkan rumus **GDD Bagian 3–7 & 16**.
File harian lengkap (720 baris: 4 mimpi × 3 pola × 60 hari) tersedia di `docs/design/P03_Simulasi_60_Hari.csv` (siap impor ke Google Sheets).

## Ringkasan Hasil Hari ke-60

| Mimpi | Pola Bermain | Uang Akhir | Utang | Keahlian | Shift/Proyek | Usaha | Kursus | Sakit | Rawat Inap | Progres | Ending |
| :--- | :--- | ---: | ---: | ---: | ---: | :---: | ---: | ---: | ---: | ---: | :--- |
| Punya Warung Sendiri | `seimbang` | Rp1,600,000 | Rp0 | 44 | 50 | 3/3 | 9 | 0 | 0 | 100.0% | **Mimpi Tercapai** |
| Punya Warung Sendiri | `rajin_2shift` | Rp1,160,000 | Rp1,500,000 | 26 | 49 | 1/3 | 0 | 4 | 2 | 72.1% | **Selangkah Lagi** |
| Punya Warung Sendiri | `santai` | Rp180,000 | Rp0 | 33 | 40 | 2/3 | 5 | 0 | 0 | 88.1% | **Selangkah Lagi** |
| Buka Bengkel Kecil | `seimbang` | Rp1,295,000 | Rp0 | 43 | 50 | 3/3 | 11 | 0 | 0 | 100.0% | **Mimpi Tercapai** |
| Buka Bengkel Kecil | `rajin_2shift` | Rp1,420,000 | Rp1,500,000 | 26 | 43 | 1/3 | 0 | 3 | 2 | 65.0% | **Pulang Sebentar** |
| Buka Bengkel Kecil | `santai` | Rp25,000 | Rp0 | 32 | 40 | 2/3 | 5 | 0 | 0 | 83.3% | **Selangkah Lagi** |
| Jadi Desainer Lepas | `seimbang` | Rp2,035,000 | Rp0 | 45 | 14 | 3/3 | 10 | 0 | 0 | 100.0% | **Mimpi Tercapai** |
| Jadi Desainer Lepas | `rajin_2shift` | Rp1,135,000 | Rp1,500,000 | 26 | 0 | 1/3 | 0 | 4 | 2 | 48.8% | **Pulang Sebentar** |
| Jadi Desainer Lepas | `santai` | Rp335,000 | Rp0 | 35 | 0 | 3/3 | 6 | 0 | 0 | 46.9% | **Arah Baru** |
| Kuliah Biaya Sendiri | `seimbang` | Rp1,980,000 | Rp0 | 45 | 50 | 0/3 | 10 | 0 | 0 | 100.0% | **Mimpi Tercapai** |
| Kuliah Biaya Sendiri | `rajin_2shift` | Rp2,415,000 | Rp1,500,000 | 27 | 61 | 0/3 | 0 | 4 | 2 | 83.8% | **Selangkah Lagi** |
| Kuliah Biaya Sendiri | `santai` | Rp615,000 | Rp0 | 35 | 40 | 0/3 | 6 | 0 | 0 | 77.9% | **Selangkah Lagi** |

## Validasi Gerbang Tahap 1 (GDD Bagian 16)
- **Uji 1 (Pola Seimbang):** Keempat mimpi harus bisa mencapai **Mimpi Tercapai** tanpa keberuntungan, dengan kursus tiap ~4 hari, ujian tingkat, kiriman rumah, dan biaya usaha.
- **Uji 2 (Pola 2 Shift Tanpa Henti):** Uang lebih besar di awal, namun mengalami sakit/rawat inap lebih sering dan keahlian akhir lebih rendah dibanding pola seimbang.
- **Uji 3 (Pola Santai):** Tidak bangkrut permanen, tetap sehat, tetapi progres lebih rendah (**Selangkah Lagi** / **Arah Baru**).
- **Catatan Tuning:** Jika ada jalur yang belum mencapai 100% di pola `seimbang` (mis. `desainer` karena biaya laptop + proyek), jadikan bahan penyetelan angka awal sebelum masuk Tahap 2 (`P09`/`P11`).
