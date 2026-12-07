using UnityEngine;

public class Door : MonoBehaviour {
    [SerializeField] private Transform entryPoint;

    private Door destination;
    private float nextTeleportTime = 0f;

    public void ConnectTo(Door otherDoor) {
        Debug.Log(
            $"[Connection] {GetComponentInParent<Room>().name}/{name} -> " +
            $"{otherDoor.GetComponentInParent<Room>().name}/{otherDoor.name}"
        );

        destination = otherDoor;
    }

    private void OnTriggerEnter(Collider other) {
        if(Time.time < nextTeleportTime) return;
        if(destination == null) return;
        if(destination.entryPoint == null) return;

        CharacterController player =
            other.GetComponentInParent<CharacterController>();

        if(player == null) return;
        if(!player.CompareTag("Player")) return;

        Room sourceRoom = GetComponentInParent<Room>();
        Room targetRoom = destination.GetComponentInParent<Room>();

        // Prevent teleportation during combat
        if(sourceRoom == null || targetRoom == null) return;
        if(sourceRoom.CombatLocked || targetRoom.CombatLocked) return;

        Debug.Log(
            $"[Teleport] {sourceRoom.name}/{gameObject.name} -> " +
            $"{targetRoom.name}/{destination.gameObject.name} | " +
            $"Position: {destination.entryPoint.position}"
        );

        nextTeleportTime = Time.time + 0.3f;
        destination.nextTeleportTime = Time.time + 0.3f;

        player.enabled = false;

        player.transform.position =
            destination.entryPoint.position;

        player.enabled = true;
        AudioManager.Instance?.PlayDoorTransition();
        
        MapGenerator mapGenerator =
            GetComponentInParent<MapGenerator>();

        if(mapGenerator != null && targetRoom != null) {
            mapGenerator.EnterRoom(targetRoom.data.id);
        }
    }
}