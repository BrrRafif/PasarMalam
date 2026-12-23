using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

// Alat bantu dokumentasi & pengujian:
//  F12 : simpan screenshot (PNG) ke folder Screenshots
//  F2  : sembunyikan / tampilkan seluruh UI (mode foto)
//  F3  : tampilkan info performa (FPS, frame time, memori)
//  F4  : mulai / berhenti merekam performa -> file CSV + ringkasan
public class AlatDokumentasi : MonoBehaviour
{
    public KeyCode tombolScreenshot = KeyCode.F12;
    public KeyCode tombolSembunyiUI = KeyCode.F2;
    public KeyCode tombolInfo = KeyCode.F3;
    public KeyCode tombolRekam = KeyCode.F4;
    [Range(1, 4)] public int perbesaranScreenshot = 1;

    public bool InfoTampil { get; private set; }
    public bool UITersembunyi { get; private set; }
    public bool SedangMerekam { get; private set; }

    const int UkuranRiwayat = 240;
    readonly float[] riwayat = new float[UkuranRiwayat];   // frame time (detik)
    int indeksRiwayat, jumlahRiwayat;

    readonly List<float> rekaman = new List<float>();
    float mulaiRekam;

    readonly List<Canvas> canvasDisembunyikan = new List<Canvas>();

    string pesan;
    float pesanMulai, pesanSelesai;
    GUIStyle gayaKotak, gayaPesan;

    string FolderKeluaran
    {
        get
        {
            string akar = Application.isEditor
                ? Directory.GetParent(Application.dataPath).FullName
                : Application.persistentDataPath;
            return Path.Combine(akar, "Screenshots");
        }
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        riwayat[indeksRiwayat] = dt;
        indeksRiwayat = (indeksRiwayat + 1) % UkuranRiwayat;
        jumlahRiwayat = Mathf.Min(jumlahRiwayat + 1, UkuranRiwayat);
        if (SedangMerekam) rekaman.Add(dt);

        if (Input.GetKeyDown(tombolScreenshot)) AmbilScreenshot();
        if (Input.GetKeyDown(tombolSembunyiUI)) SembunyikanUI(!UITersembunyi);
        if (Input.GetKeyDown(tombolInfo)) InfoTampil = !InfoTampil;
        if (Input.GetKeyDown(tombolRekam)) { if (SedangMerekam) BerhentiRekam(); else MulaiRekam(); }
    }

    // ------------------------------------------------------------------
    public void AmbilScreenshot()
    {
        Directory.CreateDirectory(FolderKeluaran);
        string nama = "PasarMalam_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + ".png";
        string path = Path.Combine(FolderKeluaran, nama);
        ScreenCapture.CaptureScreenshot(path, perbesaranScreenshot);
        // Pesan ditunda sedikit agar tidak ikut terekam di screenshot
        TampilkanPesan("Screenshot disimpan: Screenshots/" + nama, 0.15f, 2.5f);
        Debug.Log("[AlatDokumentasi] Screenshot: " + path);
    }

    public void SembunyikanUI(bool sembunyi)
    {
        if (sembunyi)
        {
            canvasDisembunyikan.Clear();
            foreach (Canvas c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (c.isRootCanvas && c.enabled && c.renderMode != RenderMode.WorldSpace)
                {
                    c.enabled = false;
                    canvasDisembunyikan.Add(c);
                }
            }
        }
        else
        {
            foreach (Canvas c in canvasDisembunyikan) if (c != null) c.enabled = true;
            canvasDisembunyikan.Clear();
        }
        UITersembunyi = sembunyi;
        TampilkanPesan(sembunyi ? "UI disembunyikan (F2 untuk menampilkan)" : "UI ditampilkan", 0f, 1.5f);
    }

    void MulaiRekam()
    {
        rekaman.Clear();
        mulaiRekam = Time.unscaledTime;
        SedangMerekam = true;
        TampilkanPesan("Merekam performa... tekan F4 untuk berhenti", 0f, 2f);
    }

