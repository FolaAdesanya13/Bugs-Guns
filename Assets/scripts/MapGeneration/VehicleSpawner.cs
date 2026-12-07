using UnityEngine;

public class VehicleSpawner : MonoBehaviour {
    void Start() {
        if(transform.childCount == 0) return;

        int selected = Random.Range(0, transform.childCount);

        for(int i = 0; i < transform.childCount; i++) {
            transform.GetChild(i).gameObject.SetActive(i == selected);
        }
    }
}