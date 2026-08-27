using System;
using UnityEngine;

public class LivePlayer : MonoBehaviour
{
    // Eventos que notifican a otros componentes cuando el jugador toma daño o se cura
    public Action<int> JugadorTomoDaño;
    public Action<int> JugadorSeCuro;

    [SerializeField] private int vidaMaxima = 3; // Vida máxima del jugador (3 corazones)
    [SerializeField] private int vidaActual;

    private void Awake()
    {
        // Al iniciar la escena, la vida actual se establece al máximo
        vidaActual = vidaMaxima;
    }

    // Método para reducir la vida del jugador
    public void TomarDaño(int daño)
    {
        int vidaTemporal = vidaActual - daño;

        // Limita la vida entre 0 y la vida máxima configurada
        vidaTemporal = Mathf.Clamp(vidaTemporal, 0, vidaMaxima);

        vidaActual = vidaTemporal;

        // Notifica a los suscriptores (como ContainerHearts) que el jugador tomó daño
        JugadorTomoDaño?.Invoke(vidaActual);
    }

    // Método para curar al jugador
    public void CurarVida(int curacion)
    {
        int vidaTemporal = vidaActual + curacion;

        vidaTemporal = Mathf.Clamp(vidaTemporal, 0, vidaMaxima);

        vidaActual = vidaTemporal;

        // Notifica que el jugador se curó
        JugadorSeCuro?.Invoke(vidaActual);
    }

    public int GetVidaMaxima() => vidaMaxima;
    public int GetVidaActual() => vidaActual;
}