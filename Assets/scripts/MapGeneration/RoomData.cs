using System.Collections.Generic;

public class RoomData {
    public int id;
    public int depth;
    public string type;
    public List<int> connections;

    public RoomData(int id, int depth, string type) {
        this.id = id;
        this.depth = depth;
        this.type = type;
        connections = new List<int>();
    }
}