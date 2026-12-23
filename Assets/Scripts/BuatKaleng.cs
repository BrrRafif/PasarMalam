using System.Collections.Generic;
using UnityEngine;

public class BuatKaleng : MonoBehaviour
{
    public GameObject prefabKaleng;     
    public int maksKalengPerBaris = 4;       
    public int maksBaris = 4;               
    public float celah = 0.01f;             
    public float batasMiring = 50f;          
    readonly List<Transform> kaleng = new List<Transform>();
    float lebarKaleng, tinggiKaleng;
    bool sudahDiukur;
    public int JumlahKaleng { get { return kaleng.Count; } }

    public int JumlahJatuh
    {
        get
        {
            int n = 0;
            foreach (Transform k in kaleng) if (Jatuh(k)) n++;
            return n;
        }
    }

    public bool SemuaJatuh { get { return kaleng.Count > 0 && JumlahJatuh == kaleng.Count; } }

    void Awake()
    {
        GameObject contoh = GameObject.Find("KalengContoh");
        if (contoh != null) contoh.SetActive(false);
    }

    // membuat susunan acak kaleng
    public int[] BangkitkanSusunan(int minKaleng, int maksKaleng)
    {
        int total = Random.Range(minKaleng, maksKaleng + 1);
        List<int[]> semua = new List<int[]>();
        CariSusunan(total, maksKalengPerBaris, new List<int>(), semua);

        if (semua.Count == 0)
            return new[] { Mathf.Clamp(total, 1, maksKalengPerBaris) };
        return semua[Random.Range(0, semua.Count)];
    }

    void CariSusunan(int sisa, int batasAtas, List<int> baris, List<int[]> hasil)
    {
        if (sisa == 0)
        {
            if (baris.Count >= 2) hasil.Add(baris.ToArray());
            return;
        }
        if (baris.Count >= maksBaris) return;
        if (baris.Count > 0 && baris[baris.Count - 1] == 1) return;  

        for (int isi = Mathf.Min(batasAtas, sisa); isi >= 1; isi--)
        {
            baris.Add(isi);
            CariSusunan(sisa - isi, isi, baris, hasil);
            baris.RemoveAt(baris.Count - 1);
        }
    }

    // Menempatkan kaleng sesuai susunan (jumlah per baris, dari bawah ke atas)
    public void Susun(int[] susunan)
    {
        if (!sudahDiukur) UkurKaleng();
        Bersihkan();

        for (int b = 0; b < susunan.Length; b++)
        {
            int isiBaris = susunan[b];
            float y = b * (tinggiKaleng + 0.002f);
            for (int i = 0; i < isiBaris; i++)
            {
                float x = (i - (isiBaris - 1) / 2f) * (lebarKaleng + celah);
                Vector3 pos = transform.TransformPoint(new Vector3(x, y, 0f));
                GameObject k = Instantiate(prefabKaleng, pos, transform.rotation, transform);
                k.name = "Kaleng_" + b + "_" + i;
                if (k.GetComponent<SuaraKaleng>() == null) k.AddComponent<SuaraKaleng>();
                kaleng.Add(k.transform);
            }
        }
    }

    public void Bersihkan()
    {
        foreach (Transform k in kaleng) if (k != null) Destroy(k.gameObject);
        kaleng.Clear();
    }

    // Kaleng jatuh jika miring jauh atau sudah turun dari meja
    bool Jatuh(Transform k)
    {
        if (k == null) return true;
        bool miring = Vector3.Angle(k.up, Vector3.up) > batasMiring;
        bool turunDariMeja = k.position.y < transform.position.y - 0.1f;
        return miring || turunDariMeja;
    }

    void UkurKaleng()
    {
        GameObject uji = Instantiate(prefabKaleng, new Vector3(0f, -50f, 0f), Quaternion.identity);
        Bounds b = new Bounds(uji.transform.position, Vector3.zero);
        bool pertama = true;
        foreach (Renderer r in uji.GetComponentsInChildren<Renderer>())
        {
            if (pertama) { b = r.bounds; pertama = false; }
            else b.Encapsulate(r.bounds);
        }
        lebarKaleng = Mathf.Max(b.size.x, b.size.z);
        tinggiKaleng = b.size.y;
        Destroy(uji);
        sudahDiukur = true;
    }
}