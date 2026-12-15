#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace DungeonKeys.EditorTools
{
    /// <summary>Tools > Dungeon Keys > Write Evidence Files : regenerates Traces/ and Traces/results.md at the project root.</summary>
    public static class EvidenceMenu
    {
        [MenuItem("Tools/Dungeon Keys/Write Evidence Files")]
        public static void Write()
        {
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Traces"));
            string summary = EvidenceBuilder.WriteAll(root);
            Debug.Log("Dungeon Keys evidence written to " + root + "\n" + summary);
            EditorUtility.RevealInFinder(root);
        }
    }
}
#endif
