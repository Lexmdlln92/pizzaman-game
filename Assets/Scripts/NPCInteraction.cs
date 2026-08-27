using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

[RequireComponent(typeof(BoxCollider2D))]
public class NPCInteraction : MonoBehaviour
{
    [Header("Configuración de Diálogo")]
    [SerializeField] private GameObject speechBubble; // Arrastra aquí 'dialogbox_0'
    
    [Header("Audios")]
    [SerializeField] private AudioClip playerInteractSound; // Sonido cuando el jugador inicia la charla
    [SerializeField] private AudioClip npcResponseSound;   // Sonido de respuesta del NPC
    [SerializeField, Range(0f, 1f)] private float volume = 1f;

    private bool playerInRange = false;
    private bool isDialogueOpen = false;
    private bool isTalking = false; // Bandera para controlar la secuencia de audios

    private void Awake()
    {
        // Asegurar que el collider de proximidad sea un Trigger
        GetComponent<BoxCollider2D>().isTrigger = true;

        // Ocultar la caja de texto al iniciar el juego
        if (speechBubble != null)
        {
            speechBubble.SetActive(false);
        }
    }

    private void Update()
    {
        // Al estar en rango y presionar la tecla E
        if (playerInRange && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (!isDialogueOpen)
            {
                // Inicia la secuencia de diálogo con sus tiempos de audio
                StartCoroutine(StartDialogueSequence());
            }
            else
            {
                // Cierra la caja de texto sin destruir al NPC
                CloseDialogue();
            }
        }
    }

    // Corrutina que maneja la secuencia de audios con el espaciado de 0.5 segundos
    private IEnumerator StartDialogueSequence()
    {
        if (isTalking) yield break;
        isTalking = true;
        isDialogueOpen = true;

        float delayBetweenSounds = 2.0f;

        // 1. Mostrar la caja de texto
        if (speechBubble != null)
        {
            speechBubble.SetActive(true);
        }

        // 2. Reproducir sonido de interacción del jugador
        if (playerInteractSound != null && AudioManager.Instance != null)
        {
            AudioManager.Instance.ReproducirSFX(playerInteractSound, volume);
        }

        // 3. Espera de 1.5 segundos antes de la respuesta del NPC
        yield return new WaitForSeconds(delayBetweenSounds);

        // 4. Reproducir la respuesta del NPC
        if (npcResponseSound != null && AudioManager.Instance != null)
        {
            AudioManager.Instance.ReproducirSFX(npcResponseSound, volume);
        }

        isTalking = false;
    }

    private void CloseDialogue()
    {
        // Oculta la caja de texto pero MANTIENE al NPC en la escena
        if (speechBubble != null)
        {
            speechBubble.SetActive(false);
        }

        isDialogueOpen = false;
        isTalking = false;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Detectar si el objeto que entra es el jugador
        if (other.GetComponent<Player>() != null)
        {
            playerInRange = true;
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.GetComponent<Player>() != null)
        {
            playerInRange = false;

            // Si el jugador se aleja, cerramos el diálogo automáticamente
            if (isDialogueOpen)
            {
                CloseDialogue();
            }
        }
    }
}