using UnityEngine;
using UnityEngine.SceneManagement; // oaqueteria necesario para cambiar de pantallas

public class MenuPrincipal : MonoBehaviour
{
    // Función para iniciar el juego
    public void Jugar()
    {
        // Carga la siguiente escena en la lista (la pantalla de despliegue)
        SceneManager.LoadScene("LevelSelection");
    }

    // Función para cerrar la aplicación
    public void Salir()
    {
        Debug.Log("Saliendo del juego..."); // Mensaje para confirmar en el editor
        Application.Quit(); // Cierra el ejecutable (.exe)
    }
}