using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TileScript : MonoBehaviour
{
    private Material mat;
    public List<Color> hitColors = new List<Color>();

    void Start()
    {
        mat = GetComponent<Renderer>().material;
    }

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