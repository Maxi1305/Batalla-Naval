using UnityEngine;

public class EnemyMissileScript : MonoBehaviour
{
    GameManager gameManager;
    EnemyScript enemyScript;
    public Vector3 targetTileLocation;
    private int targetTile = -1;

    void Start()
    {
        gameManager = GameObject.Find("GameManager").GetComponent<GameManager>();
        enemyScript = GameObject.Find("Enemy").GetComponent<EnemyScript>();
    }

    private void OnCollisionEnter(Collision collision)
    {
        // Este sistema ya no se usa en el nuevo modo de combate por turnos
        Debug.Log("Misil enemigo impactó - Sistema obsoleto, usando nuevo sistema por turnos");
        Destroy(gameObject);
    }

    public void SetTarget(int target) => targetTile = target;
}