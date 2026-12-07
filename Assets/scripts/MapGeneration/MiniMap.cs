using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Minimap : MonoBehaviour {
    [SerializeField] private RectTransform roomContainer;
    [SerializeField] private Image roomPrefab;
    [SerializeField] private float roomSpacing = 40f;

    // Store room icons by their unique room IDs.
    private Dictionary<int, Image> roomIcons =
        new Dictionary<int, Image>();

    // Each pair of room IDs represents an edge in the graph.
    private Dictionary<Vector2Int, Image> connectionIcons =
        new Dictionary<Vector2Int, Image>();

    // Separate visited rooms from discovered rooms so the map
    // gradually reveals itself as the player explores.
    private HashSet<int> visited = new HashSet<int>();
    private HashSet<int> discovered = new HashSet<int>();

    private IReadOnlyList<RoomData> rooms;

    // Generate the minimap directly from the procedural room graph.
    public void BuildMap(IReadOnlyList<RoomData> rooms) {
        ClearMap();

        this.rooms = rooms;

        foreach(RoomData room in rooms) {
            Image icon = Instantiate(roomPrefab, roomContainer);

            icon.name = "Room_" + room.id;

            // Rooms remain hidden until they are discovered.
            icon.gameObject.SetActive(false);

            roomIcons.Add(room.id, icon);
        }

        BuildConnections();
        EnterRoom(0);
    }

    public void EnterRoom(int roomId) {
        if(rooms == null) return;
        if(!roomIcons.ContainsKey(roomId)) return;

        visited.Add(roomId);
        discovered.Add(roomId);

        // Discover neighboring rooms without revealing the entire map.
        foreach(int neighborId in rooms[roomId].connections) {
            discovered.Add(neighborId);
        }

        Vector2Int currentPosition =
            rooms[roomId].gridPosition;

        foreach(RoomData room in rooms) {
            Image icon = roomIcons[room.id];

            icon.gameObject.SetActive(
                discovered.Contains(room.id)
            );

            // Calculate positions relative to the current room
            // so the player always remains at the center of the map.
            Vector2Int offset =
                room.gridPosition - currentPosition;

            // Rotate the grid coordinates by 90 degrees to match
            // the orientation of the rooms in the game.
            icon.rectTransform.anchoredPosition =
                new Vector2(-offset.y, offset.x)
                * roomSpacing;

            // Use color to communicate the player's location,
            // exploration progress, and different room types.
            if(room.id == roomId) {
                icon.color = Color.white;
            }
            else if(!visited.Contains(room.id)) {
                icon.color = new Color(0.3f, 0.3f, 0.3f);
            }
            else if(room.type == "Start") {
                icon.color = Color.green;
            }
            else if(room.type == "Exit") {
                icon.color = Color.red;
            }
            else {
                icon.color = Color.gray;
            }
        }

        UpdateConnections();
    }

    // Remove the previous map and exploration data
    // before generating a new level.
    private void ClearMap() {
        foreach(Image icon in roomIcons.Values) {
            icon.gameObject.SetActive(false);
            Destroy(icon.gameObject);
        }

        foreach(Image connection in connectionIcons.Values) {
            connection.gameObject.SetActive(false);
            Destroy(connection.gameObject);
        }

        roomIcons.Clear();
        connectionIcons.Clear();

        visited.Clear();
        discovered.Clear();
    }

    private void BuildConnections() {
        foreach(RoomData room in rooms) {
            foreach(int neighborId in room.connections) {
                // The graph is undirected, so each connection
                // appears twice in the adjacency lists.
                // Only create one visual connection per pair.
                if(room.id >= neighborId) continue;

                Image connection =
                    Instantiate(roomPrefab, roomContainer);

                connection.name =
                    $"Connection_{room.id}_{neighborId}";

                connection.color = Color.white;

                // Draw connections behind the room icons.
                connection.transform.SetAsFirstSibling();
                connection.gameObject.SetActive(false);

                Vector2Int pair =
                    new Vector2Int(room.id, neighborId);

                connectionIcons.Add(pair, connection);
            }
        }
    }

    private void UpdateConnections() {
        foreach(var entry in connectionIcons) {
            int first = entry.Key.x;
            int second = entry.Key.y;

            Image connection = entry.Value;

            // Reveal a connection when either of its rooms
            // has been visited by the player.
            bool visible =
                visited.Contains(first) ||
                visited.Contains(second);

            connection.gameObject.SetActive(visible);

            Vector2 start =
                roomIcons[first].rectTransform.anchoredPosition;

            Vector2 end =
                roomIcons[second].rectTransform.anchoredPosition;

            RectTransform rect = connection.rectTransform;

            // Place the connection at the midpoint of the two rooms.
            rect.anchoredPosition = (start + end) / 2f;

            // Determine the direction and length of the connection
            // using the coordinates of its endpoints.
            if(start.y == end.y) {
                rect.sizeDelta =
                    new Vector2(Mathf.Abs(end.x - start.x), 4f);
            }
            else {
                rect.sizeDelta =
                    new Vector2(4f, Mathf.Abs(end.y - start.y));
            }
        }
    }
}