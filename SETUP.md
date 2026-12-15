# Setup (about 2 minutes)

1. Create a Unity 6 project (2D URP template is fine) or open your existing one.
2. Copy `Assets/` from this zip into your project's `Assets/` folder (merge). Copy `Traces/` to the project root (next to `Assets/`).
3. Wait for compile. Open **Window > General > Test Runner > EditMode > Run All** (23 tests).
4. Open any scene and press **Play**. `UIController` adds itself automatically and builds the camera, Canvas, and buttons from code.
5. Regenerate evidence any time: menu **Tools > Dungeon Keys > Write Evidence Files** (writes `Traces/`).

Input System note: if your project uses only the new Input System, the controller adds `InputSystemUIInputModule` for you.

Folders: `Core/` and `Gen/` are pure C# (no UnityEngine, own .asmdef). `View/` and `Editor/` use Unity.
