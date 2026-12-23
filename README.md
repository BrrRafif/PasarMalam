# Pasar Malam 3D

Final Project **Grafika Komputer (D)** — Institut Teknologi Sepuluh Nopember.
Pasar Malam 3D adalah aplikasi grafika interaktif bertema pasar malam di malam hari. Pemain
menjelajah area pasar malam, bermain **Lempar Kaleng** dan **Tembak Bebek**, lalu naik
**Bianglala** untuk melihat seluruh area dari atas.

| Nama | NRP |
|---|---|
| Berwyn Rafif Alvaro | 5025241029 |
| Muhammad Nabil Fauzan | 5025241024 |
| Naufal Daffa Alfa Zain | 5025241066 |

Dosen pengampu: Ibu Siska Arifiani.

## Platform

- Unity **6000.3.30f1** (Unity 6) dengan **Universal Render Pipeline 17.3**
- Input Manager lama + Input System (mode *Both*)
- Scene utama: `Assets/Scenes/SampleScene.unity`

## Cara menjalankan

1. Clone repo ini, buka foldernya lewat Unity Hub (versi editor di atas).
2. Buka `Assets/Scenes/SampleScene.unity`, tekan **Play**.
3. Untuk build: *File → Build Profiles → Windows → Build*.

## Kontrol

| Tombol | Fungsi |
|---|---|
| W A S D / Shift / Spasi | berjalan / berlari / melompat |
| Mouse | melihat sekeliling, membidik |
| E / Q | masuk stan atau naik bianglala / keluar atau turun |
| Klik kiri (tahan) | Lempar Kaleng: isi tenaga lalu lepas untuk melempar |
| Klik kiri | Tembak Bebek: menembak |
| R | ulang permainan |
| H / Esc | bantuan / menu jeda |
| F12 | simpan screenshot ke folder `Screenshots/` |
| F2 | sembunyikan / tampilkan UI (mode foto) |
| F3 | info performa (FPS, frame time, memori) |
| F4 | rekam performa ke file CSV |

Menu utama: **Mulai**, **Bantuan**, **Tur Kamera** (tur sinematik keliling pasar malam), **Keluar**.

## Pemenuhan persyaratan tugas

| Persyaratan | Implementasi |
|---|---|
| Objek 3D (≥ 5 aset) | kaleng, boneka panda/kelinci/beruang/monyet, bebek karet, bianglala, pohon, pagar, bunga & rumput, stan dan gerbang dari primitive |
| Transformasi | translasi bola & bebek, rotasi bianglala & bebek terjungkal, skala normalisasi model |
| Kamera & navigasi | first-person (CharacterController), kamera stan (interpolasi), kamera menu berputar, kamera bianglala, tur kamera Catmull-Rom |
| Material & tekstur | material URP Lit, tekstur procedural (Perlin noise, sinus serat kayu, garis), emission |
| Pencahayaan (≥ 2 jenis) | Directional (bulan), Point (lentera, poros), Spot (sorot stan), emission + Bloom |
| Animasi (≥ 1) | bianglala (Animator), boneka hadiah (Animation Clip + Trigger), lentera berkedip, bebek terjungkal (coroutine), shader lampu berjalan & ombak |
| Interaksi (≥ 2 jenis) | keyboard dan mouse |
| UI informatif | HUD ronde/waktu/skor/rekor, bar tenaga, layar menang/kalah, petunjuk kontekstual |
| Bantuan | panel bantuan otomatis per mode, tombol H, tombol Bantuan di menu |

### Fitur bonus

- **Shader Programming** — shader HLSL buatan sendiri untuk URP:
  `PasarMalam/LampuBerjalan` (efek marquee/lampu berjalan + kedip acak, warna HDR untuk Bloom) dan
  `PasarMalam/OmbakAir` (ombak beranimasi: superposisi dua gelombang sinus, alpha clip, buih, ayunan vertex).
- **Particle System** — bintang, kembang api, confetti, percikan air.
- **Physics Simulation** — Rigidbody bola dan kaleng pada Lempar Kaleng.
- **Procedural Modeling** — tekstur procedural, gerbang lengkung, susunan kaleng acak, warna/nilai bebek acak,
  dan efek suara yang disintesis dari rumus gelombang (tanpa file audio).

## Struktur script (`Assets/Scripts`)

| Script | Peran |
|---|---|
| `GerakPemain` | gerakan first-person, lompat, kunci kursor |
| `StanKaleng` (`stanKaleng.cs`) | interaksi masuk/keluar stan, dipakai kedua permainan |
| `LemparBola`, `BuatKaleng`, `ManagePermainan` | mekanik fisika, susunan kaleng procedural, aturan 5 ronde |
| `TembakBebek`, `BarisBebek`, `Bebek`, `ManageTembakBebek` | raycast, rel bebek, aturan 30 detik |
| `NaikBianglala` | kamera menumpang kabin bianglala |
| `TeksturObject` | tekstur procedural (dengan cache tekstur bersama) |
| `ManageUI` | HUD, bantuan, menu, jeda, hasil, tombol Tur Kamera |
| `PenerapShader` | memasang shader buatan sendiri & memastikan emission aktif |
| `EfekSuara`, `SuaraKaleng` | efek suara procedural |
| `RekorSkor` | rekor tersimpan (PlayerPrefs) |
| `TurKamera` | tur kamera sinematik (Catmull-Rom + arc-length) |
| `AlatDokumentasi` | screenshot, mode foto, info & rekam performa |
| `PeningkatanFP` | memasang komponen tambahan otomatis saat scene dimuat |

Shader ada di `Assets/Resources/Shaders/` agar ikut ter-build dan bisa dicari dengan `Shader.Find`.

## Kredit aset

| Aset | Pembuat | Lisensi / sumber |
|---|---|---|
| Nature Kit (pohon, pagar, bunga, rumput) | Kenney | CC0 — kenney.nl |
| Food Kit (kaleng) | Kenney | CC0 — kenney.nl |
| Animated Ferris Wheel | Arif | CC-BY — Poly Pizza |
| Bear | jiang liu | CC-BY — Poly Pizza |
| Monkey | jeremy | CC-BY — Poly Pizza |
| Rubber Duck | Poly by Google | CC-BY — Poly Pizza |
| Panda, Rabbit Grey, Rabbit Blond | Quaternius | quaternius.com |
| Musik "Happy Family - bpm 100 loop" | DenKyschuk | lihat papan kredit di dalam game |

Stan, gerbang, papan, lampu, tekstur, shader, dan efek suara dibuat sendiri.

## Penggunaan AI

Sesuai ketentuan tugas, AI generatif digunakan sebagai alat bantu:

- **Claude (Anthropic)** — membantu analisis kode, menulis shader HLSL (`PM_LampuBerjalan`, `PM_OmbakAir`),
  script efek suara procedural, rekor skor, tur kamera, alat dokumentasi, optimasi tekstur, README,
  serta penyusunan materi presentasi.

Seluruh kode telah dibaca, diuji, dan dipahami oleh anggota kelompok sehingga dapat dijelaskan saat presentasi.
