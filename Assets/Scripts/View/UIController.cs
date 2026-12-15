using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DungeonKeys
{
    /// <summary>
    /// The whole app in one component. It builds the camera setup, Canvas, buttons and report panel from code,
    /// so there is nothing to wire up: open any scene and press Play (a bootstrap adds this component automatically).
    /// </summary>
    public class UIController : MonoBehaviour
    {
        const float LeftWidth = 0.23f, RightStart = 0.70f;
        static readonly Color RouteGreen = new Color(0.35f, 0.90f, 0.45f);
        static readonly Color EvidenceOrange = new Color(1f, 0.60f, 0.20f);
        static readonly Color DefectRed = new Color(1f, 0.30f, 0.30f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (FindFirstObjectByType<UIController>() == null)
                new GameObject("DungeonKeysApp").AddComponent<UIController>();
        }

        DungeonView view;
        RouteAnimator animator;
        Camera cam;
        Font font;
        Text reportText;
        InputField seedInput;

        Dungeon current;
        SolveReport report;
        string playTitle = "";
        List<TraceStep> playSteps;
        int playShown;
        int lastW, lastH;

        // ------------------------------------------------------------ setup
        void Start()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            SetupCamera();
            SetupEventSystem();
            view = new GameObject("DungeonView").AddComponent<DungeonView>();
            animator = gameObject.AddComponent<RouteAnimator>();
            BuildUI();
            Generate(42);
        }

        void SetupCamera()
        {
            cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
            }
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.12f, 0.13f, 0.16f);
            cam.rect = new Rect(LeftWidth, 0f, RightStart - LeftWidth, 1f);
        }

        static void SetupEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
        }

        void Update()
        {
            if (view != null && current != null && (Screen.width != lastW || Screen.height != lastH)) FitCamera();
        }

        void FitCamera()
        {
            lastW = Screen.width; lastH = Screen.height;
            Rect b = view.WorldBounds();
            cam.transform.position = new Vector3(b.center.x, b.center.y, -10f);
            float aspect = Mathf.Max(0.1f, cam.pixelRect.width / Mathf.Max(1f, cam.pixelRect.height));
            cam.orthographicSize = Mathf.Max(b.height / 2f, b.width / (2f * aspect));
        }

        // ------------------------------------------------------------ actions
        void Generate(int seed)
        {
            Load(DungeonGenerator.Generate(seed));
            if (seedInput != null) seedInput.text = seed.ToString();
        }

        void OnGenerateClicked()
        {
            int seed;
            if (!int.TryParse(seedInput.text, out seed)) seed = 0;
            Generate(seed);
        }

        void OnRandomSeedClicked() => Generate(Random.Range(0, 1000000));

        void Load(Dungeon d)
        {
            animator.Stop();
            current = d;
            report = Solver.Analyze(d);
            view.Show(d);
            FitCamera();
            view.ClearHighlights();
            // Broken maps: mark the offending door / room straight away.
            foreach (var p in report.Problems)
            {
                if (p.Severity != Severity.Error) continue;
                view.HighlightDoor(p.DoorIndex, DefectRed);
                if (p.Code == ProblemCode.TrappedKey || p.Code == ProblemCode.KeyUnreachable) view.HighlightRoom(p.RoomId, DefectRed);
            }
            playSteps = null; playShown = 0; playTitle = "";
            RefreshReport();
        }

        void OnRevealRoute()
        {
            if (current == null) return;
            if (!report.ExitReachable)
            {
                playSteps = null;
                playTitle = "No route exists: the exit cannot be reached. Use \"Show defect evidence\" to see why.";
                RefreshReport();
                return;
            }
            Play(report.Trace, RouteGreen, "SOLUTION ROUTE");
        }

        void OnShowEvidence()
        {
            if (current == null) return;
            var p = report.Problems.Find(x => x.Evidence != null && x.Evidence.Count > 0);
            if (p == null)
            {
                playSteps = null;
                playTitle = "No defects found, so there is no evidence to show.";
                RefreshReport();
                return;
            }
            Play(p.Evidence, EvidenceOrange, "EVIDENCE for " + p.Code + (p.LockId >= 0 ? " (Lock " + p.LockId + ")" : ""));
        }

        void Play(List<TraceStep> steps, Color color, string title)
        {
            playSteps = steps; playTitle = title; playShown = 0;
            RefreshReport();
            animator.Play(steps, view, color, 0.55f, i => { playShown = i + 1; RefreshReport(); });
        }

        void OnWriteEvidence()
        {
#if UNITY_EDITOR
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Traces"));
            string msg = EvidenceBuilder.WriteAll(root);
            playSteps = null;
            playTitle = "Evidence written to " + root + "\n" + msg;
            RefreshReport();
#endif
        }

        // ------------------------------------------------------------ report text
        void RefreshReport()
        {
            var sb = new StringBuilder();
            sb.AppendLine("<b>MAP</b>  " + current.Name);
            sb.AppendLine("<b>SEED</b> " + current.Seed + "   <b>HASH</b> " + current.ComputeHash());
            sb.AppendLine(report.IsValid && report.Problems.Count == 0
                ? "<b>VERDICT</b> <color=#5be37a>VALID</color>"
                : "<b>VERDICT</b> <color=#ff6b6b>INVALID</color>");
            sb.AppendLine();
            sb.AppendLine("Exit reachable: " + (report.ExitReachable ? "YES" : "NO") + "   states explored: " + report.StatesExplored);
            if (report.Problems.Count == 0) sb.AppendLine("Problems: none");
            else
            {
                sb.AppendLine("<b>Problems</b>");
                foreach (var p in report.Problems)
                    sb.AppendLine("<color=#ff6b6b>[" + p.Code + "]</color> " + p.Message + "\n   <i>check: " + p.Check + "</i>");
            }
            sb.AppendLine();
            if (!string.IsNullOrEmpty(playTitle)) sb.AppendLine("<b>" + playTitle + "</b>");
            if (playSteps != null)
                for (int i = 0; i < playShown && i < playSteps.Count; i++)
                    sb.AppendLine((i + 1) + ". " + playSteps[i].Text);
            reportText.text = sb.ToString();
        }

        // ------------------------------------------------------------ UI construction
        void BuildUI()
        {
            var canvasGo = new GameObject("Canvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            // left panel
            var left = MakePanel(canvasGo.transform, "Left", new Vector2(0, 0), new Vector2(LeftWidth, 1));
            var vlg = left.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(14, 14, 14, 14);
            vlg.spacing = 8;
            vlg.childControlWidth = true; vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true; vlg.childForceExpandHeight = false;

            AddLabel(left, "Dungeon Keys & Locks", 28, FontStyle.Bold, 46);
            AddLabel(left, "Seed", 20, FontStyle.Normal, 26);
            seedInput = MakeInput(left, "42");
            AddButton(left, "Generate from seed", OnGenerateClicked, new Color(0.25f, 0.5f, 0.85f));
            AddButton(left, "Random seed", OnRandomSeedClicked, new Color(0.3f, 0.34f, 0.42f));
            AddButton(left, "Reveal route", OnRevealRoute, new Color(0.2f, 0.6f, 0.35f));
            AddButton(left, "Show defect evidence", OnShowEvidence, new Color(0.8f, 0.5f, 0.15f));
            AddLabel(left, "Hand-built maps", 20, FontStyle.Normal, 30);
            AddButton(left, "Valid 5-room", () => Load(TestMaps.Valid5Room()), new Color(0.3f, 0.34f, 0.42f));
            AddButton(left, "Revisit case", () => Load(TestMaps.RevisitCase()), new Color(0.3f, 0.34f, 0.42f));
            AddButton(left, "Key behind own lock", () => Load(TestMaps.TrappedKey()), new Color(0.7f, 0.25f, 0.25f));
            AddButton(left, "Bypassable lock", () => Load(TestMaps.BypassableLock()), new Color(0.7f, 0.25f, 0.25f));
#if UNITY_EDITOR
            AddButton(left, "Write evidence files", OnWriteEvidence, new Color(0.3f, 0.34f, 0.42f));
#endif

            // right panel
            var right = MakePanel(canvasGo.transform, "Right", new Vector2(RightStart, 0), new Vector2(1, 1));
            var tgo = new GameObject("Report");
            tgo.transform.SetParent(right, false);
            reportText = tgo.AddComponent<Text>();
            reportText.font = font;
            reportText.color = new Color(0.9f, 0.92f, 0.95f);
            reportText.supportRichText = true;
            reportText.alignment = TextAnchor.UpperLeft;
            reportText.horizontalOverflow = HorizontalWrapMode.Wrap;
            reportText.verticalOverflow = VerticalWrapMode.Truncate;
            reportText.resizeTextForBestFit = true;
            reportText.resizeTextMinSize = 12;
            reportText.resizeTextMaxSize = 24;
            var rt = reportText.rectTransform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(16, 16); rt.offsetMax = new Vector2(-16, -16);
        }

        RectTransform MakePanel(Transform parent, string name, Vector2 min, Vector2 max)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = new Color(0.09f, 0.10f, 0.12f, 1f);
            var rt = img.rectTransform;
            rt.anchorMin = min; rt.anchorMax = max;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        Text MakeText(Transform parent, string text, int size, FontStyle style, TextAnchor anchor)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = font; t.text = text; t.fontSize = size; t.fontStyle = style;
            t.alignment = anchor; t.color = Color.white;
            return t;
        }

        void AddLabel(Transform parent, string text, int size, FontStyle style, float height)
        {
            var t = MakeText(parent, text, size, style, TextAnchor.MiddleLeft);
            t.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
        }

        void AddButton(Transform parent, string label, UnityAction onClick, Color bg)
        {
            var go = new GameObject("Button " + label);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = bg;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(onClick);
            go.AddComponent<LayoutElement>().preferredHeight = 46;
            var t = MakeText(go.transform, label, 22, FontStyle.Normal, TextAnchor.MiddleCenter);
            var rt = t.rectTransform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        InputField MakeInput(Transform parent, string initial)
        {
            var go = new GameObject("SeedInput");
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = new Color(0.95f, 0.96f, 0.98f);
            go.AddComponent<LayoutElement>().preferredHeight = 44;
            var input = go.AddComponent<InputField>();

            var txt = MakeText(go.transform, "", 24, FontStyle.Normal, TextAnchor.MiddleLeft);
            txt.color = new Color(0.1f, 0.1f, 0.12f);
            Stretch(txt.rectTransform, 10, 6);
            var ph = MakeText(go.transform, "number, e.g. 42", 20, FontStyle.Italic, TextAnchor.MiddleLeft);
            ph.color = new Color(0.5f, 0.5f, 0.55f);
            Stretch(ph.rectTransform, 10, 6);

            input.textComponent = txt;
            input.placeholder = ph;
            input.contentType = InputField.ContentType.IntegerNumber;
            input.text = initial;
            return input;
        }

        static void Stretch(RectTransform rt, float padX, float padY)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padX, padY); rt.offsetMax = new Vector2(-padX, -padY);
        }
    }
}
