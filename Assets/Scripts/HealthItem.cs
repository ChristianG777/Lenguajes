using UnityEngine;

/// <summary>
/// Objeto que cambia la vida del jugador al tocarlo (Collider2D con "Is Trigger").
/// - Heal (corazón): da vidas y desaparece. Si ya tienes todas, se queda esperando.
/// - Hurt (pinchos): hace daño y NO desaparece; si te quedas encima te vuelve a dañar
///   cuando termina tu invulnerabilidad.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class HealthItem : MonoBehaviour
{
    public enum Mode { Heal, Hurt }

    [SerializeField] private Mode mode = Mode.Heal;
    [SerializeField, Min(1)] private int amount = 1;

    private bool used;

    private void OnTriggerEnter2D(Collider2D other)
    {
        Apply(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (mode == Mode.Hurt) Apply(other);
    }

    private void Apply(Collider2D other)
    {
        if (used) return;

        PlayerLife life = other.GetComponentInParent<PlayerLife>();
        if (life == null) return;

        if (mode == Mode.Heal)
        {
            if (!life.Heal(amount)) return;
            used = true;
            Destroy(gameObject);
        }
        else
        {
            life.TakeDamage(amount);
        }
    }
}
