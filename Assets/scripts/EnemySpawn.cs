using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.AI;

public class EnemySpawn : MonoBehaviour {
    [SerializeField, FormerlySerializedAs("enemy")]
    private GameObject enemyPrefab;

    [SerializeField] private BoxCollider spawnArea;

    [SerializeField]
    private Vector3 minBounds = new Vector3(0.5f, 0.5f, -10f);

    [SerializeField]
    private Vector3 maxBounds = new Vector3(20f, 0.5f, 10f);

    // Reuse inactive enemies instead of repeatedly creating
    // and destroying GameObjects throughout the game.
    private readonly List<EnemyHealth> pool = new();
    private bool isSpawning;

    // Notify the WaveManager whenever an enemy is spawned.
    public event Action<EnemyHealth> EnemySpawned;

    public bool SpawnEnemies(int count, float interval) {
        return SpawnEnemies(count, interval, null);
    }

    // Select reachable positions inside the current room.
    // Random positions must satisfy several constraints
    // to prevent enemies from spawning in invalid locations.
    public bool SpawnEnemiesInRoom(
        int count, float interval, Room room, Transform player
    ) {
        if(room == null || player == null || enemyPrefab == null) {
            return false;
        }

        NavMeshAgent agent = enemyPrefab.GetComponent<NavMeshAgent>();

        Transform floor = room.transform.Find("Floor");

        Collider floorCollider = floor != null
            ? floor.GetComponentInChildren<Collider>()
            : null;

        if(agent == null || floorCollider == null) {
            Debug.LogError(
                "Combat requires an enemy NavMeshAgent and a Floor collider.",
                room
            );

            return false;
        }

        // Use the enemy's navigation settings so sampled positions
        // are compatible with its NavMeshAgent.
        NavMeshQueryFilter filter = new NavMeshQueryFilter {
            agentTypeID = agent.agentTypeID,
            areaMask = agent.areaMask
        };

        Bounds bounds = floorCollider.bounds;

        // Project the player's position onto the height of the floor.
        Vector3 playerPosition = player.position;
        playerPosition.y = bounds.max.y;

        // Find a navigable position near the player to use
        // as the destination when testing enemy paths.
        if(!NavMesh.SamplePosition(
            playerPosition, out NavMeshHit playerHit, 2f, filter
        )) {
            Debug.LogError("No NavMesh near the player in " + room.name, room);
            return false;
        }

        List<Vector3> positions = new List<Vector3>();
        NavMeshPath path = new NavMeshPath();

        // Generate random positions within the floor boundaries.
        // Limit the search to 100 attempts so the game does not
        // become stuck searching for valid spawn positions.
        for(int i = 0; i < 100 && positions.Count < count; i++) {
            Vector3 point = new Vector3(
                UnityEngine.Random.Range(bounds.min.x, bounds.max.x),
                bounds.max.y,
                UnityEngine.Random.Range(bounds.min.z, bounds.max.z)
            );

            // Find the nearest navigable point within one unit.
            if(!NavMesh.SamplePosition(
                point, out NavMeshHit hit, 1f, filter
            )) continue;

            // Avoid spawning on top of furniture by restricting
            // the height of the sampled position.
            if(Mathf.Abs(hit.position.y - bounds.max.y) > 0.4f) {
                continue;
            }

            // Ensure the sampled position is still inside the room.
            if(hit.position.x < bounds.min.x ||
               hit.position.x > bounds.max.x ||
               hit.position.z < bounds.min.z ||
               hit.position.z > bounds.max.z) {
                continue;
            }

            // Give the player space to react to newly spawned enemies.
            if(Vector3.Distance(hit.position, playerHit.position) < 2f) {
                continue;
            }

            // Only accept positions with a complete path to the player.
            // This prevents enemies from becoming trapped behind obstacles
            // or on disconnected sections of the NavMesh.
            if(!NavMesh.CalculatePath(
                hit.position, playerHit.position, filter, path
            ) || path.status != NavMeshPathStatus.PathComplete) {
                continue;
            }

            positions.Add(hit.position);
        }

        if(positions.Count == 0) {
            Debug.LogError(
                "No reachable enemy spawn positions in " + room.name,
                room
            );

            return false;
        }

        return SpawnEnemies(count, interval, positions);
    }

