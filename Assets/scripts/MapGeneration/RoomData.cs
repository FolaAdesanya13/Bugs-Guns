
using System.Collections.Generic;
using UnityEngine;

public class RoomData {
    public int id;
    public int depth;
    public string type;
    public Vector2Int gridPosition;
    public List<int> connections;

    public RoomData(int id, int depth, string type, Vector2Int gridPosition) {
        this.id = id;
        this.depth = depth;
        this.type = type;
        this.gridPosition = gridPosition;

        connections = new List<int>();
    }
}
