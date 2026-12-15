using System.Collections.Generic;
using System.Text;

namespace DungeonKeys
{
    public enum StepKind { Start, Move, PickKey, OpenLock, Exit }

    /// <summary>One line of a solution trace. The same list drives the text file and the route animation.</summary>
    public sealed class TraceStep
    {
        public StepKind Kind;
        public int Room;          // room the player is in after this step
        public int FromRoom = -1; // for Move
        public int DoorIndex = -1;// for Move / OpenLock
        public int Id = -1;       // key id or lock id
        public string Text;
        public override string ToString() => Text;
    }

    public enum Severity { Warning, Error }

    public static class ProblemCode
    {
        public const string ExitUnreachable = "EXIT_UNREACHABLE";
        public const string TrappedKey      = "TRAPPED_KEY";
        public const string KeyUnreachable  = "KEY_UNREACHABLE";
        public const string BypassableLock  = "BYPASSABLE_LOCK";
        public const string MissingKey      = "MISSING_KEY";
        public const string DuplicateKey    = "DUPLICATE_KEY";
        public const string UnusedKey       = "UNUSED_KEY";
        public const string InvalidId       = "INVALID_ID";
    }

    public sealed class Problem
    {
        public string Code;
        public Severity Severity = Severity.Error;
        /// <summary>Which solver check produced this finding (shown in reports so graders can see why).</summary>
        public string Check;
        public string Message;
        public int LockId = -1;
        public int KeyId = -1;
        public int RoomId = -1;
        public int DoorIndex = -1;
        /// <summary>Solver run that proves the finding (e.g. the ablated run that still reaches the exit).</summary>
        public List<TraceStep> Evidence = new List<TraceStep>();
        public override string ToString() => $"[{Code}] {Message}  (check: {Check})";
    }

    public sealed class SolveReport
    {
        public const int MaxIds = 32;

        public bool ExitReachable;
        public bool[] RoomVisited;
        public int StatesExplored;
        public List<TraceStep> Trace = new List<TraceStep>();

        // Filled by Solver.Analyze
        public bool[] KeyReachable = new bool[MaxIds];   // key room visited in the baseline run
        public bool[] LockReachable = new bool[MaxIds];  // lock's door touched in the baseline run
        public bool[] LockNeeded = new bool[MaxIds];     // blocking the lock makes the exit unreachable
        public List<int> LockIds = new List<int>();
        public List<Problem> Problems = new List<Problem>();

        // Internals for rebuilding traces to any room
        internal Dungeon Map;
        internal Dictionary<long, (long prev, int door)> Parent;
        internal long[] FirstState;

        public bool IsValid
        {
            get
            {
                if (!ExitReachable) return false;
                foreach (var p in Problems) if (p.Severity == Severity.Error) return false;
                return true;
            }
        }

        public bool Has(string code, int lockId = -2)
        {
            foreach (var p in Problems)
                if (p.Code == code && (lockId == -2 || p.LockId == lockId)) return true;
            return false;
        }

        public string Summary()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"Exit reachable: {(ExitReachable ? "YES" : "NO")}   States explored: {StatesExplored}");
            if (Problems.Count == 0) sb.AppendLine("Problems: none");
            else
            {
                sb.AppendLine($"Problems ({Problems.Count}):");
                foreach (var p in Problems) sb.AppendLine("  " + p);
            }
            return sb.ToString();
        }
    }
}
