using UnityEngine;

public class Breakable : MonoBehaviour {
    private bool broken = false;

    public void Break() {
        if(broken) return;

        broken = true;

        AudioManager.Instance?.PlayFurnitureBreak();
        ScoreManager.Instance?.AddScore(-20);

        Destroy(gameObject);
    }
}