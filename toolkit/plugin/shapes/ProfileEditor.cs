// The window in which a player draws the outline of one end of a procedural part: drag corners, click the line for a new one, right-click one to
// remove it, and give each a rounding. Outlines can be saved under a name for other parts and craft.
using System.Collections.Generic;
using System.IO;
using KerbachEngineering.Shapes;
using UnityEngine;

namespace KerbachEngineering
{
    public static class ProfileEditor
    {
        const string Lock = "KerbachProfileEditor";
        const float Canvas = 340, Grip = 9;

        // name, outline: ready-made shapes to start from
        static readonly string[,] Presets =
        {
            { "Round", "0,-1,0 1,-1,1 1,1,1 0,1,0" },
            { "Box", "0,-1,0 1,-1,0 1,1,0 0,1,0" },
            { "Rounded box", "0,-1,0 1,-1,0.3 1,1,0.3 0,1,0" },
            { "Flat sides", "0,-1,0 1,-1,1 1,-0.3,0 1,0.3,0 1,1,1 0,1,0" },
            { "Flat floor", "0,-1,0 1,-1,1 1,1,0.25 0,1,0" },
            { "Egg", "0,-1,0 0.62,-1,1 1,0.3,1 0.8,1,1 0,1,0" },
            { "Six sides", "0,-1,0 0.5,-1,0 1,0,0 0.5,1,0 0,1,0" },
            { "Chined", "0,-1,0 0.45,-1,0.6 1,0.1,0 0.45,1,0.6 0,1,0" },
            { "Cabin", "0,-1,0 0.7,-1,0.25 1,0.1,0.15 1,1,0.1 0,1,0" },
            { "Boat, V bottom", "0,-1,0 1,-1,0 1,-0.2,0.3 0,1,0.15" },
            { "Boat, round bottom", "0,-1,0 1,-1,0 1,1,1 0,1,0" },
        };

        static KerbachProceduralFuselage target;
        static bool atFront, snap = true, dragging;
        static Outline outline;
        static int selected = -1;
        static Rect window = new Rect(120, 120, 590, 470);
        static Vector2 scroll;
        static string saveName = "";
        static List<KeyValuePair<string, string>> saved;
        static Texture2D white;

        static string SavedFile { get { return Path.Combine(KSPUtil.ApplicationRootPath, "GameData/KerbachEngineering/PluginData/profiles.cfg"); } }

        public static void Open(KerbachProceduralFuselage module, bool front)
        {
            target = module; atFront = front; outline = module.GetOutline(front); selected = -1; dragging = false;
            if (saved == null) Load();
        }

        public static void Close(KerbachProceduralFuselage module)
        {
            if (target != module) return;
            target = null;
            InputLockManager.RemoveControlLock(Lock);
        }

        static void Load()
        {
            saved = new List<KeyValuePair<string, string>>();
            ConfigNode file = File.Exists(SavedFile) ? ConfigNode.Load(SavedFile) : null;
            if (file == null) return;
            foreach (ConfigNode node in file.GetNodes("PROFILE"))
                if (node.HasValue("name") && Outline.Parse(node.GetValue("outline")) != null)
                    saved.Add(new KeyValuePair<string, string>(node.GetValue("name"), node.GetValue("outline")));
        }

        static void Save()
        {
            var file = new ConfigNode();
            foreach (KeyValuePair<string, string> profile in saved)
            {
                ConfigNode node = file.AddNode("PROFILE");
                node.AddValue("name", profile.Key); node.AddValue("outline", profile.Value);
            }
            Directory.CreateDirectory(Path.GetDirectoryName(SavedFile));
            file.Save(SavedFile);
        }

        /// <summary>Called from the part's OnGUI; draws only for the part whose outline is open.</summary>
        public static void Draw(KerbachProceduralFuselage module)
        {
            if (target != module) return;
            if (!HighLogic.LoadedSceneIsEditor) { Close(module); return; }
            GUI.skin = HighLogic.Skin;
            window = GUILayout.Window(module.GetInstanceID(), window, Window, (atFront ? "Front" : "Rear") + " profile", GUILayout.Width(590));
            // while the pointer is over the window, clicks must not reach the craft behind it
            if (window.Contains(Event.current.mousePosition) || dragging) InputLockManager.SetControlLock(ControlTypes.ALLBUTCAMERAS, Lock);
            else InputLockManager.RemoveControlLock(Lock);
        }

        static void Apply() { target.SetOutline(atFront, outline); }

