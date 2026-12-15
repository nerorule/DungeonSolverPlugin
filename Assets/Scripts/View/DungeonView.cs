using System.Collections.Generic;
using UnityEngine;

namespace DungeonKeys
{
    /// <summary>
    /// Draws a Dungeon with plain sprites (no prefabs, no art assets needed).
    /// Rooms = squares, doors = stretched thin squares, locks = coloured squares on doors,
    /// keys = coloured diamonds in rooms. A key and its lock share a colour.
    /// </summary>
    public class DungeonView : MonoBehaviour
    {
        public float Spacing = 2.4f;

        static readonly Color[] Palette =
        {
            new Color(0.93f, 0.33f, 0.33f), new Color(0.35f, 0.60f, 1.00f), new Color(1.00f, 0.85f, 0.30f),
            new Color(0.85f, 0.45f, 0.95f), new Color(1.00f, 0.60f, 0.25f), new Color(0.30f, 0.90f, 0.90f),
            new Color(1.00f, 0.55f, 0.75f), new Color(0.60f, 0.90f, 0.30f),
        };
        public static Color ColorFor(int id) => Palette[((id % Palette.Length) + Palette.Length) % Palette.Length];

        static readonly Color StartColor = new Color(0.40f, 0.80f, 0.50f);
        static readonly Color ExitColor = new Color(0.95f, 0.75f, 0.20f);
        static readonly Color RoomColor = new Color(0.72f, 0.74f, 0.80f);
        static readonly Color DoorColor = new Color(0.45f, 0.47f, 0.52f);

        Sprite square;
        Material unlit;
        Font font;
        Transform root;
        Dungeon dungeon;
        readonly List<SpriteRenderer> roomBodies = new List<SpriteRenderer>();
        readonly List<Color> roomBase = new List<Color>();
        readonly List<SpriteRenderer> doorBars = new List<SpriteRenderer>();
        readonly List<Color> doorBase = new List<Color>();
        readonly List<Vector3> doorScale = new List<Vector3>();
        Transform token;

        public Transform Token => token;

        void EnsureResources()
        {
            if (square != null) return;
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var px = new Color32[16];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(px);
            tex.Apply();
            square = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            var sh = Shader.Find("Sprites/Default");   // unlit: works even with no 2D lights in the scene
            if (sh != null) unlit = new Material(sh);
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        public Vector3 WorldPos(int roomId)
        {
            var r = dungeon.Rooms[roomId];
            return new Vector3(r.X * Spacing, -r.Y * Spacing, 0f);
        }

        public Rect WorldBounds()
        {
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            foreach (var r in dungeon.Rooms)
            {
                var p = WorldPos(r.Id);
                minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x);
                minY = Mathf.Min(minY, p.y); maxY = Mathf.Max(maxY, p.y);
            }
            const float margin = 1.6f;
            return new Rect(minX - margin, minY - margin, maxX - minX + 2 * margin, maxY - minY + 2 * margin);
        }

        SpriteRenderer MakeSprite(string name, Transform parent, Color color, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = square;
            sr.color = color;
            sr.sortingOrder = order;
            if (unlit != null) sr.sharedMaterial = unlit;
            return sr;
        }

        void MakeLabel(Transform parent, string text, Vector3 localPos, float size, int order)
        {
            var go = new GameObject("Label " + text);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.font = font;
            tm.fontSize = 64;
            tm.characterSize = size;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = new Color(0.05f, 0.05f, 0.08f);
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = font.material;
            mr.sortingOrder = order;
        }

