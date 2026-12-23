using System.Collections.Generic;
using UnityEngine;

// Efek suara procedural: semua klip dibangkitkan dari rumus gelombang saat game mulai
// (sinus, noise, envelope peluruhan eksponensial). Tidak ada file audio tambahan,
// sehingga tidak ada masalah lisensi dan ukuran proyek tidak bertambah.
public class EfekSuara : MonoBehaviour
{
    public enum Jenis { Lempar, Kaleng, Tembak, KenaBebek, RondeSelesai, Menang, Kalah, Klik, Masuk }

    public static EfekSuara Instance { get; private set; }

    [Range(0f, 1f)] public float volume = 0.6f;
    public int jumlahSumber3D = 8;

    const int FREKUENSI = 44100;

    readonly Dictionary<Jenis, AudioClip> klip = new Dictionary<Jenis, AudioClip>();
    readonly List<AudioSource> sumber3D = new List<AudioSource>();
    AudioSource sumber2D;
    int giliran;
    System.Random acak = new System.Random(2026);

    // ---------- API statis (aman dipanggil walau EfekSuara belum ada) ----------
    public static void Mainkan(Jenis jenis, float vol = 1f, float pitch = 1f)
    {
        if (Instance != null) Instance.Main2D(jenis, vol, pitch);
    }

    public static void MainkanDi(Jenis jenis, Vector3 posisi, float vol = 1f, float pitch = 1f)
    {
        if (Instance != null) Instance.Main3D(jenis, posisi, vol, pitch);
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;

        sumber2D = gameObject.AddComponent<AudioSource>();
        sumber2D.playOnAwake = false;
        sumber2D.spatialBlend = 0f;

        for (int i = 0; i < jumlahSumber3D; i++)
        {
            GameObject g = new GameObject("Suara3D_" + i);
            g.transform.SetParent(transform, false);
            AudioSource s = g.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 1f;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = 1.5f;
            s.maxDistance = 30f;
            s.dopplerLevel = 0f;
            sumber3D.Add(s);
        }

        BangkitkanSemua();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        foreach (AudioClip c in klip.Values) if (c != null) Destroy(c);
    }

    void Main2D(Jenis jenis, float vol, float pitch)
    {
        if (!klip.TryGetValue(jenis, out AudioClip c)) return;
        sumber2D.pitch = pitch;
        sumber2D.PlayOneShot(c, vol * volume);
    }

    void Main3D(Jenis jenis, Vector3 posisi, float vol, float pitch)
    {
        if (!klip.TryGetValue(jenis, out AudioClip c) || sumber3D.Count == 0) return;
        AudioSource s = sumber3D[giliran];
        giliran = (giliran + 1) % sumber3D.Count;
        s.transform.position = posisi;
        s.pitch = pitch;
        s.clip = c;
        s.volume = Mathf.Clamp01(vol * volume);
        s.Play();
    }

    // ---------------------------- Sintesis ----------------------------
    delegate float Gelombang(float t, int i);

    void BangkitkanSemua()
    {
        // Lempar: desir angin = noise yang difilter low-pass dengan cutoff menyapu
        float lp = 0f;
        klip[Jenis.Lempar] = Buat("Lempar", 0.32f, (t, i) =>
        {
            float d = 0.32f;
            float cutoff = Mathf.Lerp(0.05f, 0.35f, Mathf.Sin(Mathf.PI * t / d));
            lp += cutoff * (Noise() - lp);
            return lp * Mathf.Sin(Mathf.PI * t / d) * 2.2f;
        });

        // Kaleng: bunyi logam = beberapa sinus tak harmonis dengan peluruhan cepat + klik awal
        float[] frekKaleng = { 523f, 1187f, 1839f, 2651f, 3420f };
        float[] faseKaleng = { 0f, 1.3f, 2.1f, 0.7f, 2.9f };
        klip[Jenis.Kaleng] = Buat("Kaleng", 0.45f, (t, i) =>
        {
            float y = 0f;
            for (int k = 0; k < frekKaleng.Length; k++)
                y += Mathf.Sin(2f * Mathf.PI * frekKaleng[k] * t + faseKaleng[k]) * Mathf.Exp(-t * (9f + k * 4f)) / (k + 1);
            y += Noise() * Mathf.Exp(-t * 180f) * 0.8f;
            return y;
        });

        // Tembak: letupan senapan gabus = noise singkat + dentum frekuensi rendah
        klip[Jenis.Tembak] = Buat("Tembak", 0.22f, (t, i) =>
            Noise() * Mathf.Exp(-t * 45f) * 0.9f + Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(180f, 70f, t / 0.22f) * t) * Mathf.Exp(-t * 18f), 0.8f);

