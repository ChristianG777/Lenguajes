using UnityEngine;

/// <summary>
/// Moneda recogible. La animación de giro (Spin) corre sola; al tocarla el jugador
/// se dispara la animación "Collected" y la moneda se destruye al terminar.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Coin : MonoBehaviour
{
    /// <summary>Monedas recogidas en la partida actual.</summary>
    public static int Total { get; private set; }

    [SerializeField] private int value = 1;
    [SerializeField] private float collectDuration = 0.4f;

    private static readonly int CollectedHash = Animator.StringToHash("Collected");

    private Animator animator;
    private Collider2D coinCollider;
    private bool collected;

    public static void ResetTotal()
    {
        Total = 0;
    }

    private void Awake()
    {
        animator = GetComponent<Animator>();
        coinCollider = GetComponent<Collider2D>();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (collected) return;
        if (other.GetComponentInParent<Playercontroller>() == null) return;

        collected = true;
        Total += value;
        coinCollider.enabled = false;

        if (animator != null) animator.SetTrigger(CollectedHash);
        Destroy(gameObject, collectDuration);
    }
}
