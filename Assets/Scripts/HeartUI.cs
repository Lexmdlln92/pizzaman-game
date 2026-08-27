using UnityEngine;
using UnityEngine.UI;

public class HeartUI : MonoBehaviour
{
    [SerializeField] private Image imagenCorazon; // Referencia al componente Image del corazón
    [SerializeField] private bool estaActivo;     // Estado actual del corazón (lleno/vacío)

    // Activa la imagen del corazón y marca su estado como activo
    public void ActivarCorazon()
    {
        if (imagenCorazon != null)
        {
            imagenCorazon.enabled = true;
        }
        estaActivo = true;
    }

    // Desactiva la imagen del corazón y marca su estado como inactivo
    public void DesactivarCorazon()
    {
        if (imagenCorazon != null)
        {
            imagenCorazon.enabled = false;
        }
        estaActivo = false;
    }

    public bool EstaActivo() => estaActivo;
}