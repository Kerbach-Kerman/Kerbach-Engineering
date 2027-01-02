// The window in which a part is designed: a drawing with clickable pieces, one tab for each component, the tab's choices, dials that show what the last change
// did, and what isn't researched. Knows nothing about engines: the family (DesignFamily.cs) says what there is to choose, the host functions reach the craft.
// The layout is the user's, from the mock-up: don't move things about.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using KerbachEngineering.Design;
using UnityEngine;

namespace KerbachEngineering
{
    public class DesignerWindow
    {
        const float Wide = 660, Pad = 12, Inner = Wide - 2 * Pad, SketchHigh = 236, TabHigh = 27, DialHigh = 60, LowDial = 42, BarHigh = 20, Gap = 5, Button = 27, Tall = 43;
        static readonly Rect SidePlace = new Rect(14, 30, 400, 176), FrontPlace = new Rect(432, 22, 192, 190);
        const string Orange = "#ff9955";
        static readonly CultureInfo Plain = CultureInfo.InvariantCulture;

        float BodyHigh { get { return family.High; } }
        float DialsHigh { get { return dials.Count > 10 ? 2 * LowDial + 4 : DialHigh; } }
        float Label { get { return family.NameWide; } }

        // the host's
        public DesignFamily family;
        public Func<string> now;                                // the design on the craft, or null
        public Func<string, string> take;                       // puts another one there; returns null or why it can't be done
        public string action; public Func<string> act;          // one more button beside the presets, for the whole part; returns what went wrong, or null
        public Func<string, string, string> stuck;              // key, value: why the craft is in the way of this choice, or null
        public Func<string, string> locked;                     // a part's name: why it can't be had yet, or null
        public Action undo, readyMade;
        public Func<List<string>> presets;                      // names
        public Action<string, string> save;                     // name, design
        public Action<string> delete;

        public bool open, small;
        public string message = "", tab;
        public int changes;                                     // since the window opened: so many steps the Undo button takes back

        readonly int id;
        readonly string inputLock;
        Rect window = new Rect(140, 80, Wide, 700);
        Vector2 put, scroll;
        bool listing, naming, wrong;                            // wrong: the list of faults is open
        float rowsHigh; string rowsOf; Vector2 rolled;          // the open tab's rows: their height, and how far they are scrolled
        int seen = -1; List<RoomBar> bars; List<Trouble> troubles;
        string presetName = "", typed = "";
        int era = Catalog.All;
        List<Dial> before;                                      // the figures ahead of the last change
        string dragged;                                         // the slider in hand
        string explained;                                       // key and value of a refused choice that was clicked
        string wanted; bool goBack, goReady;                    // done in Update, outside the drawing

        // worked out anew only when the design changes
        string design; List<DesignTab> tabs; List<Dial> dials; string warning;
        Texture2D paper; string painted; Sketch sketch; Fit side, front;

        public DesignerWindow(int id, string inputLock) { this.id = id; this.inputLock = inputLock; }

        public Rect Place { get { return window; } set { window.position = value.position; } }
        public void Open() { PartsList.Beside(id, ref window, ref put); if (!open) changes = 0; open = true; message = ""; if (tab == null) tab = family.FirstTab; }
        public void Close() { open = false; naming = false; InputLockManager.RemoveControlLock(inputLock); if (GUIUtility.keyboardControl != 0) GUIUtility.keyboardControl = 0; }
        public void Forget() { if (paper != null) UnityEngine.Object.Destroy(paper); paper = null; painted = null; design = null; reasons.Clear(); }

        /// <summary>Every frame: what was clicked while drawing.</summary>
        public void Update()
        {
            if (!open) return;
            if (dragged != null && !Input.GetMouseButton(0)) dragged = null;
            if (goReady) { goReady = false; readyMade(); return; }
            if (goBack) { goBack = false; before = dials; changes--; message = ""; undo(); return; }
            if (wanted == null) return;
            string to = wanted; wanted = null;
            if (to == now()) return;
            message = take(to) ?? "";
        }

        // ---- choices

        string Get(string key) { return family.Get(design, key); }

        void Choose(string key, string value) { explained = null; Change(family.Set(wanted ?? design, key, value), null); }

        void Change(string to, string slider)
        {
            if (to == design) return;
            if (slider == null || slider != dragged) { before = dials; changes++; }        // one drag is one change
            dragged = slider; wanted = to;
        }

