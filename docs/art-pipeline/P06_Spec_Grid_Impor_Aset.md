# P06 — Spesifikasi Grid, Skala, dan Pipeline Impor Aset (Blender → Unity 6 URP)

> **Kolaborasi:** `P06` (Programmer) ↔ `A04` (3D Artist)  
> **Target Performa (PRD Bagian 8):** ASUS TUF F15 (RTX 3050 4 GB), 60 FPS rata-rata (min 45 FPS), VRAM < 2,5 GB, < 500k tris terlihat, < 800 draw call/frame, waktu muat interior < 3 detik.

---

## 1. Skala Dunia & Ukuran Grid
| Parameter | Standar Terkunci | Catatan |
| :--- | :--- | :--- |
| **Satuan Unity** | `1 Unity Unit = 1 Meter` | Blender Scene Unit = Metric, Unit Scale = `1.0` |
| **Grid Modular Bangunan** | `1.0 m` (major), `0.5 m` (half-step), `0.25 m` (prop snap) | Semua kit dinding, lantai, pintu, jendela (`A09`) harus kelipatan `1.0 m` atau `0.5 m` |
| **Tinggi Lantai (Floor-to-Floor)** | `3.0 m` (plafon bersih `2.8 m`, tebal pelat `0.2 m`) | Konsisten untuk semua bangunan 2–3 lantai (`A10`, `A14`, `A23`) |
| **Tinggi Pintu Standar** | `2.1 m × 1.0 m` (lebar bersih `0.9 m`) | Agar kapsul collider MC (`height 1.75 m`, `radius 0.32 m`) lewat mulus |
| **Tinggi Karakter MC & NPC** | `1.68 m – 1.75 m` (proporsi manusia realistis era PS2) | Pivot tepat di tengah telapak kaki (`0, 0, 0`) |
| **Lebar Gang / Trotoar** | Gang utama `3.0 m – 4.0 m`, jalan kota `6.0 m` | Cukup untuk sepeda (`A17`) dan 2 NPC berpapasan |

## 2. Orientasi, Pivot, & Transform (Blender → Unity)
1. **Arah Depan (Forward):** Karakter, prop, dan pintu menghadap **-Y di Blender** → otomatis menjadi **+Z di Unity**.
2. **Apply Transform wajib sebelum ekspor:** `Ctrl+A → Rotation & Scale` (`Scale = 1, 1, 1`, `Rotation = 0, 0, 0`).
3. **Aturan Pivot:**
   - Karakter & NPC: dasar kaki (`0, 0, 0`).
   - Kit Modular Dinding/Lantai (`A09`): pojok kiri-bawah depan (`0, 0, 0`) agar snap grid mudah di Unity.
   - Pintu: di engsel (hinge) agar bisa diputar langsung lewat animasi/skrip.
   - Prop meja/kursi/perabot: tengah alas bawah (`Y = 0`).

## 3. Anggaran Poligon & Tekstur (Gaya Low-Poly Era PS2)
| Kategori | Budget Tris / Aset | Resolusi Tekstur | Material & Atlas |
| :--- | :---: | :---: | :--- |
| **MC (2 penampilan × 3 badan)** | `3.000 – 5.000 tris` | `512 × 512 px` | 1 material URP Lit/SimpleLit |
| **NPC (badan modular)** | `2.000 – 4.000 tris` | `256 – 512 px` | Atlas bersama per kelompok NPC |
| **Bangunan Eksterior** | `2.000 – 6.000 tris` | `256 – 512 px` | Trim sheet / atlas modular bersama |
| **Interior per Lantai** | `5.000 – 10.000 tris` | `256 – 512 px` | Dimuat per scene additive (`< 3 detik`) |
| **Perabot & Prop Kerja** | `100 – 800 tris` | `256 × 256 px` | Atlas prop bersama (kurangi draw call) |
| **Kendaraan (sepeda/gerobak)** | `500 – 2.000 tris` | `256 – 512 px` | 1 material |

- **Gaya Tekstur:** Painted / *baked ambient occlusion* langsung di tekstur (wajah & lipatan baju di tekstur, tanpa normal map berat kecuali benar-benar perlu).
- **Filter Tekstur:** Bilinear (atau Point/Trilinear sesuai hasil uji gaya `A06`), kompresi **DXT1/BC7**, Mipmaps aktif untuk 3D, non-aktif untuk ikon UI.

## 4. Format Ekspor & Penamaan File
- **Format Utama:** `.fbx` (Binary, FBX 2019/2020) untuk karakter ber-rig & animasi; `.fbx` atau `.glb` untuk prop/bangunan statis.
- **Setting Ekspor Blender FBX:**
  - *Scale:* `1.00`, *Apply Scalings:* `FBX Units Scale`
  - *Forward:* `-Z Forward`, *Up:* `Y Up`
  - *Apply Unit:* Centang, *Bake Animation:* Centang hanya untuk file animasi, *Add Leaf Bones:* **Matikan** (agar skeleton ringan).
- **Konvensi Penamaan (PascalCase + Prefix):**
  - Model karakter: `CH_MC_Raka.fbx`, `CH_NPC_BuTini.fbx`
  - Animasi: `ANIM_MC_Idle.fbx`, `ANIM_MC_WashDish.fbx`
  - Modular bangunan: `MOD_Wall_3m_A.fbx`, `MOD_Door_Warung.fbx`
  - Prop: `PROP_PlateStack_01.fbx`, `PROP_FishingRod_01.fbx`
  - Tekstur: `T_Warung_Atlas_D.png` (`_D` Diffuse/Albedo, `_M` Metallic/Mask, `_N` Normal)
  - Material: `M_Warung_Atlas.mat`

## 5. Folder Tujuan di Unity (`UnityProject/Assets/_Project/Art/`)
- `Art/Models/Characters/` — MC & NPC
- `Art/Models/Modular/` — Kit bangunan (`A09`)
- `Art/Models/Buildings/` — Eksterior & interior bangunan (`A10`, `A14`, `A23`)
- `Art/Models/Props/` — Prop kerja & perabot (`A11`, `A18`, `A29`)
- `Art/Animations/` — Klip animasi & Animator Controller
- `Art/Textures/` — Atlas 256–512 px
- `Art/Materials/` — Material URP SimpleLit / Lit
- `Art/VFX/` — Partikel uap, hujan, ikon stat (`A21`, `A30`)

## 6. Checklist Uji Impor Pertama (`A02` — Kubus Bertekstur)
1. 3D Artist ekspor `PROP_TestCube_1m.fbx` ukuran `1m × 1m × 1m` + tekstur `T_TestCube_D.png` (`256×256`).
2. Taruh di `UnityProject/Assets/_Project/Art/Models/Props/` dan `Art/Textures/`.
3. Pastikan saat ditaruh di Unity, ukurannya tepat sama dengan Unity Primitive Cube (`1×1×1`), skala `(1, 1, 1)`, rotasi `(0, 0, 0)`, dan tekstur tidak blur/terbalik.
