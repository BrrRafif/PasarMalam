using UnityEngine;

public class TembakBebek : MonoBehaviour
{
    public StanKaleng interaksi;
    public Transform titikKamera;
    public ManageTembakBebek manajer;
  

    public float sensitivitas = 1.5f;
    public float batasKiriKanan = 30f;
    public float batasAtasBawah = 15f;
    public float jarakTembak = 30f;

    Quaternion rotasiDasar;
    Camera kameraUtama;
    float yaw, pitch;
    bool tadiMain;

    void Start() { rotasiDasar = titikKamera.localRotation; }

    void Update()
    {
        bool main = interaksi.SedangMain;
        if (main && !tadiMain) { yaw = 0f; pitch = 0f; }
        tadiMain = main;
        if (!main) { titikKamera.localRotation = rotasiDasar; return; }

        // membidik
        yaw = Mathf.Clamp(yaw + Input.GetAxis("Mouse X") * sensitivitas, -batasKiriKanan, batasKiriKanan);
        pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * sensitivitas, -batasAtasBawah, batasAtasBawah);
        titikKamera.localRotation = rotasiDasar * Quaternion.Euler(pitch, yaw, 0f);

        if (Input.GetMouseButtonDown(0) && manajer.BolehTembak) Tembak();
    }

    void Tembak()
    {
        manajer.MulaiJikaBelum();
        EfekSuara.Mainkan(EfekSuara.Jenis.Tembak, 0.8f, Random.Range(0.95f, 1.08f));
        if (kameraUtama == null) kameraUtama = Camera.main;      // cache: Camera.main tidak dicari tiap tembakan
        Ray sinar = kameraUtama.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        if (Physics.Raycast(sinar, out RaycastHit hit, jarakTembak))
        {
            Bebek b = hit.collider.GetComponentInParent<Bebek>();
            if (b != null) b.Kena(hit.point);
        }
    }
}