    void BerhentiRekam()
    {
        SedangMerekam = false;
        if (rekaman.Count < 2) return;

        float total = 0f, terlama = 0f;
        foreach (float d in rekaman) { total += d; terlama = Mathf.Max(terlama, d); }
        float rataFps = rekaman.Count / total;

        // 1% low: rata-rata FPS dari 1% frame terlambat
        List<float> urut = new List<float>(rekaman);
        urut.Sort();
        int satuPersen = Mathf.Max(1, urut.Count / 100);
        float jumlahLambat = 0f;
        for (int i = urut.Count - satuPersen; i < urut.Count; i++) jumlahLambat += urut[i];
        float fpsLow = satuPersen / jumlahLambat;

        Directory.CreateDirectory(FolderKeluaran);
        string nama = "Performa_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".csv";
        StringBuilder sb = new StringBuilder("frame,frame_time_ms,fps\n");
        for (int i = 0; i < rekaman.Count; i++)
            sb.Append(i).Append(',').Append((rekaman[i] * 1000f).ToString("F3", System.Globalization.CultureInfo.InvariantCulture))
              .Append(',').Append((1f / rekaman[i]).ToString("F1", System.Globalization.CultureInfo.InvariantCulture)).Append('\n');
        File.WriteAllText(Path.Combine(FolderKeluaran, nama), sb.ToString());

        string ringkasan = string.Format("Rekaman {0:F1} dtk, {1} frame | rata-rata {2:F0} FPS | 1% low {3:F0} FPS | frame terlama {4:F1} ms",
            Time.unscaledTime - mulaiRekam, rekaman.Count, rataFps, fpsLow, terlama * 1000f);
        TampilkanPesan(ringkasan + "\nDisimpan: Screenshots/" + nama, 0f, 6f);
        Debug.Log("[AlatDokumentasi] " + ringkasan);
    }

    void TampilkanPesan(string isi, float tunda, float lama)
    {
        pesan = isi;
        pesanMulai = Time.unscaledTime + tunda;
        pesanSelesai = pesanMulai + lama;
    }

    // ------------------------------------------------------------------
    void OnGUI()
    {
        if (gayaKotak == null)
        {
            gayaKotak = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, fontSize = 15, richText = true };
            gayaKotak.normal.textColor = Color.white;
            gayaKotak.padding = new RectOffset(10, 10, 8, 8);
            gayaPesan = new GUIStyle(gayaKotak) { alignment = TextAnchor.MiddleCenter, fontSize = 16 };
        }

        if (InfoTampil && !UITersembunyi)
        {
            GUI.Box(new Rect(Screen.width - 330, 10, 320, 150), TeksInfo(), gayaKotak);
        }

        if (SedangMerekam && !UITersembunyi)
        {
            GUI.Box(new Rect(10, 10, 210, 32), "<color=#FF5050>●</color> REC performa  " +
                    (Time.unscaledTime - mulaiRekam).ToString("F0") + " dtk", gayaKotak);
        }

        float now = Time.unscaledTime;
        if (!string.IsNullOrEmpty(pesan) && now >= pesanMulai && now <= pesanSelesai)
        {
            float lebar = Mathf.Min(Screen.width - 40, 760);
            GUI.Box(new Rect((Screen.width - lebar) / 2f, Screen.height - 140, lebar, 60), pesan, gayaPesan);
        }
    }

    string TeksInfo()
    {
        float total = 0f, terlama = 0f;
        for (int i = 0; i < jumlahRiwayat; i++) { total += riwayat[i]; terlama = Mathf.Max(terlama, riwayat[i]); }
        float rata = jumlahRiwayat > 0 ? total / jumlahRiwayat : 0f;
        float fps = rata > 0f ? 1f / rata : 0f;
        float fpsMin = terlama > 0f ? 1f / terlama : 0f;
        long memoriMB = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / (1024 * 1024);
        string kualitas = QualitySettings.names.Length > 0 ? QualitySettings.names[QualitySettings.GetQualityLevel()] : "-";

        return "<b>INFO PERFORMA</b> (F3)\n" +
               "FPS        <b>" + fps.ToString("F0") + "</b>   (min " + fpsMin.ToString("F0") + ")\n" +
               "Frame      " + (rata * 1000f).ToString("F1") + " ms\n" +
               "Resolusi   " + Screen.width + " x " + Screen.height + "\n" +
               "Kualitas   " + kualitas + "\n" +
               "Memori     " + memoriMB + " MB\n" +
               "<size=12>F12 foto  •  F2 sembunyikan UI  •  F4 rekam</size>";
    }
}
