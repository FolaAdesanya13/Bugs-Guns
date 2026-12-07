using UnityEngine;

public class Room : MonoBehaviour {
    [SerializeField] private Door[] doors;
    [SerializeField] private Transform playerSpawnPoint;

    public Transform PlayerSpawnPoint => playerSpawnPoint;

    public RoomData data { get; private set; }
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

        foreach(Door door in doors) {
            door.gameObject.SetActive(false);
        }

        Transform destructible = transform.Find("Furniture/Destructible");        
        if(destructible != null) {
            foreach(Transform furniture in destructible) {
                if(furniture.GetComponent<Breakable>() == null) {
                    furniture.gameObject.AddComponent<Breakable>();
                }
            }
        }
    }

    public Door GetDoor(string doorName) {
        foreach(Door door in doors) {
            if(door.name == doorName) {
                return door;
            }
        }

        return null;
    }
}