        readonly Dictionary<string, string> reasons = new Dictionary<string, string>();
        float asked = -1;
        string Locked(Option option)
        {
            if (option == null || option.part == null) return null;
            if (Time.realtimeSinceStartup - asked > 1) { asked = Time.realtimeSinceStartup; reasons.Clear(); }          // research may change while the window is open
            string why;
            if (!reasons.TryGetValue(option.part, out why)) reasons[option.part] = why = locked(option.part);
            return why;
        }

        struct Missing { public DesignTab tab; public Row row; public Option option; public string why; }

        static List<Missing> Unresearched(List<DesignTab> tabs, Func<string, string> get, Func<Option, string> why)
        {
            var list = new List<Missing>();
            foreach (DesignTab t in tabs) foreach (Row row in t.rows)
            {
                if (row.options == null) continue;
                string value = get(row.key); Option option = row.options.Find(o => o.value == value);
                if (why(option) != null) list.Add(new Missing { tab = t, row = row, option = option, why = why(option) });
            }
            return list;
        }

        /// <summary>Every choice that can't be had yet becomes the best one below it that can, or the first.</summary>
        public string Swapped(string from)
        {
            for (int i = 0; i < 20; i++)
            {
                string at = from; bool changed = false;
                foreach (Missing m in Unresearched(family.Tabs(at), key => family.Get(at, key), Locked))
                {
                    int place = m.row.options.IndexOf(m.option);
                    List<Option> can = m.row.options.FindAll(o => o.off == null && Locked(o) == null);
                    if (can.Count == 0) continue;
                    from = family.Set(at, m.row.key, (can.FindLast(o => m.row.options.IndexOf(o) < place) ?? can[0]).value); changed = from != at;
                    if (changed) break;
                }
                if (!changed) break;
            }
            return from;
        }

        void Refresh()
        {
            string is_ = now();
            if (is_ == design && seen == family.Seen) return;
            design = is_; seen = family.Seen;
            if (design == null) return;
            tabs = family.Tabs(design); dials = family.Figures(design); warning = family.Warning(design); bars = family.Bars(design); troubles = family.Troubles(design); if (troubles == null || troubles.Count == 0) wrong = false;
        }

        // ---- drawing

        /// <summary>From OnGUI.</summary>
        public void Draw()
        {
            if (!open) return;
            GUI.skin = WindowStyle.Skin;
            Refresh();
            window.height = design == null ? 72 : small ? 78 : 34 + 32 + (bars == null ? 0 : bars.Count * BarHigh + 22) + SketchHigh + 6 + 2 * TabHigh + BodyHigh + 8 + DialsHigh + 8 + 27 + 12;
            Resize.Keep(id, ref window);
            window = GUI.Window(id, window, Window, "");
            if (Resize.Over(id, window)) InputLockManager.SetControlLock(GUIUtility.keyboardControl != 0 ? ControlTypes.ALLBUTCAMERAS : ControlTypes.ALLBUTCAMERAS & ~ControlTypes.EDITOR_UNDO_REDO, inputLock);
            else InputLockManager.RemoveControlLock(inputLock);
        }

        static string Warned(string text) { return "<color=" + Orange + ">" + text + "</color>"; }
        static string Small(string text) { return "<size=" + Mathf.RoundToInt(11 * Scaled.Factor) + ">" + text + "</size>"; }
        static string Number(float value, int decimals) { return value.ToString("N" + decimals, Plain); }

        void Window(int windowId)
        {
            WindowStyle.Header(family.Header);
            if (GUI.Button(new Rect(Wide - 32, 5, 24, 22), new GUIContent("X", "Close this window"))) { Close(); return; }
            if (design == null) { GUI.Label(new Rect(Pad, 34, Inner, 25), "The part you were designing is gone. Right-click one on your craft to design it."); GUI.DragWindow(); return; }
            if (GUI.Button(new Rect(Wide - 90, 5, 54, 22), new GUIContent(small ? "Full" : "Small", ""))) { small = !small; return; }
            float y = 38;
            if (small) { GUI.Label(new Rect(Pad, y, Inner, 25), "<b>" + family.Name(design) + "</b>: " + string.Join(", ", dials.Take(4).Select(d => d.title.ToLowerInvariant() + " " + Number(d.value, d.decimals) + d.unit).ToArray())); GUI.DragWindow(); return; }

            if (readyMade != null)                              // a family without finished parts to exchange shows only the name
            {
                if (GUI.Toggle(new Rect(Pad, y, 120, 25), false, "Ready-made", GUI.skin.button)) goReady = true;
                GUI.Toggle(new Rect(Pad + 125, y, 140, 25), true, "Design your own", GUI.skin.button);
            }
            float at = readyMade != null ? 280 : 4; GUI.Label(new Rect(Pad + at, y, Inner - at, 25), "<b>" + family.Name(design) + "</b>");
            y += 32;
            List<Missing> missing = Unresearched(tabs, Get, Locked);
            if (missing.Count == 0) listing = false;
            if (bars != null) DrawBars(ref y);
            DrawSketch(new Rect(Pad, y, Inner, SketchHigh)); y += SketchHigh + 6;
            DrawTabs(ref y, missing);
            var body = new Rect(Pad, y, Inner, BodyHigh);
            GUI.Box(body, GUIContent.none);
            DesignTab chosen = tabs.Find(t => t.id == tab) ?? tabs[0];
            if (listing) DrawMissing(body, missing); else if (wrong) DrawTroubles(body); else if (chosen.rows.Any(r => r.search)) DrawSearch(Above(body, chosen), chosen.rows.First(r => r.search)); else DrawRolled(body, chosen);
            y += BodyHigh + 8;
            DrawDials(y); y += DialsHigh + 8;
            DrawFoot(y, missing);
            GUI.DragWindow();
        }

