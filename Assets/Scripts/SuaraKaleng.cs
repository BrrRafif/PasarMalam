using UnityEngine;

// Dipasang otomatis pada setiap kaleng (lihat BuatKaleng.Susun).
// Saat kaleng bertabrakan cukup keras, bunyi logam diputar di posisi tabrakan.
// Volume dan pitch mengikuti kecepatan relatif tabrakan agar terdengar alami.
public class SuaraKaleng : MonoBehaviour
{
    public float kecepatanMin = 1.2f;   // m/s, di bawah ini dianggap hanya bersentuhan
    public float jeda = 0.08f;          // detik antar bunyi pada kaleng yang sama

    float terakhir = -10f;

    void OnCollisionEnter(Collision tabrakan)
    {
        float v = tabrakan.relativeVelocity.magnitude;
        if (v < kecepatanMin || Time.time - terakhir < jeda) return;
        terakhir = Time.time;

        Vector3 titik = tabrakan.contactCount > 0 ? tabrakan.GetContact(0).point : transform.position;
        float vol = Mathf.InverseLerp(kecepatanMin, 9f, v) * 0.8f + 0.2f;
        float pitch = Random.Range(0.9f, 1.15f);
        EfekSuara.MainkanDi(EfekSuara.Jenis.Kaleng, titik, vol, pitch);
    }
}
