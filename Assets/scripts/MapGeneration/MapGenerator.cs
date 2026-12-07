
using System.Collections.Generic;
using UnityEngine;
using Unity.AI.Navigation;
using TMPro;

// Generates the logical room graph first, then builds a playable Unity level from it.
public class MapGenerator : MonoBehaviour {
    [SerializeField] private int level = 1;

    [Header("Room Prefabs")]
    [SerializeField] private Room startRoomPrefab;
    [SerializeField] private Room exitRoomPrefab;
    [SerializeField] private Room[] combatRoomPrefabs;

    [SerializeField] private float roomSpacing = 50f;
    [SerializeField] private CharacterController player;

    [SerializeField] private Minimap minimap;
    [SerializeField] private WaveManager waveManager;
    [SerializeField] private NavMeshSurface navMeshSurface;
    [SerializeField] private TMP_Text dayText;
    [SerializeField] private PlayerHealth playerHealth;

    public int CurrentLevel => level;

    // Keep the instantiated rooms separate from the graph data. Room IDs index both lists.
    private List<Room> physicalRooms = new List<Room>();
    private List<RoomData> rooms = new List<RoomData>();

    public IReadOnlyList<RoomData> Rooms => rooms;

    // Track prefab usage across the whole run and within each day to reduce repetition.
    private HashSet<Room> usedRoomsThisRun = new HashSet<Room>();
    private HashSet<Room> usedRoomsThisLevel = new HashSet<Room>();

    private static readonly Vector2Int[] directions = {
        Vector2Int.up,
        Vector2Int.down,
        Vector2Int.right,
        Vector2Int.left
    };

    void Start() {
        if(playerHealth == null && player != null) {
            playerHealth = player.GetComponentInChildren<PlayerHealth>();
        }

        if(playerHealth == null) {
            Debug.LogError("PlayerHealth component not found!");
        }

        BuildLevel(level);
    }

    // -------------------------
    // Map Generation
    // -------------------------

    public void GenerateLevel(int level) {
        level = Mathf.Clamp(level, 1, 5);
        // Increase the number of rooms each day, from four on day one to eight on day five.
        int roomCount = 3 + level;

        // Randomly decide whether to attempt a cycle
        bool wantCycle = level > 1 && Random.value < 0.6f;

        // Limit regeneration attempts so optional loops cannot stall level generation.
        int maxAttempts = wantCycle ? 20 : 1;

        for(int attempt = 0; attempt < maxAttempts; attempt++) {
            rooms.Clear();

            // Use a logical 2D grid for the layout, starting at the origin.
            List<Vector2Int> path = new List<Vector2Int>();
            path.Add(Vector2Int.zero);

            // Generate a connected grid path
            if(!GeneratePath(path, roomCount)) {
                continue;
            }

            // Create room data
            for(int i = 0; i < roomCount; i++) {
                string type = "Combat";

                if(i == 0) {
                    type = "Start";
                }
                else if(i == roomCount - 1) {
                    type = "Exit";
                }

                rooms.Add(new RoomData(
                    i, i, type, path[i]
                ));
            }

            // The main path connects every room before optional shortcuts are considered.
            // Connect the main path
            for(int i = 0; i < roomCount - 1; i++) {
                AddConnection(i, i + 1);
            }

            // Attempt to create additional routes
            int addedConnections = 0;

            if(wantCycle) {
                addedConnections = AddExtraConnections(level);
            }

            UpdateDepths();

            if(!wantCycle || addedConnections > 0) {
                break;
            }
        }
    }

