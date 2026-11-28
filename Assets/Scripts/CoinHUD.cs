using UnityEngine;

/// <summary>Muestra el contador de monedas arriba a la izquierda. Basta con ponerlo en cualquier objeto de la escena.</summary>
public class CoinHUD : MonoBehaviour
{
    private GUIStyle style;

    private void Awake()
    {
        Coin.ResetTotal();
    }

    private void OnGUI()
    {
        if (style == null)
        {
            style = new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold };
            style.normal.textColor = Color.white;
        }

        string text = "Monedas: " + Coin.Total;
        GUI.color = Color.black;
        GUI.Label(new Rect(22, 22, 400, 50), text, style);
        GUI.color = Color.white;
        GUI.Label(new Rect(20, 20, 400, 50), text, style);
    }
}
