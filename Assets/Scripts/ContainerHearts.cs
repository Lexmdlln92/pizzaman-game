using System;
using UnityEngine;

public class ContainerHearts : MonoBehaviour
{
    [SerializeField] private HeartUI[] corazones; // Arreglo con las referencias a los scripts HeartUI de cada corazón
    private LivePlayer vidaJugador;

    private void Start()
    {
        // Busca el componente LivePlayer en la escena (asociado al jugador)
        vidaJugador = FindFirstObjectByType<LivePlayer>();

        if (vidaJugador != null)
        {
            // Se suscribe a los eventos de daño y curación del jugador
            vidaJugador.JugadorTomoDaño += ActivarCorazones;
            vidaJugador.JugadorSeCuro += ActivarCorazones;

            // Inicializa el estado visual de los corazones según la vida actual al arrancar
            ActivarCorazones(vidaJugador.GetVidaActual());
        }
        else
        {
            Debug.LogWarning($"[{nameof(ContainerHearts)}] No se encontró LivePlayer en la escena.", this);
        }
    }

    void OnDisable()
    {
        if (vidaJugador != null)
        {
            // Desuscribe los eventos al desactivar el objeto para evitar fugas de memoria
            vidaJugador.JugadorTomoDaño -= ActivarCorazones;
            vidaJugador.JugadorSeCuro -= ActivarCorazones;
        }
    }

    // Método que activa o desactiva visualmente cada corazón según la vida actual
    private void ActivarCorazones(int vidaActual)
    {
        for (int i = 0; i < corazones.Length; i++)
        {
            if (i < vidaActual)
            {
                if (corazones[i].EstaActivo()) { continue; }

                corazones[i].ActivarCorazon();
            }
            else
            {
                if (!corazones[i].EstaActivo()) { continue; }

                corazones[i].DesactivarCorazon();
            }
        }
    }
}