using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TileScript : MonoBehaviour
{
    private GameManager gameManager;
    private RaycastHit hit;

    // Estos índices ayudarán a cambiar los colores (Agua, Tocado, Hundido)
    public List<Color> hitColors = new List<Color>();
    private Material mat;

    void Start()
    {
        // Buscamos el GameManager en la escena para poder comunicarnos con él
        gameManager = FindObjectOfType<GameManager>();
        mat = GetComponent<Renderer>().material;
    }

    // Esta es la función que te faltaba
    private void OnMouseDown()
    {
        // Al hacer clic, le pasamos esta casilla al GameManager
        gameManager.TileClicked(gameObject);
    }

    // Función para cambiar el color de la casilla (usada por el GameManager)
    public void SetTileColor(int index, Color32 color)
    {
        if (index < hitColors.Count)
        {
            hitColors[index] = color;
        }
        else
        {
            hitColors.Add(color);
        }
    }

    public void SwitchColors(int colorIndex)
    {
        if (colorIndex < hitColors.Count)
        {
            mat.color = hitColors[colorIndex];
        }
    }
}