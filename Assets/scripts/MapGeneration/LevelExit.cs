
using UnityEngine;

public class LevelExit : MonoBehaviour {
    private bool activated = false;

    private void OnTriggerEnter(Collider other) {
        if(activated) return;

        CharacterController player =
            other.GetComponentInParent<CharacterController>();

        if(player == null) return;
        if(!player.CompareTag("Player")) return;

        LevelManager manager =
            GetComponentInParent<LevelManager>();

        if(manager == null) {
            Debug.LogError("Missing LevelManager");
            return;
        }

        activated = true;
        AudioManager.Instance?.PlayEngineStart();
        manager.NextLevel();
    }
}
