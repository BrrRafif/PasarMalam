using System.Collections.Generic;
using UnityEngine;

// Memasang shader buatan sendiri (Assets/Resources/Shaders) ke objek scene saat game mulai:
//  - PasarMalam/LampuBerjalan -> semua bohlam (material PM_Bohlam*)
//  - PasarMalam/OmbakAir      -> ombak di stan Tembak Bebek (Ombak1..3)
// Juga memastikan keyword _EMISSION aktif pada material yang memiliki warna emisi,
// sehingga bohlam, lentera, dan bulan benar-benar berpendar dan tertangkap Bloom.
public class PenerapShader : MonoBehaviour
{
    [Header("Lampu berjalan")]
    public bool pakaiLampuBerjalan = true;
    public string awalanMaterialBohlam = "PM_Bohlam";
    public float kecepatanBerjalan = 1.2f;
    public float kerapatan = 0.9f;

    [Header("Ombak air")]
    public bool pakaiOmbakAir = true;
    public string awalanNamaOmbak = "Ombak";

    public int JumlahBohlam { get; private set; }
    public int JumlahOmbak { get; private set; }
    public int JumlahMaterialEmisi { get; private set; }

    readonly Dictionary<Material, Material> petaBohlam = new Dictionary<Material, Material>();
    Material materialOmbak;

    void Start()
    {
        AktifkanEmisi();
        if (pakaiLampuBerjalan) PasangLampuBerjalan();
        if (pakaiOmbakAir) PasangOmbakAir();
        Debug.Log("[PenerapShader] Emisi: " + JumlahMaterialEmisi + " material, lampu berjalan: "
                  + JumlahBohlam + " bohlam, ombak air: " + JumlahOmbak + " objek.");
    }

    void AktifkanEmisi()
    {
        HashSet<Material> sudah = new HashSet<Material>();
        foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            foreach (Material m in r.sharedMaterials)
            {
                if (m == null || !sudah.Add(m) || !m.HasProperty("_EmissionColor")) continue;
                if (m.GetColor("_EmissionColor").maxColorComponent < 0.01f) continue;
                if (!m.IsKeywordEnabled("_EMISSION"))
                {
                    m.EnableKeyword("_EMISSION");
                    m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }
                JumlahMaterialEmisi++;
            }
        }
    }

    void PasangLampuBerjalan()
    {
        Shader shader = Shader.Find("PasarMalam/LampuBerjalan");
        if (shader == null || !shader.isSupported)
        {
            Debug.LogWarning("[PenerapShader] Shader PasarMalam/LampuBerjalan tidak ditemukan / tidak didukung.");
            return;
        }

        foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            Material asal = r.sharedMaterial;
            if (asal == null || !asal.name.StartsWith(awalanMaterialBohlam)) continue;

            if (!petaBohlam.TryGetValue(asal, out Material baru))
            {
                baru = new Material(shader) { name = asal.name + "_Berjalan" };
                Color emisi = asal.HasProperty("_EmissionColor") ? asal.GetColor("_EmissionColor") : Color.white * 3f;
                Color dasar = asal.HasProperty("_BaseColor") ? asal.GetColor("_BaseColor") : Color.white;
                baru.SetColor("_WarnaEmisi", emisi);
                baru.SetColor("_WarnaDasar", dasar);
                baru.SetFloat("_Kecepatan", kecepatanBerjalan);
                baru.SetFloat("_Kerapatan", kerapatan);
                baru.enableInstancing = true;
                petaBohlam.Add(asal, baru);
            }
            r.sharedMaterial = baru;
            JumlahBohlam++;
        }
    }

    void PasangOmbakAir()
    {
        Shader shader = Shader.Find("PasarMalam/OmbakAir");
        if (shader == null || !shader.isSupported)
        {
            Debug.LogWarning("[PenerapShader] Shader PasarMalam/OmbakAir tidak ditemukan / tidak didukung.");
            return;
        }

        foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (!r.gameObject.name.StartsWith(awalanNamaOmbak)) continue;

            // Tekstur garis lama dimatikan dulu agar MaterialPropertyBlock-nya dibersihkan
            TeksturObject tekstur = r.GetComponent<TeksturObject>();
            if (tekstur != null) tekstur.enabled = false;
            r.SetPropertyBlock(null);

            if (materialOmbak == null) materialOmbak = new Material(shader) { name = "PM_OmbakAir_Runtime" };
            r.sharedMaterial = materialOmbak;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            JumlahOmbak++;
        }
    }

    void OnDestroy()
    {
        foreach (Material m in petaBohlam.Values) if (m != null) Destroy(m);
        petaBohlam.Clear();
        if (materialOmbak != null) Destroy(materialOmbak);
    }
}
