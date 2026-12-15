namespace DungeonKeys
{
    public sealed class GenParams
    {
        public int RoomCount = 12;   // rule 1
        public int ExtraLoops = 2;   // rule 1
        public int LockCount = 3;    // rules 3-6 (the generator places up to this many)
        public int GridWidth = 5;
        public int GridHeight = 4;
    }
}
