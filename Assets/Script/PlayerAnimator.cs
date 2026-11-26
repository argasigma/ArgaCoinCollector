using UnityEngine;

// Mengirim parameter ke Animator berdasarkan gerakan player (4 arah: atas, bawah, kiri, kanan).
//
// Parameter Animator:
//   MoveX, MoveY (float) -> arah hadap terakhir (dipakai Blend Tree untuk memilih arah)
//   IsWalking   (bool)   -> true saat bergerak (Idle <-> Walk)
//   IsDashing   (bool)   -> true saat dash (opsional)
//   Die         (trigger)-> saat player mati
//
// Titik di Blend Tree (Walk dan Idle harus sama):
//   (0,-1)  -> down
//   (-1,0)  -> side
//   (0,1)   -> up
// Arah kanan memakai clip side yang di-flip lewat SpriteRenderer.flipX.
[RequireComponent(typeof(Animator))]
public class PlayerAnimator : MonoBehaviour
{
    private static readonly int MoveX = Animator.StringToHash("MoveX");
    private static readonly int MoveY = Animator.StringToHash("MoveY");
    private static readonly int IsWalking = Animator.StringToHash("IsWalking");
    private static readonly int Die = Animator.StringToHash("Die");
    private static readonly int IsDashing = Animator.StringToHash("IsDashing");

    [Tooltip("Centang kalau sprite 'side' aslinya menghadap KIRI (kanan akan di-flip). Matikan kalau aslinya menghadap kanan.")]
    [SerializeField] private bool spriteSideMenghadapKiri = true;

    private Animator animator;
    private Rigidbody2D rb;
    private PlayerMovement gerakan;
    private SpriteRenderer sr;
    private bool punyaParamDash;
    private Vector2 arahTerakhir = Vector2.down; // awal game menghadap ke bawah
    private bool sudahMati = false;

    private void OnEnable() => PlayerHealth.OnPlayerMati += MainkanDeath;
    private void OnDisable() => PlayerHealth.OnPlayerMati -= MainkanDeath;

    // Dipanggil saat HP habis
    private void MainkanDeath()
    {
        if (sudahMati || animator == null) return;
        sudahMati = true;

        // Game di-pause (Time.timeScale = 0), jadi animasi harus jalan pakai waktu asli
        animator.updateMode = AnimatorUpdateMode.UnscaledTime;
        animator.SetBool(IsWalking, false);
        if (punyaParamDash) animator.SetBool(IsDashing, false);
        animator.SetTrigger(Die);
    }

    private void Awake()
    {
        animator = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();
        gerakan = GetComponent<PlayerMovement>();
        sr = GetComponent<SpriteRenderer>();
        if (sr == null) sr = GetComponentInChildren<SpriteRenderer>();

        if (animator == null || animator.runtimeAnimatorController == null)
        {
            Debug.LogWarning("PlayerAnimator: Animator Controller belum dipasang.", this);
            return;
        }

        // Cek parameter IsDashing ada (supaya tidak muncul warning kalau controller lama)
        foreach (AnimatorControllerParameter p in animator.parameters)
        {
            if (p.nameHash == IsDashing) punyaParamDash = true;
        }
    }

    private void Update()
    {
        if (animator == null || animator.runtimeAnimatorController == null || sudahMati) return;

        Vector2 gerak = rb != null ? rb.linearVelocity : Vector2.zero;
        bool sedangJalan = gerak.sqrMagnitude > 0.01f;

        if (sedangJalan) arahTerakhir = KeArahSprite(gerak);

        animator.SetBool(IsWalking, sedangJalan);
        if (punyaParamDash) animator.SetBool(IsDashing, gerakan != null && gerakan.SedangDash);

        // Blend Tree hanya punya titik (-1,0) untuk samping, jadi kirim X selalu negatif.
        // Arah kiri/kanan ditentukan lewat flipX.
        animator.SetFloat(MoveX, arahTerakhir.x != 0 ? -1f : 0f);
        animator.SetFloat(MoveY, arahTerakhir.y);

        if (sr != null && arahTerakhir.x != 0)
        {
            bool menghadapKanan = arahTerakhir.x > 0;
            sr.flipX = spriteSideMenghadapKiri ? menghadapKanan : !menghadapKanan;
        }
    }

    // Dibulatkan ke 4 arah: atas, bawah, kiri, kanan.
    private static Vector2 KeArahSprite(Vector2 arah)
    {
        if (Mathf.Abs(arah.x) > Mathf.Abs(arah.y))
            return new Vector2(arah.x < 0 ? -1f : 1f, 0f); // samping

        return arah.y > 0 ? Vector2.up : Vector2.down;
    }
}