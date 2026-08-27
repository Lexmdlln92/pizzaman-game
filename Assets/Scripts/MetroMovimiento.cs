using UnityEngine;

public class MetroMovimiento : MonoBehaviour
{
    public Transform puntoIzquierdo;
    public Transform puntoDerecho;
    public float velocidad = 2f;

    private bool moviendoADerecha = true;
    private SpriteRenderer sr;
    private float yFija;

    void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        yFija = transform.position.y; // guarda la altura del riel una sola vez
    }

    void Update()
    {
        float destinoX = moviendoADerecha ? puntoDerecho.position.x : puntoIzquierdo.position.x;

        float nuevaX = Mathf.MoveTowards(transform.position.x, destinoX, velocidad * Time.deltaTime);

        transform.position = new Vector3(nuevaX, yFija, transform.position.z);

        sr.flipX = !moviendoADerecha;

        if (Mathf.Abs(transform.position.x - destinoX) < 0.05f)
        {
            moviendoADerecha = !moviendoADerecha;
        }
    }
}