# Lulusan Baru

> *"CV-mu adalah ceritamu."*

Game simulasi kehidupan (*slice of life*) 3D low-poly bergaya era PS2 berlatar **Kota Sumberasri**, Indonesia. Pemain baru lulus SMA/SMK, merantau dengan uang pas-pasan (Rp500.000) dan CV kosong, lalu meniti karier, menjaga kesehatan & relasi, serta mengejar salah satu dari 4 mimpi dalam 60 hari (+ Mode Bebas).

## Spesifikasi Teknis
- **Engine:** Unity 6 (`6000.6.10f1`) — Universal Render Pipeline (URP) 3D
- **Target Platform:** PC Windows (Offline, tanpa internet/instalasi tambahan)
- **Acuan Performa:** ASUS TUF F15 (RTX 3050 4 GB) — 60 FPS rata-rata, min 45 FPS @ 1080p Medium, VRAM < 2,5 GB
- **Tim:** 2 orang (Programmer/Designer/Writer/QA & 3D Artist/Tech Artist/UI/Audio)

## Struktur Repository
```text
LulusanBaru/
├── .gitattributes                  # Konfigurasi Git LFS untuk aset biner (3D, tekstur, audio)
├── .gitignore                      # Ignore file generated Unity, IDE, Blender backup
├── docs/
│   ├── design/
│   │   ├── P03_simulasi_60_hari.py # Simulator balancing 60 hari (4 mimpi x 3 pola main)
│   │   ├── P03_Simulasi_60_Hari.csv# Output tabel simulasi (siap impor ke Google Sheets)
│   │   ├── P03_Laporan_Balancing.md# Ringkasan hasil uji balancing vs GDD Bab 16
│   │   ├── P04_Prototipe_Kertas.md # Aturan & lembar main prototipe kertas
│   │   └── P05_Naskah_Tutorial_Demo.md # Naskah tutorial hari 1-3 & dialog demo (→ A18)
│   └── art-pipeline/
│       └── P06_Spec_Grid_Impor_Aset.md # Ukuran grid, skala, tri budget, ekspor Blender→Unity (↔ A04)
└── UnityProject/                   # Proyek Unity 6 URP
    └── Assets/_Project/
        ├── Art/                    # Workspace 3D Artist (Models, Textures, Materials, Animations, VFX)
        ├── Audio/                  # Music, Ambience, SFX
        ├── Data/                   # ScriptableObjects (Jobs, Skills, NPCs, Events, Dreams)
        ├── Dialogue/               # Naskah dialog (Yarn Spinner / Ink)
        ├── Prefabs/                # Player, NPCs, Buildings, Props, UI
        ├── Scenes/                 # Boot, MainMenu, City_Sumberasri, Interiors/, Minigames/
        ├── Scripts/                # Runtime/ & Editor/ (C# Programmer)
        └── UI/                     # UXML, USS, Fonts, Icons
```

## Setup Awal (Programmer & 3D Artist)
1. Pastikan **Git LFS** terpasang (`git lfs install`).
2. Clone repository:
   ```bash
   git clone https://github.com/syifamojocanggih-hash/LulusanBaru.git
   cd LulusanBaru
   git lfs pull
   ```
3. Buka folder `UnityProject/` melalui **Unity Hub** menggunakan **Unity `6000.6.10f1`**.
4. **3D Artist:** Baca [docs/art-pipeline/P06_Spec_Grid_Impor_Aset.md](docs/art-pipeline/P06_Spec_Grid_Impor_Aset.md) sebelum ekspor kubus uji (`A02`) dan aset modular (`A09`).

## Alur Git Branch
- `main`: Build stabil tiap gerbang tahap (Prototipe, Demo 5 Hari, Produksi Penuh, Rilis Final).
- `develop`: Branch integrasi utama Programmer & 3D Artist.
- `chore/p01-p06-setup-and-design`: Setup proyek, Git LFS, simulasi 60 hari, prototipe kertas, naskah demo, spec impor aset.
- `feat/*`: Branch fitur per sistem (`core-movement-camera`, `time-shift-agenda`, `stats-skills-courses`, `economy-billing`, `jobs-and-minigames`, `side-jobs-and-activities`, `phone-cv-interview`, `save-load-system`, `npc-dialogue-events`, `tutorial-flow`, `world-interiors-business`, `dreams-endings-freemode`, `ui-hud-settings`).
- `qa/playtest-perf-release`: Playtest, benchmark TUF F15, bugfix, dan build rilis.
