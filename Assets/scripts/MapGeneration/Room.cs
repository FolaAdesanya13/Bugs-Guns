
using UnityEngine;

public class Room : MonoBehaviour {
    [SerializeField] private Door[] doors;
    [SerializeField] private Transform playerSpawnPoint;

    public Transform PlayerSpawnPoint => playerSpawnPoint;

    public RoomData data { get; private set; }

    public void Initialize(RoomData roomData) {
        data = roomData;

        // Disable all doors initially
        foreach(Door door in doors) {
            door.gameObject.SetActive(false);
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
