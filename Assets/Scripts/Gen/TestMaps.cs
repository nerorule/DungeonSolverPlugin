namespace DungeonKeys
{
    /// <summary>Hand-built maps. Each is small enough to verify by eye.</summary>
    public static class TestMaps
    {
        static Dungeon Build(string name, int rooms, int start, int exit)
        {
            var d = new Dungeon { Name = name, StartId = start, ExitId = exit };
            for (int i = 0; i < rooms; i++) d.Rooms.Add(new Room { Id = i, X = i % 3, Y = i / 3 });
            d.Rooms[start].IsStart = true;
            d.Rooms[exit].IsExit = true;
            return d;
        }

        /// <summary>
        /// R0(start) - R1[Key0] =Lock0= R2 - R3(exit),  R0 - R4 dead end. Valid: key is found before its lock.
        /// </summary>
        public static Dungeon Valid5Room()
        {
            var d = Build("valid_5_room", 5, 0, 3);
            d.Rooms[1].KeyId = 0;
            d.Doors.Add(new Door(0, 1));
            d.Doors.Add(new Door(0, 4));
            d.Doors.Add(new Door(1, 2, 0));
            d.Doors.Add(new Door(2, 3));
            return d;
        }

        /// <summary>
        /// R0(start) - R1 =Lock0= R3(exit);  R1 - R2[Key0].
        /// The player must walk R0->R1->R2, get the key, then come BACK through R1 and open the door.
        /// A room-only BFS marks R1 visited the first time (no key) and never expands it again, so it fails.
        /// </summary>
        public static Dungeon RevisitCase()
        {
            var d = Build("revisit_case", 4, 0, 3);
            d.Rooms[2].KeyId = 0;
            d.Doors.Add(new Door(0, 1));
            d.Doors.Add(new Door(1, 2));
            d.Doors.Add(new Door(1, 3, 0));
            return d;
        }

        /// <summary>
        /// DEFECT A. R0(start) - R1 =Lock0= R2[Key0] - R3(exit).
        /// Key 0 sits in R2, which is only reachable by crossing Lock 0. Nothing can ever open it.
        /// </summary>
        public static Dungeon TrappedKey()
        {
            var d = Build("trapped_key", 5, 0, 3);
            d.Rooms[2].KeyId = 0;
            d.Doors.Add(new Door(0, 1));
            d.Doors.Add(new Door(0, 4));
            d.Doors.Add(new Door(1, 2, 0));
            d.Doors.Add(new Door(2, 3));
            return d;
        }

        /// <summary>
        /// DEFECT B. Same as Valid5Room plus an open side route R0 - R4 - R3.
        /// The map is solvable, but Lock 0 gates nothing because R4 leads straight to the exit.
        /// </summary>
        public static Dungeon BypassableLock()
        {
            var d = Build("bypassable_lock", 5, 0, 3);
            d.Rooms[1].KeyId = 0;
            d.Doors.Add(new Door(0, 1));
            d.Doors.Add(new Door(0, 4));
            d.Doors.Add(new Door(1, 2, 0));
            d.Doors.Add(new Door(2, 3));
            d.Doors.Add(new Door(4, 3));   // the bypass
            return d;
        }

        public static Dungeon[] All() => new[] { Valid5Room(), RevisitCase(), TrappedKey(), BypassableLock() };
    }
}
