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

    bool MainBebek { get { return interaksiBebek != null && interaksiBebek.SedangMain; } }
    bool Naik { get { return bianglala != null && bianglala.SedangNaik; } }

    void Start()
    {
        tombolMulai.onClick.AddListener(TombolMulai);
        tombolBantuan.onClick.AddListener(() => BukaBantuan(Bantuan.Jalan));
        tombolKeluar.onClick.AddListener(TombolKeluar);

        panelBantuan.alpha = 0f;
        panelHasil.SetActive(false);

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

        if (diMenu) PutarKameraMenu();
        if (diMenu || jeda) panelMenu.SetActive(!bantuanTerbuka);   

        // HUD
        bool tampilHUD = (main || mainBebek) && !diMenu;
        panelInfo.SetActive(tampilHUD);
        bidikan.SetActive(tampilHUD);
        barTenaga.SetActive(main && !diMenu);          
        if (main) HUDLemparKaleng();
        else if (mainBebek) HUDTembakBebek();

        // Petunjuk bawah layar
        if (diMenu || jeda) teksPetunjuk.text = "";
        else if (naik) teksPetunjuk.text = "<b>Q</b> turun";
        else if (main || mainBebek) teksPetunjuk.text = "<b>Q</b> keluar   •   <b>R</b> ulang";
        else if (interaksi.Dekat) teksPetunjuk.text = "Tekan <b>E</b> untuk bermain " + interaksi.namaStan;
        else if (interaksiBebek != null && interaksiBebek.Dekat) teksPetunjuk.text = "Tekan <b>E</b> untuk bermain " + interaksiBebek.namaStan;
        else if (bianglala != null && bianglala.Dekat) teksPetunjuk.text = "Tekan <b>E</b> untuk naik Bianglala";
        else teksPetunjuk.text = "";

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
        teksInfo.text =
            "<b>RONDE " + manage.Ronde + "/" + manage.JumlahRonde + "</b>\n" +
            "Skor     <b>" + manage.Skor + "</b>\n" +
            "Bola     <b>" + manage.SisaBola + "</b> / " + manage.TingkatSekarang.jumlahBola + "\n" +
            "Kaleng   <b>" + manage.susunan.JumlahJatuh + "</b> / " + manage.susunan.JumlahKaleng;

        float t = lemparBola.Tenaga;
        isiTenaga.localScale = new Vector3(t, 1f, 1f);
        warnaIsiTenaga.color = Color.Lerp(new Color(0.3f, 1f, 0.4f), new Color(1f, 0.25f, 0.2f), t);
    }

    void HUDTembakBebek()
    {
        string mulai = manageBebek.StatusSekarang == ManageTembakBebek.Status.Siap
            ? "\n<size=80%><color=#FFD84A>Tembak untuk mulai!</color></size>" : "";
        teksInfo.text =
            "<b>TEMBAK BEBEK</b>\n" +
            "Waktu    <b>" + Mathf.CeilToInt(manageBebek.SisaWaktu) + "</b> dtk\n" +
            "Skor     <b>" + manageBebek.Skor + "</b> / " + manageBebek.skorTarget + mulai;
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
                "<b>H</b>   buka/tutup bantuan\n";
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
                "Skor akhir: <b>" + manage.Skor + "</b>\n\n" +
                "<size=80%><b>R</b> main lagi   •   <b>Q</b> keluar</size>");
            return true;
        }
        if (s == ManagePermainan.Status.Gagal)
        {
            TampilHasil(false, "BOLA HABIS!",
                "Masih ada kaleng yang berdiri\n" +
                "Skor: <b>" + manage.Skor + "</b>\n\n" +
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
                "Waktu permainan: " + Mathf.CeilToInt(manageBebek.durasi - manageBebek.SisaWaktu) + " detik\n" +
                "Skor: <b>" + manageBebek.Skor + "</b> / " + manageBebek.skorTarget + "\n\n" +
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
