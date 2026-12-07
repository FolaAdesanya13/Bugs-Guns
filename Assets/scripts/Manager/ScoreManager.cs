using UnityEngine;
using TMPro;

public class ScoreManager : MonoBehaviour {
    public static ScoreManager Instance { get; private set; }

    [SerializeField] private TMP_Text scoreText;

    public int Score { get; private set; }

    void Awake() {
        Instance = this;
        Score = 0;
        UpdateScore();
    }

    public void AddScore(int amount) {
        Score += amount;
        UpdateScore();
    }

    private void UpdateScore() {
        if(scoreText != null) {
            scoreText.text = $"Score: {Score}";
        }
    }
}