using UnityEngine;

/// <summary>Tipos de sonido que tiene el juego.</summary>
public enum Sfx { Jump, Coin, Hurt, Heal, GameOver, Win }

/// <summary>
/// Reproduce los efectos de sonido. Ponlo en un objeto de la escena (lo hace Tools > Juego > 3)
/// y desde cualquier script usa: SoundManager.Play(Sfx.Coin);
/// </summary>
[DisallowMultipleComponent]
public class SoundManager : MonoBehaviour
{
    [SerializeField] private AudioClip jump;
    [SerializeField] private AudioClip coin;
    [SerializeField] private AudioClip hurt;
    [SerializeField] private AudioClip heal;
    [SerializeField] private AudioClip gameOver;
    [SerializeField] private AudioClip win;
    [SerializeField, Range(0f, 1f)] private float volume = 0.7f;

    private static SoundManager instance;
    private AudioSource source;

    private void Awake()
    {
        instance = this;
        source = GetComponent<AudioSource>();
        if (source == null) source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    public static void Play(Sfx sfx)
    {
        if (instance == null) return;

        AudioClip clip = null;
        switch (sfx)
        {
            case Sfx.Jump: clip = instance.jump; break;
            case Sfx.Coin: clip = instance.coin; break;
            case Sfx.Hurt: clip = instance.hurt; break;
            case Sfx.Heal: clip = instance.heal; break;
            case Sfx.GameOver: clip = instance.gameOver; break;
            case Sfx.Win: clip = instance.win; break;
        }

        if (clip != null) instance.source.PlayOneShot(clip, instance.volume);
    }
}
