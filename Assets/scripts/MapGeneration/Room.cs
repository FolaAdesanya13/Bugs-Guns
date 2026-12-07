using UnityEngine;

public class Room : MonoBehaviour {
    [SerializeField] private Door[] doors;
    [SerializeField] private Transform playerSpawnPoint;

    public Transform PlayerSpawnPoint => playerSpawnPoint;

    // Associate the physical room with its logical graph representation.
    public RoomData data { get; private set; }

    // Track combat progress to control room accessibility
    // and prevent completed encounters from repeating.
    public bool CombatLocked { get; private set; }
    public bool CombatCleared { get; private set; }

    public void SetCombatLocked(bool locked) {
        CombatLocked = locked;
    }

    public void CompleteCombat() {
        CombatCleared = true;
        CombatLocked = false;
    }

    public void Initialize(RoomData roomData) {
        data = roomData;

        // Initially disable all doors so MapGenerator can
        // selectively enable them based on graph connections.
        foreach(Door door in doors) {
            door.gameObject.SetActive(false);
        }

        // Dynamically assign breakable behavior to designated furniture
        // instead of manually configuring every individual object.
        Transform destructible = transform.Find("Furniture/Destructible");

        if(destructible != null) {
            foreach(Transform furniture in destructible) {
                if(furniture.GetComponent<Breakable>() == null) {
                    furniture.gameObject.AddComponent<Breakable>();
                }
            }
        }
    }

    // Find a specific door by its directional name
    // when connecting neighboring rooms.
    public Door GetDoor(string doorName) {
        foreach(Door door in doors) {
            if(door.name == doorName) {
                return door;
            }
        }

        return null;
    }
}