        static void Window(int id)
        {
            GUILayout.BeginHorizontal();
            GUILayout.BeginVertical(GUILayout.Width(Canvas));
            Rect canvas = GUILayoutUtility.GetRect(Canvas, Canvas, GUILayout.Width(Canvas), GUILayout.Height(Canvas));
            DrawCanvas(canvas);
            GUILayout.Label("Drag a corner. Click the line for a new corner. Right-click a corner to remove it.");
            if (selected >= 0 && selected < outline.points.Count)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label("Rounding of this corner: " + Mathf.RoundToInt(outline.rounding[selected] * 100) + " %", GUILayout.Width(200));
                float r = Mathf.Round(GUILayout.HorizontalSlider(outline.rounding[selected], 0, 1) * 20) / 20;
                if (r != outline.rounding[selected]) { outline.rounding[selected] = r; Apply(); }
                GUILayout.EndHorizontal();
            }
            else GUILayout.Label("Click a corner to set its rounding.");
            Vector2 size = target.EndSize(atFront);
            if (outline.Crosses(size.x, size.y))
            {
                Color old = GUI.contentColor;
                GUI.contentColor = new Color(1, .4f, .3f);
                GUILayout.Label("The outline crosses itself. Move a corner until it doesn't.");
                GUI.contentColor = old;
            }
            GUILayout.EndVertical();

