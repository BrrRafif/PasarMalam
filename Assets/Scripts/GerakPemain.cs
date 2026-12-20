using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class GerakPemain : MonoBehaviour
{
    public Transform kamera;                 
    public float kecepatanJalan = 3.5f;      
    public float kecepatanLari = 6f;         
    public float sensitivitasMouse = 2f;
    public float gravitasi = -9.81f;
    public bool bisaBergerak = true;      
    public float lompat = 1.0f;

    CharacterController cc;
    float rotasiAtasBawah;                  
    float kecepatanJatuh;

    void Start()
    {
        cc = GetComponent<CharacterController>();
        if (kamera == null && Camera.main != null) kamera = Camera.main.transform;
        KunciKursor(true);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) KunciKursor(false);
        if (Input.GetMouseButtonDown(0) && bisaBergerak && Cursor.lockState != CursorLockMode.Locked) KunciKursor(true);
        if (!bisaBergerak) return;

        //    kamera menunduk-mendongak
        if (Cursor.lockState == CursorLockMode.Locked)
        {
            float mx = Input.GetAxis("Mouse X") * sensitivitasMouse;
            float my = Input.GetAxis("Mouse Y") * sensitivitasMouse;
            transform.Rotate(0f, mx, 0f);
            rotasiAtasBawah = Mathf.Clamp(rotasiAtasBawah - my, -80f, 80f);
            kamera.localEulerAngles = new Vector3(rotasiAtasBawah, 0f, 0f);
        }

        float h = Input.GetAxis("Horizontal");   // A / D
        float v = Input.GetAxis("Vertical");     // W / S
        Vector3 arah = transform.right * h + transform.forward * v;
        if (arah.sqrMagnitude > 1f) arah.Normalize(); 
        float kecepatan = Input.GetKey(KeyCode.LeftShift) ? kecepatanLari : kecepatanJalan;

        // 3) lompat
        if (cc.isGrounded && kecepatanJatuh < 0f) kecepatanJatuh = -2f;
        if (cc.isGrounded && Input.GetKeyDown(KeyCode.Space))
            kecepatanJatuh = Mathf.Sqrt(lompat * -2f * gravitasi);

        kecepatanJatuh += gravitasi * Time.deltaTime;

        Vector3 gerak = arah * kecepatan + Vector3.up * kecepatanJatuh;
        cc.Move(gerak * Time.deltaTime);
    }

    public void KunciKursor(bool kunci)
    {
        Cursor.lockState = kunci ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !kunci;
    }
}