        void DrawSketch(Rect place)
        {
            float size = Mathf.Min(2.5f, Scaled.Factor);
            string want = design + "|" + tab + "|" + size + "|" + seen;
            if (paper == null || painted != want) Paint(place, size, want);
            GUI.DrawTexture(place, paper);
            Color was = GUI.color;
            GUI.color = WindowStyle.Quiet;
            GUI.Label(new Rect(place.x + 8, place.yMax - 24, 40, 24), sketch.side.title); GUI.Label(new Rect(place.x + 436, place.yMax - 24, 46, 24), sketch.front.title);
            Bar(place.x + 50, place.yMax - 12, side.scale); Bar(place.x + 484, place.yMax - 12, front.scale);
            // names of the open tab's pieces, side by side above the drawing
            GUI.color = WindowStyle.Chosen;
            var names = sketch.labels.FindAll(l => l.tab == tab).Select(l => new { l.text, at = place.position + side.To(l.at) }).OrderBy(l => l.at.x).ToList();
            float left = place.x + 6;
            for (int i = 0; i < names.Count; i++)
            {
                float wide = 8 + names[i].text.Length * 7.2f, x = Mathf.Max(left, Mathf.Min(names[i].at.x - wide / 2, place.x + 424 - names.Skip(i).Sum(n => 8 + n.text.Length * 7.2f)));
                GUI.Label(new Rect(x, place.y + 1, wide + 10, 22), "<b>" + names[i].text + "</b>");
                GUI.Line(new Vector2(Mathf.Clamp(names[i].at.x, x + 4, x + wide), place.y + 23), names[i].at, 1, Texture2D.whiteTexture);
                left = x + wide + 6;
            }
            GUI.color = was;
            Event e = Event.current;
            if (e.type != EventType.MouseDown || e.button != 0 || !place.Contains(e.mousePosition)) return;
            Vector2 p = e.mousePosition - place.position;
            string hit = p.x < 424 ? Painter.At(sketch.side, side.Back(p)) : Painter.At(sketch.front, front.Back(p));
            if (hit == null) return;
            Go(hit); e.Use();
        }

