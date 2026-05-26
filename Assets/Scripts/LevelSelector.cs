using UnityEngine;
using UnityEngine.SceneManagement;

public class LevelSelector : MonoBehaviour
{
    // Carga la escena por su nombre exacto
    public void LoadLevel(string levelName)
    {
        SceneManager.LoadScene(levelName);
    }
}