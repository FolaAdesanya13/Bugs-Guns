using UnityEngine;

public class Breakable : MonoBehaviour {
    private bool broken = false;

    public void Break() {
        // Prevent repeated destruction and score deductions
        // if the same object receives multiple hits.
        if(broken) return;

        broken = true;

        // Combine sound and visual feedback with a score penalty
        // to encourage the player to aim carefully around furniture.
        AudioManager.Instance?.PlayFurnitureBreak();
        ScoreManager.Instance?.AddScore(-20);

        Destroy(gameObject);
    }
}