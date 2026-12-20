using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ManageUI : MonoBehaviour
{
    [Header("Referensi permainan")]
    public ManagePermainan manajer;
    public LemparBola lemparBola;
    public StanKaleng interaksi;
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

    [Header("Kondisi Menang / Kalah")]
    public GameObject panelHasil;
    public TMP_Text teksJudulHasil;
    public TMP_Text teksDetailHasil;

    [Header("Menu utama")]
    public GameObject panelMenu;
    public Button tombolMulai;
    public Button tombolBantuan;
    public Button tombolKeluar;
    public bool tampilkanMenuDiAwal = true;
    public Vector3 pusatPutaran = new Vector3(0f, 0f, 10f);   
    public float jarakPutaran = 24f;
    public float tinggiPutaran = 11f;
    public float kecepatanPutaran = 6f;                        

    enum Bantuan { Jalan, Lempar, Lengkap }

    bool diMenu;
    bool bantuanTerbuka;
    int frameBukaBantuan;
    bool sudahLihatBantuanLempar;
    bool tadiMain;
    float sudutPutaran;
    Transform kamera;
    Vector3 posisiKameraAsal;
    Quaternion rotasiKameraAsal;

    void Start()
    {
        tombolMulai.onClick.AddListener(TombolMulai);
        tombolBantuan.onClick.AddListener(() => BukaBantuan(Bantuan.Lengkap));
        tombolKeluar.onClick.AddListener(TombolKeluar);

        panelBantuan.alpha = 0f;
        panelHasil.SetActive(false);

        if (tampilkanMenuDiAwal) BukaMenu();
        else { panelMenu.SetActive(false); BukaBantuan(Bantuan.Jalan); }
    }

    void Update()
    {
        bool main = interaksi.SedangMain;

        if (diMenu) PutarKameraMenu();
        if (diMenu) panelMenu.SetActive(!bantuanTerbuka);

        // HUD
        bool tampilHUD = main && !diMenu;
        panelInfo.SetActive(tampilHUD);
        bidikan.SetActive(tampilHUD);
        barTenaga.SetActive(tampilHUD);
        if (tampilHUD) PerbaruiHUD();

        if (diMenu) teksPetunjuk.text = "";
        
        else if (bianglala != null && bianglala.SedangNaik)
        teksPetunjuk.text = bianglala.durasiNaik > 0f
        ? "<b>Q</b> turun   •   sisa " + Mathf.CeilToInt(bianglala.SisaWaktu) + " detik" : "<b>Q</b> untuk turun";
        
        else if (bianglala != null && bianglala.Dekat) teksPetunjuk.text = "Tekan <b>E</b> untuk naik Bianglala";
        else if (main) teksPetunjuk.text = "<b>Q</b> keluar   •   <b>R</b> ulang dari ronde 1";
        else if (interaksi.Dekat) teksPetunjuk.text = "Tekan <b>E</b> untuk bermain " + interaksi.namaStan;
        else teksPetunjuk.text = "";

        teksTombolH.gameObject.SetActive(!diMenu);

        // Bantuan
        // pertama kali masuk
        if (main && !tadiMain && !sudahLihatBantuanLempar)
        {
            sudahLihatBantuanLempar = true;
            BukaBantuan(Bantuan.Lempar);
        }
        tadiMain = main;

        // menutup bantuan
        if (bantuanTerbuka && Time.frameCount > frameBukaBantuan && Input.anyKeyDown)
            bantuanTerbuka = false;
        else if (!bantuanTerbuka && !diMenu && Input.GetKeyDown(KeyCode.H))
            BukaBantuan(main ? Bantuan.Lempar : Bantuan.Jalan);

        // efek pudar
        float target = bantuanTerbuka ? 1f : 0f;
        panelBantuan.alpha = Mathf.MoveTowards(panelBantuan.alpha, target, Time.deltaTime * 4f);
        panelBantuan.blocksRaycasts = panelBantuan.alpha > 0.01f;

        // Menang / Kalah
        ManagePermainan.Status s = manajer.StatusSekarang;
        bool tampilHasil = main && !diMenu && (s == ManagePermainan.Status.Menang || s == ManagePermainan.Status.Gagal);
        panelHasil.SetActive(tampilHasil);
        if (tampilHasil) PerbaruiHasil(s);
    }

    // HUD
    void PerbaruiHUD()
    {
        teksInfo.text =
            "<b>RONDE " + manajer.Ronde + "/" + manajer.JumlahRonde + "</b>\n" +
            "Skor     <b>" + manajer.Skor + "</b>\n" +
            "Bola     <b>" + manajer.SisaBola + "</b> / " + manajer.TingkatSekarang.jumlahBola + "\n" +
            "Kaleng   <b>" + manajer.susunan.JumlahJatuh + "</b> / " + manajer.susunan.JumlahKaleng;

        float t = lemparBola.Tenaga;
        isiTenaga.localScale = new Vector3(t, 1f, 1f);
        warnaIsiTenaga.color = Color.Lerp(new Color(0.3f, 1f, 0.4f), new Color(1f, 0.25f, 0.2f), t);
    }

    // Bantuan
    void BukaBantuan(Bantuan jenis)
    {
        string jalan =
            "<b>W A S D</b>   berjalan\n" +
            "<b>Shift</b>   berlari\n" +
            "<b>Mouse</b>   melihat sekeliling\n" +
            "<b>E</b>   interaksi\n" +
            "<b>Esc</b>   melepas kursor\n" +
            "<b>H</b>   buka/tutup bantuan\n\n";
            
        string bola = "";
        foreach (ManagePermainan.Tingkat t in manajer.tingkat)
            bola += (bola.Length > 0 ? " / " : "") + t.nama + " " + t.jumlahBola;

        string lempar =
            "<b>Mouse</b>   membidik\n" +
            "<b>Tahan klik kiri</b>   mengisi tenaga (naik-turun)\n" +
            "<b>Lepas klik</b>   melempar bola\n" +
            "<b>Q</b>   keluar        <b>R</b>   ulang dari ronde 1\n\n" +
            "<b>Aturan:</b> " + manajer.JumlahRonde + " ronde, jatuhkan semua kaleng.\n" +
            "Bola per ronde: " + bola + ".\n" +
            "Skor " + manajer.poinPerKaleng + " per kaleng, bonus " + manajer.bonusPerBola + " per bola sisa.\n" +
            "Bola habis = kembali ke ronde 1.\n";

        string isi = jenis == Bantuan.Jalan ? jalan
                   : jenis == Bantuan.Lempar ? lempar
                   : jalan;

        teksBantuan.text = isi;
        bantuanTerbuka = true;
        frameBukaBantuan = Time.frameCount;
    }

    // Menang / Kalah

    void PerbaruiHasil(ManagePermainan.Status s)
    {
        if (s == ManagePermainan.Status.Menang)
        {
            teksJudulHasil.text = "SELAMAT!";
            teksJudulHasil.color = new Color(1f, 0.85f, 0.25f);
            teksDetailHasil.text =
                "Skor akhir: <b>" + manajer.Skor + "</b>\n\n" +
                "<size=80%><b>R</b> main lagi   •   <b>Q</b> keluar</size>";
        }
        else
        {
            teksJudulHasil.text = "BOLA HABIS!";
            teksJudulHasil.color = new Color(1f, 0.35f, 0.3f);
            teksDetailHasil.text =
                "Masih ada kaleng yang berdiri\n" +
                "Skor: <b>" + manajer.Skor + "</b>";
        }
    }

    // Menu

    void BukaMenu()
    {
        diMenu = true;
        panelMenu.SetActive(true);
        pemain.bisaBergerak = false;

        kamera = pemain.kamera;
        posisiKameraAsal = kamera.localPosition;
        rotasiKameraAsal = kamera.localRotation;
        kamera.SetParent(null, true);
    }

    // animasi berputar di menu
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
        diMenu = false;
        panelMenu.SetActive(false);

        kamera.SetParent(pemain.transform, false);  
        kamera.localPosition = posisiKameraAsal;
        kamera.localRotation = rotasiKameraAsal;

        pemain.bisaBergerak = true;
        pemain.KunciKursor(true);
        BukaBantuan(Bantuan.Jalan);
    }

    void TombolKeluar()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false; 
#else
        Application.Quit();                                
#endif
    }
}