    // Generate a randomized path without overlapping rooms
    private bool GeneratePath(
        List<Vector2Int> path, int roomCount
    ) {
        // Base case: the recursive search has placed every required room.
        if(path.Count == roomCount) {
            return true;
        }

        Vector2Int current = path[path.Count - 1];

        // Randomize the first direction, then try all four directions in cyclic order.
        int start = Random.Range(0, directions.Length);

        for(int i = 0; i < directions.Length; i++) {
            int index = (start + i) % directions.Length;

            Vector2Int next = current + directions[index];

            // Cannot place two rooms in the same cell
            if(path.Contains(next)) continue;

            path.Add(next);

            // Recursively extend the path. If it fails, remove the last cell and try another direction.
            if(GeneratePath(path, roomCount)) {
                return true;
            }

            // Backtrack if the path gets stuck
            path.RemoveAt(path.Count - 1);
        }

        return false;
    }

    // Each edge is stored in both adjacency lists because doors can be traversed in both directions.
    private void AddConnection(int first, int second) {
        rooms[first].connections.Add(second);
        rooms[second].connections.Add(first);
    }

    private void RemoveConnection(int first, int second) {
        rooms[first].connections.Remove(second);
        rooms[second].connections.Remove(first);
    }

    // Match graph degree limits to the number of doors available on each room type.
    private int GetDoorLimit(RoomData room) {
        switch(room.type) {
            case "Start":
                return 3;

            case "Exit":
                return 1;

            default:
                return 4;
        }
    }

    // Create additional connections between adjacent rooms
    private int AddExtraConnections(int level) {
        // Collect potential extra edges once, without considering the same unordered pair twice.
        List<Vector2Int> candidates = new List<Vector2Int>();

        for(int i = 0; i < rooms.Count; i++) {
            for(int j = i + 1; j < rooms.Count; j++) {
                RoomData first = rooms[i];
                RoomData second = rooms[j];

                // Exit must only have one door
                if(first.type == "Exit" ||
                   second.type == "Exit") {
                    continue;
                }

                // Skip existing connections
                if(first.connections.Contains(j)) {
                    continue;
                }

                Vector2Int difference =
                    first.gridPosition - second.gridPosition;

                // Manhattan distance of one means the rooms share a side, not just a corner.
                int distance =
                    Mathf.Abs(difference.x) +
                    Mathf.Abs(difference.y);

                // Only connect adjacent grid cells
                if(distance == 1) {
                    candidates.Add(new Vector2Int(i, j));
                }
            }
        }

        // Choose a random target number of extra edges; later days may have more alternate routes.
        int target = Random.Range(1, level + 1);
        int added = 0;

        while(added < target && candidates.Count > 0) {
            int index = Random.Range(0, candidates.Count);

            Vector2Int pair = candidates[index];
            candidates.RemoveAt(index);

            RoomData first = rooms[pair.x];
            RoomData second = rooms[pair.y];

            if(first.connections.Count >= GetDoorLimit(first) ||
               second.connections.Count >= GetDoorLimit(second)) {
                continue;
            }

            // Tentatively add this shortcut. Roll it back if the shortest-path restrictions fail.
            AddConnection(first.id, second.id);

            // Ensure exit remains among the furthest rooms
            if(!UpdateDepths()) {
                RemoveConnection(first.id, second.id);
                continue;
            }

            added++;
        }

        UpdateDepths();

        return added;
    }

    // Calculate shortest distances using BFS
    private bool UpdateDepths() {
        foreach(RoomData room in rooms) {
            // Use -1 as the unvisited marker for breadth-first search.
            room.depth = -1;
        }

        // BFS uses a FIFO queue to visit rooms in order of increasing distance from the start.
        Queue<int> queue = new Queue<int>();

        rooms[0].depth = 0;
        queue.Enqueue(0);

        while(queue.Count > 0) {
            RoomData current = rooms[queue.Dequeue()];

            foreach(int id in current.connections) {
                if(rooms[id].depth != -1) continue;

                // The first visit gives the shortest distance in an unweighted graph, measured in doors.
                rooms[id].depth = current.depth + 1;
                queue.Enqueue(id);
            }
        }

        // Validate shortest routes, not just the original generated path, after adding shortcuts.
        int exitDepth = rooms[rooms.Count - 1].depth;

        // Require at least two combat rooms before the exit
        if(exitDepth < 3) {
            return false;
        }

        // Exit must be strictly further than every other room
        foreach(RoomData room in rooms) {
            if(room.type == "Exit") continue;

            if(room.depth == -1 || room.depth >= exitDepth) {
                return false;
            }
        }

        return true;
    }

