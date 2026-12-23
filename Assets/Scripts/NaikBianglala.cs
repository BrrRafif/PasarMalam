using UnityEngine;

public class NaikBianglala : MonoBehaviour
{
    public GerakPemain pemain;
    public Transform bianglala;              
    public float jarakInteraksi = 3f;
    public float durasiNaik = 10.4f;         
    public float tinggiMata = 0.2f;          
    public float sensitivitasMouse = 2f;
    public float maksUkuranKabin = 4f;     

    public bool SedangNaik { get; private set; }
    public bool Dekat { get; private set; }
    public float SisaWaktu { get { return Mathf.Max(0f, durasiNaik - waktu); } }

    Transform kamera;
    Renderer kabin;
    Vector3 posisiLokalAsal;
    Quaternion rotasiLokalAsal;
    float waktu, yaw, pitch;

    void Update()
    {
        Vector3 a = pemain.transform.position; a.y = 0f;
        Vector3 b = transform.position; b.y = 0f;
        Dekat = Vector3.Distance(a, b) < jarakInteraksi;

        if (!SedangNaik && Dekat && pemain.bisaBergerak && Input.GetKeyDown(KeyCode.E)) Naik();
        else if (SedangNaik && (Input.GetKeyDown(KeyCode.Q) || (durasiNaik > 0f && waktu >= durasiNaik))) Turun();    }

    void LateUpdate()
    {
        if (!SedangNaik) return;
        waktu += Time.deltaTime;

        // kamera mengikuti titik tengah kabin
        Vector3 target = kabin.bounds.center + Vector3.up * tinggiMata;
        kamera.position = waktu < 0.6f ? Vector3.Lerp(kamera.position, target, waktu / 0.6f) : target;

        // melihat dengan mouse
        yaw += Input.GetAxis("Mouse X") * sensitivitasMouse;
        pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * sensitivitasMouse, -70f, 70f);
        kamera.rotation = Quaternion.Euler(pitch, yaw, 0f);
    }

    void Naik()
    {
        kabin = CariKabinTerbawah();
        if (kabin == null) { Debug.LogWarning("[Bianglala] Kabin tidak ditemukan."); return; }

        SedangNaik = true;
        waktu = 0f;
        pemain.bisaBergerak = false;

        kamera = pemain.kamera;
        posisiLokalAsal = kamera.localPosition;
        rotasiLokalAsal = kamera.localRotation;
        kamera.SetParent(null, true);

        yaw = 180f;   
        pitch = 10f;
        pemain.KunciKursor(true);
        EfekSuara.Mainkan(EfekSuara.Jenis.Masuk, 0.7f);
    }

    void Turun()
    {
        SedangNaik = false;
        kamera.SetParent(pemain.transform, false);
        kamera.localPosition = posisiLokalAsal;
        kamera.localRotation = rotasiLokalAsal;
        pemain.bisaBergerak = true;
    }

    Renderer CariKabinTerbawah()
    {
        Renderer terbaik = null;
        foreach (Renderer r in bianglala.GetComponentsInChildren<Renderer>())
        {
            Vector3 s = r.bounds.size;
            if (Mathf.Max(s.x, s.y, s.z) > maksUkuranKabin) continue;
            if (terbaik == null || r.bounds.center.y < terbaik.bounds.center.y) terbaik = r;
        }
        return terbaik;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, jarakInteraksi);
    }
}