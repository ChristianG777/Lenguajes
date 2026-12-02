using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Vidas del jugador.
/// - Empieza con "maxLives" vidas.
/// - Al recibir daño parpadea y no puede ser dañado por un momento (invulnerabilidad).
/// - Si cae al vacío pierde una vida y reaparece donde empezó.
/// - Con 0 vidas se avisa con el evento Died (la pantalla de Game Over la muestra GameUI).
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerLife : MonoBehaviour
{
    [SerializeField, Min(1)] private int maxLives = 3;
    [Tooltip("Segundos sin poder recibir daño después de un golpe.")]
    [SerializeField] private float invulnerableSeconds = 1.2f;
    [Tooltip("Saltito hacia arriba cuando te hacen daño.")]
    [SerializeField] private float hitHop = 4f;
    [Tooltip("Si el jugador baja de esta altura (Y) se cae al vacío.")]
    [SerializeField] private float fallLimitY = -8f;

    public int Lives { get; private set; }
    public int MaxLives => maxLives;
    public bool IsDead { get; private set; }
    public bool IsInvulnerable => Time.time < invulnerableUntil;

    /// <summary>Se dispara cuando cambia la cantidad de vidas.</summary>
    public event Action Changed;
    /// <summary>Se dispara una sola vez cuando se acaban las vidas.</summary>
    public event Action Died;

    private Rigidbody2D rb;
    private SpriteRenderer[] renderers;
    private Vector2 spawnPoint;
    private float invulnerableUntil;
    private Coroutine blink;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        // Si el cuerpo se "duerme" quieto, Unity deja de avisar que sigue sobre los pinchos.
        rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
        renderers = GetComponentsInChildren<SpriteRenderer>();
        spawnPoint = rb.position;
        Lives = maxLives;
    }

    private void FixedUpdate()
    {
        if (IsDead || rb.position.y >= fallLimitY) return;

        // Cayó al vacío: pierde una vida y vuelve al inicio.
        LoseLives(1);
        if (IsDead) return;

        rb.position = spawnPoint;
        rb.linearVelocity = Vector2.zero;
        StartInvulnerability();
    }

    /// <summary>Quita vidas. Devuelve false si no hizo efecto (muerto o invulnerable).</summary>
    public bool TakeDamage(int amount = 1)
    {
        if (IsDead || IsInvulnerable || amount <= 0) return false;

        LoseLives(amount);
        if (!IsDead)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, hitHop);
            StartInvulnerability();
        }
        return true;
    }

    /// <summary>Da vidas. Devuelve false si ya estaba al máximo (así el corazón no se gasta).</summary>
    public bool Heal(int amount = 1)
    {
        if (IsDead || amount <= 0 || Lives >= maxLives) return false;

        Lives = Mathf.Min(maxLives, Lives + amount);
        SoundManager.Play(Sfx.Heal);
        Changed?.Invoke();
        return true;
    }

    private void LoseLives(int amount)
    {
        Lives = Mathf.Max(0, Lives - amount);
        Changed?.Invoke();

        if (Lives > 0)
        {
            SoundManager.Play(Sfx.Hurt);
            return;
        }

        IsDead = true;
        if (blink != null) StopCoroutine(blink);
        SetVisible(true);

        var controller = GetComponent<Playercontroller>();
        if (controller != null) controller.enabled = false;

        SoundManager.Play(Sfx.GameOver);
        Died?.Invoke();
    }

    private void StartInvulnerability()
    {
        invulnerableUntil = Time.time + invulnerableSeconds;
        if (blink != null) StopCoroutine(blink);
        blink = StartCoroutine(Blink());
    }

    private IEnumerator Blink()
    {
        bool visible = true;
        while (Time.time < invulnerableUntil)
        {
            visible = !visible;
            SetVisible(visible);
            yield return new WaitForSeconds(0.08f);
        }
        SetVisible(true);
        blink = null;
    }

    private void SetVisible(bool visible)
    {
        foreach (SpriteRenderer r in renderers)
        {
            if (r != null) r.enabled = visible;
        }
    }
}
