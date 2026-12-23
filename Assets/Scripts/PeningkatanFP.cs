using UnityEngine;

// Titik masuk fitur tambahan. Dijalankan otomatis setelah scene dimuat, sehingga
// fitur baru aktif tanpa perlu mengubah file scene (aman dari konflik merge).
// Jika komponen-komponen ini sudah dipasang manual di scene, bootstrap tidak membuat duplikat.
public static class PeningkatanFP
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Pasang()
    {
        if (Object.FindFirstObjectByType<PenerapShader>() != null) return;

        GameObject wadah = new GameObject("PeningkatanFP");
        wadah.AddComponent<EfekSuara>();
        wadah.AddComponent<PenerapShader>();
        wadah.AddComponent<TurKamera>();
        wadah.AddComponent<AlatDokumentasi>();
    }
}
