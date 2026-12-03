using UnityEngine;

public class Door : MonoBehaviour {
    [SerializeField] private Transform entryPoint;

    private Door destination;

    public void ConnectTo(Door otherDoor) {
        destination = otherDoor;
    }

    private void OnTriggerEnter(Collider other) {
        if(destination == null) return;
        if(destination.entryPoint == null) return;

        CharacterController player =
            other.GetComponentInParent<CharacterController>();

        if(player == null) return;
        if(!player.CompareTag("Player")) return;

        player.enabled = false;

        player.transform.position =
            destination.entryPoint.position;

        player.enabled = true;
    }
}