            GUILayout.BeginVertical();
            snap = GUILayout.Toggle(snap, "Snap to the grid");
            if (GUILayout.Button("Copy the other end")) { outline = target.GetOutline(!atFront); selected = -1; Apply(); }
            scroll = GUILayout.BeginScrollView(scroll, GUILayout.Height(270));
            GUILayout.Label("Start from");
            for (int i = 0; i < Presets.GetLength(0); i++)
                if (GUILayout.Button(Presets[i, 0])) { outline = Outline.Parse(Presets[i, 1]); selected = -1; Apply(); }
            if (saved.Count > 0) GUILayout.Label("Your profiles");
            for (int i = 0; i < saved.Count; i++)
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Button(saved[i].Key)) { outline = Outline.Parse(saved[i].Value); selected = -1; Apply(); }
                if (GUILayout.Button("X", GUILayout.Width(28))) { saved.RemoveAt(i); Save(); }
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
            GUILayout.Label("Save this profile as");
            GUILayout.BeginHorizontal();
            saveName = GUILayout.TextField(saveName, 30);
            if (GUILayout.Button("Save", GUILayout.Width(60)) && saveName.Trim().Length > 0)
            {
                saved.RemoveAll(p => p.Key == saveName.Trim());
                saved.Add(new KeyValuePair<string, string>(saveName.Trim(), outline.ToString()));
                Save();
            }
            GUILayout.EndHorizontal();
            if (GUILayout.Button("Close")) Close(target);
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
            GUI.DragWindow();
        }

        static void DrawCanvas(Rect canvas)
        {
            Vector2 size = target.EndSize(atFront), other = target.EndSize(!atFront);
            float scale = (Canvas - 30) / Mathf.Max(size.x, size.y, other.x, other.y);          // pixels per metre: both ends fit
            Vector2 middle = canvas.center;
            System.Func<Vector2, Vector2> toScreen = p => middle + new Vector2(p.x * size.x / 2, p.y * size.y / 2) * scale;
            System.Func<Vector2, Vector2> toOutline = p => new Vector2((p.x - middle.x) / scale / (size.x / 2), (p.y - middle.y) / scale / (size.y / 2));

            Event e = Event.current;
            int control = GUIUtility.GetControlID(FocusType.Passive);
            switch (e.GetTypeForControl(control))
            {
                case EventType.MouseDown:
                    if (!canvas.Contains(e.mousePosition)) break;
                    int hit = -1;
                    for (int i = 0; i < outline.points.Count; i++)
                        if ((toScreen(outline.points[i]) - e.mousePosition).magnitude <= Grip && (hit < 0 || (toScreen(outline.points[i]) - e.mousePosition).magnitude < (toScreen(outline.points[hit]) - e.mousePosition).magnitude)) hit = i;
                    if (e.button == 1)
                    {
                        if (hit > 0 && hit < outline.points.Count - 1 && outline.points.Count > 3)
                        {
                            outline.points.RemoveAt(hit); outline.rounding.RemoveAt(hit); selected = -1; Apply();
                        }
                    }
                    else if (e.button == 0)
                    {
                        if (hit < 0 && outline.points.Count < Outline.MaxPoints) hit = Insert(e.mousePosition, toScreen, toOutline, size);
                        selected = hit;
                        if (hit >= 0) { dragging = true; GUIUtility.hotControl = control; }
                    }
                    e.Use();
                    break;
                case EventType.MouseDrag:
                    if (!dragging || GUIUtility.hotControl != control) break;
                    Vector2 p = toOutline(e.mousePosition);
                    if (snap) p = new Vector2(Mathf.Round(p.x * 20) / 20, Mathf.Round(p.y * 20) / 20);
                    p = new Vector2(selected == 0 || selected == outline.points.Count - 1 ? 0 : Mathf.Clamp01(p.x), Mathf.Clamp(p.y, -1, 1));
                    if (p != outline.points[selected]) { outline.points[selected] = p; Apply(); }
                    e.Use();
                    break;
                case EventType.MouseUp:
                    if (GUIUtility.hotControl == control) { GUIUtility.hotControl = 0; e.Use(); }
                    dragging = false;
                    break;
                case EventType.Repaint:
                    GUI.Box(canvas, GUIContent.none);
                    for (int i = -10; i <= 10; i += 5)              // a grid at every half of the half width and height
                    {
                        Line(toScreen(new Vector2(i / 10f, -1)), toScreen(new Vector2(i / 10f, 1)), new Color(1, 1, 1, i == 0 ? .25f : .08f), 1);
                        Line(toScreen(new Vector2(-1, i / 10f)), toScreen(new Vector2(1, i / 10f)), new Color(1, 1, 1, i == 0 ? .25f : .08f), 1);
                    }
                    Trace(target.GetOutline(!atFront), other, middle, scale, new Color(.45f, .7f, 1, .45f), 1.5f);
                    for (int i = 0; i < outline.points.Count - 1; i++)
                        Line(toScreen(outline.points[i]), toScreen(outline.points[i + 1]), new Color(1, .8f, .2f, .35f), 1);
                    Trace(outline, size, middle, scale, Color.white, 2);
                    for (int i = 0; i < outline.points.Count; i++)
                    {
                        Vector2 at = toScreen(outline.points[i]);
                        Color old = GUI.color;
                        GUI.color = i == selected ? new Color(1, .8f, .2f) : Color.white;
                        GUI.DrawTexture(new Rect(at.x - 4, at.y - 4, 8, 8), White);
                        GUI.color = old;
                    }
                    GUI.Label(new Rect(canvas.x + 6, canvas.y + 4, 200, 20), "top");
                    GUI.Label(new Rect(canvas.x + 6, canvas.yMax - 24, 300, 20), "belly      blue: the other end");
                    break;
            }
        }

        // a new corner where the line was clicked: on the edge between two corners that passes closest
        static int Insert(Vector2 mouse, System.Func<Vector2, Vector2> toScreen, System.Func<Vector2, Vector2> toOutline, Vector2 size)
        {
            var line = new List<Vector2>();
            outline.Trace(size.x, size.y, line, new List<bool>(), new List<float>());
            float nearLine = float.MaxValue;
            for (int i = 0; i < line.Count - 1; i++)
                nearLine = Mathf.Min(nearLine, Distance(mouse, toScreen(new Vector2(line[i].x / (size.x / 2), line[i].y / (size.y / 2))), toScreen(new Vector2(line[i + 1].x / (size.x / 2), line[i + 1].y / (size.y / 2)))));
            int edge = -1; float nearEdge = float.MaxValue;
            for (int i = 0; i < outline.points.Count - 1; i++)
            {
                float d = Distance(mouse, toScreen(outline.points[i]), toScreen(outline.points[i + 1]));
                if (d < nearEdge) { nearEdge = d; edge = i; }
            }
            if (Mathf.Min(nearLine, nearEdge) > Grip || edge < 0) return -1;
            Vector2 p = toOutline(mouse);
            outline.points.Insert(edge + 1, new Vector2(Mathf.Clamp(p.x, .01f, 1), Mathf.Clamp(p.y, -1, 1)));
            outline.rounding.Insert(edge + 1, 0);
            Apply();
            return edge + 1;
        }

        static float Distance(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = ab.sqrMagnitude < 1e-9f ? 0 : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return (p - (a + ab * t)).magnitude;
        }

        static void Trace(Outline o, Vector2 size, Vector2 middle, float scale, Color color, float width)
        {
            var line = new List<Vector2>();
            o.Trace(size.x, size.y, line, new List<bool>(), new List<float>());
            for (int i = 0; i < line.Count - 1; i++)
            {
                Line(middle + line[i] * scale, middle + line[i + 1] * scale, color, width);
                Line(middle + new Vector2(-line[i].x, line[i].y) * scale, middle + new Vector2(-line[i + 1].x, line[i + 1].y) * scale, color, width);
            }
        }

        static Texture2D White
        {
            get
            {
                if (white == null) { white = new Texture2D(1, 1); white.SetPixel(0, 0, Color.white); white.Apply(); }
                return white;
            }
        }

        static void Line(Vector2 a, Vector2 b, Color color, float width)
        {
            Matrix4x4 matrix = GUI.matrix;
            Color old = GUI.color;
            GUI.color = color;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg, a);
            GUI.DrawTexture(new Rect(a.x, a.y - width / 2, (b - a).magnitude, width), White);
            GUI.matrix = matrix;
            GUI.color = old;
        }
    }
}
