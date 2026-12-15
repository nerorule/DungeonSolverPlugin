namespace DungeonKeys
{
    /// <summary>An undirected edge between two rooms. LockId -1 means the door is open.</summary>
    public sealed class Door
    {
        public int A, B;
        public int LockId = -1;
        /// <summary>True for edges added on top of the spanning tree (generator rule 1).</summary>
        public bool IsLoop;

        public Door(int a, int b, int lockId = -1, bool isLoop = false)
        {
            A = a < b ? a : b;   // canonical order so hashes and traces are stable
            B = a < b ? b : a;
            LockId = lockId;
            IsLoop = isLoop;
        }

        public bool IsLocked => LockId >= 0;
        public int Other(int room) => room == A ? B : A;
        public Door Clone() => (Door)MemberwiseClone();
    }
}
