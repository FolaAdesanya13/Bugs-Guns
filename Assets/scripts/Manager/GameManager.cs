using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class GameManager : MonoBehaviour {
    public static GameManager Instance { get; private set; }

    [SerializeField] private GameObject endPanel;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text dayText;
    [SerializeField] private MapGenerator mapGenerator;

    private bool gameEnded;

    void Awake() {
        Instance = this;
        endPanel.SetActive(false);
        Time.timeScale = 1f;
    }

    public void GameOver() {
        EndGame(false);
    }

    public void Victory() {
        EndGame(true);
    }

    private void EndGame(bool won) {
        if(gameEnded) return;

        gameEnded = true;

        titleText.text = won ? "YOU ESCAPED!" : "YOU GOT CAUGHT!";

        titleText.color = won ? Color.green : Color.red;

        int score = ScoreManager.Instance != null
            ? ScoreManager.Instance.Score : 0;

        scoreText.text = $"Final Score: {score}";
        dayText.text = $"Day Reached: {mapGenerator.CurrentLevel}/5";

        AudioManager.Instance?.StopDamageSound();

        endPanel.SetActive(true);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        Time.timeScale = 0f;
    }

    public void RestartGame() {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}