        // Kena bebek: cicit naik dengan vibrato (seperti bebek karet)
        klip[Jenis.KenaBebek] = Buat("KenaBebek", 0.2f, (t, i) =>
        {
            float f = Mathf.Lerp(850f, 1500f, t / 0.2f) + 40f * Mathf.Sin(2f * Mathf.PI * 30f * t);
            return Persegi(f, t) * Envelope(t, 0.2f, 0.01f);
        }, 0.35f);

        // Musik kecil (nada dalam Hz): ronde selesai, menang, kalah
        klip[Jenis.RondeSelesai] = Melodi("RondeSelesai", new[] { 659.25f, 880f }, new[] { 0.1f, 0.22f });
        klip[Jenis.Menang] = Melodi("Menang", new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, new[] { 0.11f, 0.11f, 0.11f, 0.45f });
        klip[Jenis.Kalah] = Melodi("Kalah", new[] { 392f, 329.63f, 261.63f }, new[] { 0.18f, 0.18f, 0.5f });

        // UI: klik pendek dan "masuk stan" (chirp naik)
        klip[Jenis.Klik] = Buat("Klik", 0.05f, (t, i) => Mathf.Sin(2f * Mathf.PI * 1250f * t) * Envelope(t, 0.05f, 0.002f), 0.4f);
        klip[Jenis.Masuk] = Buat("Masuk", 0.16f, (t, i) =>
            Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(420f, 840f, t / 0.16f) * t) * Envelope(t, 0.16f, 0.01f), 0.6f);
    }

    AudioClip Melodi(string nama, float[] nada, float[] durasi)
    {
        float total = 0f;
        foreach (float d in durasi) total += d;
        return Buat(nama, total, (t, i) =>
        {
            float awal = 0f;
            for (int k = 0; k < nada.Length; k++)
            {
                if (t < awal + durasi[k])
                {
                    float tl = t - awal;
                    float f = nada[k];
                    // Nada "chiptune": sinus + harmoni ke-2 dan ke-3
                    float y = Mathf.Sin(2f * Mathf.PI * f * tl) + 0.35f * Mathf.Sin(4f * Mathf.PI * f * tl)
                              + 0.15f * Mathf.Sin(6f * Mathf.PI * f * tl);
                    return y * 0.55f * Envelope(tl, durasi[k], 0.008f);
                }
                awal += durasi[k];
            }
            return 0f;
        });
    }

    AudioClip Buat(string nama, float durasi, Gelombang fungsi, float gain = 0.9f)
    {
        int n = Mathf.CeilToInt(durasi * FREKUENSI);
        float[] data = new float[n];
        float puncak = 0.0001f;
        for (int i = 0; i < n; i++)
        {
            float y = fungsi((float)i / FREKUENSI, i);
            data[i] = y;
            puncak = Mathf.Max(puncak, Mathf.Abs(y));
        }
        // Normalisasi ke 'gain' + fade-out 5 ms agar tidak ada bunyi "klik" di ujung
        int fade = Mathf.Min(n, FREKUENSI / 200);
        for (int i = 0; i < n; i++)
        {
            data[i] = data[i] / puncak * gain;
            if (i >= n - fade) data[i] *= (float)(n - 1 - i) / fade;
        }
        AudioClip c = AudioClip.Create("SFX_" + nama, n, 1, FREKUENSI, false);
        c.SetData(data, 0);
        return c;
    }

    float Noise() { return (float)(acak.NextDouble() * 2.0 - 1.0); }

    static float Persegi(float f, float t) { return Mathf.Sin(2f * Mathf.PI * f * t) >= 0f ? 1f : -1f; }

    // Envelope attack-release sederhana
    static float Envelope(float t, float durasi, float attack)
    {
        float a = Mathf.Clamp01(t / attack);
        float r = Mathf.Clamp01(1f - t / durasi);
        return a * r * r;
    }
}
