using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Sonidos del jugador sin tocar su script de movimiento:
/// - Salto: cuando pulsas espacio estando en el suelo.
/// - Moneda: cuando sube el contador de monedas (Coin.Total).
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerSounds : MonoBehaviour
{
    private Rigidbody2D rb;
    private GroundCheck groundCheck;
    private int lastCoins;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        groundCheck = GetComponentInChildren<GroundCheck>();
    }

    private void Start()
    {
        lastCoins = Coin.Total;
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame
            && groundCheck != null && groundCheck.IsGrounded && rb.linearVelocity.y <= 0.01f)
        {
            SoundManager.Play(Sfx.Jump);
        }

        if (Coin.Total > lastCoins) SoundManager.Play(Sfx.Coin);
        lastCoins = Coin.Total;
    }
}
