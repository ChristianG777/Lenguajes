using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Enemigo lento que patrulla de un lado a otro y da saltitos de vez en cuando.
/// - Si el jugador cae encima, el enemigo se aplasta y el jugador rebota.
/// - Si el jugador lo toca de lado, le quita vidas (PlayerLife). Sin PlayerLife reinicia la escena.
/// El Animator del prefab usa el parámetro bool "isJumping" (estados Walk y Jump).
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class Enemy : MonoBehaviour
{
    [Header("Movimiento (lento)")]
    [SerializeField] private float speed = 1f;
    [Tooltip("Distancia máxima a cada lado del punto donde lo colocas antes de dar la vuelta.")]
    [SerializeField] private float patrolDistance = 3f;

    [Header("Salto")]
    [SerializeField] private float jumpForce = 4.5f;
    [Tooltip("Cada cuántos segundos salta (valor al azar entre X e Y).")]
    [SerializeField] private Vector2 jumpIntervalRange = new Vector2(2.5f, 5f);

    [Header("Suelo (si queda en 0 usa la capa 'Ground')")]
    [SerializeField] private LayerMask groundLayer;

    [Header("Al tocar al jugador")]
    [SerializeField] private float bounceOnStomp = 6f;
    [SerializeField, Min(1)] private int damageToPlayer = 1;

    private static readonly int IsJumping = Animator.StringToHash("isJumping");

    private readonly RaycastHit2D[] rayHits = new RaycastHit2D[6];
    private readonly Collider2D[] overlapHits = new Collider2D[6];

    private Rigidbody2D rb;
    private Collider2D body;
    private Animator animator;
    private SpriteRenderer sprite;

    private float startX;
    private float direction = 1f;
    private float nextJumpTime;
    private bool grounded;
    private bool dead;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        body = GetComponent<Collider2D>();
        animator = GetComponent<Animator>();
        sprite = GetComponentInChildren<SpriteRenderer>();

        if (groundLayer.value == 0) groundLayer = LayerMask.GetMask("Ground");
        if (groundLayer.value == 0) groundLayer = LayerMask.GetMask("Default");
    }

    private void Start()
    {
        startX = transform.position.x;
        direction = Random.value < 0.5f ? -1f : 1f;
        ScheduleNextJump();

        // Los enemigos no chocan entre ellos: se cruzan sin empujarse.
        foreach (var other in FindObjectsByType<Enemy>(FindObjectsSortMode.None))
        {
            if (other != this) Physics2D.IgnoreCollision(body, other.body);
        }
    }

    private void Update()
    {
        if (dead || sprite == null) return;
        sprite.flipX = direction > 0f;
    }

    private void FixedUpdate()
    {
        if (dead) return;

        Bounds b = body.bounds;
        grounded = CheckGrounded(b);

        // ¿Pared delante, borde del suelo o límite de patrulla? -> dar la vuelta.
        bool wall = Probe(b.center, Vector2.right * direction, b.extents.x + 0.15f);
        Vector2 edgeOrigin = new Vector2(b.center.x + direction * (b.extents.x + 0.05f), b.min.y + 0.1f);
        bool edge = grounded && !Probe(edgeOrigin, Vector2.down, 0.4f);
        bool tooFar = (transform.position.x - startX) * direction > patrolDistance;
        if (wall || edge || tooFar) direction = -direction;

        float vy = rb.linearVelocity.y;
        if (grounded && Time.time >= nextJumpTime)
        {
            vy = jumpForce;
            ScheduleNextJump();
        }

        rb.linearVelocity = new Vector2(direction * speed, vy);

        if (animator != null) animator.SetBool(IsJumping, !grounded);
    }

    private void ScheduleNextJump()
    {
        nextJumpTime = Time.time + Random.Range(jumpIntervalRange.x, jumpIntervalRange.y);
    }

    private bool CheckGrounded(Bounds b)
    {
        var filter = new ContactFilter2D { useTriggers = false };
        filter.SetLayerMask(groundLayer);
        Vector2 feet = new Vector2(b.center.x, b.min.y - 0.04f);
        int count = Physics2D.OverlapCircle(feet, 0.1f, filter, overlapHits);
        for (int i = 0; i < count; i++)
        {
            if (IsSolidScenery(overlapHits[i])) return true;
        }
        return false;
    }

    private bool Probe(Vector2 origin, Vector2 dir, float distance)
    {
        var filter = new ContactFilter2D { useTriggers = false };
        filter.SetLayerMask(groundLayer);
        int count = Physics2D.Raycast(origin, dir, filter, rayHits, distance);
        for (int i = 0; i < count; i++)
        {
            if (IsSolidScenery(rayHits[i].collider)) return true;
        }
        return false;
    }

    private bool IsSolidScenery(Collider2D c)
    {
        return c != null && c != body && !c.isTrigger
               && c.GetComponentInParent<Enemy>() == null
               && c.GetComponentInParent<Playercontroller>() == null;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (dead) return;
        if (collision.collider.GetComponentInParent<Playercontroller>() == null) return;

        if (IsStomp(collision.collider))
        {
            Rigidbody2D playerBody = collision.collider.attachedRigidbody;
            if (playerBody != null)
                playerBody.linearVelocity = new Vector2(playerBody.linearVelocity.x, bounceOnStomp);
            dead = true;
            StartCoroutine(Squash());
        }
        else
        {
            HurtPlayer(collision.collider);
        }
    }

    // Si el jugador se queda pegado al enemigo, vuelve a recibir daño cuando termina su invulnerabilidad.
    private void OnCollisionStay2D(Collision2D collision)
    {
        if (dead) return;
        if (collision.collider.GetComponentInParent<Playercontroller>() == null) return;
        if (!IsStomp(collision.collider)) HurtPlayer(collision.collider);
    }

    private bool IsStomp(Collider2D playerCollider)
    {
        Rigidbody2D playerBody = playerCollider.attachedRigidbody;
        float playerFeet = playerCollider.bounds.min.y;
        float enemyTop = body.bounds.max.y;
        bool fromAbove = playerFeet >= enemyTop - 0.35f;
        bool notRising = playerBody == null || playerBody.linearVelocity.y <= 0.5f;
        return fromAbove && notRising;
    }

    private void HurtPlayer(Collider2D playerCollider)
    {
        PlayerLife life = playerCollider.GetComponentInParent<PlayerLife>();
        if (life != null)
            life.TakeDamage(damageToPlayer);
        else
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private IEnumerator Squash()
    {
        yield return new WaitForFixedUpdate();

        body.enabled = false;
        rb.simulated = false;
        if (animator != null) animator.enabled = false;

        Transform visual = sprite != null ? sprite.transform : transform;
        Vector3 startScale = visual.localScale;
        Vector3 startPos = visual.localPosition;
        float halfHeight = sprite != null && sprite.sprite != null ? sprite.sprite.bounds.extents.y * startScale.y : 0.5f;

        const float duration = 0.2f;
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            float k = t / duration;
            visual.localScale = new Vector3(startScale.x * (1f + 0.3f * k), startScale.y * Mathf.Lerp(1f, 0.1f, k), startScale.z);
            visual.localPosition = startPos + Vector3.down * (halfHeight * 0.9f * k);
            yield return null;
        }

        Destroy(gameObject);
    }

    private void OnDrawGizmosSelected()
    {
        float cx = Application.isPlaying ? startX : transform.position.x;
        Gizmos.color = Color.yellow;
        Vector3 a = new Vector3(cx - patrolDistance, transform.position.y, 0f);
        Vector3 c = new Vector3(cx + patrolDistance, transform.position.y, 0f);
        Gizmos.DrawLine(a, c);
        Gizmos.DrawWireSphere(a, 0.1f);
        Gizmos.DrawWireSphere(c, 0.1f);
    }
}