        void Paint(Rect place, float size, string want)
        {
            family.Show(tab); sketch = family.Draw(design);
            side = new Fit(sketch.side.frame, SidePlace, sketch.most); front = new Fit(sketch.front.frame, FrontPlace, sketch.most);
            var painter = new Painter(Mathf.RoundToInt(place.width * size), Mathf.RoundToInt(place.height * size), size, WindowStyle.Hex(0x191b18));
            painter.Paint(sketch.side, side, new Rect(2, 24, 422, SketchHigh - 48), family.Lit(design, tab), WindowStyle.Hex(0xf2c230)); painter.Paint(sketch.front, front, new Rect(426, 2, Inner - 428, SketchHigh - 26), family.Lit(design, tab), WindowStyle.Hex(0xf2c230));
            if (paper != null) UnityEngine.Object.Destroy(paper);
            paper = new Texture2D(painter.wide, painter.high, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var up = new Color32[painter.pixels.Length];        // a texture starts at the lower left
            for (int y = 0; y < painter.high; y++) Array.Copy(painter.pixels, y * painter.wide, up, (painter.high - 1 - y) * painter.wide, painter.wide);
            paper.SetPixels32(up); paper.Apply();
            painted = want;
        }

        // a scale bar of 10 cm to 1 m, of 10 to 100 m for ships; scale: units for a centimetre
        static void Bar(float x, float y, float scale)
        {
            int[] sizes = { 10000, 5000, 2000, 1000, 100, 50, 20, 10 }; int cm = sizes.FirstOrDefault(s => s * scale <= 88); if (cm == 0) cm = 10;
            float wide = cm * scale;
            foreach (Rect r in new[] { new Rect(x, y, wide, 1.5f), new Rect(x, y - 4, 1.5f, 9), new Rect(x + wide - 1.5f, y - 4, 1.5f, 9) }) GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.Label(new Rect(x + wide + 4, y - 12, 60, 24), cm >= 100 ? cm / 100 + " m" : cm + " cm");
        }

        void Go(string to)
        {
            string[] part = to.Split(':'); if (part.Length == 3) { to = part[0]; Choose(part[1], part[2]); }
            explained = null; tab = to; listing = wrong = false; rolled = Vector2.zero; scroll = Vector2.zero; typed = ""; era = Catalog.All;
        }

        void DrawTabs(ref float y, List<Missing> missing)
        {
            // two rows if they don't fit into one
            var sizes = tabs.ConvertAll(t => 16 + t.title.Length * 7f); bool two = sizes.Sum() + 3 * (tabs.Count - 1) > Inner; int split = two ? (tabs.Count + 1) / 2 : tabs.Count;
            if (!two)                                           // the window keeps its height; the warning goes here when the foot has the research button
            {
                if (missing.Count > 0 && warning != null && message == "") GUI.Label(new Rect(Pad, y - 1, Inner, 25), Warned(warning));
                y += TabHigh;
            }
            for (int r = 0; r < (two ? 2 : 1); r++)
            {
                int from = r == 0 ? 0 : split, to = r == 0 ? split : tabs.Count; float x = Pad, room = Inner - 3 * (to - from - 1), sum = sizes.Skip(from).Take(to - from).Sum();
                for (int i = from; i < to; i++)
                {
                    var place = new Rect(x, y, room * sizes[i] / sum, TabHigh - 2); bool on = tabs[i].id == tab && !listing && !wrong;
                    if (GUI.Toggle(place, on, tabs[i].title, GUI.skin.button) && !on) Go(tabs[i].id);
                    string id_ = tabs[i].id;
                    if (missing.Any(m => m.tab.id == id_) || troubles != null && troubles.Any(t => t.tab == id_)) Dot(place.xMax - 11, place.y + 4);
                    x += place.width + 3;
                }
                y += TabHigh;
            }
        }

        static void Dot(float x, float y) { Color was = GUI.color; GUI.color = new Color(1, .6f, .33f); GUI.DrawTexture(new Rect(x, y, 7, 7), Texture2D.whiteTexture); GUI.color = was; }

        // rows that don't fit are scrolled; their height is known from the last time they were drawn
        void DrawRolled(Rect body, DesignTab shown)
        {
            if (rowsOf != shown.id) { rowsOf = shown.id; rowsHigh = 0; rolled = Vector2.zero; }
            if (rowsHigh <= body.height - 4) { rowsHigh = DrawRows(body, shown) - body.y; return; }
            var frame = new Rect(body.x, body.y + 3, body.width - 2, body.height - 6);
            rolled = GUI.BeginScrollView(frame, rolled, new Rect(0, 0, body.width - 24, rowsHigh));
            rowsHigh = DrawRows(new Rect(0, 0, body.width - 20, rowsHigh), shown);
            GUI.EndScrollView();
        }

        void DrawBars(ref float y)
        {
            Color was = GUI.color;
            foreach (RoomBar b in bars)
            {
                double used = b.Used, most = Math.Max(b.room, Math.Max(used, .01)); bool over = b.mark < 0 && used > b.room * 1.001; var place = new Rect(Pad + 56, y + 4, Inner - 56 - 142, 13);
                GUI.Label(new Rect(Pad + 2, y - 2, 56, 24), b.title); GUI.color = new Color(.1f, .11f, .09f); GUI.DrawTexture(place, Texture2D.whiteTexture);
                float x = place.x; for (int i = 0; i < b.use.Length; i++) { float wide = (float)(b.use[i] / most) * place.width; GUI.color = WindowStyle.Hex(b.colors[i]); GUI.DrawTexture(new Rect(x, place.y, wide, place.height), Texture2D.whiteTexture); x += wide; }
                if (over) { GUI.color = new Color(1, .6f, .33f); GUI.DrawTexture(new Rect(place.x + (float)(b.room / most) * place.width - 1, place.y - 2, 3, place.height + 4), Texture2D.whiteTexture); }
                if (b.mark >= 0) { GUI.color = Color.white; GUI.DrawTexture(new Rect(place.x + (float)Math.Min(1, b.mark) * place.width - 1.5f, place.y - 3, 3, place.height + 6), Texture2D.whiteTexture); }
                GUI.color = was; string say = b.say != null ? b.say : over ? (used - b.room).ToString("0.0", Plain) + " m³ too much" : (b.room - used).ToString("0.0", Plain) + " of " + b.room.ToString("0.0", Plain) + " m³ free"; GUI.Label(new Rect(place.xMax + 8, y - 2, 134, 24), over ? Warned(say) : say); y += BarHigh;
            }
            float at = Pad + 56; RoomBar first = bars[0]; float all = 0; for (int i = 0; i < first.use.Length; i++) if (first.use[i] >= .05) all += 24 + 7.2f * (first.uses[i].Length + 1 + first.use[i].ToString(first.form, Plain).Length); float tight = Mathf.Min(1, (Inner - 60) / Mathf.Max(1, all));
            for (int i = 0; i < first.use.Length; i++) { if (first.use[i] < .05) continue; string say = first.uses[i] + " " + first.use[i].ToString(first.form, Plain); GUI.color = WindowStyle.Hex(first.colors[i]); GUI.DrawTexture(new Rect(at, y + 6, 8, 8), Texture2D.whiteTexture); GUI.color = was; GUI.Label(new Rect(at + 11, y - 2, 110, 22), Small(say)); at += (24 + say.Length * 7.2f) * tight; }
            y += 22;
        }

        void DrawTroubles(Rect body)
        {
            float y = 4, room = body.width - 40, high = 0; foreach (Trouble t in troubles) high += 26 + 18 * Lines(t.text, Mathf.FloorToInt(room / 6.6f)).Count + (t.cures.Count == 0 ? 0 : CureLines(t, room) * 30) + 8;
            scroll = GUI.BeginScrollView(new Rect(body.x + 6, body.y + 3, body.width - 8, body.height - 6), scroll, new Rect(0, 0, room, high));
            foreach (Trouble t in troubles)
            {
                GUI.Label(new Rect(0, y, room - 90, 24), "<b>" + Warned(t.title) + "</b>"); if (GUI.Button(new Rect(room - 86, y, 84, 23), "Go there")) { Go(t.tab); break; }
                y += 24; foreach (string line in Lines(t.text, Mathf.FloorToInt(room / 6.6f))) { GUI.Label(new Rect(0, y, room, 22), line); y += 18; }
                float x = 0; foreach (string[] c in t.cures) { float wide = 18 + c[0].Length * 7.2f; if (x > 0 && x + wide > room) { x = 0; y += 30; } if (GUI.Button(new Rect(x, y + 2, wide, 26), c[0])) Choose(c[1], c[2]); x += wide + Gap; }
                y += (t.cures.Count == 0 ? 0 : 30) + 10;
            }
            GUI.EndScrollView();
        }

        static int CureLines(Trouble t, float room) { int n = 1; float x = 0; foreach (string[] c in t.cures) { float wide = 18 + c[0].Length * 7.2f; if (x > 0 && x + wide > room) { x = 0; n++; } x += wide + Gap; } return n; }

        float DrawRows(Rect body, DesignTab shown)
        {
            float y = body.y + 8, x = body.x + 8, step = shown.rows.Count > 6 ? 28 : 32;           // closer together if there are many
            foreach (Row row in shown.rows)
            {
                if (row.note) { foreach (string line in Lines(row.text, Mathf.FloorToInt((body.width - 16) / 6.6f))) { GUI.Label(new Rect(x, y, body.width - 16, 22), line); y += 18; } y += 8; continue; }
                if (row.curves != null) { DrawCurves(new Rect(x, y, body.width - 16, 62), row.curves); y += 68; continue; }
                GUI.Label(new Rect(x, y, Label, 25), row.title);
                float left = x + Label, room = body.xMax - 8 - left;
                if (row.most > row.least)
                {
                    float value; float.TryParse(Get(row.key), NumberStyles.Float, Plain, out value);
                    Color was = GUI.color; GUI.color = new Color(.45f, .5f, .43f); GUI.DrawTexture(new Rect(left - 1, y + 10, family.SlideWide + 2, 6), Texture2D.whiteTexture); GUI.color = was;      // the usual groove can't be seen on the dark panel
                    float to = GUI.HorizontalSlider(new Rect(left, y + 6, family.SlideWide, 14), value, row.least, row.most);
                    to = Mathf.Clamp(Mathf.Round(to / row.step) * row.step, row.least, row.most);
                    if (Mathf.Abs(to - value) > row.step / 2) Change(family.Set(design, row.key, to.ToString("0.###", Plain)), row.key);
                    GUI.Label(new Rect(left + family.SlideWide + 12, y, room - family.SlideWide - 12, 25), row.text);
                    y = Below(row, left, y + step, room, 5); continue;
                }
                if (row.options == null) { GUI.Label(new Rect(left, y, room, 25), row.text); y += 32; continue; }
                y = Below(row, left, DrawOptions(row, left, y, room) + 6, room, 4);
            }
            return y;
        }

        float Below(Row row, float left, float y, float room, float up)
        {
            if (row.below == null) return y;
            Color was = GUI.color; GUI.color = new Color(.77f, .8f, .74f); y -= up;
            foreach (string line in Lines(row.below, Mathf.FloorToInt(room / 6.4f))) { GUI.Label(new Rect(left, y, room, 20), Small(line)); y += 15; }
            GUI.color = was; return y + 6;
        }

        // filled from below, in narrow upright bars
        static void DrawCurves(Rect place, List<Curve> curves)
        {
            float wide = (place.width - 10 * (curves.Count - 1)) / curves.Count, high = place.height - 20; Color was = GUI.color;
            for (int c = 0; c < curves.Count; c++)
            {
                Curve curve = curves[c]; float x = place.x + c * (wide + 10), foot = place.yMax, step = wide / curve.values.Length; GUI.Label(new Rect(x, place.y - 4, wide + 8, 22), Small(curve.title));
                GUI.color = new Color(.1f, .11f, .09f); GUI.DrawTexture(new Rect(x, foot - high, wide, high), Texture2D.whiteTexture); GUI.color = WindowStyle.Hex(curve.color);
                for (int i = 0; i < curve.values.Length; i++) { float up = Mathf.Clamp01(curve.values[i]) * high; if (up >= .5f) GUI.DrawTexture(new Rect(x + i * step, foot - up, step, up), Texture2D.whiteTexture); }
                GUI.color = Color.white; foreach (float mark in curve.marks) GUI.DrawTexture(new Rect(x + Mathf.Clamp01(mark) * (wide - 1.5f), foot - high, 1.5f, high), Texture2D.whiteTexture); GUI.color = was;
            }
        }

        // buttons as wide as their words need, in as many lines as it takes
        float DrawOptions(Row row, float left, float y, float room)
        {
            string value = Get(row.key); bool tall = row.options.Any(o => o.hint != null || Reason(row, o) != null && o.title.Length > 2) && (row.tall || row.options.Count <= 5); float high = tall ? Tall : Button, x = left, top = y;
            foreach (Option option in row.options)
            {
                string why = Reason(row, option), below = row.tall && option.hint != null ? option.hint : why ?? option.hint; bool on = option.value == value;
                float wide = Mathf.Max(option.title.Length < 3 || row.tight ? 40 : 58, (row.tight ? 14 : 18) + option.title.Length * 7.4f); if (tall && below != null) wide = Mathf.Max(wide, 14 + below.Length * 6.6f) + (row.tight ? 8 : 0);
                if (x > left && x + wide > left + room) { x = left; y += high + Gap; }
                GUI.enabled = why == null || on;
                Color was = GUI.color; if (option.why != null && !on) GUI.color = new Color(1, 1, 1, .6f);
                if (GUI.Toggle(new Rect(x, y, wide, high), on, tall && below != null ? option.title + "\n" + Small(below) : option.title, GUI.skin.button) && !on)
                    if (option.why != null) explained = row.key + ":" + option.value; else Choose(row.key, option.value);
                GUI.color = was;
                GUI.enabled = true;
                if (on && Locked(option) != null) Dot(x + wide - 11, y + 4);
                x += wide + Gap;
            }
            Option asked_ = row.options.Find(o => o.why != null && row.key + ":" + o.value == explained);
            if (asked_ != null)
            {
                y += high + 2;
                foreach (string line in Lines(asked_.title + ": " + asked_.why, Mathf.FloorToInt(room / 7.1f))) { GUI.Label(new Rect(left, y, room, 22), Warned(line)); y += 18; }
                return y;
            }
            if (row.text != null && y == top) GUI.Label(new Rect(x + 6, y + 1, left + room - x - 6, 24), row.text);     // beside a few narrow buttons
            // small buttons have no room for the reason
            string[] greyed = tall && !row.tall ? new string[0] : row.options.Where(o => o.value != value).Select(o => Reason(row, o)).Where(w => w != null).Distinct().ToArray();
            if (greyed.Length > 0) { y += high; GUI.Label(new Rect(left, y, room, 22), Small("Greyed out: " + string.Join(", ", greyed))); return y + 18; }
            return y + high;
        }

        static List<string> Lines(string text, int most)
        {
            var lines = new List<string> { "" };
            foreach (string word in text.Split(' ')) if (lines[lines.Count - 1].Length + word.Length >= most) lines.Add(word); else lines[lines.Count - 1] += (lines[lines.Count - 1] == "" ? "" : " ") + word;
            return lines;
        }

        string Reason(Row row, Option option) { return option.off ?? stuck(row.key, option.value) ?? Locked(option); }

        /// <summary>Rows of buttons over a list with a search, such as the kind of ship. Gives the room that is left for the list.</summary>
        Rect Above(Rect body, DesignTab shown)
        {
            float y = body.y + 8; foreach (Row row in shown.rows.Where(r => !r.search && r.options != null))
            {
                string value = Get(row.key); int on = row.options.FindIndex(o => o.value == value); GUI.Label(new Rect(body.x + 8, y, family.NameWide, 25), row.title); float x = body.x + 8 + family.NameWide;
                for (int i = 0; i < row.options.Count; i++) { float wide = (body.width - 16 - family.NameWide) / Mathf.Max(3, row.options.Count) - 4; if (GUI.Toggle(new Rect(x, y, wide, 25), i == on, row.options[i].title, GUI.skin.button) && i != on) Choose(row.key, row.options[i].value); x += wide + 4; }
                y += 29;
            }
            return new Rect(body.x, y - 8, body.width, body.yMax - y + 8);
        }

        void DrawSearch(Rect body, Row row)
        {
            float y = body.y + 8, x = body.x + 8, room = body.width - 16; string value = Get(row.key);
            Func<Option, int, bool> fits = (o, of) => (of == Catalog.All || o.era == of) && typed.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).All(w => (" " + o.title + " " + o.hint + " " + o.country).IndexOf(" " + w, StringComparison.OrdinalIgnoreCase) >= 0);
            GUI.Label(new Rect(x, y, 50, 25), "Search"); typed = GUI.TextField(new Rect(x + 50, y, 200, 25), typed, 40);
            List<Option> shown = row.options.FindAll(o => fits(o, era));
            GUI.Label(new Rect(x + 262, y, 200, 25), shown.Count + " of " + row.options.Count);
            y += 30;
            int was = era;
            era = Choices.Draw(x, ref y, room, "All eras", Choices.Titles(Catalog.Eras), null, 6, false, era, i => row.options.Count(o => fits(o, i)));
            if (era != was) scroll = Vector2.zero;
            const float High = 44;
            var frame = new Rect(x, y + 2, room, body.yMax - y - 8);
            scroll = GUI.BeginScrollView(frame, scroll, new Rect(0, 0, room - 22, shown.Count * High));
            for (int i = 0; i < shown.Count; i++)
            {
                Option option = shown[i]; bool on = option.value == value; string why = Reason(row, option);
                GUI.enabled = why == null || on;
                if (GUI.Toggle(new Rect(0, i * High, room - 24, High - 4), on, "", WindowStyle.Row) && !on) Choose(row.key, option.value);
                GUI.enabled = true;
                Color before_ = GUI.color; if (why != null && !on) GUI.color = new Color(1, 1, 1, .5f);
                GUI.Label(new Rect(8, i * High - 1, 200, 22), "<b>" + option.title + "</b>");
                GUI.Label(new Rect(8, i * High + 17, room - 40, 22), option.hint + (option.country == null ? "" : " · " + option.country + " · " + Catalog.Eras[option.era].title));
                if (why != null) GUI.Label(new Rect(210, i * High - 1, room - 240, 22), Warned(why));
                GUI.color = before_;
            }
            GUI.EndScrollView();
        }

