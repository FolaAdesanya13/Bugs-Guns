using System;
using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    [SerializeField] private float maxHealth = 50f;
    [SerializeField] private GameObject explosionEffect;

    private float health;
    private bool isDead;

    public event Action<EnemyHealth> Died;
    public bool IsDead() => isDead;

    private void Awake()
    {
        health = maxHealth;
    }

    public void TakeDamage(float amt)
    {
        if (isDead || amt <= 0f)
        {
            return;
        }

        health = Mathf.Max(0f, health - amt);
        if (health > 0f)
        {
            return;
        }

        AudioManager.Instance?.PlayBugDeath();

        isDead = true;
        ScoreManager.Instance?.AddScore(10);
        if (explosionEffect != null)
        {
            Instantiate(explosionEffect, transform.position, Quaternion.identity);
        }

        Died?.Invoke(this);
    }

    public void Respawned()
    {
        health = maxHealth;
        isDead = false;
    }
}