using System.Collections.Generic;
using UnityEngine;

public class LemparBola : MonoBehaviour
{
    public StanKaleng interaksi;
    public Transform titikKamera;            
    public Material materialBola;
    public ManagePermainan manajer;         

    [Header("Lemparan")]
    public float kecepatanMin = 6f;          // m/s saat tenaga 0
    public float kecepatanMax = 14f;         // m/s saat tenaga penuh
    public float ukuranBola = 0.16f;         // diameter (m)
    public float massaBola = 0.4f;           // kg
    public float lamaBolaHilang = 6f;        // detik sebelum bola dihapus

    [Header("Bidikan")]
    public float sensitivitas = 1.5f;
    public float batasKiriKanan = 25f;       // derajat
    public float batasAtasBawah = 15f;

    public float Tenaga { get; private set; }  
    public bool SedangMengisi { get; private set; }

    Quaternion rotasiDasar;
    float yaw, pitch;
    float mulaiIsi;
    bool tadiMain;
    readonly List<GameObject> daftarBola = new List<GameObject>();

    void Start()
    {
        rotasiDasar = titikKamera.localRotation;
    }

    void Update()
    {
        bool main = interaksi.SedangMain;
        if (main && !tadiMain) { yaw = 0f; pitch = 0f; SedangMengisi = false; }
        tadiMain = main;
        if (!main)
        {
            titikKamera.localRotation = rotasiDasar;
            return;
        }

        // Membidik: putar titik kamera dalam batas tertentu (kamera mengikuti dengan halus)
        yaw = Mathf.Clamp(yaw + Input.GetAxis("Mouse X") * sensitivitas, -batasKiriKanan, batasKiriKanan);
        pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * sensitivitas, -batasAtasBawah, batasAtasBawah);
        titikKamera.localRotation = rotasiDasar * Quaternion.Euler(pitch, yaw, 0f);

        // Tenaga: naik-turun selama klik ditahan, jadi pemain harus pas melepasnya
        bool boleh = manajer == null || manajer.BolehLempar;
        if (!boleh) SedangMengisi = false;
        if (boleh && Input.GetMouseButtonDown(0)) { SedangMengisi = true; mulaiIsi = Time.time; }
        if (SedangMengisi) Tenaga = Mathf.PingPong((Time.time - mulaiIsi) * 1.2f, 1f);
        if (SedangMengisi && Input.GetMouseButtonUp(0))
        {
            SedangMengisi = false;
            Lempar(Tenaga);
            Tenaga = 0f;
        }
    }

    void Lempar(float tenaga)
    {
        GameObject bola = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        bola.name = "Bola";
        bola.transform.position = titikKamera.position + titikKamera.forward * 0.5f - titikKamera.up * 0.1f;
        bola.transform.localScale = Vector3.one * ukuranBola;
        if (materialBola != null) bola.GetComponent<Renderer>().sharedMaterial = materialBola;

        // bola diberi fisika (gravitasi, tabrakan dengan kaleng)
        Rigidbody rb = bola.AddComponent<Rigidbody>();
        rb.mass = massaBola;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; 

        // Arah = arah bidikan, sedikit ke atas agar membentuk lengkungan
        Vector3 arah = (titikKamera.forward + titikKamera.up * 0.06f).normalized;
        rb.linearVelocity = arah * Mathf.Lerp(kecepatanMin, kecepatanMax, tenaga);

        EfekSuara.MainkanDi(EfekSuara.Jenis.Lempar, bola.transform.position, 0.5f + 0.5f * tenaga, 0.9f + 0.3f * tenaga);
        Destroy(bola, lamaBolaHilang);
        daftarBola.Add(bola);
        if (manajer != null) manajer.BolaDilempar();
    }

    // Dipanggil saat ganti ronde
    public void HapusSemuaBola()
    {
        foreach (GameObject b in daftarBola) if (b != null) Destroy(b);
        daftarBola.Clear();
    }
}