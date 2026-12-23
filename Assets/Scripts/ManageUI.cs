using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ManageUI : MonoBehaviour
{
    [Header("Referensi permainan")]
    public ManagePermainan manage;             
    public LemparBola lemparBola;
    public StanKaleng interaksi;              
    public ManageTembakBebek manageBebek;       
    public StanKaleng interaksiBebek;          
    public GerakPemain pemain;
    public NaikBianglala bianglala;         

    [Header("HUD")]
    public GameObject panelInfo;
    public TMP_Text teksInfo;
    public GameObject bidikan;
    public GameObject barTenaga;
    public RectTransform isiTenaga;
    public Image warnaIsiTenaga;
    public TMP_Text teksPetunjuk;

    [Header("Bantuan")]
    public CanvasGroup panelBantuan;
    public TMP_Text teksBantuan;
    public TMP_Text teksTombolH;

    [Header("Menang / Kalah")]
    public GameObject panelHasil;
    public TMP_Text teksJudulHasil;
    public TMP_Text teksDetailHasil;

    [Header("Menu")]
    public GameObject panelMenu;
    public Button tombolMulai;
    public Button tombolBantuan;
    public Button tombolKeluar;
    public bool tampilkanMenuDiAwal = true;
    public Vector3 pusatPutaran = new Vector3(0f, 0f, 10f);
    public float jarakPutaran = 24f;
    public float tinggiPutaran = 11f;
    public float kecepatanPutaran = 6f;

    enum Bantuan { Jalan, Lempar, Bebek }

    bool diMenu, jeda, sudahMulai;
    bool bantuanTerbuka;
    int frameBukaBantuan, frameBukaJeda;
    bool sudahLihatBantuanLempar, sudahLihatBantuanBebek;
    bool tadiMain, tadiMainBebek;
    float sudutPutaran;
    Transform kamera;
    Vector3 posisiKameraAsal;
    Quaternion rotasiKameraAsal;

    // Tur kamera sinematik (tombol tambahan di menu utama)
    TurKamera turKamera;
    Button tombolTur;
    bool sedangTur;
    Vector2 posisiKeluarAsal;

    // Cache HUD: teks hanya dibangun ulang bila nilainya berubah (mengurangi alokasi string tiap frame)
    int kunciHUD = int.MinValue;
    string petunjukTerakhir;

    bool MainBebek { get { return interaksiBebek != null && interaksiBebek.SedangMain; } }
    bool Naik { get { return bianglala != null && bianglala.SedangNaik; } }

    void Start()
    {
        tombolMulai.onClick.AddListener(TombolMulai);
        tombolBantuan.onClick.AddListener(() => BukaBantuan(Bantuan.Jalan));
        tombolKeluar.onClick.AddListener(TombolKeluar);
        BuatTombolTur();
        tombolMulai.onClick.AddListener(BunyiKlik);
        tombolBantuan.onClick.AddListener(BunyiKlik);

        panelBantuan.alpha = 0f;
        panelHasil.SetActive(false);

        // Panel info sedikit dipertinggi untuk baris rekor (tepi atas tetap di tempat)
        RectTransform rtInfo = panelInfo.GetComponent<RectTransform>();
        const float tambahan = 44f;
        rtInfo.sizeDelta += new Vector2(0f, tambahan);
        rtInfo.anchoredPosition -= new Vector2(0f, tambahan * (1f - rtInfo.pivot.y));

        if (tampilkanMenuDiAwal) BukaMenu();
        else { panelMenu.SetActive(false); sudahMulai = true; BukaBantuan(Bantuan.Jalan); }
    }

    void Update()
    {
        bool main = interaksi.SedangMain;
        bool mainBebek = MainBebek;
        bool naik = Naik;

        // Menu jeda
        if (!diMenu && !jeda && sudahMulai && pemain.bisaBergerak && !main && !mainBebek && !naik
            && Input.GetKeyDown(KeyCode.Escape))
            BukaJeda();
        else if (jeda && !bantuanTerbuka && Time.frameCount > frameBukaJeda && Input.GetKeyDown(KeyCode.Escape))
            TutupJeda();

        if (diMenu && !sedangTur) PutarKameraMenu();
        if (diMenu || jeda) panelMenu.SetActive(!bantuanTerbuka && !sedangTur);

        // HUD
        bool tampilHUD = (main || mainBebek) && !diMenu;
        panelInfo.SetActive(tampilHUD);
        bidikan.SetActive(tampilHUD);
        barTenaga.SetActive(main && !diMenu);          
        if (main) HUDLemparKaleng();
        else if (mainBebek) HUDTembakBebek();
        else kunciHUD = int.MinValue;

        // Petunjuk bawah layar
        string petunjuk;
        if (sedangTur) petunjuk = "Tekan tombol apa saja untuk kembali";
        else if (diMenu || jeda) petunjuk = "";
        else if (naik) petunjuk = "<b>Q</b> turun";
        else if (main || mainBebek) petunjuk = "<b>Q</b> keluar   •   <b>R</b> ulang";
        else if (interaksi.Dekat) petunjuk = "Tekan <b>E</b> untuk bermain " + interaksi.namaStan;
        else if (interaksiBebek != null && interaksiBebek.Dekat) petunjuk = "Tekan <b>E</b> untuk bermain " + interaksiBebek.namaStan;
        else if (bianglala != null && bianglala.Dekat) petunjuk = "Tekan <b>E</b> untuk naik Bianglala";
        else petunjuk = "";
        if (petunjuk != petunjukTerakhir) { teksPetunjuk.text = petunjuk; petunjukTerakhir = petunjuk; }

        teksTombolH.gameObject.SetActive(!diMenu && !jeda);

        // Bantuan
        if (main && !tadiMain && !sudahLihatBantuanLempar) { sudahLihatBantuanLempar = true; BukaBantuan(Bantuan.Lempar); }
        if (mainBebek && !tadiMainBebek && !sudahLihatBantuanBebek) { sudahLihatBantuanBebek = true; BukaBantuan(Bantuan.Bebek); }
        tadiMain = main;
        tadiMainBebek = mainBebek;

        if (bantuanTerbuka && Time.frameCount > frameBukaBantuan && Input.anyKeyDown)
            bantuanTerbuka = false;
        else if (!bantuanTerbuka && !diMenu && !jeda && (main || mainBebek || pemain.bisaBergerak) && Input.GetKeyDown(KeyCode.H))
            BukaBantuan(main ? Bantuan.Lempar : mainBebek ? Bantuan.Bebek : Bantuan.Jalan);

        panelBantuan.alpha = Mathf.MoveTowards(panelBantuan.alpha, bantuanTerbuka ? 1f : 0f, Time.unscaledDeltaTime * 4f);
        panelBantuan.blocksRaycasts = panelBantuan.alpha > 0.01f;

        // Menang / Kalah
        bool tampilHasil = false;
        if (!diMenu && main)
            tampilHasil = HasilLemparKaleng();
        else if (!diMenu && mainBebek)
            tampilHasil = HasilTembakBebek();
        panelHasil.SetActive(tampilHasil);
    }

    // HUD
    void HUDLemparKaleng()
    {
        int jatuh = manage.susunan.JumlahJatuh;
        int kunci = Kunci(1, manage.Ronde, manage.Skor, manage.SisaBola, jatuh, manage.susunan.JumlahKaleng, manage.Rekor);
        if (kunci != kunciHUD)
        {
            kunciHUD = kunci;
            teksInfo.text =
                "<b>RONDE " + manage.Ronde + "/" + manage.JumlahRonde + "</b>\n" +
                "Skor     <b>" + manage.Skor + "</b>\n" +
                "Bola     <b>" + manage.SisaBola + "</b> / " + manage.TingkatSekarang.jumlahBola + "\n" +
                "Kaleng   <b>" + jatuh + "</b> / " + manage.susunan.JumlahKaleng + "\n" +
                "<size=80%><color=#FFD84A>Rekor  " + manage.Rekor + "</color></size>";
        }

        float t = lemparBola.Tenaga;
        isiTenaga.localScale = new Vector3(t, 1f, 1f);
        warnaIsiTenaga.color = Color.Lerp(new Color(0.3f, 1f, 0.4f), new Color(1f, 0.25f, 0.2f), t);
    }

    void HUDTembakBebek()
    {
        bool siap = manageBebek.StatusSekarang == ManageTembakBebek.Status.Siap;
        int detik = Mathf.CeilToInt(manageBebek.SisaWaktu);
        int kunci = Kunci(2, detik, manageBebek.Skor, siap ? 1 : 0, Mathf.RoundToInt(manageBebek.Rekor * 10f), 0, 0);
        if (kunci == kunciHUD) return;
        kunciHUD = kunci;

        string mulai = siap ? "\n<size=80%><color=#FFD84A>Tembak untuk mulai!</color></size>" : "";
        string rekor = manageBebek.Rekor > 0f
            ? "\n<size=80%><color=#FFD84A>Rekor  " + manageBebek.Rekor.ToString("F1") + " dtk</color></size>" : "";
        teksInfo.text =
            "<b>TEMBAK BEBEK</b>\n" +
            "Waktu    <b>" + detik + "</b> dtk\n" +
            "Skor     <b>" + manageBebek.Skor + "</b> / " + manageBebek.skorTarget + mulai + rekor;
    }

    static int Kunci(int a, int b, int c, int d, int e, int f, int g)
    {
        unchecked
        {
            int h = 17;
            h = h * 31 + a; h = h * 31 + b; h = h * 31 + c; h = h * 31 + d;
            h = h * 31 + e; h = h * 31 + f; h = h * 31 + g;
            return h;
        }
    }

    // Bantuan
    void BukaBantuan(Bantuan jenis)
    {
        if (jenis == Bantuan.Jalan)
        {
            teksBantuan.text =
                "<b>W A S D</b>   berjalan\n" +
                "<b>Shift</b>   berlari\n" +
                "<b>Spasi</b>   melompat\n" +
                "<b>Mouse</b>   melihat sekeliling\n" +
                "<b>E</b>   interaksi (stan / bianglala)\n" +
                "<b>Esc</b>   menu / jeda\n" +
                "<b>H</b>   buka/tutup bantuan\n" +
                "<size=85%><b>F12</b> foto   <b>F2</b> sembunyikan UI   <b>F3</b> info performa</size>\n";
        }
        else if (jenis == Bantuan.Lempar)
        {
            string bola = "";
            foreach (ManagePermainan.Tingkat t in manage.tingkat)
                bola += (bola.Length > 0 ? " / " : "") + t.nama + " " + t.jumlahBola;

            teksBantuan.text =
                "<align=center><size=130%><b>LEMPAR KALENG</b></size></align>\n\n" +
                "<b>Mouse</b>   membidik\n" +
                "<b>Tahan klik kiri</b>   mengisi tenaga (naik-turun)\n" +
                "<b>Lepas klik</b>   melempar bola\n" +
                "<b>Q</b>   keluar        <b>R</b>   ulang dari ronde 1\n\n" +
                "<b>Aturan:</b> " + manage.JumlahRonde + " ronde, jatuhkan semua kaleng.\n" +
                "Bola per ronde: " + bola + ".\n" +
                "Skor " + manage.poinPerKaleng + " per kaleng, bonus " + manage.bonusPerBola + " per bola sisa.\n" +
                "Bola habis = kembali ke ronde 1.\n";
        }
        else
        {
            teksBantuan.text =
                "<align=center><size=130%><b>TEMBAK BEBEK</b></size></align>\n\n" +
                "<b>Mouse</b>   membidik\n" +
                "<b>Klik kiri</b>   menembak\n" +
                "<b>Q</b>   keluar        <b>R</b>   ulang\n\n" +
                "<b>Aturan:</b> capai skor <b>" + manageBebek.skorTarget + "</b> dalam <b>" + manageBebek.durasi + " detik</b>.\n" +
                "Waktu mulai saat tembakan pertama. Peluru tidak terbatas.\n" +
                "<color=#FFD84A>Kuning 10</color>   <color=#5BD35B>Hijau 20</color>   <color=#FF4A4A>Merah 30</color>\n";
        }

        bantuanTerbuka = true;
        frameBukaBantuan = Time.frameCount; 
    }

    // Menang / Kalah

    bool HasilLemparKaleng()
    {
        ManagePermainan.Status s = manage.StatusSekarang;
        if (s == ManagePermainan.Status.Menang)
        {
            TampilHasil(true, "SELAMAT!",
                "Semua " + manage.JumlahRonde + " ronde selesai\n" +
                "Skor akhir: <b>" + manage.Skor + "</b>\n" +
                TeksRekor(manage.RekorBaru, "Rekor: " + manage.Rekor) + "\n\n" +
                "<size=80%><b>R</b> main lagi   •   <b>Q</b> keluar</size>");
            return true;
        }
        if (s == ManagePermainan.Status.Gagal)
        {
            TampilHasil(false, "BOLA HABIS!",
                "Masih ada kaleng yang berdiri\n" +
                "Skor: <b>" + manage.Skor + "</b>\n" +
                TeksRekor(manage.RekorBaru, "Rekor: " + manage.Rekor) + "\n\n" +
                "<size=80%>Kembali ke ronde 1...</size>");
            return true;
        }
        return false;
    }

    bool HasilTembakBebek()
    {
        ManageTembakBebek.Status s = manageBebek.StatusSekarang;
        if (s == ManageTembakBebek.Status.Menang)
        {
            TampilHasil(true, "SELAMAT!",
                "Waktu permainan: " + manageBebek.WaktuMain.ToString("F1") + " detik\n" +
                "Skor: <b>" + manageBebek.Skor + "</b> / " + manageBebek.skorTarget + "\n" +
                TeksRekor(manageBebek.RekorBaru, "Rekor tercepat: " + manageBebek.Rekor.ToString("F1") + " dtk") + "\n\n" +
                "<size=80%><b>R</b> main lagi   •   <b>Q</b> keluar</size>");
            return true;
        }
        if (s == ManageTembakBebek.Status.Gagal)
        {
            TampilHasil(false, "WAKTU HABIS!",
                "Skor belum mencapai target\n" +
                "Skor: <b>" + manageBebek.Skor + "</b> / " + manageBebek.skorTarget + "\n\n" +
                "<size=80%><b>R</b> coba lagi   •   <b>Q</b> keluar</size>");
            return true;
        }
        return false;
    }

    static string TeksRekor(bool baru, string isi)
    {
        return baru ? "<voffset=-0.5em><color=#FFD84A><b>REKOR BARU!</b></color></voffset>"
        : "<voffset=-0.5em><size=85%>" + isi + "</size></voffset>";
    }

    void TampilHasil(bool menang, string judul, string detail)
    {
        teksJudulHasil.text = judul;
        teksJudulHasil.color = menang ? new Color(1f, 0.85f, 0.25f) : new Color(1f, 0.35f, 0.3f);
        teksDetailHasil.text = detail;
    }

    // Menu utama

    void BukaMenu()
    {
        diMenu = true;
        panelMenu.SetActive(true);
        AturTombolTur(true);
        pemain.bisaBergerak = false;

        if (pemain.kamera == null) pemain.kamera = Camera.main.transform;
        kamera = pemain.kamera;
        posisiKameraAsal = kamera.localPosition;
        rotasiKameraAsal = kamera.localRotation;
        kamera.SetParent(null, true);
    }

    void PutarKameraMenu()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        sudutPutaran += kecepatanPutaran * Time.deltaTime;
        float rad = sudutPutaran * Mathf.Deg2Rad;
        kamera.position = pusatPutaran + new Vector3(Mathf.Sin(rad) * jarakPutaran, tinggiPutaran, -Mathf.Cos(rad) * jarakPutaran);
        kamera.LookAt(pusatPutaran + Vector3.up * 2f);
    }

    void TombolMulai()
    {
        if (jeda) { TutupJeda(); return; }

        diMenu = false;
        panelMenu.SetActive(false);

        kamera.SetParent(pemain.transform, false);
        kamera.localPosition = posisiKameraAsal;
        kamera.localRotation = rotasiKameraAsal;

        pemain.bisaBergerak = true;
        pemain.KunciKursor(true);

        if (!sudahMulai) BukaBantuan(Bantuan.Jalan);
        sudahMulai = true;

        TMP_Text teksMulai = tombolMulai.GetComponentInChildren<TMP_Text>();
        if (teksMulai != null) teksMulai.text = "Lanjut";
    }

    // ---------------- Tur kamera ----------------

    void BuatTombolTur()
    {
        RectTransform rtKeluar = tombolKeluar.GetComponent<RectTransform>();
        posisiKeluarAsal = rtKeluar.anchoredPosition;

        // Tombol baru = salinan tombol Bantuan, diletakkan di posisi tombol Keluar
        tombolTur = Instantiate(tombolBantuan, tombolBantuan.transform.parent);
        tombolTur.name = "TurKamera";
        tombolTur.onClick = new Button.ButtonClickedEvent();
        tombolTur.onClick.AddListener(BunyiKlik);
        tombolTur.onClick.AddListener(MulaiTur);
        tombolTur.GetComponent<RectTransform>().anchoredPosition = posisiKeluarAsal;
        TMP_Text label = tombolTur.GetComponentInChildren<TMP_Text>();
        if (label != null) label.text = "Tur Kamera";
        tombolTur.transform.SetSiblingIndex(tombolKeluar.transform.GetSiblingIndex());
        AturTombolTur(true);
    }

    // Menu utama: Mulai, Bantuan, Tur Kamera, Keluar. Menu jeda: tanpa Tur Kamera.
    void AturTombolTur(bool tampil)
    {
        if (tombolTur == null) return;
        tombolTur.gameObject.SetActive(tampil);
        float jarak = tombolBantuan.GetComponent<RectTransform>().anchoredPosition.y
                    - tombolMulai.GetComponent<RectTransform>().anchoredPosition.y;   // -110 di scene
        tombolKeluar.GetComponent<RectTransform>().anchoredPosition =
            tampil ? posisiKeluarAsal + new Vector2(0f, jarak) : posisiKeluarAsal;
    }

    void MulaiTur()
    {
        if (turKamera == null) turKamera = FindFirstObjectByType<TurKamera>();
        if (turKamera == null) turKamera = gameObject.AddComponent<TurKamera>();
        if (kamera == null) return;
        sedangTur = true;
        panelMenu.SetActive(false);
        turKamera.Mulai(kamera, SelesaiTur);
    }

    void SelesaiTur()
    {
        sedangTur = false;
        if (diMenu) panelMenu.SetActive(true);
    }

    void BunyiKlik()
    {
        EfekSuara.Mainkan(EfekSuara.Jenis.Klik, 0.6f);
    }

    void TombolKeluar()
    {
        Time.timeScale = 1f;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // Menu jeda

    void BukaJeda()
    {
        jeda = true;
        frameBukaJeda = Time.frameCount;
        panelMenu.SetActive(true);
        AturTombolTur(false);
        pemain.bisaBergerak = false;
        pemain.KunciKursor(false);
        Time.timeScale = 0f;             
    }

    void TutupJeda()
    {
        jeda = false;
        panelMenu.SetActive(false);
        Time.timeScale = 1f;
        pemain.bisaBergerak = true;
        pemain.KunciKursor(true);
    }
}