    private bool SpawnEnemies(
        int count, float interval, List<Vector3> positions
    ) {
        if(count < 0) {
            Debug.LogError("Enemy spawn count cannot be negative.", this);
            return false;
        }

        if(interval < 0f) {
            Debug.LogError("Enemy spawn interval cannot be negative.", this);
            return false;
        }

        // Prevent multiple spawn routines from running simultaneously.
        if(isSpawning) {
            Debug.LogError(
                "An enemy spawn batch is already in progress.", this
            );

            return false;
        }

        if(enemyPrefab == null ||
           enemyPrefab.GetComponent<EnemyHealth>() == null) {
            Debug.LogError(
                "Assign an enemy prefab with an EnemyHealth component.",
                this
            );

            return false;
        }

        if(count == 0) {
            return true;
        }

        isSpawning = true;

        // Use a coroutine to spawn enemies over time
        // without blocking the rest of the game.
        StartCoroutine(SpawnRoutine(count, interval, positions));

        return true;
    }

    private IEnumerator SpawnRoutine(
        int count, float interval, List<Vector3> positions
    ) {
        for(int i = 0; i < count; i++) {
            // Cycle through valid positions if fewer positions
            // were found than the requested number of enemies.
            Vector3 position = positions == null
                ? GetSpawnPosition()
                : positions[i % positions.Count];

            EnemyHealth enemy = GetPooledEnemy(position);

            if(enemy == null) {
                isSpawning = false;
                yield break;
            }

            // Reset the health and death state of a reused enemy.
            enemy.Respawned();

            NavMeshAgent agent = enemy.GetComponent<NavMeshAgent>();
            NavMeshAgent prefabAgent = enemyPrefab.GetComponent<NavMeshAgent>();

            if(agent != null && prefabAgent != null) {
                // Introduce variation by randomly adjusting each
                // enemy's speed within 0.5 units of the original speed.
                // Use the prefab's speed to avoid accumulating changes
                // when the same enemy is reused.
                agent.speed = Mathf.Max(
                    0.01f,
                    prefabAgent.speed + UnityEngine.Random.Range(-0.5f, 0.5f)
                );
            }

            enemy.transform.SetPositionAndRotation(
                position, Quaternion.identity
            );

            enemy.gameObject.SetActive(true);

            // Allow the WaveManager to track the newly spawned enemy.
            EnemySpawned?.Invoke(enemy);

            // Spread out enemy spawning rather than spawning
            // every enemy at the same time.
            if(i < count - 1 && interval > 0f) {
                yield return new WaitForSeconds(interval);
            }
        }

        isSpawning = false;
    }

    private EnemyHealth GetPooledEnemy(Vector3 position) {
        // Search the pool for an inactive enemy before
        // allocating a new GameObject.
        foreach(EnemyHealth pooledEnemy in pool) {
            if(pooledEnemy != null &&
               !pooledEnemy.gameObject.activeSelf) {
                return pooledEnemy;
            }
        }

        // Expand the pool only when all existing enemies are active.
        GameObject instance = Instantiate(
            enemyPrefab,
            position,
            Quaternion.identity,
            transform
        );

        EnemyHealth enemy = instance.GetComponent<EnemyHealth>();

        if(enemy == null) {
            Debug.LogError(
                "The enemy prefab has no EnemyHealth component.",
                instance
            );

            Destroy(instance);
            return null;
        }

        // Subscribe to the death event so defeated enemies
        // automatically return to the pool.
        enemy.Died += ReturnToPool;

        instance.SetActive(false);
        pool.Add(enemy);

        return enemy;
    }

    private void ReturnToPool(EnemyHealth enemy) {
        // Deactivate the enemy instead of destroying it
        // so it can be reused in another encounter.
        if(enemy != null) {
            enemy.gameObject.SetActive(false);
        }
    }

    // Original spawn method for the continuous wave mode.
    private Vector3 GetSpawnPosition() {
        if(spawnArea != null) {
            Bounds bounds = spawnArea.bounds;

            return new Vector3(
                UnityEngine.Random.Range(bounds.min.x, bounds.max.x),
                UnityEngine.Random.Range(bounds.min.y, bounds.max.y),
                UnityEngine.Random.Range(bounds.min.z, bounds.max.z)
            );
        }

        return new Vector3(
            UnityEngine.Random.Range(minBounds.x, maxBounds.x),
            UnityEngine.Random.Range(minBounds.y, maxBounds.y),
            UnityEngine.Random.Range(minBounds.z, maxBounds.z)
        );
    }

    // Remove event subscriptions when the spawner is destroyed.
    private void OnDestroy() {
        foreach(EnemyHealth enemy in pool) {
            if(enemy != null) {
                enemy.Died -= ReturnToPool;
            }
        }
    }
}