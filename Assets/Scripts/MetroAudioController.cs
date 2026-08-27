using UnityEngine;

public class MetroAudioController : MonoBehaviour
{
    [SerializeField] private float maxHearingDistance = 30f; // Rango aumentado para asegurar que se escuche
    private Transform playerTransform;

    private void Start()
    {
        Player player = FindFirstObjectByType<Player>();
        if (player != null)
        {
            playerTransform = player.transform;
        }
        else
        {
            Debug.LogWarning($"[{nameof(MetroAudioController)}] No se encontró al componente Player en la escena.");
        }
    }

    private void Update()
    {
        if (playerTransform == null || AudioManager.Instance == null) return;

        // Calcula la distancia entre el metro y el jugador
        float distance = Vector2.Distance(transform.position, playerTransform.position);

        // Descomenta la siguiente línea si quieres ver la distancia exacta en la Consola de Unity
        // Debug.Log("Distancia al metro: " + distance);

        // Envía la distancia al AudioManager para actualizar el volumen del metro
        AudioManager.Instance.ActualizarVolumenMetro(distance, maxHearingDistance);
    }
}