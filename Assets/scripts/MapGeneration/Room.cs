using UnityEngine;

public class Room : MonoBehaviour {
    [SerializeField] private Door[] doors;

    public RoomData data { get; private set; }

    public void Initialize(RoomData roomData) {
        data = roomData;

        for(int i = 0; i < doors.Length; i++) {
            doors[i].gameObject.SetActive(
                i < data.connections.Count
            );
        }
    }

    public Door GetDoor(int index) {
        return doors[index];
    }
}