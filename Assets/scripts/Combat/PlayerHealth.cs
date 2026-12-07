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

    // Identify each room using both its day and room ID.
    // This prevents the player from repeatedly recovering health
    // by entering and leaving the same room.
    private HashSet<(int, int)> visitedRooms = new();

    public float Health { get; private set; } = maxHealth;

    void Awake() {
        if(healthBar != null) {
            healthBar.minValue = 0f;
            healthBar.maxValue = maxHealth;
        }

        UpdateHealth();
    }

    // Detect contact with living enemies using a trigger collider
    // rather than relying on physical collisions with the player.
    void OnTriggerStay(Collider other) {
        EnemyHealth enemy = other.GetComponentInParent<EnemyHealth>();

        if(enemy != null && !enemy.IsDead()) {
            touchingEnemy = true;
        }
    }

    void FixedUpdate() {
        if(dead) return;

        if(touchingEnemy) {
            // Reduce health by one point per second of enemy contact.
            // Using fixedDeltaTime keeps damage consistent over time.
            // A boolean prevents overlapping enemies from multiplying
            // the damage within the same physics update.
            Health = Mathf.Max(0f, Health - Time.fixedDeltaTime);

            // Start the looping damage sound only once when
            // the player begins taking damage.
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
            // Stop the sound when the player is no longer taking damage.
            AudioManager.Instance?.StopDamageSound();
            playingDamageSound = false;
        }

        // Reset contact detection for the next physics step.
        touchingEnemy = false;
    }

    public void EnterRoom(int day, int roomId) {
        if(dead) return;

        // HashSet.Add returns true only when the room has not
        // previously been visited during the current playthrough.
        if(visitedRooms.Add((day, roomId))) {
            float previousHealth = Health;

            // Reward exploration with a small amount of health
            // without allowing health to exceed its maximum value.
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

    // Keep the numerical health display and visual health bar
    // synchronized with the player's actual health.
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

        // Notify the game manager to display the defeat screen
        // and pause gameplay.
        GameManager.Instance?.GameOver();

        Time.timeScale = 0f;
    }
}