        public void Show(Dungeon d)
        {
            EnsureResources();
            if (root != null) Destroy(root.gameObject);
            dungeon = d;
            roomBodies.Clear(); roomBase.Clear(); doorBars.Clear(); doorBase.Clear(); doorScale.Clear();
            root = new GameObject("Dungeon " + d.Name).transform;
            root.SetParent(transform, false);

            // doors first (drawn underneath rooms)
            for (int i = 0; i < d.Doors.Count; i++)
            {
                var door = d.Doors[i];
                Vector3 a = WorldPos(door.A), b = WorldPos(door.B);
                Color c = door.IsLocked ? ColorFor(door.LockId) : DoorColor;
                var bar = MakeSprite($"Door {i} R{door.A}-R{door.B}", root, c, 0);
                bar.transform.position = (a + b) * 0.5f;
                float ang = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;
                bar.transform.rotation = Quaternion.Euler(0, 0, ang);
                var sc = new Vector3((b - a).magnitude, door.IsLocked ? 0.2f : 0.12f, 1f);
                bar.transform.localScale = sc;
                doorBars.Add(bar); doorBase.Add(c); doorScale.Add(sc);
            }

            // rooms, labels, key diamonds
            foreach (var r in d.Rooms)
            {
                var holder = new GameObject($"Room {r.Id}").transform;
                holder.SetParent(root, false);
                holder.position = WorldPos(r.Id);
                Color c = r.IsStart ? StartColor : r.IsExit ? ExitColor : RoomColor;
                var body = MakeSprite("Body", holder, c, 1);
                body.transform.localScale = new Vector3(0.95f, 0.95f, 1f);
                roomBodies.Add(body); roomBase.Add(c);
                string tag = r.IsStart ? $"R{r.Id}\nSTART" : r.IsExit ? $"R{r.Id}\nEXIT" : $"R{r.Id}";
                MakeLabel(holder, tag, new Vector3(0, -0.12f, 0), 0.085f, 4);

                if (r.KeyId >= 0)
                {
                    var key = MakeSprite("Key " + r.KeyId, holder, ColorFor(r.KeyId), 3);
                    key.transform.localPosition = new Vector3(0.42f, 0.42f, 0);
                    key.transform.localRotation = Quaternion.Euler(0, 0, 45);
                    key.transform.localScale = new Vector3(0.5f, 0.5f, 1f);
                    MakeLabel(holder, "K" + r.KeyId, new Vector3(0.42f, 0.42f, 0), 0.07f, 4);
                }
            }

            // lock squares on door midpoints
            for (int i = 0; i < d.Doors.Count; i++)
            {
                if (!d.Doors[i].IsLocked) continue;
                var holder = new GameObject($"Lock {d.Doors[i].LockId}").transform;
                holder.SetParent(root, false);
                holder.position = doorBars[i].transform.position;
                var sq = MakeSprite("Body", holder, ColorFor(d.Doors[i].LockId), 3);
                sq.transform.localScale = new Vector3(0.55f, 0.55f, 1f);
                MakeLabel(holder, "L" + d.Doors[i].LockId, Vector3.zero, 0.07f, 4);
            }

            var tk = MakeSprite("Player", root, new Color(0.15f, 0.9f, 1f), 6);
            tk.transform.localScale = new Vector3(0.38f, 0.38f, 1f);
            tk.transform.localRotation = Quaternion.Euler(0, 0, 45);
            token = tk.transform;
            token.position = WorldPos(d.StartId);
            token.gameObject.SetActive(false);
        }

        // ---------- highlighting ----------
        public void ClearHighlights()
        {
            for (int i = 0; i < roomBodies.Count; i++) roomBodies[i].color = roomBase[i];
            for (int i = 0; i < doorBars.Count; i++) { doorBars[i].color = doorBase[i]; doorBars[i].transform.localScale = doorScale[i]; }
            if (token != null) token.gameObject.SetActive(false);
        }

        public void HighlightRoom(int id, Color c)
        {
            if (id >= 0 && id < roomBodies.Count) roomBodies[id].color = c;
        }

        public void HighlightDoor(int index, Color c)
        {
            if (index < 0 || index >= doorBars.Count) return;
            doorBars[index].color = c;
            var s = doorScale[index];
            doorBars[index].transform.localScale = new Vector3(s.x, 0.3f, 1f);
        }

        public void ShowToken(int roomId)
        {
            token.gameObject.SetActive(true);
            token.position = WorldPos(roomId);
        }
    }
}
