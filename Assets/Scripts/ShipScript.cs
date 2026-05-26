using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ShipScript : MonoBehaviour
{
    [Header("Configuración del Barco")]
    public int shipSize;
    public float xOffset = 0;
    public float zOffset = 0;
    
    private float nextZRotation = 90f;
    private GameObject clickedTile;
    private int hitCount = 0;

    private Material[] allMaterials;
    private List<Color> allColors = new List<Color>();
    
    public List<GameObject> touchTiles = new List<GameObject>();

    // CORREGIDO: Palabra junta sin espacios intermedios
    [HideInInspector] public bool esCopiaComprada = false;
    private bool seEstaArrastrandoAlInicio = false;

    private void Start()
    {
        allMaterials = GetComponent<Renderer>().materials;
        for (int i = 0; i < allMaterials.Length; i++)
            allColors.Add(allMaterials[i].color);

        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null) {
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        if (esCopiaComprada)
        {
            seEstaArrastrandoAlInicio = true;
        }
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

    private void OnMouseDown()
    {
        if (esCopiaComprada)
        {
            touchTiles.Clear();
        }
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
        if (esCopiaComprada && !seEstaArrastrandoAlInicio)
        {
            SeguirCursor();
        }
    }

    private void OnMouseUp()
    {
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
        foreach(Material mat in allMaterials) mat.color = tempColor;
        Invoke("ResetColor", 0.5f);
    }

    private void ResetColor()
    {
        for (int i = 0; i < allMaterials.Length; i++) 
            allMaterials[i].color = allColors[i];
    }
}