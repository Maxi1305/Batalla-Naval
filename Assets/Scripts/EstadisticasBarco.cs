using UnityEngine;

public class EstadisticasBarco : MonoBehaviour
{
    [Header("Configuración del Barco")]
    public string nombreBarco;
    public int vidaMaxima;
    public int vidaActual;
    public int danoAtaque;
    public int velocidadTurno; // Quién ataca primero (mayor velocidad = ataca antes)
    public bool esEnemigo;     // Para saber a qué bando pertenece

    void Start()
    {
        // Al iniciar, el barco empieza con toda su vida
        vidaActual = vidaMaxima;
    }

    public void RecibirDano(int cantidad)
    {
        vidaActual -= cantidad;
        Debug.Log(nombreBarco + " recibió " + cantidad + " de daño. Vida restante: " + vidaActual);

        if (vidaActual <= 0)
        {
            vidaActual = 0;
            DestruirBarco();
        }
    }

    void DestruirBarco()
    {
        Debug.Log(nombreBarco + " ha sido hundido.");
        // Por ahora solo lo desactivamos visualmente, luego procesamos la baja en el tablero
        gameObject.SetActive(false); 
    }
}