    // -------------------------
    // Door Connections
    // -------------------------

    // Convert logical grid directions into the matching named doors on room prefabs.
    private string GetDoorName(Vector2Int direction) {
        if(direction == Vector2Int.up) {
            return "NorthDoor";
        }

        if(direction == Vector2Int.down) {
            return "SouthDoor";
        }

        if(direction == Vector2Int.right) {
            return "EastDoor";
        }

        if(direction == Vector2Int.left) {
            return "WestDoor";
        }

        return null;
    }

    private bool ConnectRooms(List<Room> physicalRooms) {
        foreach(RoomData room in rooms) {
            foreach(int neighborId in room.connections) {
                // Only process each connection once
                if(room.id >= neighborId) continue;

                RoomData neighbor = rooms[neighborId];

                Vector2Int direction =
                    neighbor.gridPosition - room.gridPosition;

                string firstDoorName = GetDoorName(direction);
                // The neighboring room uses the opposite-facing door for the same connection.
                string secondDoorName = GetDoorName(-direction);

                Door first = physicalRooms[room.id]
                    .GetDoor(firstDoorName);

                Door second = physicalRooms[neighborId]
                    .GetDoor(secondDoorName);

                if(first == null || second == null) {
                    Debug.LogError(
                        $"Missing door between Room {room.id} " +
                        $"and Room {neighborId}"
                    );

                    return false;
                }

                // Link both door objects and activate only the doors used by the generated graph.
                first.ConnectTo(second);
                second.ConnectTo(first);

                first.gameObject.SetActive(true);
                second.gameObject.SetActive(true);
            }
        }

        return true;
    }

    // -------------------------
    // Physical Room Generation
    // -------------------------

    private Room GetRoomPrefab(string type) {
        switch(type) {
            case "Start":
                return startRoomPrefab;

            case "Exit":
                return exitRoomPrefab;

            default:
                return GetCombatRoomPrefab();
        }
    }

    private Room GetCombatRoomPrefab() {
        List<Room> candidates = new List<Room>();

        // Prioritize rooms that have not appeared this run
        foreach(Room prefab in combatRoomPrefabs) {
            if(!usedRoomsThisRun.Contains(prefab)) {
                candidates.Add(prefab);
            }
        }

        // Once every room has appeared, avoid repeats within this level
        if(candidates.Count == 0) {
            foreach(Room prefab in combatRoomPrefabs) {
                if(!usedRoomsThisLevel.Contains(prefab)) {
                    candidates.Add(prefab);
                }
            }
        }

        // Allow repeats only when there are not enough unique prefabs
        if(candidates.Count == 0) {
            candidates.AddRange(combatRoomPrefabs);
        }

        // Randomly select from the best available pool after filtering out repeated room designs.
        Room selected = candidates[
            Random.Range(0, candidates.Count)
        ];

        usedRoomsThisRun.Add(selected);
        usedRoomsThisLevel.Add(selected);

        return selected;
    }

    public void BuildLevel(int level) {
        this.level = Mathf.Clamp(level, 1, 5);

        if(startRoomPrefab == null ||
           exitRoomPrefab == null ||
           combatRoomPrefabs == null ||
           combatRoomPrefabs.Length == 0) {
            Debug.LogError("Missing room prefabs");
            return;
        }

        foreach(Room prefab in combatRoomPrefabs) {
            if(prefab == null) {
                Debug.LogError("Missing combat room prefab");
                return;
            }
        }

        // Finish the abstract layout before creating physical objects or building navigation.
        GenerateLevel(this.level);
        PrintMap();

        if(rooms.Count == 0) {
            Debug.LogError("Map generation failed");
            return;
        }

        SpawnRooms();

        // Update the current day
        if(dayText != null) {
            dayText.text = $"Day {this.level}/5";
        }

        // Recover health upon entering the new starting room
        playerHealth?.EnterRoom(this.level, 0);
    }

