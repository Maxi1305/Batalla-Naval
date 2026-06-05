using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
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
    public GameObject[] ships;
    
    private List<GameObject> barcosCompradosEnTablero = new List<GameObject>();
    private int maxTiposPermitidos = 2; 
    private int maxBarcosTotales = 3; 

    [Header("HUD y UI")]
    public Button rotateBtn;
    public Button replayBtn;
    public Button comenzarBatallaBtn; 
    public Text topText;
    public Text playerShipText;
    public Text enemyShipText;
    public GameObject panelAcciones;
    public Button btnMover;
    public Button btnAtacar;
    public Text textoBarcoSeleccionado;

    [Header("Prefabs y Objetos")]
    public GameObject firePrefab;
    public GameObject woodDock;
    public GameObject tileHighlightPrefab;  // Prefab para resaltar casillas (un cuadro verde)

    [Header("Control de Cámara")]
    public Vector3 attackViewPos = new Vector3(5, 15, -5);
    public Vector3 defenseViewPos = new Vector3(30, 10, -10); 
    public float cameraSpeed = 5f;
    private Vector3 targetCameraPos;

    private bool setupComplete = false;
    private int enemyShipCount = 5;
    private int playerShipCount = 0; 

    private int costePrecompraTemp = 0;
    private GameObject clonActual = null;
    
    private List<ShipScript> barcosAliados = new List<ShipScript>();
    private List<ShipScript> barcosEnemigos = new List<ShipScript>();
    private List<ShipScript> barcosAliadosPorTurno = new List<ShipScript>();
    private int indiceBarcoActual = 0;
    private ShipScript barcoSeleccionado = null;
    private bool esperandoAccion = false;
    private bool esperandoMovimiento = false;
    private bool esperandoAtaque = false;
    private bool turnoJugador = true;

    // Variables para movimiento con rango
    private int rangoMovimiento = 3;  // Distancia máxima que puede moverse por turno
    private List<Vector2Int> casillasAlcanzables = new List<Vector2Int>();
    private List<GameObject> highlights = new List<GameObject>();

    private Color colorIluminado = new Color(0.2f, 0.9f, 0.2f, 1f);
    private Dictionary<ShipScript, Color> coloresOriginales = new Dictionary<ShipScript, Color>();

    void Start()
    {
        string nombreEscena = SceneManager.GetActiveScene().name;
        ConfigurarNivel(nombreEscena);

        ActualizarInterfazPC();

        for (int i = 0; i < ships.Length; i++)
        {
            if (ships[i] != null) ships[i].SetActive(i < maxTiposPermitidos);
        }

        rotateBtn.onClick.AddListener(() => RotateClicked());
        replayBtn.onClick.AddListener(() => ReplayClicked());
        
        if(comenzarBatallaBtn != null)
        {
            comenzarBatallaBtn.onClick.AddListener(() => IniciarBatalla());
        }
        
        if(panelAcciones != null) panelAcciones.SetActive(false);
        if(btnMover != null) btnMover.onClick.AddListener(() => AccionMover());
        if(btnAtacar != null) btnAtacar.onClick.AddListener(() => AccionAtacar());

        targetCameraPos = Camera.main.transform.position;
        
        CrearEnemigosVisibles();
    }
    
    void ConfigurarNivel(string nombreEscena)
    {
        if (nombreEscena == "Level2")
        {
            puntosDeCompra = 14; maxTiposPermitidos = 3; maxBarcosTotales = 4;
            rangoMovimiento = 3;
        }
        else if (nombreEscena == "Level3")
        {
            puntosDeCompra = 18; maxTiposPermitidos = 4; maxBarcosTotales = 4;
            rangoMovimiento = 4;
        }
        else if (nombreEscena == "Level4")
        {
            puntosDeCompra = 20; maxTiposPermitidos = 4; maxBarcosTotales = 5;
            rangoMovimiento = 4;
        }
        else if (nombreEscena == "Level5")
        {
            puntosDeCompra = 26; maxTiposPermitidos = 5; maxBarcosTotales = 5;
            rangoMovimiento = 5;
        }
        else 
        {
            puntosDeCompra = 10; maxTiposPermitidos = 2; maxBarcosTotales = 3;
            rangoMovimiento = 3;
        }
        topText.text = $"Nivel {nombreEscena.Replace("Level", "")} - Compra tus barcos";
    }

    void CrearEnemigosVisibles()
    {
        GameObject enemyContainer = GameObject.Find("Enemy");
        if (enemyContainer != null)
        {
            Destroy(enemyContainer);
        }
        
        enemyContainer = new GameObject("Enemy");
        barcosEnemigos.Clear();
        
        Vector3[] posiciones = { 
            new Vector3(1, 0.5f, 12), new Vector3(3, 0.5f, 12), 
            new Vector3(5, 0.5f, 12), new Vector3(7, 0.5f, 12), 
            new Vector3(9, 0.5f, 12)
        };
        
        string[] nombres = { "Destructor", "Submarino", "Crucero", "Lancha", "Acorazado" };
        int[] vidas = { 40, 15, 60, 20, 100 };
        int[] daños = { 12, 25, 20, 15, 30 };
        
        for (int i = 0; i < 5; i++)
        {
            GameObject enemyShipGO = new GameObject($"Enemy_{nombres[i]}");
            enemyShipGO.transform.parent = enemyContainer.transform;
            enemyShipGO.transform.position = posiciones[i];
            
            ShipScript s = enemyShipGO.AddComponent<ShipScript>();
            s.esAliado = false;
            s.shipName = nombres[i];
            s.vidaMax = vidas[i];
            s.vida = s.vidaMax;
            s.daño = daños[i];
            s.rango = 5;
            
            BoxCollider col = enemyShipGO.AddComponent<BoxCollider>();
            col.size = new Vector3(1, 0.5f, 1);
            
            MeshRenderer renderer = enemyShipGO.AddComponent<MeshRenderer>();
            MeshFilter filter = enemyShipGO.AddComponent<MeshFilter>();
            filter.mesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            renderer.material.color = new Color(0.8f, 0.2f, 0.2f, 1f);
            
            barcosEnemigos.Add(s);
        }
        
        enemyShipCount = barcosEnemigos.Count;
        if(enemyShipText != null) enemyShipText.text = enemyShipCount.ToString();
    }

    void Update()
    {
        Camera.main.transform.position = Vector3.Lerp(Camera.main.transform.position, targetCameraPos, Time.deltaTime * cameraSpeed);
        
        if (!Input.GetMouseButtonUp(0)) return;
        
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        
        // MOVIMIENTO
        if (esperandoMovimiento)
        {
            Plane suelo = new Plane(Vector3.up, Vector3.zero);
            float distancia;
            if (suelo.Raycast(ray, out distancia))
            {
                Vector3 punto = ray.GetPoint(distancia);
                int destinoX = Mathf.RoundToInt(punto.x);
                int destinoZ = Mathf.RoundToInt(punto.z);
                
                // Verificar si la casilla está en las alcanzables
                bool esAlcanzable = casillasAlcanzables.Any(c => c.x == destinoX && c.y == destinoZ);
                
                if (esAlcanzable)
                {
                    MoverBarco(new Vector3(destinoX, 0.5f, destinoZ));
                }
                else
                {
                    topText.text = "Solo puedes moverte a casillas dentro del rango (verde)";
                }
            }
            return;
        }
        
        // ATAQUE
        if (esperandoAtaque)
        {
            RaycastHit hit;
            if (Physics.Raycast(ray, out hit))
            {
                ShipScript enemigo = hit.collider.GetComponent<ShipScript>();
                if (enemigo != null && !enemigo.esAliado && enemigo.vida > 0)
                {
                    // Verificar distancia de ataque
                    float distancia = Vector3.Distance(barcoSeleccionado.transform.position, enemigo.transform.position);
                    if (distancia <= barcoSeleccionado.rango)
                    {
                        AtacarEnemigo(enemigo);
                    }
                    else
                    {
                        topText.text = $"Enemigo fuera de rango! (Distancia: {distancia:F1}, Rango: {barcoSeleccionado.rango})";
                    }
                }
                else
                {
                    topText.text = "¡Haz clic en un barco ENEMIGO (rojo)!";
                }
            }
        }
    }

    public void IntentarComprarBarcoDesdeVitrina(GameObject barcoVitrina)
    {
        if (setupComplete || clonActual != null) return;

        if (barcosCompradosEnTablero.Count >= maxBarcosTotales)
        {
            topText.text = "¡Límite de barcos alcanzado!";
            return;
        }

        int indice = Array.IndexOf(ships, barcoVitrina);
        int coste = 2;
        switch(indice)
        {
            case 1: coste = 4; break;
            case 2: coste = 3; break;
            case 3: coste = 5; break;
            case 4: coste = 6; break;
        }

        if (puntosDeCompra < coste)
        {
            topText.text = "¡PC Insuficientes!";
            return;
        }

        puntosDeCompra -= coste;
        costePrecompraTemp = coste;
        ActualizarInterfazPC();

        clonActual = Instantiate(barcoVitrina, new Vector3(15, 2, -5), barcoVitrina.transform.rotation);
        clonActual.name = barcoVitrina.name + "_Copia";
        
        ShipScript scriptClon = clonActual.GetComponent<ShipScript>();
        scriptClon.esCopiaComprada = true;
        scriptClon.ConfigurarSegunTipo(indice);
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
            topText.text = "¡Barco colocado! Compra más o inicia batalla.";
        }
    }

    public void CancelarPrecompra()
    {
        puntosDeCompra += costePrecompraTemp;
        costePrecompraTemp = 0;
        clonActual = null;
        ActualizarInterfazPC();
        topText.text = "Colocación cancelada.";
    }

    void ActualizarInterfazPC()
    {
        if(pcTexto != null) pcTexto.text = "PC: " + puntosDeCompra;
    }

    public void IniciarBatalla()
    {
        if (playerShipCount == 0)
        {
            topText.text = "¡Debes comprar al menos 1 barco!";
            return;
        }

        rotateBtn.gameObject.SetActive(false);
        comenzarBatallaBtn.gameObject.SetActive(false);
        if(woodDock != null) woodDock.SetActive(false);
        for (int i = 0; i < ships.Length; i++) 
        {
            if (ships[i] != null) ships[i].SetActive(false);
        }
        
        barcosAliados.Clear();
        coloresOriginales.Clear();
        
        int posX = 1;
        foreach (GameObject barco in barcosCompradosEnTablero)
        {
            if (barco != null)
            {
                ShipScript s = barco.GetComponent<ShipScript>();
                if (s != null)
                {
                    s.esAliado = true;
                    s.vida = s.vidaMax;
                    s.rango = 5;
                    
                    Vector3 nuevaPos = new Vector3(posX, 0.5f, 2);
                    s.transform.position = nuevaPos;
                    posX += 2;
                    if (posX > 9) posX = 1;
                    
                    Renderer rend = s.GetComponent<Renderer>();
                    if (rend != null)
                    {
                        coloresOriginales[s] = rend.material.color;
                        rend.material.color = new Color(0.3f, 0.6f, 0.3f, 1f);
                    }
                    
                    barcosAliados.Add(s);
                }
            }
        }
        
        playerShipCount = barcosAliados.Count;
        if(playerShipText != null) playerShipText.text = playerShipCount.ToString();
        
        setupComplete = true;
        turnoJugador = true;
        targetCameraPos = attackViewPos;
        
        barcosAliadosPorTurno = new List<ShipScript>(barcosAliados);
        indiceBarcoActual = 0;
        EmpezarTurnoJugador();
    }
    
    void IluminarBarcoActual()
    {
        foreach (var barco in barcosAliados)
        {
            if (barco != null && coloresOriginales.ContainsKey(barco))
            {
                Renderer rend = barco.GetComponent<Renderer>();
                if (rend != null)
                {
                    rend.material.color = new Color(0.3f, 0.6f, 0.3f, 1f);
                }
            }
        }
        
        if (barcoSeleccionado != null && barcoSeleccionado.vida > 0)
        {
            Renderer rend = barcoSeleccionado.GetComponent<Renderer>();
            if (rend != null)
            {
                rend.material.color = colorIluminado;
            }
        }
    }
    
    void EmpezarTurnoJugador()
    {
        if (!setupComplete) return;
        
        barcosAliadosPorTurno = barcosAliadosPorTurno.Where(b => b != null && b.vida > 0).ToList();
        
        if (indiceBarcoActual >= barcosAliadosPorTurno.Count)
        {
            turnoJugador = false;
            StartCoroutine(TurnoEnemigo());
            return;
        }
        
        barcoSeleccionado = barcosAliadosPorTurno[indiceBarcoActual];
        if (barcoSeleccionado == null || barcoSeleccionado.vida <= 0)
        {
            indiceBarcoActual++;
            EmpezarTurnoJugador();
            return;
        }
        
        esperandoAccion = true;
        IluminarBarcoActual();
        
        if(panelAcciones != null) panelAcciones.SetActive(true);
        if(textoBarcoSeleccionado != null) 
            textoBarcoSeleccionado.text = $"Turno: {barcoSeleccionado.shipName} (Mov:{rangoMovimiento} casillas, Ataque:{barcoSeleccionado.rango})";
        topText.text = $"{barcoSeleccionado.shipName} - ¿Qué haces? ({indiceBarcoActual + 1}/{barcosAliadosPorTurno.Count})";
    }
    
    public void SeleccionarBarco(ShipScript barco)
    {
        if (barco != barcoSeleccionado) return;
        
        if (!esperandoAccion)
        {
            esperandoAccion = true;
            if(panelAcciones != null) panelAcciones.SetActive(true);
            topText.text = $"{barcoSeleccionado.shipName} - ¿Qué haces?";
        }
    }
    
    void AccionMover()
    {
        if (!esperandoAccion || barcoSeleccionado == null) return;
        
        // Calcular casillas alcanzables
        CalcularCasillasAlcanzables();
        MostrarHighlights();
        
        if(panelAcciones != null) panelAcciones.SetActive(false);
        topText.text = $"Moviendo {barcoSeleccionado.shipName}... Casillas VERDES son a las que puedes moverte (máx {rangoMovimiento} casillas)";
        esperandoAccion = false;
        esperandoMovimiento = true;
    }
    
    void CalcularCasillasAlcanzables()
    {
        casillasAlcanzables.Clear();
        
        int startX = Mathf.RoundToInt(barcoSeleccionado.transform.position.x);
        int startZ = Mathf.RoundToInt(barcoSeleccionado.transform.position.z);
        
        // BFS para encontrar todas las casillas a distancia <= rangoMovimiento
        Queue<Vector2Int> cola = new Queue<Vector2Int>();
        Dictionary<Vector2Int, int> distancias = new Dictionary<Vector2Int, int>();
        
        Vector2Int inicio = new Vector2Int(startX, startZ);
        cola.Enqueue(inicio);
        distancias[inicio] = 0;
        
        int[] dx = { 0, 0, 1, -1 };
        int[] dz = { 1, -1, 0, 0 };
        
        while (cola.Count > 0)
        {
            Vector2Int actual = cola.Dequeue();
            int distActual = distancias[actual];
            
            if (distActual < rangoMovimiento)
            {
                for (int i = 0; i < 4; i++)
                {
                    Vector2Int vecino = new Vector2Int(actual.x + dx[i], actual.y + dz[i]);
                    
                    // Verificar límites
                    if (vecino.x < 0 || vecino.x > 9 || vecino.y < 0 || vecino.y > 12) continue;
                    
                    // Verificar si está ocupado por otro barco aliado
                    bool ocupado = false;
                    foreach (ShipScript barco in barcosAliados)
                    {
                        if (barco != barcoSeleccionado && barco.vida > 0)
                        {
                            if (Mathf.RoundToInt(barco.transform.position.x) == vecino.x &&
                                Mathf.RoundToInt(barco.transform.position.z) == vecino.y)
                            {
                                ocupado = true;
                                break;
                            }
                        }
                    }
                    
                    if (!ocupado && !distancias.ContainsKey(vecino))
                    {
                        distancias[vecino] = distActual + 1;
                        cola.Enqueue(vecino);
                    }
                }
            }
        }
        
        // Excluir la posición actual
        foreach (var pos in distancias.Keys)
        {
            if (pos.x != startX || pos.y != startZ)
            {
                casillasAlcanzables.Add(pos);
            }
        }
        
        Debug.Log($"Casillas alcanzables: {casillasAlcanzables.Count}");
    }
    
    void MostrarHighlights()
    {
        // Limpiar highlights anteriores
        foreach (var h in highlights)
        {
            if (h != null) Destroy(h);
        }
        highlights.Clear();
        
        if (tileHighlightPrefab == null) return;
        
        foreach (var casilla in casillasAlcanzables)
        {
            GameObject highlight = Instantiate(tileHighlightPrefab, new Vector3(casilla.x, 0.6f, casilla.y), Quaternion.identity);
            highlight.transform.localScale = new Vector3(0.9f, 0.1f, 0.9f);
            highlights.Add(highlight);
        }
    }
    
    void MoverBarco(Vector3 destino)
    {
        if (!esperandoMovimiento || barcoSeleccionado == null) return;
        
        int destinoX = Mathf.RoundToInt(destino.x);
        int destinoZ = Mathf.RoundToInt(destino.z);
        
        barcoSeleccionado.transform.position = new Vector3(destinoX, 0.5f, destinoZ);
        topText.text = $"{barcoSeleccionado.shipName} se movió a ({destinoX}, {destinoZ})!";
        
        // Limpiar highlights
        foreach (var h in highlights) Destroy(h);
        highlights.Clear();
        casillasAlcanzables.Clear();
        
        esperandoMovimiento = false;
        StartCoroutine(TerminarAccionJugador());
    }
    
    void AccionAtacar()
    {
        if (!esperandoAccion || barcoSeleccionado == null) return;
        
        if(panelAcciones != null) panelAcciones.SetActive(false);
        topText.text = $"Atacando... Haz clic en un barco ENEMIGO (rojo) - Rango de ataque: {barcoSeleccionado.rango} casillas";
        esperandoAccion = false;
        esperandoAtaque = true;
    }
    
    void AtacarEnemigo(ShipScript enemigo)
    {
        if (!esperandoAtaque) return;
        
        float distancia = Vector3.Distance(barcoSeleccionado.transform.position, enemigo.transform.position);
        
        if (distancia <= barcoSeleccionado.rango)
        {
            float daño = barcoSeleccionado.CalcularDaño(enemigo);
            int dañoInt = Mathf.RoundToInt(daño);
            enemigo.RecibirDaño(dañoInt);
            
            topText.text = $"{barcoSeleccionado.shipName} → {enemigo.shipName}: {dañoInt} daño!";
            
            if (firePrefab != null)
            {
                Instantiate(firePrefab, enemigo.transform.position, Quaternion.identity);
            }
            
            if (enemigo.vida <= 0)
            {
                topText.text += $" ¡{enemigo.shipName} HUNDIDO!";
                enemyShipCount--;
                if(enemyShipText != null) enemyShipText.text = enemyShipCount.ToString();
                barcosEnemigos.Remove(enemigo);
                Destroy(enemigo.gameObject);
            }
            
            esperandoAtaque = false;
            
            if (enemyShipCount <= 0)
            {
                GameOver("¡VICTORIA!");
                return;
            }
            
            StartCoroutine(TerminarAccionJugador());
        }
        else
        {
            topText.text = $"Enemigo fuera de rango! (Distancia: {distancia:F2})";
        }
    }
    
    IEnumerator TerminarAccionJugador()
    {
        esperandoAccion = false;
        esperandoMovimiento = false;
        esperandoAtaque = false;
        if(panelAcciones != null) panelAcciones.SetActive(false);
        
        indiceBarcoActual++;
        yield return new WaitForSeconds(0.5f);
        
        if (indiceBarcoActual < barcosAliadosPorTurno.Count)
        {
            EmpezarTurnoJugador();
        }
        else
        {
            turnoJugador = false;
            topText.text = "Turno del ENEMIGO...";
            yield return new WaitForSeconds(1.5f);
            yield return StartCoroutine(TurnoEnemigo());
        }
    }
    
    IEnumerator TurnoEnemigo()
    {
        List<ShipScript> enemigosActivos = barcosEnemigos.Where(e => e != null && e.vida > 0).ToList();

        foreach (ShipScript enemigo in enemigosActivos)
        {
            if (enemigo == null || enemigo.vida <= 0) continue;
            
            ShipScript objetivo = null;
            float distanciaMin = float.MaxValue;
            foreach (ShipScript aliado in barcosAliados)
            {
                if (aliado == null || aliado.vida <= 0) continue;
                float dist = Vector3.Distance(enemigo.transform.position, aliado.transform.position);
                if (dist < distanciaMin) { distanciaMin = dist; objetivo = aliado; }
            }
            
            if (objetivo == null) continue;

            if (distanciaMin <= enemigo.rango)
            {
                topText.text = $"{enemigo.shipName} ATACA a {objetivo.shipName}!";
                yield return new WaitForSeconds(0.8f);

                float daño = enemigo.CalcularDaño(objetivo);
                int dañoInt = Mathf.RoundToInt(daño);
                objetivo.RecibirDaño(dañoInt);
                topText.text = $"{enemigo.shipName} → {objetivo.shipName}: -{dañoInt} HP";

                if (firePrefab != null)
                    Instantiate(firePrefab, objetivo.transform.position, Quaternion.identity);

                if (objetivo.vida <= 0)
                {
                    topText.text += $" ¡{objetivo.shipName} HUNDIDO!";
                    playerShipCount--;
                    if (playerShipText != null) playerShipText.text = playerShipCount.ToString();
                    barcosAliados.Remove(objetivo);
                    Destroy(objetivo.gameObject);
                }
            }
            else
            {
                // Moverse 1 casilla hacia el objetivo
                int ex = Mathf.RoundToInt(enemigo.transform.position.x);
                int ez = Mathf.RoundToInt(enemigo.transform.position.z);
                int ox = Mathf.RoundToInt(objetivo.transform.position.x);
                int oz = Mathf.RoundToInt(objetivo.transform.position.z);

                int dx = (ox > ex) ? 1 : (ox < ex) ? -1 : 0;
                int dz = (oz > ez) ? 1 : (oz < ez) ? -1 : 0;
                
                int nx = ex + dx;
                int nz = ez + dz;
                
                // Verificar límites
                nx = Mathf.Clamp(nx, 0, 9);
                nz = Mathf.Clamp(nz, 0, 12);
                
                // Verificar si está ocupado
                bool libre = true;
                foreach (ShipScript a in barcosAliados)
                {
                    if (a != null && a.vida > 0)
                    {
                        if (Mathf.RoundToInt(a.transform.position.x) == nx &&
                            Mathf.RoundToInt(a.transform.position.z) == nz)
                        { libre = false; break; }
                    }
                }
                
                if (libre)
                {
                    enemigo.transform.position = new Vector3(nx, 0.5f, nz);
                    topText.text = $"{enemigo.shipName} avanza hacia ti";
                }
            }

            yield return new WaitForSeconds(0.9f);

            if (playerShipCount <= 0)
            {
                GameOver("¡DERROTA!");
                yield break;
            }
        }

        indiceBarcoActual = 0;
        barcosAliadosPorTurno = barcosAliados.Where(b => b != null && b.vida > 0).ToList();
        turnoJugador = true;
        EmpezarTurnoJugador();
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
        if(replayBtn != null) replayBtn.gameObject.SetActive(true);
        setupComplete = false;
        if(panelAcciones != null) panelAcciones.SetActive(false);
        esperandoAccion = false;
        esperandoMovimiento = false;
        esperandoAtaque = false;
        
        foreach (var h in highlights) Destroy(h);
        highlights.Clear();
    }
    
    public bool EstaEnCombate() => setupComplete;
}