        void DrawMissing(Rect body, List<Missing> missing)
        {
            float y = body.y + 6, x = body.x + 8; float[] at = { 0, 175, 330, body.width - 100 };
            string[] heads = { "Where", "In your design", "Why not" };
            for (int i = 0; i < 3; i++) GUI.Label(new Rect(x + at[i], y, 150, 25), "<color=#c4cdbd>" + heads[i] + "</color>");
            y += 22;
            foreach (Missing m in missing.Take(5))
            {
                GUI.Label(new Rect(x, y, 172, 25), m.row.title.Length > 10 || m.tab.title == m.row.title ? m.row.title : m.tab.title + ", " + m.row.title.ToLowerInvariant());
                GUI.Label(new Rect(x + at[1], y, 152, 25), m.option.title); GUI.Label(new Rect(x + at[2], y, 200, 25), Warned(m.why));
                if (GUI.Button(new Rect(x + at[3], y + 1, 84, 24), "Go there")) Go(m.tab.id);
                y += 28;
            }
            if (missing.Count > 5) GUI.Label(new Rect(x + 270, body.yMax - 33, 200, 25), "and " + (missing.Count - 5) + " more");
            if (GUI.Button(new Rect(x, body.yMax - 34, 260, 27), "Swap them all for researched ones")) { Change(Swapped(design), null); listing = false; }
        }

