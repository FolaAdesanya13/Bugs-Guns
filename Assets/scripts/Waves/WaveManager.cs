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

    [SerializeField] private bool roomBasedMode;

    private Room activeRoom;

    private readonly HashSet<EnemyHealth> aliveEnemies = new();
    private int remainingToSpawn;

    public int CurrentWave { get; private set; }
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

    // Called when the player enters an uncleared combat room
    public void BeginRoomWave(Room room, Transform player, int day) {
        if(!roomBasedMode ||
           !isActiveAndEnabled ||
           activeRoom != null ||
           room == null ||
           room.CombatCleared ||
           room.data.type != "Combat") {
            return;
        }

        activeRoom = room;
        room.SetCombatLocked(true);

        CurrentWave++;

        remainingToSpawn = Mathf.Max(
            1,
            firstWaveEnemyCount + (day - 1) * additionalEnemiesPerWave
        );

        State = WaveState.Spawning;

        UpdateHUD();

        if(!enemySpawner.SpawnEnemiesInRoom(
            remainingToSpawn, spawnInterval, room, player
        )) {
            // Prevent the player from becoming trapped if spawning fails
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

    private void CompleteRoom() {
        if(activeRoom != null) {
            activeRoom.CompleteCombat();
            activeRoom = null;
        }

        State = WaveState.Intermission;

        UpdateHUD();
    }

    // Original continuous wave behavior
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

        if(remainingToSpawn > 0) {
            remainingToSpawn--;
        }

        if(aliveEnemies.Add(enemy)) {
            enemy.Died += OnEnemyDied;
        }

        if(remainingToSpawn == 0) {
            State = WaveState.WaitingForEnemies;
        }

        UpdateHUD();
    }

    private void OnEnemyDied(EnemyHealth enemy) {
        if(enemy != null && aliveEnemies.Remove(enemy)) {
            enemy.Died -= OnEnemyDied;

            UpdateHUD();
            TryCompleteWave();
        }
    }

    private void TryCompleteWave() {
        if(State == WaveState.Intermission ||
           State == WaveState.ChoosingCard ||
           remainingToSpawn > 0 ||
           aliveEnemies.Count > 0) {
            return;
        }

        State = WaveState.ChoosingCard;

        UpdateHUD();

        StartCoroutine(OfferAfterDelay());
    }

    private IEnumerator OfferAfterDelay() {
        yield return new WaitForSeconds(offerDelay);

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
        if(waveHUD != null) {
            waveHUD.UpdateWaveInfo(
                CurrentWave,
                remainingToSpawn + aliveEnemies.Count,
                State
            );
        }
    }
}