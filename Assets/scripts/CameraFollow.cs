using UnityEngine;

public class CameraFollow : MonoBehaviour {
    [SerializeField] private Transform player;

    private Vector3 offset;

    void Awake() {
        offset = transform.position - player.position;
    }

    void LateUpdate() {
        transform.position = player.position + offset;
    }
}