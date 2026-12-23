using UnityEngine;
using UnityEngine.Events;

public class ManagePermainan : MonoBehaviour
{
    [System.Serializable]
    public class Tingkat
    {
        public string nama;
        public int minKaleng;
        public int maksKaleng;
        public int jumlahBola;
    }

    public enum Status { Siap, Bermain, MenungguBola, RondeSelesai, Gagal, Menang }

    [Header("Referensi")]
    public BuatKaleng susunan;
    public LemparBola lemparBola;
    public StanKaleng interaksi;

    [Header("Aturan")]
    public Tingkat[] tingkat =
    {
        new Tingkat { nama = "Mudah",     minKaleng = 3, maksKaleng = 5,  jumlahBola = 5 },
        new Tingkat { nama = "Sedang",    minKaleng = 6, maksKaleng = 8,  jumlahBola = 6 },
        new Tingkat { nama = "Sulit",     minKaleng = 9, maksKaleng = 10, jumlahBola = 7 },
    };
    public int[] tingkatPerRonde = { 0, 0, 1, 1, 2 };   // indeks ke 'tingkat' untuk ronde 1..5
    public int poinPerKaleng = 10;
    public int bonusPerBola = 20;
    public float tungguBolaTerakhir = 1.5f;             // detik menunggu kaleng berhenti setelah bola terakhir
    public float jedaAntarRonde = 2.5f;

    [Header("Event (dipakai di tahap 7: hadiah, kembang api)")]
    public UnityEvent saatRondeSelesai;
    public UnityEvent saatMenang;
    public UnityEvent saatGagal;
    public Status StatusSekarang { get; private set; }
    public int Ronde { get; private set; }           
    public int JumlahRonde { get { return tingkatPerRonde.Length; } }
    public int SisaBola { get; private set; }
    public int Skor { get { return skorTersimpan + susunan.JumlahJatuh * poinPerKaleng; } }
    public Tingkat TingkatSekarang { get { return tingkat[tingkatPerRonde[Ronde - 1]]; } }
    public string Pesan { get; private set; }
    public bool RekorBaru { get; private set; }
    public int Rekor { get { return RekorSkor.LemparKaleng; } }
    public bool BolehLempar { get { return (StatusSekarang == Status.Siap || StatusSekarang == Status.Bermain) && SisaBola > 0; } }

    int skorTersimpan;      
    float pewaktu;
    bool tadiMain;

    void Start()
    {
        if (lemparBola.manajer == null) lemparBola.manajer = this;
        MulaiPermainanBaru();
    }

    void Update()
    {
        // Input R = ulang dari ronde 1
        if (interaksi.SedangMain && Input.GetKeyDown(KeyCode.R)) MulaiPermainanBaru();

        // Masuk stan lagi setelah menang
        if (interaksi.SedangMain && !tadiMain && StatusSekarang == Status.Menang) MulaiPermainanBaru();
        tadiMain = interaksi.SedangMain;

        switch (StatusSekarang)
        {
            case Status.Bermain:
            case Status.MenungguBola:
                if (susunan.SemuaJatuh)
                {
                    RondeBerhasil();
                }
                else if (StatusSekarang == Status.MenungguBola)
                {
                    pewaktu -= Time.deltaTime;
                    if (pewaktu <= 0f) RondeGagal();
                }
                break;

            case Status.RondeSelesai:
            case Status.Gagal:
                pewaktu -= Time.deltaTime;
                if (pewaktu <= 0f)
                {
                    if (StatusSekarang == Status.Gagal) MulaiPermainanBaru();
                    else MulaiRonde(Ronde + 1);
                }
                break;
        }
    }

    public void MulaiPermainanBaru()
    {
        skorTersimpan = 0;
        RekorBaru = false;
        MulaiRonde(1);
    }

    void MulaiRonde(int ronde)
    {
        Ronde = ronde;
        Tingkat t = TingkatSekarang;
        SisaBola = t.jumlahBola;
        lemparBola.HapusSemuaBola();
        susunan.Susun(susunan.BangkitkanSusunan(t.minKaleng, t.maksKaleng));
        StatusSekarang = Status.Siap;
    }

    // Dipanggil LemparBola setiap kali bola dilempar
    public void BolaDilempar()
    {
        if (!BolehLempar) return;
        SisaBola--;
        StatusSekarang = Status.Bermain;
        
        if (SisaBola == 0)
        {
            StatusSekarang = Status.MenungguBola;
            pewaktu = tungguBolaTerakhir;
        }
    }

    void RondeBerhasil()
    {
        int bonus = SisaBola * bonusPerBola;
        skorTersimpan += susunan.JumlahKaleng * poinPerKaleng + bonus;
        susunan.Bersihkan();

        if (Ronde >= JumlahRonde)
        {
            StatusSekarang = Status.Menang;
            Pesan = "SELAMAT! Semua ronde selesai. Skor akhir: " + skorTersimpan + "   (R = main lagi)";
            RekorBaru = RekorSkor.SimpanLemparKaleng(skorTersimpan);
            EfekSuara.Mainkan(EfekSuara.Jenis.Menang);
            saatMenang.Invoke();
        }
        else
        {
            StatusSekarang = Status.RondeSelesai;
            
            pewaktu = jedaAntarRonde;
            EfekSuara.Mainkan(EfekSuara.Jenis.RondeSelesai, 0.8f);
            saatRondeSelesai.Invoke();
        }
    }

    void RondeGagal()
    {
        // Skor yang sudah dikumpulkan tetap bisa menjadi rekor walau gagal
        RekorBaru = RekorSkor.SimpanLemparKaleng(Skor);
        StatusSekarang = Status.Gagal;
        Pesan = "Bola habis! Kembali ke ronde 1...";
        EfekSuara.Mainkan(EfekSuara.Jenis.Kalah, 0.8f);
        pewaktu = jedaAntarRonde + 0.5f;
        saatGagal.Invoke();
    }
}