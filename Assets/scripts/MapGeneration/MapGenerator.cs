using System.Collections.Generic;
using UnityEngine;

public class MapGenerator : MonoBehaviour {
    [SerializeField] private int level = 1;
    [Header("Room Prefabs")]
    //The master bedroom
    [SerializeField] private Room startRoomPrefab;
    [SerializeField] private Room exitRoomPrefab;
    [SerializeField] private Room[] combatRoomPrefabs;

    [SerializeField] private float roomSpacing = 50f;

    [SerializeField] private CharacterController player;

    private List<Room> physicalRooms = new List<Room>();

    private List<RoomData> rooms = new List<RoomData>();

    void Start() {
        BuildLevel(level);
    }

    public void GenerateLevel(int level) {
        rooms.Clear();

        level = Mathf.Clamp(level, 1, 5);
        int roomCount = 3 + level;

        // Create starting room
        rooms.Add(new RoomData(0, 0, "Start"));

        // Generate remaining rooms
        for(int i = 1; i < roomCount; i++) {
            List<RoomData> availableRooms = new List<RoomData>();

            foreach(RoomData room in rooms) {
                if(room.id == 0 && room.connections.Count >= 1) {
                    continue;
                }
                if(room.connections.Count < 4) {
                    availableRooms.Add(room);
                }
            }

            int index = Random.Range(0, availableRooms.Count);
            RoomData parent = availableRooms[index];

            RoomData newRoom = new RoomData(
                i, parent.depth + 1, "Combat"
            );

            // Create bidirectional connection
            parent.connections.Add(newRoom.id);
            newRoom.connections.Add(parent.id);

            rooms.Add(newRoom);
        }

        // Make the furthest room the exit
        RoomData exitRoom = rooms[0];

        foreach(RoomData room in rooms) {
            if(room.depth > exitRoom.depth) {
                exitRoom = room;
            }
        }

        exitRoom.type = "Exit";
    }

    public void PrintMap() {
        foreach(RoomData room in rooms) {
            Debug.Log(
                "Room " + room.id +
                " [" + room.type + "] -> " +
                string.Join(", ", room.connections)
            );
        }
    }

    private void ConnectRooms(List<Room> physicalRooms) {
        foreach(RoomData room in rooms) {
            foreach(int neighborId in room.connections) {
                // Only process each connection once
                if(room.id >= neighborId) continue;

                RoomData neighbor = rooms[neighborId];

                int doorIndex =
                    room.connections.IndexOf(neighborId);

                int neighborDoorIndex =
                    neighbor.connections.IndexOf(room.id);

                Door first = physicalRooms[room.id]
                    .GetDoor(doorIndex);

                Door second = physicalRooms[neighborId]
                    .GetDoor(neighborDoorIndex);

                first.ConnectTo(second);
                second.ConnectTo(first);
            }
        }
    }
    private Room GetRoomPrefab(string type) {
        switch(type) {
            case "Start":
                return startRoomPrefab;

            case "Exit":
                return exitRoomPrefab;

            default:
                int index = Random.Range(0, combatRoomPrefabs.Length);
                return combatRoomPrefabs[index];
        }
    }
    public void BuildLevel(int level) {
        GenerateLevel(level);
        PrintMap();

        if(startRoomPrefab == null ||
        exitRoomPrefab == null ||
        combatRoomPrefabs == null ||
        combatRoomPrefabs.Length == 0) {
            return;
        }

        SpawnRooms();
    }

    private void SpawnRooms() {
        // Remove rooms from the previous level
        foreach(Room room in physicalRooms) {
            room.gameObject.SetActive(false);
            Destroy(room.gameObject);
        }

        physicalRooms.Clear();

        // Instantiate each generated room
        foreach(RoomData data in rooms) {
            Room prefab = GetRoomPrefab(data.type);

            Vector3 position = new Vector3(
                data.id * roomSpacing, 0f, 0f
            );

            Room room = Instantiate(
                prefab, position, Quaternion.identity, transform
            );

            room.name = data.type + "_" + data.id;
            room.Initialize(data);

            physicalRooms.Add(room);
        }
        // Connect teleport doors
        ConnectRooms(physicalRooms);
        // Spawn player
        SpawnPlayer();
    }

    private void SpawnPlayer() {
        if(player == null) return;

        Transform spawn = physicalRooms[0].PlayerSpawnPoint;

        if(spawn == null) {
            Debug.LogError("Missing player spawn point");
            return;
        }

        player.enabled = false;
        player.transform.position = spawn.position;
        player.enabled = true;
    }
}