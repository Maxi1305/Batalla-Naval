using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ShipScript : MonoBehaviour
{
    [Header("Configuración del Barco")]
    public int shipSize;
    public float xOffset = 0;
    public float zOffset = 0;
    
    [Header("Estadísticas para Combate Automático")]
    public string shipName = "Lancha";
    public int coste = 2;
    public int vida = 20;
    public int vidaMax = 20;
    public int daño = 15;
    public int velocidad = 4;
    public int rango = 3;
    public string ventajaContra = "Destructor";
    public bool puedeMoverse = true;
    public bool esAliado = true;
    
    private float nextZRotation = 90f;
    private GameObject clickedTile;
    private int hitCount = 0;

    private Material[] allMaterials;
    private List<Color> allColors = new List<Color>();
    
    public List<GameObject> touchTiles = new List<GameObject>();

    [HideInInspector] public bool esCopiaComprada = false;
    private bool seEstaArrastrandoAlInicio = false;
    private bool estaFijo = false;

    private void Start()
    {
        Renderer rend = GetComponent<Renderer>();
        if (rend != null)
        {
            allMaterials = rend.materials;
            for (int i = 0; i < allMaterials.Length; i++)
                allColors.Add(allMaterials[i].color);
        }

        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null) 
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        if (esCopiaComprada)
        {
            seEstaArrastrandoAlInicio = true;
        }
        
        vida = vidaMax;
    }

    private void Update()
    {
        if (seEstaArrastrandoAlInicio)
        {
            SeguirCursor();

            if (Input.GetMouseButtonUp(0))
            {
                seEstaArrastrandoAlInicio = false;
                FijarBarcoEnTablero();
            }
        }
    }

    // SOLO UN OnMouseDown - Este es el único
    private void OnMouseDown()
    {
        // Si ya está fijo y estamos en combate, seleccionar el barco
        if (estaFijo)
        {
            GameManager gm = FindObjectOfType<GameManager>();
            if (gm != null && gm.EstaEnCombate())
            {
                if (esAliado && vida > 0)
                {
                    gm.SeleccionarBarco(this);
                }
            }
        }
        // Si es copia comprada y no está fija, manejar compra
        else if (esCopiaComprada)
        {
            touchTiles.Clear();
        }
        // Si es barco del muelle (vitrina)
        else
        {
            GameManager gm = FindObjectOfType<GameManager>();
            if (gm != null)
            {
                gm.IntentarComprarBarcoDesdeVitrina(gameObject);
            }
        }
    }

    private void OnMouseDrag()
    {
        if (estaFijo) return;
        if (esCopiaComprada && !seEstaArrastrandoAlInicio)
        {
            SeguirCursor();
        }
    }

    private void OnMouseUp()
    {
        if (estaFijo) return;
        if (esCopiaComprada && !seEstaArrastrandoAlInicio)
        {
            FijarBarcoEnTablero();
        }
    }

    private void SeguirCursor()
    {
        Plane plane = new Plane(Vector3.up, new Vector3(0, 0, 0)); 
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        float distance;

        if (plane.Raycast(ray, out distance))
        {
            Vector3 worldPos = ray.GetPoint(distance);
            transform.position = new Vector3(worldPos.x, 2.0f, worldPos.z);
        }
    }

    private void FijarBarcoEnTablero()
    {
        if (estaFijo) return;
        
        if (touchTiles.Count == 0)
        {
            RaycastHit hit;
            if (Physics.Raycast(transform.position, Vector3.down, out hit, 10f))
            {
                if (hit.collider.gameObject.CompareTag("Tile"))
                {
                    touchTiles.Add(hit.collider.gameObject);
                }
            }
        }

        if (touchTiles.Count > 0) 
        {
            GameObject closestTile = touchTiles[0];
            float closestDistance = Vector3.Distance(transform.position, closestTile.transform.position);

            foreach (GameObject tile in touchTiles)
            {
                float dist = Vector3.Distance(transform.position, tile.transform.position);
                if (dist < closestDistance)
                {
                    closestDistance = dist;
                    closestTile = tile;
                }
            }

            SetPosition(closestTile.transform.position);
            clickedTile = closestTile;
            
            estaFijo = true;
            
            Collider col = GetComponent<Collider>();
            if (col != null) col.enabled = true;

            GameManager gm = FindObjectOfType<GameManager>();
            if (gm != null)
            {
                gm.ConfirmarColocacionExitosa(gameObject);
            }
        }
        else
        {
            GameManager gm = FindObjectOfType<GameManager>();
            if (gm != null) gm.CancelarPrecompra();
            Destroy(gameObject);
        }
    }

    private void OnTriggerStay(Collider other)
    {
        if (other.gameObject.CompareTag("Tile") && !touchTiles.Contains(other.gameObject))
        {
            touchTiles.Add(other.gameObject);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.gameObject.CompareTag("Tile"))
        {
            touchTiles.Remove(other.gameObject);
        }
    }

    public void SetPosition(Vector3 newVec)
    {
        transform.position = new Vector3(newVec.x + xOffset, 0.5f, newVec.z + zOffset);
    }

    public void RotateShip()
    {
        if (estaFijo) return;
        
        touchTiles.Clear();
        transform.localEulerAngles += new Vector3(0, 0, nextZRotation);
        nextZRotation *= -1;
        
        float temp = xOffset;
        xOffset = zOffset;
        zOffset = temp;

        if (clickedTile != null) SetPosition(clickedTile.transform.position);
    }

    public bool OnGameBoard() => touchTiles.Count > 0;
    public bool HitCheckSank() => ++hitCount >= shipSize;

    public void FlashColor(Color tempColor)
    {
        if (allMaterials != null)
        {
            foreach(Material mat in allMaterials) mat.color = tempColor;
            Invoke("ResetColor", 0.5f);
        }
    }

    private void ResetColor()
    {
        if (allMaterials != null)
        {
            for (int i = 0; i < allMaterials.Length && i < allColors.Count; i++) 
                allMaterials[i].color = allColors[i];
        }
    }
    
    // Métodos para combate
    public void RecibirDaño(int cantidad)
    {
        vida -= cantidad;
        Debug.Log($"{shipName} recibe {cantidad} daño. Vida: {vida}/{vidaMax}");
        
        if (vida <= 0)
        {
            Destruir();
        }
    }
    
    private void Destruir()
    {
        Debug.Log($"{shipName} ha sido destruido!");
        GameManager gm = FindObjectOfType<GameManager>();
        if (gm != null && gm.firePrefab != null)
        {
            Instantiate(gm.firePrefab, transform.position, Quaternion.identity);
        }
        Destroy(gameObject);
    }
    
    public float CalcularDaño(ShipScript objetivo)
    {
        float multiplicador = 1f;
        if (ventajaContra == objetivo.shipName)
        {
            multiplicador = 1.5f;
        }
        return daño * multiplicador;
    }
    
    public void ConfigurarSegunTipo(int tipoIndex)
    {
        switch(tipoIndex)
        {
            case 0:
                shipName = "Lancha"; coste = 2; vidaMax = 20; daño = 15; 
                velocidad = 4; rango = 3; ventajaContra = "Destructor"; shipSize = 1;
                break;
            case 1:
                shipName = "Destructor"; coste = 4; vidaMax = 40; daño = 12; 
                velocidad = 3; rango = 3; ventajaContra = "Submarino"; shipSize = 2;
                break;
            case 2:
                shipName = "Submarino"; coste = 3; vidaMax = 15; daño = 25; 
                velocidad = 3; rango = 3; ventajaContra = "Acorazado"; shipSize = 1;
                break;
            case 3:
                shipName = "Crucero"; coste = 5; vidaMax = 60; daño = 20; 
                velocidad = 2; rango = 3; ventajaContra = "Destructor"; shipSize = 4;
                break;
            case 4:
                shipName = "Acorazado"; coste = 6; vidaMax = 100; daño = 30; 
                velocidad = 1; rango = 3; ventajaContra = "Crucero"; shipSize = 3;
                break;
        }
        vida = vidaMax;
    }
}