using UnityEngine;

public class VehicleSpawner : MonoBehaviour {
    void Start() {
        if(transform.childCount == 0) return;

        // Randomly select one of the available vehicles
        // to introduce additional visual variation between levels.
        int selected = Random.Range(0, transform.childCount);

        // Enable only the selected vehicle and hide all others.
        for(int i = 0; i < transform.childCount; i++) {
            transform.GetChild(i).gameObject.SetActive(i == selected);
        }
    }
}