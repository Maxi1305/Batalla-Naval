using UnityEngine;
using UnityEngine.SceneManagement;

public class MenuPausa : MonoBehaviour
{
    public GameObject objetoMenuPausa; // Aquí arrastraremos el Panel del menú
    private bool juegoPausado = false;

    void Update()
    {
        // Detecta si presionas la tecla Escape (ESC) o la P
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
        {
            if (juegoPausado)
            {
                Reanudar();
            }
            else
            {
                Pausar();
            }
        }
    }

    public void Reanudar()
    {
        objetoMenuPausa.SetActive(false); // Esconde el menú
        Time.timeScale = 1f;              // Reanuda el tiempo del juego
        juegoPausado = false;
    }

    void Pausar()
    {
        objetoMenuPausa.SetActive(true);  // Muestra el menú
        Time.timeScale = 0f;              // Congela el juego por completo
        juegoPausado = true;
    }

    public void SalirAlMenu()
    {
        Time.timeScale = 1f;             
        SceneManager.LoadScene("MenuPrincipal"); 
    }
}