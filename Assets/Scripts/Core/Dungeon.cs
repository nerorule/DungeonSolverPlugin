using System.Collections.Generic;
using System.Text;

namespace DungeonKeys
{
    /// <summary>
    /// Rooms are nodes, doors are edges. Locks sit on doors (Door.LockId),
    /// keys sit in rooms (Room.KeyId). A key with id k opens every lock with id k.
    /// </summary>
    public sealed class Dungeon
    {
        public string Name = "";
        public int Seed;
        public List<Room> Rooms = new List<Room>();
        public List<Door> Doors = new List<Door>();
        public int StartId, ExitId;

        public Room Start => Rooms[StartId];
        public Room Exit => Rooms[ExitId];

        public Dungeon Clone()
        {
            var c = new Dungeon { Name = Name, Seed = Seed, StartId = StartId, ExitId = ExitId };
            foreach (var r in Rooms) c.Rooms.Add(r.Clone());
            foreach (var d in Doors) c.Doors.Add(d.Clone());
            return c;
        }

        /// <summary>Door indices touching each room, in Doors order (deterministic).</summary>
        public List<int>[] BuildAdjacency()
        {
            var adj = new List<int>[Rooms.Count];
            for (int i = 0; i < adj.Length; i++) adj[i] = new List<int>();
            for (int i = 0; i < Doors.Count; i++)
            {
                adj[Doors[i].A].Add(i);
                adj[Doors[i].B].Add(i);
            }
            return adj;
        }

        public int FindLockDoor(int lockId)
        {
            for (int i = 0; i < Doors.Count; i++) if (Doors[i].LockId == lockId) return i;
            return -1;
        }

        public int FindKeyRoom(int keyId)
        {
            for (int i = 0; i < Rooms.Count; i++) if (Rooms[i].KeyId == keyId) return i;
            return -1;
        }

        /// <summary>
        /// 64-bit FNV-1a over every structural field, in list order. Equal hashes mean identical maps.
        /// Name and Seed are deliberately excluded: the hash describes the map itself.
        /// </summary>
        public string ComputeHash()
        {
            unchecked
            {
                ulong h = 14695981039346656037UL;
                void Mix(int v)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        h ^= (byte)(v >> (i * 8));
                        h *= 1099511628211UL;
                    }
                }
                Mix(Rooms.Count); Mix(Doors.Count); Mix(StartId); Mix(ExitId);
                foreach (var r in Rooms) { Mix(r.Id); Mix(r.X); Mix(r.Y); Mix(r.KeyId); Mix(r.IsStart ? 1 : 0); Mix(r.IsExit ? 1 : 0); }
                foreach (var d in Doors) { Mix(d.A); Mix(d.B); Mix(d.LockId); }
                return h.ToString("x16");
            }
        }

        /// <summary>Stable, diff-friendly text form of the map (used in traces).</summary>
        public string ToText()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"Rooms ({Rooms.Count}):");
            foreach (var r in Rooms)
            {
                sb.Append($"  R{r.Id} at ({r.X},{r.Y})");
                if (r.IsStart) sb.Append("  START");
                if (r.IsExit) sb.Append("  EXIT");
                if (r.KeyId >= 0) sb.Append($"  holds Key {r.KeyId}");
                sb.AppendLine();
            }
            sb.AppendLine($"Doors ({Doors.Count}):");
            foreach (var d in Doors)
                sb.AppendLine($"  R{d.A} - R{d.B}" + (d.IsLocked ? $"  LOCK {d.LockId}" : ""));
            return sb.ToString();
        }
    }
}
