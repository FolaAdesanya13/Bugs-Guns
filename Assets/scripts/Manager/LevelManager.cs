
using UnityEngine;

[RequireComponent(typeof(MapGenerator))]
public class LevelManager : MonoBehaviour {
    private MapGenerator mapGenerator;

    private bool transitionPending = false;

    public bool GameCompleted { get; private set; }

    private const int maxLevel = 5;

    void Awake() {
        mapGenerator = GetComponent<MapGenerator>();
    }

    public void NextLevel() {
        if(transitionPending || GameCompleted) return;

        transitionPending = true;
    }

    void Update() {
        if(!transitionPending) return;

        transitionPending = false;

        int currentLevel = mapGenerator.CurrentLevel;

        if(currentLevel >= maxLevel) {
            CompleteGame();
            return;
        }

        int nextLevel = currentLevel + 1;

        Debug.Log($"Advancing to Level {nextLevel}");

        mapGenerator.BuildLevel(nextLevel);
    }

    private void CompleteGame() {
        GameCompleted = true;

        Debug.Log("Game Completed!");
        GameManager.Instance?.Victory();
    }
}
