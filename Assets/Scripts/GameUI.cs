using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Interfaz del juego:
/// - Dibuja los corazones de vida.
/// - Pantalla de "FIN DEL JUEGO" cuando se acaban las vidas.
/// - Pantalla de "NIVEL COMPLETADO" cuando recoges todas las monedas.
/// En las dos puedes reiniciar con el botón o con la tecla R / Enter.
/// </summary>
public class GameUI : MonoBehaviour
{
    [Header("Vidas")]
    [SerializeField] private PlayerLife player;
    [SerializeField] private Image[] hearts;
    [SerializeField] private Sprite heartFull;
    [SerializeField] private Sprite heartEmpty;

    [Header("Fin del juego")]
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private Button restartButton;
    [SerializeField] private Text finalCoinsText;

    [Header("Nivel completado")]
    [SerializeField] private GameObject victoryPanel;
    [SerializeField] private Button victoryButton;
    [SerializeField] private Text victoryCoinsText;

    private int totalCoins;
    private bool finished;

    private void Awake()
    {
        Time.timeScale = 1f;
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (victoryPanel != null) victoryPanel.SetActive(false);
    }

    private void OnEnable()
    {
        if (player != null)
        {
            player.Changed += RefreshHearts;
            player.Died += ShowGameOver;
        }
        if (restartButton != null) restartButton.onClick.AddListener(Restart);
        if (victoryButton != null) victoryButton.onClick.AddListener(Restart);
    }

    private void Start()
    {
        RefreshHearts();
        // Cuántas monedas hay en el nivel al empezar.
        totalCoins = FindObjectsByType<Coin>(FindObjectsSortMode.None).Length;
    }

    private void OnDisable()
    {
        if (player != null)
        {
            player.Changed -= RefreshHearts;
            player.Died -= ShowGameOver;
        }
        if (restartButton != null) restartButton.onClick.RemoveListener(Restart);
        if (victoryButton != null) victoryButton.onClick.RemoveListener(Restart);
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;
    }

    private void Update()
    {
        if (!finished && totalCoins > 0 && Coin.Total >= totalCoins)
        {
            finished = true;
            StartCoroutine(VictoryRoutine());
        }

        bool panelOpen = (gameOverPanel != null && gameOverPanel.activeSelf)
                         || (victoryPanel != null && victoryPanel.activeSelf);
        if (!panelOpen) return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && (keyboard.rKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame))
            Restart();
    }

    private void RefreshHearts()
    {
        if (player == null || hearts == null) return;

        for (int i = 0; i < hearts.Length; i++)
        {
            if (hearts[i] != null)
                hearts[i].sprite = i < player.Lives ? heartFull : heartEmpty;
        }
    }

    private void ShowGameOver()
    {
        finished = true;
        if (finalCoinsText != null) finalCoinsText.text = "Monedas: " + Coin.Total;
        if (gameOverPanel != null) gameOverPanel.SetActive(true);
        Time.timeScale = 0f;
    }

    // Espera un momento para que se vea la animación de la última moneda.
    private IEnumerator VictoryRoutine()
    {
        yield return new WaitForSeconds(0.6f);
        if (player != null && player.IsDead) yield break;

        if (victoryCoinsText != null) victoryCoinsText.text = "Monedas: " + Coin.Total;
        if (victoryPanel != null) victoryPanel.SetActive(true);
        SoundManager.Play(Sfx.Win);
        Time.timeScale = 0f;
    }

    private void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
