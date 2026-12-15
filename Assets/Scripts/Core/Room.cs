namespace DungeonKeys
{
    /// <summary>A node in the dungeon graph. Pure data: no UnityEngine types.</summary>
    public sealed class Room
    {
        public int Id;
        /// <summary>Grid position, used only for drawing and for the generator's nearest-neighbour wiring.</summary>
        public int X, Y;
        /// <summary>Id of the key lying in this room, or -1 for none. A room holds at most one key.</summary>
        public int KeyId = -1;
        public bool IsStart, IsExit;

        public Room Clone() => (Room)MemberwiseClone();
    }
}
