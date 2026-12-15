using System.IO;
using System.Text;

namespace DungeonKeys
{
    public static class TraceWriter
    {
        /// <summary>Human-readable evidence file: header, map, verdict, problems, numbered trace.</summary>
        public static string Format(Dungeon d, SolveReport rep)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"map     = {d.Name}");
            sb.AppendLine($"seed    = {d.Seed}");
            sb.AppendLine($"hash    = {d.ComputeHash()}");
            sb.AppendLine($"verdict = {(rep.IsValid ? "VALID" : "INVALID")}");
            sb.AppendLine();
            sb.Append(d.ToText());
            sb.AppendLine();
            sb.Append(rep.Summary());
            sb.AppendLine();
            sb.AppendLine(rep.ExitReachable ? "Solution trace:" : "Solution trace: none (exit is unreachable)");
            for (int i = 0; i < rep.Trace.Count; i++) sb.AppendLine($"  {i + 1}. {rep.Trace[i].Text}");
            foreach (var p in rep.Problems)
            {
                if (p.Evidence == null || p.Evidence.Count == 0) continue;
                sb.AppendLine();
                sb.AppendLine($"Evidence for {p.Code}" + (p.LockId >= 0 ? $" (Lock {p.LockId})" : "") + ":");
                for (int i = 0; i < p.Evidence.Count; i++) sb.AppendLine($"  {i + 1}. {p.Evidence[i].Text}");
            }
            return sb.ToString();
        }

        public static void Write(string path, Dungeon d, SolveReport rep)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, Format(d, rep), new UTF8Encoding(false));
        }
    }
}
