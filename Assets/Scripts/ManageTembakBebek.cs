using UnityEngine;
using UnityEngine.Events;

public class ManageTembakBebek : MonoBehaviour
{
    public enum Status { Siap, Bermain, Menang, Gagal }

    public StanKaleng interaksi;
    public BarisBebek[] baris;
    public float durasi = 30f;               
    public int skorTarget = 500;

    [Header("Event (kembang api, confetti, suara)")]
    public UnityEvent saatMenang;
    public UnityEvent saatGagal;

    public Status StatusSekarang { get; private set; }
    public int Skor { get; private set; }
    public float SisaWaktu { get; private set; }
    public bool BolehTembak { get { return StatusSekarang == Status.Siap || StatusSekarang == Status.Bermain; } }
    public bool RekorBaru { get; private set; }
    public float Rekor { get { return RekorSkor.TembakBebek; } }
    public float WaktuMain { get { return durasi - SisaWaktu; } }
    public bool BebekBergerak { get { return StatusSekarang != Status.Menang; } } 

    bool tadiMain;

    void Start() { Ulang(); }

    void Update()
    {
        bool main = interaksi.SedangMain;
        if (main && !tadiMain && (StatusSekarang == Status.Menang || StatusSekarang == Status.Gagal)) Ulang();
        tadiMain = main;

        if (main && Input.GetKeyDown(KeyCode.R)) Ulang();

        if (StatusSekarang == Status.Bermain)
        {
            SisaWaktu -= Time.deltaTime;
            if (SisaWaktu <= 0f)
            {
                SisaWaktu = 0f;
                StatusSekarang = Status.Gagal;
                EfekSuara.Mainkan(EfekSuara.Jenis.Kalah, 0.8f);
                saatGagal.Invoke();
            }
        }
    }

    public void MulaiJikaBelum()
    {
        if (StatusSekarang == Status.Siap) StatusSekarang = Status.Bermain;
    }

    public void TambahSkor(int n)
    {
        if (StatusSekarang != Status.Bermain) return;
        Skor += n;
        if (Skor >= skorTarget)
        {
            StatusSekarang = Status.Menang;
            RekorBaru = RekorSkor.SimpanTembakBebek(WaktuMain);
            EfekSuara.Mainkan(EfekSuara.Jenis.Menang);
            saatMenang.Invoke();
        }
    }

    public void Ulang()
    {
        Skor = 0;
        RekorBaru = false;
        SisaWaktu = durasi;
        StatusSekarang = Status.Siap;
        foreach (BarisBebek b in baris) if (b != null) b.BerdiriSemua();
    }
}
