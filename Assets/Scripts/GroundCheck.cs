using UnityEngine;

public sealed class GroundCheck : MonoBehaviour
{
    private const float Radius = 0.1f;

    [SerializeField] private LayerMask groundLayer;
    private readonly Collider2D[] groundHits = new Collider2D[1];

    public bool IsGrounded
    {
        get
        {
            var filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(groundLayer);
            return Physics2D.OverlapCircle(transform.position, Radius, filter, groundHits) > 0;
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = IsGrounded ? Color.green : Color.red;
        Gizmos.DrawWireSphere(transform.position, Radius);
    }
}
