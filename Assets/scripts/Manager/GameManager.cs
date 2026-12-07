using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class GameManager : MonoBehaviour {
    // Provide a central point of access for ending the game.
    public static GameManager Instance { get; private set; }

    [SerializeField] private GameObject endPanel;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text dayText;
    [SerializeField] private MapGenerator mapGenerator;

    private bool gameEnded;

    void Awake() {
        Instance = this;

        // Initialize the game with the end screen hidden
        // and gameplay running at normal speed.
        endPanel.SetActive(false);
        Time.timeScale = 1f;
    }

    public void GameOver() {
        EndGame(false);
    }

    public void Victory() {
        EndGame(true);
    }

    // Both victory and defeat share the same interface,
    // avoiding the need for separate end-game systems.
    private void EndGame(bool won) {
        // Prevent the end-game sequence from being triggered twice.
        if(gameEnded) return;

        gameEnded = true;

        // Use text and color to communicate the outcome.
        titleText.text = won ? "YOU ESCAPED!" : "YOU GOT CAUGHT!";

        titleText.color = won ? Color.green : Color.red;

        // Summarize the player's performance using their
        // accumulated score and progression through the five days.
        int score = ScoreManager.Instance != null
            ? ScoreManager.Instance.Score : 0;

        scoreText.text = $"Final Score: {score}";
        dayText.text = $"Day Reached: {mapGenerator.CurrentLevel}/5";

        AudioManager.Instance?.StopDamageSound();

        endPanel.SetActive(true);

        // Restore mouse interaction so the player can
        // interact with the end-game interface.
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // Pause gameplay while keeping the interface accessible.
        Time.timeScale = 0f;
    }

    public void RestartGame() {
        // Restore normal game speed and reload the scene.
        // MapGenerator will generate a new layout for the next run.
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}