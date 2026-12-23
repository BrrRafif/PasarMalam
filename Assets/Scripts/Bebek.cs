using System.Collections;
using UnityEngine;

public class Bebek : MonoBehaviour
{
    public int nilai = 10;
    public bool SudahKena { get; private set; }

    [HideInInspector] public ManageTembakBebek manajer;
    [HideInInspector] public GameObject prefabPercikan;
    [HideInInspector] public Transform model;     
    public void Kena(Vector3 titik)
    {
        if (SudahKena) return;
        SudahKena = true;
        manajer.TambahSkor(nilai);
        EfekSuara.MainkanDi(EfekSuara.Jenis.KenaBebek, titik, 0.9f, nilai >= 30 ? 1.25f : nilai >= 20 ? 1.1f : 1f);

        if (prefabPercikan != null)
        {
            GameObject p = Instantiate(prefabPercikan, titik, Quaternion.identity);
            Destroy(p, 2f);
        }
        StopAllCoroutines();
        StartCoroutine(Putar(0f, 90f)); 
    }

    public void Berdiri()
    {
        SudahKena = false;
        StopAllCoroutines();
        model.localRotation = Quaternion.identity;
    }

    IEnumerator Putar(float dari, float ke)
    {
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / 0.25f;
            model.localRotation = Quaternion.Euler(Mathf.Lerp(dari, ke, t), 0f, 0f);
            yield return null;
        }
    }
}