    private void SpawnRooms() {
        // Remove previous rooms
        foreach(Room room in physicalRooms) {
            // Deactivate old rooms immediately because Destroy is deferred until the end of the frame.
            room.gameObject.SetActive(false);
            Destroy(room.gameObject);
        }

        physicalRooms.Clear();

        usedRoomsThisLevel.Clear();

        if(level == 1) {
            usedRoomsThisRun.Clear();
        }

        // Instantiate generated rooms
        foreach(RoomData data in rooms) {
            Room prefab = GetRoomPrefab(data.type);

            Debug.Log(
                $"Day {level} | Room {data.id}: {prefab.name}"
            );

            // Space physical rooms along the X axis rather than using their logical grid coordinates.
            // Door teleportation preserves the logical layout while preventing rooms from overlapping.
            Vector3 position = new Vector3(
                data.id * roomSpacing, 0f, 0f
            );

            Room room = Instantiate(
                prefab, position,
                Quaternion.identity, transform
            );

            room.name = data.type + "_" + data.id;

            // Attach the graph data to the room instance before connecting its doors.
            room.Initialize(data);
            room.gameObject.SetActive(true);

            physicalRooms.Add(room);
        }

        if(!ConnectRooms(physicalRooms)) {
            return;
        }

        // Build navigation for the newly generated rooms
        if(navMeshSurface != null) {
            // Synchronize the new room transforms before rebuilding navigation for the generated geometry.
            Physics.SyncTransforms();
            navMeshSurface.BuildNavMesh();
        }

        SpawnPlayer();

        if(minimap != null) {
            minimap.BuildMap(Rooms);
        }
        else {
            Debug.LogWarning("Missing minimap reference");
        }
    }

    private void SpawnPlayer() {
        if(player == null) {
            Debug.LogError("Missing player reference");
            return;
        }

        Transform spawn = physicalRooms[0].PlayerSpawnPoint;

        if(spawn == null) {
            Debug.LogError("Missing player spawn point");
            return;
        }

        // Temporarily disable the CharacterController to reposition the player directly at the spawn point.
        player.enabled = false;
        player.transform.position = spawn.position;
        player.enabled = true;

        Debug.Log(
            $"[Spawn] Level {level} | " +
            $"Room: {physicalRooms[0].name} | " +
            $"Position: {player.transform.position}"
        );
    }

    // A room transition updates exploration UI, health recovery, and combat through one entry point.
    public void EnterRoom(int roomId) {
        if(roomId < 0 || roomId >= physicalRooms.Count) {
            return;
        }

        // Update the minimap
        if(minimap != null) {
            minimap.EnterRoom(roomId);
        }

        // Recover health when visiting a new room
        if(playerHealth != null) {
            playerHealth.EnterRoom(level, roomId);
        }
        else {
            Debug.LogError("PlayerHealth reference is missing!");
        }

        // Start combat when entering an uncleared combat room
        if(waveManager != null && player != null) {
            Room room = physicalRooms[roomId];

            if(room.data.type == "Combat" && !room.CombatCleared) {
                waveManager.BeginRoomWave(
                    room, player.transform, level
                );
            }
        }
    }

    // -------------------------
    // Debugging
    // -------------------------

    public void PrintMap() {
        foreach(RoomData room in rooms) {
            Debug.Log(
                $"Room {room.id} [{room.type}] " +
                $"at {room.gridPosition} " +
                $"Depth: {room.depth} -> " +
                string.Join(", ", room.connections)
            );
        }
    }
}