        void DrawDials(float y)
        {
            bool two = dials.Count > 10; int across = two ? (dials.Count + 1) / 2 : dials.Count; float wide = (Inner - Gap * (across - 1)) / across;
            for (int i = 0; i < dials.Count; i++)
            {
                Dial d = dials[i]; var r = new Rect(Pad + i % across * (wide + Gap), y + i / across * (LowDial + 4), wide, two ? LowDial : DialHigh);
                GUI.Box(r, GUIContent.none);
                Color was = GUI.color; GUI.color = WindowStyle.Quiet; GUI.Label(new Rect(r.x + 3, r.y - 1, wide - 2, 20), Small(d.title)); GUI.color = was;
                GUI.Label(new Rect(r.x + 3, r.y + 16, wide - 2, 24), "<b>" + (d.text ?? Number(d.value, d.decimals) + d.unit) + "</b>");
                float change = before != null && i < before.Count ? d.value - before[i].value : 0;
                if (float.IsNaN(change) || float.IsInfinity(change) || Mathf.Abs(change) < .5f * Mathf.Pow(10, -d.decimals)) continue;
                string by = (change > 0 ? "+" : "−") + Number(Mathf.Abs(change), d.decimals); GUI.color = d.better == 0 ? WindowStyle.Chosen : change * d.better > 0 ? new Color(.62f, .82f, .55f) : new Color(1, .56f, .35f);
                GUI.Label(two ? new Rect(r.xMax - 6 - by.Length * 6.2f, r.y + 17, by.Length * 6.2f + 8, 20) : new Rect(r.x + 3, r.y + 36, wide - 2, 20), Small(by)); GUI.color = was;
            }
        }

