using System.Collections.Generic;
using UnityEngine;

// Tur kamera sinematik dari menu utama.
// Kamera bergerak di sepanjang kurva Catmull-Rom yang melewati titik-titik kontrol,
// dengan parameterisasi panjang busur (arc-length) agar kecepatannya konstan,
// lalu diberi easing (smoothstep) supaya mulai dan berhenti dengan halus.
// Arah pandang mengikuti kurva target kedua sehingga kamera selalu menyorot objek menarik.
public class TurKamera : MonoBehaviour
{
    [Tooltip("Titik kontrol posisi kamera (world space)")]
    public Vector3[] titikPosisi =
    {
        new Vector3(0f, 9f, -20f),      // dari luar area, melihat gerbang
        new Vector3(0f, 3.2f, -11f),    // mendekati gerbang
        new Vector3(0f, 2.0f, -4.5f),   // melewati gerbang lengkung
        new Vector3(-0.3f, 1.9f, 1.0f), // papan kelompok
        new Vector3(0.8f, 1.9f, 4.6f),  // stan Lempar Kaleng
        new Vector3(-0.8f, 1.9f, 10.6f),// stan Tembak Bebek
        new Vector3(2.5f, 2.0f, 13.5f), // menengadah ke bianglala
        new Vector3(9f, 9f, 15f),       // memutari bianglala
        new Vector3(10f, 14f, -2f),     // pemandangan dari atas
        new Vector3(0f, 18f, -16f)      // penutup
    };

    [Tooltip("Titik yang dilihat kamera, jumlahnya sama dengan titikPosisi")]
    public Vector3[] titikTarget =
    {
        new Vector3(0f, 3f, 0f),
        new Vector3(0f, 3f, -3f),
        new Vector3(0f, 2.5f, 3f),
        new Vector3(-2.7f, 1.6f, 1.0f),
        new Vector3(5.0f, 1.4f, 5.0f),
        new Vector3(-4.6f, 1.4f, 11.3f),
        new Vector3(0f, 6.5f, 19.3f),
        new Vector3(0f, 5f, 17f),
        new Vector3(0f, 2f, 8f),
        new Vector3(0f, 2f, 6f)
    };

    public float durasi = 28f;
    public int sampelPanjangBusur = 400;

    public bool SedangBerjalan { get; private set; }
    public float Kemajuan { get { return durasi > 0f ? Mathf.Clamp01(waktu / durasi) : 1f; } }

    Transform kamera;
    System.Action saatSelesai;
    float waktu;
    readonly List<float> panjangKumulatif = new List<float>();
    float panjangTotal;

    public void Mulai(Transform kameraDipakai, System.Action selesai)
    {
        if (kameraDipakai == null || titikPosisi.Length < 2 || titikTarget.Length != titikPosisi.Length) return;
        kamera = kameraDipakai;
        saatSelesai = selesai;
        waktu = 0f;
        HitungPanjangBusur();
        SedangBerjalan = true;
    }

    public void Hentikan()
    {
        if (!SedangBerjalan) return;
        SedangBerjalan = false;
        System.Action cb = saatSelesai;
        saatSelesai = null;
        if (cb != null) cb();
    }

    void LateUpdate()
    {
        if (!SedangBerjalan) return;
        waktu += Time.unscaledDeltaTime;

        // Easing: posisi sepanjang kurva = smoothstep(waktu) x panjang total
        float e = Mathf.SmoothStep(0f, 1f, Kemajuan);
        float u = ParameterDariJarak(e * panjangTotal);

        Vector3 p = TitikKurva(titikPosisi, u);
        Vector3 target = TitikKurva(titikTarget, u);
        kamera.position = p;
        if ((target - p).sqrMagnitude > 0.0001f) kamera.rotation = Quaternion.LookRotation(target - p, Vector3.up);

        // Tombol apa saja menghentikan tur (kecuali tombol dokumentasi F2/F3/F4/F12)
        bool tombolDokumentasi = Input.GetKeyDown(KeyCode.F2) || Input.GetKeyDown(KeyCode.F3)
                                 || Input.GetKeyDown(KeyCode.F4) || Input.GetKeyDown(KeyCode.F12);
        if (waktu > 0.5f && Input.anyKeyDown && !tombolDokumentasi) Hentikan();
        else if (Kemajuan >= 1f) Hentikan();
    }

    // Rumus Catmull-Rom (tension 0.5): kurva melewati p1 dan p2
    static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float t2 = t * t, t3 = t2 * t;
        return 0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
    }

    // u = 0..1 di sepanjang seluruh titik kontrol
    static Vector3 TitikKurva(Vector3[] titik, float u)
    {
        int n = titik.Length;
        float f = Mathf.Clamp01(u) * (n - 1);
        int i = Mathf.Min(Mathf.FloorToInt(f), n - 2);
        float t = f - i;
        Vector3 p0 = titik[Mathf.Max(i - 1, 0)];
        Vector3 p1 = titik[i];
        Vector3 p2 = titik[i + 1];
        Vector3 p3 = titik[Mathf.Min(i + 2, n - 1)];
        return CatmullRom(p0, p1, p2, p3, t);
    }

    // Tabel panjang busur: sampel kurva lalu jumlahkan jarak antar sampel
    void HitungPanjangBusur()
    {
        panjangKumulatif.Clear();
        int n = Mathf.Max(10, sampelPanjangBusur);
        Vector3 sebelum = TitikKurva(titikPosisi, 0f);
        float total = 0f;
        panjangKumulatif.Add(0f);
        for (int i = 1; i <= n; i++)
        {
            Vector3 p = TitikKurva(titikPosisi, (float)i / n);
            total += Vector3.Distance(sebelum, p);
            panjangKumulatif.Add(total);
            sebelum = p;
        }
        panjangTotal = total;
    }

    // Kebalikan tabel: jarak -> parameter u (pencarian biner + interpolasi linear)
    float ParameterDariJarak(float jarak)
    {
        int n = panjangKumulatif.Count - 1;
        if (n <= 0 || panjangTotal <= 0f) return 0f;
        int lo = 0, hi = n;
        while (hi - lo > 1)
        {
            int mid = (lo + hi) / 2;
            if (panjangKumulatif[mid] < jarak) lo = mid; else hi = mid;
        }
        float a = panjangKumulatif[lo], b = panjangKumulatif[hi];
        float t = b > a ? (jarak - a) / (b - a) : 0f;
        return (lo + t) / n;
    }

    void OnDrawGizmosSelected()
    {
        if (titikPosisi == null || titikPosisi.Length < 2) return;
        Gizmos.color = Color.cyan;
        Vector3 a = TitikKurva(titikPosisi, 0f);
        for (int i = 1; i <= 100; i++)
        {
            Vector3 b = TitikKurva(titikPosisi, i / 100f);
            Gizmos.DrawLine(a, b);
            a = b;
        }
        Gizmos.color = Color.yellow;
        foreach (Vector3 t in titikTarget) Gizmos.DrawWireSphere(t, 0.3f);
    }
}
