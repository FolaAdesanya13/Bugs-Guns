using UnityEngine;

public class Door : MonoBehaviour {
    [SerializeField] private Transform entryPoint;

    // Store the corresponding door in the connected room.
    // Physical rooms are separated in world space but connected
    // logically through the procedurally generated graph.
    private Door destination;
    private float nextTeleportTime = 0f;

    // Called by MapGenerator when connecting two generated rooms.
    public void ConnectTo(Door otherDoor) {
        Debug.Log(
            $"[Connection] {GetComponentInParent<Room>().name}/{name} -> " +
            $"{otherDoor.GetComponentInParent<Room>().name}/{otherDoor.name}"
        );

        destination = otherDoor;
    }

    private void OnTriggerEnter(Collider other) {
        // Ignore inactive connections and doors that are
        // temporarily unavailable due to the teleportation cooldown.
        if(Time.time < nextTeleportTime) return;
        if(destination == null) return;
        if(destination.entryPoint == null) return;

        // Search parent objects because the player's trigger
        // collider may belong to a child of the player.
        CharacterController player =
            other.GetComponentInParent<CharacterController>();

        if(player == null) return;
        if(!player.CompareTag("Player")) return;

        Room sourceRoom = GetComponentInParent<Room>();
        Room targetRoom = destination.GetComponentInParent<Room>();

        // Prevent teleportation during combat so the player
        // must complete the current encounter before leaving.
        if(sourceRoom == null || targetRoom == null) return;
        if(sourceRoom.CombatLocked || targetRoom.CombatLocked) return;

        Debug.Log(
            $"[Teleport] {sourceRoom.name}/{gameObject.name} -> " +
            $"{targetRoom.name}/{destination.gameObject.name} | " +
            $"Position: {destination.entryPoint.position}"
        );

        // Apply a cooldown to both doors to prevent the player
        // from immediately teleporting back upon arrival.
        nextTeleportTime = Time.time + 0.3f;
        destination.nextTeleportTime = Time.time + 0.3f;

        // Temporarily disable the CharacterController while
        // directly repositioning the player to the destination.
        player.enabled = false;

        player.transform.position =
            destination.entryPoint.position;

        player.enabled = true;

        // Provide audio feedback whenever the player changes rooms.
        AudioManager.Instance?.PlayDoorTransition();

        MapGenerator mapGenerator =
            GetComponentInParent<MapGenerator>();

        // Notify MapGenerator of the new room so it can update
        // the minimap, health recovery, and combat state.
        if(mapGenerator != null && targetRoom != null) {
            mapGenerator.EnterRoom(targetRoom.data.id);
        }
    }
}