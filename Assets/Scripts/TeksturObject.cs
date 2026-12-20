using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(Renderer))]
public class TeksturObject : MonoBehaviour
{
    public enum Jenis { Garis, Rumput, Kayu }

    public Jenis jenis = Jenis.Garis;
    [Range(16, 1024)] public int ukuran = 256;  
    public Color warnaA = Color.red;
    public Color warnaB = Color.white;
    public int jumlahGaris = 8;                   // Garis & Kayu
    public float skalaNoise = 10f;                // Rumput & Kayu
    public Vector2 tiling = Vector2.one;        

    Texture2D tex;
    MaterialPropertyBlock mpb;
    bool perluUpdate;

    void OnEnable() { Terapkan(); }

    void OnValidate() { perluUpdate = true; }

    void Update()
    {
        if (perluUpdate) { perluUpdate = false; Terapkan(); }
    }

    void OnDisable()
    {
        HapusTekstur();
        Renderer r = GetComponent<Renderer>();
        if (r != null) r.SetPropertyBlock(null);
    }

    public void Terapkan()
    {
        HapusTekstur();
        tex = BuatTekstur();

        Renderer r = GetComponent<Renderer>();
        if (mpb == null) mpb = new MaterialPropertyBlock();
        r.GetPropertyBlock(mpb);
        mpb.SetTexture("_BaseMap", tex);
        mpb.SetVector("_BaseMap_ST", new Vector4(tiling.x, tiling.y, 0f, 0f));
        mpb.SetColor("_BaseColor", Color.white);
        r.SetPropertyBlock(mpb);
    }

    Texture2D BuatTekstur()
    {
        Texture2D t = new Texture2D(ukuran, ukuran, TextureFormat.RGBA32, true);
        t.wrapMode = TextureWrapMode.Repeat;
        t.filterMode = FilterMode.Bilinear;
        t.hideFlags = HideFlags.DontSave;

        Color[] piksel = new Color[ukuran * ukuran];
        for (int y = 0; y < ukuran; y++)
        {
            for (int x = 0; x < ukuran; x++)
            {
                float u = (float)x / ukuran; 
                float v = (float)y / ukuran; 
                piksel[y * ukuran + x] = HitungWarna(u, v);
            }
        }
        t.SetPixels(piksel);
        t.Apply(true);
        return t;
    }

    Color HitungWarna(float u, float v)
    {
        switch (jenis)
        {
            case Jenis.Garis:
            {
                bool genap = (int)(u * jumlahGaris) % 2 == 0;
                return genap ? warnaA : warnaB;
            }
            case Jenis.Rumput:
            {
                float n = NoiseMulus(u, v, skalaNoise);
                return Color.Lerp(warnaA, warnaB, Mathf.SmoothStep(0f, 1f, n));
            }
            default:
            {
                float belok = NoiseMulus(u, v, skalaNoise) * 0.3f;
                float serat = Mathf.Sin((u + belok) * jumlahGaris * Mathf.PI * 2f) * 0.5f + 0.5f;
                return Color.Lerp(warnaA, warnaB, serat);
            }
        }
    }

    static float NoiseMulus(float u, float v, float skala)
    {
        float a = Perlin(u, v, skala);
        float b = Perlin(u - 1f, v, skala);
        float c = Perlin(u, v - 1f, skala);
        float d = Perlin(u - 1f, v - 1f, skala);
        return a * (1 - u) * (1 - v) + b * u * (1 - v) + c * (1 - u) * v + d * u * v;
    }

    static float Perlin(float u, float v, float skala)
    {
        return Mathf.PerlinNoise(u * skala + 100f, v * skala + 100f);
    }

    void HapusTekstur()
    {
        if (tex == null) return;
        if (Application.isPlaying) Destroy(tex);
        else DestroyImmediate(tex);
        tex = null;
    }
}
