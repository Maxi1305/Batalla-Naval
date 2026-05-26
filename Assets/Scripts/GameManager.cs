using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class GameManager : MonoBehaviour
{
    [Header("Configuración de Presupuesto")]
    private int puntosDeCompra = 10; 
    public TextMeshProUGUI pcTexto; 

    [Header("Moldes de Barcos en el Muelle")]
    // Elemento 0 = Lancha Torpedera (2 PC)
    // Elemento 1 = Destructor (4 PC)
    // Elemento 2 = Submarino (3 PC)
    // Elemento 3 = Crucero (5 PC)
    // Elemento 4 = Acorazado (6 PC)
    public GameObject[] ships;
    
    private List<GameObject> barcosCompradosEnTablero = new List<GameObject>();
    private int maxTiposPermitidos = 2; 
    private int maxBarcosTotales = 3; 

    [Header("Componentes y Scripts")]
    public EnemyScript enemyScript;
    private List<int[]> enemyShips;
    public List<TileScript> allTileScripts;    

    [Header("HUD y UI")]
    public Button rotateBtn;
    public Button replayBtn;
    public Button comenzarBatallaBtn; 
    public Text topText;
    public Text playerShipText;
    public Text enemyShipText;

    [Header("Prefabs y Objetos")]
    public GameObject missilePrefab;
    public GameObject firePrefab;
    public GameObject woodDock;

    [Header("Control de Cámara")]
    public Vector3 attackViewPos = new Vector3(0, 10, -10); 
    public Vector3 defenseViewPos = new Vector3(30, 10, -10); 
    public float cameraSpeed = 5f;
    private Vector3 targetCameraPos;

    private bool setupComplete = false;
    private bool playerTurn = true;
    private List<GameObject> playerFires = new List<GameObject>();
    private List<GameObject> enemyFires = new List<GameObject>();
    private int enemyShipCount = 5;
    private int playerShipCount = 0; 

    private int costePrecompraTemp = 0;
    private GameObject clonActual = null;

    void Start()
    {
        string nombreEscena = SceneManager.GetActiveScene().name;

        if (nombreEscena == "Level2")
        {
            puntosDeCompra = 14; maxTiposPermitidos = 3; maxBarcosTotales = 4;
            topText.text = "Nivel 2: Haz clic en los barcos del muelle para comprarlos (Máx 4)";
        }
        else if (nombreEscena == "Level3")
        {
            puntosDeCompra = 18; maxTiposPermitidos = 4; maxBarcosTotales = 4;
            topText.text = "Nivel 3: Haz clic en los barcos del muelle para comprarlos (Máx 4)";
        }
        else if (nombreEscena == "Level4")
        {
            puntosDeCompra = 20; maxTiposPermitidos = 4; maxBarcosTotales = 5;
            topText.text = "Nivel 4: Haz clic en los barcos del muelle para comprarlos (Máx 5)";
        }
        else if (nombreEscena == "Level5")
        {
            puntosDeCompra = 26; maxTiposPermitidos = 5; maxBarcosTotales = 5;
            topText.text = "Nivel 5: ¡Flota Completa! Compra libremente (Máx 5)";
        }
        else 
        {
            puntosDeCompra = 10; maxTiposPermitidos = 2; maxBarcosTotales = 3;
            topText.text = "Nivel 1: Haz clic en un barco del muelle para clonarlo";
        }

        ActualizarInterfazPC();

        // Mostrar solo los barcos permitidos en el muelle
        for (int i = 0; i < ships.Length; i++)
        {
            if (ships[i] != null) ships[i].SetActive(i < maxTiposPermitidos);
        }

        rotateBtn.onClick.AddListener(() => RotateClicked());
        replayBtn.onClick.AddListener(() => ReplayClicked());
        
        if(comenzarBatallaBtn != null)
        {
            comenzarBatallaBtn.onClick.AddListener(() => IniciarBatalla());
            comenzarBatallaBtn.gameObject.SetActive(true); 
        }

        enemyShips = enemyScript.PlaceEnemyShips();
        targetCameraPos = Camera.main.transform.position; 
    }

    void Update()
    {
        Camera.main.transform.position = Vector3.Lerp(Camera.main.transform.position, targetCameraPos, Time.deltaTime * cameraSpeed);
    }

    public void IntentarComprarBarcoDesdeVitrina(GameObject barcoVitrina)
    {
        if (setupComplete || clonActual != null) return;

        if (barcosCompradosEnTablero.Count >= maxBarcosTotales)
        {
            topText.text = "¡Límite de barcos en tablero alcanzado!";
            return;
        }

        // Buscar el índice del molde original
        int indice = Array.IndexOf(ships, barcoVitrina);
        int coste = 2;
        switch(indice)
        {
            case 1: coste = 4; break; // Destructor
            case 2: coste = 3; break; // Submarino
            case 3: coste = 5; break; // Crucero
            case 4: coste = 6; break; // Acorazado
        }

        if (puntosDeCompra < coste)
        {
            topText.text = "¡PC Insuficientes!";
            return;
        }

        // Restamos temporalmente los puntos para reservar la compra
        puntosDeCompra -= coste;
        costePrecompraTemp = coste;
        ActualizarInterfazPC();

        // Generar el clon en el tablero
        clonActual = Instantiate(barcoVitrina, new Vector3(15, 2, -5), barcoVitrina.transform.rotation);
        clonActual.name = barcoVitrina.name + "_Copia";
        
        ShipScript scriptClon = clonActual.GetComponent<ShipScript>();
        scriptClon.esCopiaComprada = true; // Declaramos que es un clon legítimo
        clonActual.SetActive(true);

        topText.text = "Arrastra y suelta para ubicar tu barco.";
    }

    public void ConfirmarColocacionExitosa(GameObject clonColocado)
    {
        if (clonActual == clonColocado)
        {
            if (!barcosCompradosEnTablero.Contains(clonColocado))
            {
                barcosCompradosEnTablero.Add(clonColocado);
                playerShipCount++;
            }
            clonActual = null;
            costePrecompraTemp = 0;
            topText.text = "¡Barco comprado! Elige otro o inicia la batalla.";
        }
    }

    public void CancelarPrecompra()
    {
        // Si el jugador tiró el barco al vacío, le regresamos sus puntos
        puntosDeCompra += costePrecompraTemp;
        costePrecompraTemp = 0;
        clonActual = null;
        ActualizarInterfazPC();
        topText.text = "Colocación cancelada. Puntos devueltos.";
    }

    void ActualizarInterfazPC()
    {
        if(pcTexto != null) pcTexto.text = "PC: " + puntosDeCompra;
    }

    public void IniciarBatalla()
    {
        if (playerShipCount == 0)
        {
            topText.text = "¡Debes comprar y colocar al menos 1 barco antes de pelear!";
            return;
        }

        rotateBtn.gameObject.SetActive(false);
        if(comenzarBatallaBtn != null) comenzarBatallaBtn.gameObject.SetActive(false);
        if(woodDock != null) woodDock.SetActive(false);
        
        topText.text = "¡FUEGO!";
        playerShipText.text = playerShipCount.ToString();
        setupComplete = true;
        targetCameraPos = attackViewPos; 

        for (int i = 0; i < ships.Length; i++) if (ships[i] != null) ships[i].SetActive(false);
        foreach (GameObject b in barcosCompradosEnTablero) if (b != null) b.SetActive(false);
    }

    public void TileClicked(GameObject tile)
    {
        if(setupComplete && playerTurn)
        {
            Vector3 tilePos = tile.transform.position;
            tilePos.y += 15;
            playerTurn = false;
            Instantiate(missilePrefab, tilePos, missilePrefab.transform.rotation);
        }
    }

    public void CheckHit(GameObject tile)
    {
        Match match = Regex.Match(tile.name, @"\d+");
        if (!match.Success) return;

        int tileNum = Int32.Parse(match.Value);
        int hitCount = 0;
        bool isHit = false;

        foreach(int[] tileNumArray in enemyShips)
        {
            if (tileNumArray.Contains(tileNum))
            {
                isHit = true;
                for (int i = 0; i < tileNumArray.Length; i++)
                {
                    if (tileNumArray[i] == tileNum) { tileNumArray[i] = -5; hitCount++; }
                    else if (tileNumArray[i] == -5) hitCount++;
                }
                
                if (hitCount == tileNumArray.Length)
                {
                    enemyShipCount--;
                    topText.text = "¡BARCO HUNDIDO!";
                    enemyFires.Add(Instantiate(firePrefab, tile.transform.position, Quaternion.identity));
                }
                else
                {
                    topText.text = "¡Tocado!";
                }

                tile.GetComponent<TileScript>().SetTileColor(1, new Color32(255, 0, 0, 255));
                tile.GetComponent<TileScript>().SwitchColors(1);
                break;
            }
        }

        if(!isHit)
        {
            tile.GetComponent<TileScript>().SetTileColor(1, new Color32(38, 57, 76, 255));
            tile.GetComponent<TileScript>().SwitchColors(1);
            topText.text = "¡Agua!";
        }
        Invoke("EndPlayerTurn", 2.0f);
    }

    public void EnemyHitPlayer(Vector3 tile, int tileNum, GameObject hitObj)
    {
        enemyScript.MissileHit(tileNum);
        tile.y += 0.2f;
        playerFires.Add(Instantiate(firePrefab, tile, Quaternion.identity));
        if (hitObj.GetComponent<ShipScript>().HitCheckSank())
        {
            playerShipCount--;
            playerShipText.text = playerShipCount.ToString();
            enemyScript.SunkPlayer();
        }
       Invoke("EndEnemyTurn", 2.0f);
    }

    private void EndPlayerTurn()
    {
        foreach (GameObject b in barcosCompradosEnTablero) if (b != null) b.SetActive(true);
        foreach (GameObject fire in playerFires) fire.SetActive(true);
        foreach (GameObject fire in enemyFires) fire.SetActive(false);
        enemyShipText.text = enemyShipCount.ToString();
        topText.text = "Turno enemigo...";
        targetCameraPos = defenseViewPos; 
        Invoke("StartEnemyAttack", 1.5f);
    }

    private void StartEnemyAttack()
    {
        enemyScript.NPCTurn();
        ColorAllTiles(0); 
        if (playerShipCount < 1) GameOver("¡DERROTA!");
    }

    public void EndEnemyTurn()
    {
        foreach (GameObject b in barcosCompradosEnTablero) if (b != null) b.SetActive(false);
        foreach (GameObject fire in playerFires) fire.SetActive(false);
        foreach (GameObject fire in enemyFires) fire.SetActive(true);
        playerShipText.text = playerShipCount.ToString();
        topText.text = "Tu turno";
        playerTurn = true;
        targetCameraPos = attackViewPos; 
        ColorAllTiles(1); 
        if (enemyShipCount < 1) GameOver("¡VICTORIA!");
    }

    private void ColorAllTiles(int colorIndex)
    {
        if (allTileScripts.Count > 0)
        {
            foreach (TileScript tileScript in allTileScripts) 
            {
                if (tileScript != null) tileScript.SwitchColors(colorIndex);
            }
        }
    }

    void RotateClicked()
    {
        if (clonActual != null)
        {
            clonActual.GetComponent<ShipScript>().RotateShip();
        }
    }
    
    void ReplayClicked() => SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    
    void GameOver(string winner)
    {
        topText.text = winner;
        replayBtn.gameObject.SetActive(true);
        playerTurn = false;
    }
}