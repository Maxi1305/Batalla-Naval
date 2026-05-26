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
        // Detecta el objeto impactado y envía la orden de daño
        gameManager.CheckHit(collision.gameObject);
        Destroy(gameObject);
    }
}