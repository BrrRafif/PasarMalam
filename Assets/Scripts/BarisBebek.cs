using System.Collections.Generic;
using UnityEngine;

public class BarisBebek : MonoBehaviour
{
    public GameObject prefabBebek;           
    public GameObject prefabPercikan;       
    public ManageTembakBebek manajer;

    [Header("Rel")]
    public int jumlahBebek = 5;
    public float panjangRel = 5f;            
    public float kecepatan = 1.2f;       
    public bool keKanan = true;         
    public float tinggiBebek = 0.45f;
    public float rotasiModelY = 90f;         

    [Header("Warna & nilai")]
    public Color warnaKuning = new Color(1f, 1f, 1f);
    public Color warnaHijau = new Color(0.3f, 1f, 0.3f);
    public Color warnaMerah = new Color(1f, 0.25f, 0.25f);
    public int peluangHijau = 30;
    public int peluangMerah = 12;    

    readonly List<Bebek> daftar = new List<Bebek>();
    MaterialPropertyBlock mpb;   // dipakai ulang agar tidak membuat objek baru setiap bebek berganti warna

    void Start()
    {
        float jarak = panjangRel / jumlahBebek;
        for (int i = 0; i < jumlahBebek; i++)
        {
            float x = -panjangRel / 2f + jarak * (i + 0.5f);
            daftar.Add(BuatBebek(new Vector3(x, 0f, 0f)));
        }
    }

    void Update()
    {
        if (!manajer.BebekBergerak) return;
        float arah = keKanan ? 1f : -1f;
        foreach (Bebek b in daftar)
        {
            Vector3 p = b.transform.localPosition;
            p.x += arah * kecepatan * Time.deltaTime;

            if (p.x > panjangRel / 2f) { p.x -= panjangRel; AturWarna(b); b.Berdiri(); }
            if (p.x < -panjangRel / 2f) { p.x += panjangRel; AturWarna(b); b.Berdiri(); }
            b.transform.localPosition = p;
        }
    }

    public void BerdiriSemua()
    {
        foreach (Bebek b in daftar) { AturWarna(b); b.Berdiri(); }
    }

    Bebek BuatBebek(Vector3 posisi)
    {
        GameObject wadah = new GameObject("Bebek");
        wadah.transform.SetParent(transform, false);
        wadah.transform.localPosition = posisi;

        Transform poros = new GameObject("Poros").transform;
        poros.SetParent(wadah.transform, false);

        Transform arah = new GameObject("Arah").transform;
        arah.SetParent(poros, false);
        arah.localRotation = Quaternion.Euler(0f, keKanan ? rotasiModelY : rotasiModelY + 180f, 0f);

        GameObject model = Instantiate(prefabBebek, arah);
        model.name = "Model";
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;

        Bounds b = Batas(model);
        if (b.size.y > 0.0001f) model.transform.localScale *= tinggiBebek / b.size.y;
        b = Batas(model);
        model.transform.position -= new Vector3(b.center.x, b.min.y, b.center.z) - wadah.transform.position;

        BoxCollider kotak = wadah.AddComponent<BoxCollider>();
        kotak.center = new Vector3(0f, tinggiBebek / 2f, 0f);
        kotak.size = new Vector3(tinggiBebek, tinggiBebek, tinggiBebek);

        Bebek bebek = wadah.AddComponent<Bebek>();
        bebek.manajer = manajer;
        bebek.prefabPercikan = prefabPercikan;
        bebek.model = poros;
        AturWarna(bebek);
        return bebek;
    }

    void AturWarna(Bebek b)
    {
        int r = Random.Range(0, 100);
        Color c;
        if (r < peluangMerah) { c = warnaMerah; b.nilai = 30; }
        else if (r < peluangMerah + peluangHijau) { c = warnaHijau; b.nilai = 20; }
        else { c = warnaKuning; b.nilai = 10; }

        if (mpb == null) mpb = new MaterialPropertyBlock();
        foreach (Renderer rd in b.GetComponentsInChildren<Renderer>())
        {
            rd.GetPropertyBlock(mpb);
            mpb.SetColor("_BaseColor", c);
            rd.SetPropertyBlock(mpb);
        }
    }

    static Bounds Batas(GameObject g)
    {
        Renderer[] rs = g.GetComponentsInChildren<Renderer>();
        Bounds b = rs.Length > 0 ? rs[0].bounds : new Bounds(g.transform.position, Vector3.zero);
        foreach (Renderer r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawLine(new Vector3(-panjangRel / 2f, 0f, 0f), new Vector3(panjangRel / 2f, 0f, 0f));
    }
}
