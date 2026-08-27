using UnityEngine;

// Ítem recolectable (GameObject "Medicine" / botiquín) que restaura
// TODA la vida del Player al ser recolectado, sin importar cuánta le falte.
// Requiere un Collider2D configurado como "Is Trigger" (funciona con Box, Circle, etc.).
[RequireComponent(typeof(Collider2D))]
public class HealthPickup : MonoBehaviour
{
    [Header("Feedback")]
    [Tooltip("Efecto visual opcional (partículas, animación, etc.) instanciado al recolectar.")]
    [SerializeField] private GameObject pickupEffectPrefab;

    private void Reset()
    {
        // Aseguramos que el collider sea trigger por defecto al agregar el script.
        Collider2D col = GetComponent<Collider2D>();
        if (col != null)
        {
            col.isTrigger = true;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Buscamos LivePlayer en el objeto que entró en contacto (o en sus padres,
        // por si el collider del Player está en un hijo, igual que hace el Alien).
        LivePlayer livePlayer = other.GetComponentInParent<LivePlayer>();

        if (livePlayer == null)
            return;

        // Curación total: pasamos la vida máxima como cantidad a curar.
        // CurarVida() ya hace Clamp(0, vidaMaxima), así que esto garantiza
        // que el Player quede siempre con los 3 corazones llenos,
        // sin importar cuánta vida le faltaba.
        livePlayer.CurarVida(livePlayer.GetVidaMaxima());

        AudioManager.Instance?.PlayHeal();

        if (pickupEffectPrefab != null)
        {
            Instantiate(pickupEffectPrefab, transform.position, Quaternion.identity);
        }

        Debug.Log($"[{nameof(HealthPickup)}] El Player recolectó el botiquín y recuperó toda su vida.");

        Destroy(gameObject);
    }
}