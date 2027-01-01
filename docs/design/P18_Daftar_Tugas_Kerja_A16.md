# Daftar Tugas Kerja Demo (Handoff P18 -> 3D Artist A16)

Dokumen ini menjabarkan kebutuhan aset 3D untuk 4 pekerjaan demo di luar Cuci Piring (`P18`, GDD 6.1 & 6.3) agar tim 3D Artist bisa langsung menyiapkan `A16`. Skala wajib mengikuti [P06_Spec_Grid_Impor_Aset.md](../art-pipeline/P06_Spec_Grid_Impor_Aset.md) (`1 unit = 1 m`, pivot di dasar).

## 1. Kurir (`Pangkalan Kurir Jono`)
- **Pola Minigame**: `RuteDanBeban` (4–6 tugas, ~5 menit nyata)
- **Upah / Energi / Skill**: `Rp85.000`, Energi `40`, butuh sepeda bekas, `Ketelitian` (utama) + `Komunikasi`
- **Kebutuhan Aset 3D (`A16`)**:
  - `PROP_Kurir_RakPaket.fbx` — rak sortir paket 3 tingkat (`1.6 × 0.5 × 1.8 m`)
  - `PROP_Kurir_KardusKecil.fbx`, `PROP_Kurir_KardusSedang.fbx`, `PROP_Kurir_Amplop.fbx` (100–300 tris)
  - `VEH_Sepeda_Keranjang.fbx` — sepeda bekas dengan keranjang belakang/depan (500–1.500 tris)
  - `PROP_Kurir_PapanRute.fbx` — papan jadwal rute gang & toko

## 2. Kuli Angkut Pasar (`Pasar Koh Aan`)
- **Pola Minigame**: `RuteDanBeban`
- **Upah / Energi / Skill**: `Rp95.000`, Energi `50`, syarat `Fisik >= 35`, `Fisik +2`, Kesehatan `-1`
- **Kebutuhan Aset 3D (`A16`)**:
  - `PROP_Pasar_KarungBeras.fbx` (200–400 tris, tekstur goni 256 px)
  - `PROP_Pasar_PetiSayur.fbx` — peti kayu isi sayur/buah (300–600 tris)
  - `PROP_Pasar_GerobakDorong.fbx` (500–1.200 tris)
  - `PROP_Pasar_TimbanganDuduk.fbx` (250–500 tris)
  - `PROP_Pasar_PaletKayu.fbx` — area muat & bongkar (`1.2 × 1.0 × 0.15 m`)

## 3. Penjaga Toko (`Minimarket`)
- **Pola Minigame**: `Sortir` + `PilihRespons`
- **Upah / Energi / Skill**: `Rp65.000`, Energi `25`, `Komunikasi` (utama) + `Ketelitian`
- **Kebutuhan Aset 3D (`A16`)**:
  - `PROP_Toko_MejaKasir.fbx` (`1.6 × 0.7 × 0.9 m`) + `PROP_Toko_MesinKasir.fbx`
  - `PROP_Toko_RakDisplay.fbx` (`1.2 × 0.5 × 1.8 m`, modular bisa diulang)
  - `PROP_Toko_KeranjangBelanja.fbx` (150–300 tris)
  - `PROP_Toko_PaketBarang_Set.fbx` — 4–6 varian kotak/botol untuk tugas sortir

## 4. Sebar Brosur (`Pangkalan Kurir Jono` / Gang Utama)
- **Pola Minigame**: `RuteDanBeban`
- **Upah / Energi / Skill**: `Rp60.000`, Energi `30`, `Komunikasi` (utama) + `Ketelitian`, jam fleksibel
- **Kebutuhan Aset 3D (`A16`)**:
  - `PROP_Brosur_Tumpukan.fbx` — tumpukan brosur dipegang MC (50–150 tris)
  - `PROP_Brosur_KotakSurat.fbx` — kotak surat pagar warga (150–300 tris)
  - `PROP_Brosur_TasSelempang.fbx` — bisa pakai ulang tas selempang MC

## Catatan Handoff 12 Job Dadakan (`P21` -> `A27`)
Selain 4 job demo di atas, 12 job dadakan di [SideJobManager.cs](../../UnityProject/Assets/_Project/Scripts/Runtime/Jobs/SideJobManager.cs) dapat memakai prop kecil tambahan saat masuk Tahap 4 (`A27`): payung ojek payung, tenda hajatan lipat, ember+spons cuci motor, sabit/karung panen, rompi parkir + peluit, galon air biru, mesin/gunting rumput, kardus pindahan, genteng tanah liat cadangan, spanduk warung, buku les, dan panci/dandang hajatan.