        void DrawFoot(float y, List<Missing> missing)
        {
            if (naming)
            {
                GUI.Label(new Rect(Pad, y, 50, 25), "Name"); presetName = GUI.TextField(new Rect(Pad + 50, y, 230, 27), presetName, 40);
                string name = presetName.Trim(); bool known = presets().Contains(name);
                GUI.enabled = name != "";
                if (GUI.Button(new Rect(Pad + 286, y, 90, 27), known ? "Replace" : "Save")) { save(name, design); naming = false; message = ""; }
                GUI.enabled = true;
                if (GUI.Button(new Rect(Pad + 381, y, 80, 27), "Cancel")) naming = false;
                if (known && GUI.Button(new Rect(Pad + 466, y, 80, 27), "Delete")) { delete(name); naming = false; }
                if (!naming && GUIUtility.keyboardControl != 0) GUIUtility.keyboardControl = 0;
                return;
            }
            GUI.enabled = changes > 0;
            if (GUI.Button(new Rect(Pad, y, 70, 27), "Undo")) goBack = true;
            GUI.enabled = true;
            if (GUI.Button(new Rect(Pad + 75, y, 140, 27), "Save as my preset")) { naming = true; if (presetName == "") presetName = family.Name(design); }
            float used = 226; if (action != null) { if (GUI.Button(new Rect(Pad + 220, y, 160, 27), action)) message = act() ?? ""; used = 390; }
            var right = new Rect(Pad + used, y, Inner - used, 27);
            if (message != "") { GUI.Label(right, Warned(message)); return; }
            if (troubles != null && troubles.Count > 0)
            {
                if (GUI.Button(new Rect(right.xMax - 250, y, 250, 27), Warned(wrong ? "Back to the tab" : troubles.Count + (troubles.Count == 1 ? " fault" : " faults") + ", show"))) { wrong = !wrong; listing = false; scroll = Vector2.zero; }
                return;
            }
            if (missing.Count > 0)
            {
                string words = listing ? "Back to the tab" : missing.Count + (missing.Count == 1 ? " choice" : " choices") + " not researched, show";
                if (GUI.Button(new Rect(right.xMax - 250, y, 250, 27), Warned(words))) listing = !listing;
                return;
            }
            GUI.Label(right, warning != null ? Warned(warning) : Small(family.Note(design)));
        }
    }
}
