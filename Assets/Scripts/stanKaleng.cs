using UnityEngine;
using UnityEngine.Events;

public class StanKaleng : MonoBehaviour
{
    public string namaStan = "Lempar Kaleng";
    public GerakPemain pemain;
    public Transform titikKamera;  
    public float jarakInteraksi = 2.5f;      
    public float kecepatanKamera = 4f;       

    public bool SedangMain { get; private set; }
    public bool Dekat { get { return dekat; } }   

    Transform kamera;
    Vector3 posisiLokalAsal;
    Quaternion rotasiLokalAsal;
    bool dekat;

    void Update()
    {
        Vector3 a = pemain.transform.position; a.y = 0f;
        Vector3 b = transform.position; b.y = 0f;
        dekat = Vector3.Distance(a, b) < jarakInteraksi;

        if (!SedangMain && dekat && pemain.bisaBergerak && Input.GetKeyDown(KeyCode.E)) Mulai();
        else if (SedangMain && Input.GetKeyDown(KeyCode.Q)) Selesai();

        if (SedangMain)
        {
            float t = 1f - Mathf.Exp(-kecepatanKamera * Time.deltaTime);
            kamera.position = Vector3.Lerp(kamera.position, titikKamera.position, t);
            kamera.rotation = Quaternion.Slerp(kamera.rotation, titikKamera.rotation, t);
        }
    }

    void Mulai()
    {
        SedangMain = true;
        pemain.bisaBergerak = false;

        kamera = pemain.kamera;
        posisiLokalAsal = kamera.localPosition;
        rotasiLokalAsal = kamera.localRotation;
        kamera.SetParent(null, true);       

    }

    void Selesai()
    {
        SedangMain = false;

        kamera.SetParent(pemain.transform, false);  
        kamera.localPosition = posisiLokalAsal;
        kamera.localRotation = rotasiLokalAsal;

        pemain.bisaBergerak = true;
    }
    
    // Lingkaran jarak interaksi
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, jarakInteraksi);
    }
}