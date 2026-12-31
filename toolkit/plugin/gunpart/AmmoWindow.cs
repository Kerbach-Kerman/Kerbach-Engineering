// The window of the self-filling ammo box: its size, and how much of its room each kind of ammunition gets. The sums are in AmmoMix.cs.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace KerbachEngineering
{
    public static class AmmoWindow
    {
        const int Id = 0x4B454142;
        const string Lock = "KerbachAmmoWindow";
        const float Wide = 470, Pad = 12, Inner = Wide - 2 * Pad, Tall = 82;
        const int Most = 6;                                 // so many kinds before the list scrolls
        static readonly CultureInfo Plain = CultureInfo.InvariantCulture;
        static readonly Color[] Colors = { Rgb(0xf2c230), Rgb(0x6fa8c9), Rgb(0xd9793a), Rgb(0x8fbf6a), Rgb(0xc98fb8), Rgb(0xd8d2b8), Rgb(0x5fb5a5), Rgb(0xb0553f) };

        // what the window asks of the box on the craft; the preview outside KSP puts in its own (tests/AmmoTests.cs)
        public static Func<bool> there = () => box != null;
        public static Func<float> load = () => box.load;
        public static Func<string> mix = () => box.mix;
        public static Func<List<AmmoNeed>> needs = () => AmmoStore.Needs(EditorLogic.fetch.ship.parts);
        public static Action<float, string> take = (kg, shares) => box.Take(kg, shares);
        public static Func<bool> attached = () => EditorLogic.fetch != null && EditorLogic.fetch.ship != null && EditorLogic.fetch.ship.parts.Contains(box.part);

        static KerbachAmmoBox box;
        static uint craftId;
        static bool open;
        static Rect window = new Rect(140, 80, Wide, 200);
        static Vector2 put, scroll;
        static float looked = -1;
        static List<AmmoNeed> list = new List<AmmoNeed>();
        static readonly HashSet<string> held = new HashSet<string>();
        static Action wanted;                               // clicked; done in the next Update, outside the drawing

        public static bool IsOpen { get { return open; } }

        static Color Rgb(int c) { return new Color((c >> 16) / 255f, (c >> 8 & 255) / 255f, (c & 255) / 255f); }

        public static void Open(Part part)
        {
            if (part != null) { if (part.craftID != craftId) held.Clear(); box = part.Modules.GetModule<KerbachAmmoBox>(); craftId = part.craftID; PartsList.Beside(Id, ref window, ref put); }
            open = true; looked = -1; Update();
        }

        public static void Close() { open = false; wanted = null; InputLockManager.RemoveControlLock(Lock); }
        public static void Forget() { Close(); box = null; craftId = 0; list.Clear(); held.Clear(); }

        /// <summary>Every frame. The box may have been made anew by an undo, and guns come and go.</summary>
        public static void Update()
        {
            if (!open) return;
            if (wanted != null) { Action now = wanted; wanted = null; if (there()) now(); looked = -1; }
            if (Time.realtimeSinceStartup - looked < .3f && looked >= 0) return;
            looked = Time.realtimeSinceStartup;
            if (!there()) Find();
            list = there() && attached() ? needs() : new List<AmmoNeed>();
        }

        static void Find()
        {
            if (EditorLogic.fetch == null || EditorLogic.fetch.ship == null) return;
            foreach (Part part in EditorLogic.fetch.ship.parts) if (part.craftID == craftId) { box = part.Modules.GetModule<KerbachAmmoBox>(); if (box != null) return; }
        }

        public static void Draw()
        {
            if (!open) return;
            GUI.skin = WindowStyle.Skin;
            window.height = !there() || list.Count == 0 ? 132 : 198 + Tall * Mathf.Min(Most, list.Count);
            Resize.Keep(Id, ref window);
            window = GUI.Window(Id, window, Window, "");
            // while the pointer is over the window, clicks must not reach the craft behind it; undo still works
            if (Resize.Over(Id, window)) InputLockManager.SetControlLock(ControlTypes.ALLBUTCAMERAS & ~ControlTypes.EDITOR_UNDO_REDO, Lock);
            else InputLockManager.RemoveControlLock(Lock);
        }

        static void Window(int id)
        {
            WindowStyle.Header("Ammo Box");
            if (GUI.Button(new Rect(Wide - 32, 5, 24, 22), new GUIContent("X", "Close this window"))) { Close(); return; }
            if (!there()) { GUI.Label(new Rect(Pad, 38, Inner, 50), "This box is gone. Right-click a self-filling ammo box and press Choose ammunition."); GUI.DragWindow(); return; }

            float size = load(), y = 40; string set = mix();
            GUI.Label(new Rect(Pad, y, 90, 25), "<b>Room</b>");
            float to = GUI.HorizontalSlider(new Rect(Pad + 90, y + 6, 250, 14), size, KerbachAmmoBox.Least, KerbachAmmoBox.Most); to = Mathf.Clamp(Mathf.Round(to / KerbachAmmoBox.Step) * KerbachAmmoBox.Step, KerbachAmmoBox.Least, KerbachAmmoBox.Most);
            GUI.Label(new Rect(Pad + 354, y, 92, 25), "<b>" + size.ToString("0", Plain) + " kg</b>");
            if (Mathf.Abs(to - size) >= KerbachAmmoBox.Step / 2) wanted = () => take(to, mix());
            y += 32;
            if (list.Count == 0) { GUI.Label(new Rect(Pad, y, Inner, 50), attached() ? "There are no guns on your craft yet. The box fills itself as soon as there is one." : "Attach the box to your craft first."); GUI.DragWindow(); return; }

            bool own = list.Any(n => AmmoMix.Read(set).ContainsKey(n.name)); float half = (Inner - 6) / 2;
            if (GUI.Toggle(new Rect(Pad, y, half, 26), !own, "All guns fire equally long", GUI.skin.button) && own) { held.Clear(); wanted = () => take(load(), ""); }
            if (GUI.Toggle(new Rect(Pad + half + 6, y, half, 26), own, "My own mix", GUI.skin.button) && !own) wanted = () => take(load(), AmmoMix.Start(needs()));
            y += 36;

            // the room in the box, one color for each kind
            float[] shares = AmmoMix.Shares(list, set); int[] rounds = AmmoMix.Rounds(list, set, size);
            GUI.Box(new Rect(Pad, y, Inner, 22), GUIContent.none); float x = Pad + 3, room = Inner - 6; Color before = GUI.color;
            for (int i = 0; i < list.Count; i++) { float w = room * shares[i]; if (w >= 1) { GUI.color = Colors[i % Colors.Length]; GUI.DrawTexture(new Rect(x, y + 3, w, 16), Texture2D.whiteTexture); } x += w; }
            GUI.color = before; y += 32;

            bool scrolls = list.Count > Most; float wide = Inner - (scrolls ? 20 : 0);
            if (scrolls) { scroll = GUI.BeginScrollView(new Rect(Pad, y, Inner, Tall * Most), scroll, new Rect(0, 0, wide, Tall * list.Count)); for (int i = 0; i < list.Count; i++) Kind(i, 0, i * Tall, wide, own, set, size, shares[i], rounds[i]); GUI.EndScrollView(); y += Tall * Most; }
            else { for (int i = 0; i < list.Count; i++) Kind(i, Pad, y + i * Tall, wide, own, set, size, shares[i], rounds[i]); y += Tall * list.Count; }

            GUI.Label(new Rect(Pad, y + 2, Inner, 40), own ? "Move a slider and the others make room. A lit lamp holds that one still." : "Move a slider to make a mix of your own.");
            GUI.DragWindow();
        }

        static void Kind(int i, float left, float y, float wide, bool own, string set, float size, float share, int rounds)
        {
            AmmoNeed n = list[i]; Color before = GUI.color;
            GUI.color = Colors[i % Colors.Length]; GUI.DrawTexture(new Rect(left, y + 7, 12, 12), Texture2D.whiteTexture); GUI.color = before;
            GUI.Label(new Rect(left + 18, y, wide - 116, 25), "<b>" + n.title + "</b>   " + Guns(n));
            GUI.Label(new Rect(left + wide - 92, y, 92, 25), "<b>" + (share * 100).ToString("0", Plain) + "%</b>, " + Kg(rounds * n.kg));
            bool hold = held.Contains(n.name);
            GUI.enabled = own && list.Count > 1;
            if (GUI.Toggle(new Rect(left, y + 24, 66, 25), hold, " Hold") != hold) { if (hold) held.Remove(n.name); else held.Add(n.name); }
            GUI.enabled = list.Count > 1 && !hold;
            float now = Mathf.Round(share * 100), to = Mathf.Round(GUI.HorizontalSlider(new Rect(left + 74, y + 30, wide - 74, 14), now, 0, 100));
            GUI.enabled = true;
            if (Mathf.Abs(to - now) >= 1 && list.Count > 1 && !hold) { string name = n.name; wanted = () => { List<AmmoNeed> fresh = needs(); take(load(), AmmoMix.Set(fresh, mix() == "" ? AmmoMix.Start(fresh) : mix(), held, name, to / 100)); }; }
            GUI.Label(new Rect(left, y + 48, wide, 25), Line(n, rounds));
        }

        /// <summary>"1,234 rounds, 29 s of fire. The guns hold 410 more".</summary>
        static string Line(AmmoNeed n, int rounds)
        {
            string own = n.own < 1 ? "" : ". The guns hold " + n.own.ToString("#,0", Plain) + " more";
            return rounds == 0 ? (n.rate <= 0 ? "None: the drum holds the rounds" : "None" + own) : rounds.ToString("#,0", Plain) + (rounds == 1 ? " round, " : " rounds, ") + Seconds(rounds / n.all) + " of fire" + own;
        }

        static string Guns(AmmoNeed n)
        {
            var kinds = n.guns.GroupBy(g => g).ToList(); IGrouping<string, string> first = kinds[0]; int others = n.guns.Count - first.Count();
            string guns = (first.Count() > 1 ? first.Count() + " guns: " : "") + first.Key; if (guns.Length > 28) guns = guns.Substring(0, 27).TrimEnd() + "…";
            return guns + (others > 0 ? " + " + others : "");
        }

        static string Seconds(float s) { return s.ToString(s < 10 ? "0.0" : "#,0", Plain) + " s"; }
        static string Kg(float kg) { return kg.ToString(kg < 10 ? "0.0" : "0", Plain) + " kg"; }
    }
}
