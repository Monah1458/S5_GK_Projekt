using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public GameObject gameOverUI; // Assign a UI Panel in the inspector
    public GameObject victoryUI; // Add this
    public static void TriggerGameOver()
    {
        Debug.Log("GAME OVER!");
        Time.timeScale = 0f; // Pause the game

        // Show the UI
        if (Instance != null && Instance.gameOverUI != null)
        {
            Instance.gameOverUI.SetActive(true);
        }
    }

    public static GameManager Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this) Destroy(this);
        else Instance = this;
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }


    

    public static void TriggerVictory()
    {
        Debug.Log("VICTORY!");
        Time.timeScale = 0f;
        if (Instance != null && Instance.victoryUI != null)
        {
            Instance.victoryUI.SetActive(true);
        }
    }
}
