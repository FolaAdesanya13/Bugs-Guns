using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class PlayerHealth : MonoBehaviour {
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private Slider healthBar;
    [SerializeField] private float roomRecovery = 0.5f;

    private const float maxHealth = 10f;

    private bool touchingEnemy;
    private bool playingDamageSound;
    private bool dead;

    private HashSet<(int, int)> visitedRooms = new();

    public float Health { get; private set; } = maxHealth;

    void Awake() {
        if(healthBar != null) {
            healthBar.minValue = 0f;
            healthBar.maxValue = maxHealth;
        }

        UpdateHealth();
    }

    void OnTriggerStay(Collider other) {
        EnemyHealth enemy = other.GetComponentInParent<EnemyHealth>();

        if(enemy != null && !enemy.IsDead()) {
            touchingEnemy = true;
        }
    }

    void FixedUpdate() {
        if(dead) return;

        if(touchingEnemy) {
            Health = Mathf.Max(0f, Health - Time.fixedDeltaTime);

            if(!playingDamageSound) {
                AudioManager.Instance?.StartDamageSound();
                playingDamageSound = true;
            }

            UpdateHealth();

            if(Health <= 0f) {
                GameOver();
            }
        }
        else if(playingDamageSound) {
            AudioManager.Instance?.StopDamageSound();
            playingDamageSound = false;
        }

        touchingEnemy = false;
    }

    public void EnterRoom(int day, int roomId) {
        if(dead) return;

        if(visitedRooms.Add((day, roomId))) {
            float previousHealth = Health;

            Health = Mathf.Min(maxHealth, Health + roomRecovery);
            UpdateHealth();

            Debug.Log(
                $"Day {day}, Room {roomId}: " +
                $"HP {previousHealth:F1} -> {Health:F1}"
            );
        }
        else {
            Debug.Log($"Day {day}, Room {roomId} already visited.");
        }
    }

    private void UpdateHealth() {
        if(healthText != null) {
            healthText.text = $"HP: {Health:F1}/10";
        }

        if(healthBar != null) {
            healthBar.value = Health;
        }
    }

    private void GameOver() {
        dead = true;

        AudioManager.Instance?.StopDamageSound();
        playingDamageSound = false;

        Debug.Log("Game Over!");

        GameManager.Instance?.GameOver();

        Time.timeScale = 0f;
    }
}