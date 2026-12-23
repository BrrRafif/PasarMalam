using UnityEngine;

// Menyimpan rekor permainan secara permanen di perangkat (PlayerPrefs).
//  - Lempar Kaleng : skor tertinggi
//  - Tembak Bebek  : waktu tercepat mencapai skor target (detik)
public static class RekorSkor
{
    const string KunciLemparKaleng = "PasarMalam.RekorLemparKaleng";
    const string KunciTembakBebek = "PasarMalam.RekorTembakBebek";

    // Nilai di-cache agar HUD yang membaca rekor setiap frame tidak selalu mengakses PlayerPrefs
    static int? cacheKaleng;
    static float? cacheBebek;

    public static int LemparKaleng
    {
        get { if (!cacheKaleng.HasValue) cacheKaleng = PlayerPrefs.GetInt(KunciLemparKaleng, 0); return cacheKaleng.Value; }
    }

    // 0 berarti belum ada rekor
    public static float TembakBebek
    {
        get { if (!cacheBebek.HasValue) cacheBebek = PlayerPrefs.GetFloat(KunciTembakBebek, 0f); return cacheBebek.Value; }
    }

    // Mengembalikan true bila skor memecahkan rekor
    public static bool SimpanLemparKaleng(int skor)
    {
        if (skor <= LemparKaleng) return false;
        PlayerPrefs.SetInt(KunciLemparKaleng, skor);
        cacheKaleng = skor;
        PlayerPrefs.Save();
        return true;
    }

    // Mengembalikan true bila waktu lebih cepat dari rekor
    public static bool SimpanTembakBebek(float detik)
    {
        float lama = TembakBebek;
        if (detik <= 0f || (lama > 0f && detik >= lama)) return false;
        PlayerPrefs.SetFloat(KunciTembakBebek, detik);
        cacheBebek = detik;
        PlayerPrefs.Save();
        return true;
    }

    public static void HapusSemua()
    {
        PlayerPrefs.DeleteKey(KunciLemparKaleng);
        PlayerPrefs.DeleteKey(KunciTembakBebek);
        cacheKaleng = null;
        cacheBebek = null;
        PlayerPrefs.Save();
    }
}
