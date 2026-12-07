using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WaveManager : MonoBehaviour {
    [SerializeField] private EnemySpawn enemySpawner;
    [SerializeField] private WaveHUD waveHUD;
    [SerializeField] private CardManager cards;

    [SerializeField, Min(1)]
    private int firstWaveEnemyCount = 5;

    [SerializeField, Min(0)]
    private int additionalEnemiesPerWave = 2;

    [SerializeField, Min(0f)]
    private float spawnInterval = 0.5f;

    [SerializeField, Min(0f)]
    private float intermissionDuration = 3f;

    [SerializeField, Min(0f)]
    private float offerDelay = 1f;

    // Supports both room-based encounters and the original
    // continuous wave system used during development.
    [SerializeField] private bool roomBasedMode;

    private Room activeRoom;

    // Track living enemies without counting the same instance twice.
    private readonly HashSet<EnemyHealth> aliveEnemies = new();

    // Track enemies that have not yet been spawned separately.
    private int remainingToSpawn;

    public int CurrentWave { get; private set; }

    // Use a state machine to control the different stages of combat.
    public WaveState State { get; private set; } = WaveState.Starting;

    private void Awake() {
        if(enemySpawner == null) {
            enemySpawner = GetComponent<EnemySpawn>();
        }

        if(enemySpawner == null) {
            Debug.LogError(
                "Assign an EnemySpawn component to WaveManager.", this
            );

            enabled = false;
            return;
        }

        if(waveHUD == null) {
            Debug.LogWarning(
                "Assign a WaveHUD component to WaveManager.", this
            );
        }

        if(cards == null) {
            Debug.LogWarning(
                "Assign a CardManager to enable card offers.", this
            );
        }
    }

    // Subscribe to events instead of repeatedly checking whether
    // an enemy has spawned or the player has selected a card.
    private void OnEnable() {
        if(enemySpawner != null) {
            enemySpawner.EnemySpawned += OnEnemySpawned;
        }

        if(cards != null) {
            cards.CardPicked += OnCardPicked;
        }
    }

    private void Start() {
        UpdateHUD();

        if(!roomBasedMode) {
            BeginNextWave();
        }
    }

    // Remove event subscriptions when the component is disabled.
    private void OnDisable() {
        if(enemySpawner != null) {
            enemySpawner.EnemySpawned -= OnEnemySpawned;
        }

        if(cards != null) {
            cards.CardPicked -= OnCardPicked;
        }
    }

    private void OnDestroy() {
        foreach(EnemyHealth enemy in aliveEnemies) {
            if(enemy != null) {
                enemy.Died -= OnEnemyDied;
            }
        }
    }

    // Called when the player enters an uncleared combat room.
    public void BeginRoomWave(Room room, Transform player, int day) {
        // Prevent overlapping encounters and repeated combat
        // in rooms that have already been cleared.
        if(!roomBasedMode ||
           !isActiveAndEnabled ||
           activeRoom != null ||
           room == null ||
           room.CombatCleared ||
           room.data.type != "Combat") {
            return;
        }

        // Lock the room's doors until the encounter is complete.
        activeRoom = room;
        room.SetCombatLocked(true);

        CurrentWave++;

        // Increase difficulty based on the current day.
        // With the default values, the enemy count progresses
        // from 5 on day one to 13 on day five.
        remainingToSpawn = Mathf.Max(
            1,
            firstWaveEnemyCount + (day - 1) * additionalEnemiesPerWave
        );

        State = WaveState.Spawning;

        UpdateHUD();

        if(!enemySpawner.SpawnEnemiesInRoom(
            remainingToSpawn, spawnInterval, room, player
        )) {
            // Prevent the player from becoming trapped if spawning fails.
            // Restore the encounter state and unlock the room.
            remainingToSpawn = 0;
            CurrentWave--;

            activeRoom.SetCombatLocked(false);
            activeRoom = null;

            State = WaveState.Starting;

            UpdateHUD();

            Debug.LogError(
                "Room combat could not start. Check NavMesh and enemy prefab.",
                room
            );
        }
    }

    // Mark the room as permanently cleared for the current level
    // and allow the player to continue exploring.
    private void CompleteRoom() {
        if(activeRoom != null) {
            activeRoom.CompleteCombat();
            activeRoom = null;
        }

        State = WaveState.Intermission;

        UpdateHUD();
    }

    // Original continuous wave behavior.
    private void BeginNextWave() {
        CurrentWave++;

        remainingToSpawn = Mathf.Max(
            1,
            firstWaveEnemyCount +
            (CurrentWave - 1) * additionalEnemiesPerWave
        );

        State = WaveState.Spawning;

        UpdateHUD();

        if(!enemySpawner.SpawnEnemies(
            remainingToSpawn, spawnInterval
        )) {
            remainingToSpawn = 0;
            State = WaveState.Starting;

            UpdateHUD();

            enabled = false;
        }
    }

    private void OnEnemySpawned(EnemyHealth enemy) {
        if(enemy == null) {
            return;
        }

        // Move the enemy from the pending spawn count
        // into the collection of currently living enemies.
        if(remainingToSpawn > 0) {
            remainingToSpawn--;
        }

        if(aliveEnemies.Add(enemy)) {
            enemy.Died += OnEnemyDied;
        }

        // Once every enemy has spawned, wait for the
        // remaining enemies to be defeated.
        if(remainingToSpawn == 0) {
            State = WaveState.WaitingForEnemies;
        }

        UpdateHUD();
    }

    private void OnEnemyDied(EnemyHealth enemy) {
        // Remove defeated enemies and check whether combat is complete.
        if(enemy != null && aliveEnemies.Remove(enemy)) {
            enemy.Died -= OnEnemyDied;

            UpdateHUD();
            TryCompleteWave();
        }
    }

    private void TryCompleteWave() {
        // A wave is only complete when no enemies remain alive
        // and there are no additional enemies waiting to spawn.
        // The state checks prevent multiple card offers.
        if(State == WaveState.Intermission ||
           State == WaveState.ChoosingCard ||
           remainingToSpawn > 0 ||
           aliveEnemies.Count > 0) {
            return;
        }

        State = WaveState.ChoosingCard;

        UpdateHUD();

        // Delay the upgrade selection without blocking gameplay.
        StartCoroutine(OfferAfterDelay());
    }

    private IEnumerator OfferAfterDelay() {
        yield return new WaitForSeconds(offerDelay);

        // If no cards are available, complete the encounter anyway
        // so the player can continue after reaching card stack limits.
        if(cards == null || !cards.RequestOffer()) {
            if(roomBasedMode) {
                CompleteRoom();
            }
            else {
                State = WaveState.Intermission;

                UpdateHUD();

                StartCoroutine(BeginNextWaveAfterDelay());
            }
        }
    }

    private void OnCardPicked(CardDefinition card) {
        if(State != WaveState.ChoosingCard) return;

        // In room-based mode, choosing an upgrade finishes
        // the encounter and unlocks the room.
        if(roomBasedMode) {
            CompleteRoom();
            return;
        }

        State = WaveState.Intermission;

        UpdateHUD();

        StartCoroutine(BeginNextWaveAfterDelay());
    }

    private IEnumerator BeginNextWaveAfterDelay() {
        yield return new WaitForSeconds(intermissionDuration);

        BeginNextWave();
    }

    private void UpdateHUD() {
        // Display both living enemies and enemies waiting to spawn
        // so the player knows how many enemies remain in the encounter.
        if(waveHUD != null) {
            waveHUD.UpdateWaveInfo(
                CurrentWave,
                remainingToSpawn + aliveEnemies.Count,
                State
            );
        }
    }
}