using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

public class EnemySpawn : MonoBehaviour
{
    [SerializeField, FormerlySerializedAs("enemy")] private GameObject enemyPrefab;
    [SerializeField] private BoxCollider spawnArea;
    [SerializeField] private Vector3 minBounds = new Vector3(0.5f, 0.5f, -10f);
    [SerializeField] private Vector3 maxBounds = new Vector3(20f, 0.5f, 10f);

    private readonly List<EnemyHealth> pool = new();
    private bool isSpawning;

    public event Action<EnemyHealth> EnemySpawned;

    public bool SpawnEnemies(int count, float interval)
    {
        if (count < 0)
        {
            Debug.LogError("Enemy spawn count cannot be negative.", this);
            return false;
        }

        if (interval < 0f)
        {
            Debug.LogError("Enemy spawn interval cannot be negative.", this);
            return false;
        }

        if (isSpawning)
        {
            Debug.LogError("An enemy spawn batch is already in progress.", this);
            return false;
        }

        if (enemyPrefab == null || enemyPrefab.GetComponent<EnemyHealth>() == null)
        {
            Debug.LogError("Assign an enemy prefab with an EnemyHealth component to EnemySpawn.", this);
            return false;
        }

        if (count == 0)
        {
            return true;
        }

        isSpawning = true;
        StartCoroutine(SpawnRoutine(count, interval));
        return true;
    }

    private IEnumerator SpawnRoutine(int count, float interval)
    {
        for (int i = 0; i < count; i++)
        {
            EnemyHealth enemy = GetPooledEnemy();
            if (enemy == null)
            {
                isSpawning = false;
                yield break;
            }

            enemy.Respawned();
            enemy.transform.SetPositionAndRotation(GetSpawnPosition(), Quaternion.identity);
            enemy.gameObject.SetActive(true);
            EnemySpawned?.Invoke(enemy);

            if (i < count - 1 && interval > 0f)
            {
                yield return new WaitForSeconds(interval);
            }
        }

        isSpawning = false;
    }

    private EnemyHealth GetPooledEnemy()
    {
        foreach (EnemyHealth pooledEnemy in pool)
        {
            if (pooledEnemy != null && !pooledEnemy.gameObject.activeSelf)
            {
                return pooledEnemy;
            }
        }

        GameObject instance = Instantiate(enemyPrefab, transform.position, Quaternion.identity);
        EnemyHealth enemy = instance.GetComponent<EnemyHealth>();
        if (enemy == null)
        {
            Debug.LogError("The enemy prefab has no EnemyHealth component.", instance);
            Destroy(instance);
            return null;
        }

        enemy.Died += ReturnToPool;
        instance.SetActive(false);
        pool.Add(enemy);
        return enemy;
    }

    private void ReturnToPool(EnemyHealth enemy)
    {
        if (enemy != null)
        {
            enemy.gameObject.SetActive(false);
        }
    }

    private Vector3 GetSpawnPosition()
    {
        if (spawnArea != null)
        {
            Bounds bounds = spawnArea.bounds;
            return new Vector3(
                UnityEngine.Random.Range(bounds.min.x, bounds.max.x),
                UnityEngine.Random.Range(bounds.min.y, bounds.max.y),
                UnityEngine.Random.Range(bounds.min.z, bounds.max.z));
        }

        return new Vector3(
            UnityEngine.Random.Range(minBounds.x, maxBounds.x),
            UnityEngine.Random.Range(minBounds.y, maxBounds.y),
            UnityEngine.Random.Range(minBounds.z, maxBounds.z));
    }

    private void OnDestroy()
    {
        foreach (EnemyHealth enemy in pool)
        {
            if (enemy != null)
            {
                enemy.Died -= ReturnToPool;
            }
        }
    }
}
