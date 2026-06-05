using UnityEngine;

public class MissileScript : MonoBehaviour
{
    private GameManager gameManager;
    
    void Start()
    {
        gameManager = GameObject.Find("GameManager").GetComponent<GameManager>();
    }

    private void OnCollisionEnter(Collision collision)
    {
        // Este sistema ya no se usa en el nuevo modo de combate por turnos
        // Los misiles son reemplazados por el sistema de clic en barcos
        Debug.Log("Misile impactó - Sistema obsoleto, usando nuevo sistema por turnos");
        Destroy(gameObject);
    }
}