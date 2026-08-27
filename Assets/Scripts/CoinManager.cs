using UnityEngine;
using TMPro;
using System.Collections;

public class CoinManager : MonoBehaviour
{
    public static CoinManager Instance;

    [SerializeField] private TextMeshProUGUI coinText;
    [SerializeField] private string textFormat = ""; // editable desde el Inspector

    [Header("Mensaje de primera moneda")]
    [Tooltip("Panel que contiene el mensaje. Debe empezar desactivado en la escena.")]
    [SerializeField] private GameObject messagePanel;

    [Tooltip("Texto TMP dentro del panel donde se escribe el mensaje.")]
    [SerializeField] private TextMeshProUGUI messageText;

    [SerializeField] private string firstCoinMessage =
        "Recolecta las monedas y llega antes que el metro se estrelle.";

    [SerializeField] private float messageDuration = 5f; // Cambiado a 5 por defecto

    private int coinCount = 0;

    void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }

    void Start()
    {
        UpdateCoinText();

        // Nos aseguramos de que el panel arranque oculto,
        // por si alguien lo dejó activo por error en la escena.
        if (messagePanel != null)
        {
            messagePanel.SetActive(false);
        }
    }

    public void AddCoin(int amount = 1)
    {
        // Detectamos si esta es la primera moneda ANTES de sumarla.
        bool isFirstCoin = coinCount == 0;

        coinCount += amount;
        UpdateCoinText();

        if (isFirstCoin)
        {
            ShowFirstCoinMessage();
        }
    }

    // =========================================================
    // MENSAJE DE LA PRIMERA MONEDA
    // =========================================================

    private void ShowFirstCoinMessage()
    {
        if (messagePanel == null)
        {
            Debug.LogWarning(
                $"[{nameof(CoinManager)}] 'Message Panel' no está asignado en el Inspector.",
                this
            );
            return;
        }

        if (messageText != null)
        {
            messageText.text = firstCoinMessage;
        }

        StopAllCoroutines();
        StartCoroutine(ShowMessageRoutine());
    }

    private IEnumerator ShowMessageRoutine()
    {
        // 1. Activamos el panel visual
        messagePanel.SetActive(true);

        // 2. Pausamos el juego completamente
        Time.timeScale = 0f;

        // 3. Esperamos en tiempo real (ya que Time.timeScale es 0)
        yield return new WaitForSecondsRealtime(messageDuration);

        // 4. Restauramos el tiempo para quitar la pausa
        Time.timeScale = 1f;

        // 5. Ocultamos el panel
        messagePanel.SetActive(false);
    }

    void UpdateCoinText()
    {
        if (coinText != null)
        {
            coinText.text = string.Format(textFormat, coinCount);
        }
        else
        {
            Debug.LogWarning($"[{nameof(CoinManager)}] 'Coin Text' no está asignado en el Inspector.", this);
        }
    }
}