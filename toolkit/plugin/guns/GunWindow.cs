// The window that chooses the gun on a mount: pictures and figures of every gun that fits, by country, and shield or bare. "Small" folds it to one line.
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace KerbachEngineering
{
    public static class GunWindow
    {
        const string Lock = "KerbachGunWindow";
        const float Wide = 600, Pad = 12, Inner = Wide - 2 * Pad, High = 640, Row = 80, PictureWide = 236, PictureHigh = 59;
        static readonly CultureInfo Plain = CultureInfo.InvariantCulture;

        static Part target;
        static uint craftId;                                // the target's, to find it again after an undo, which makes every part anew
        static bool open, small;
        static string family = "", country = "", message = "";
        static List<GunInfo> guns = new List<GunInfo>();
        static GunInfo wanted;                              // clicked; exchanged in the next Update, outside the drawing
        static Rect window = new Rect(140, 80, Wide, High);
        static Vector2 put;                                 // where PartsList.Beside left it
        static Vector2 scroll;
        static float looked = -1;

        public static bool IsOpen { get { return open; } }

        /// <summary>Opens the window for this mount or gun. Null: the one shown last, or the first on the craft.</summary>
        public static void Open(Part part)
        {
            PartsList.Beside(ref window, ref put);
            open = true; message = "";
            if (part == null) { Find(true); return; }
            Turn(part);
        }

        static void Turn(Part part)
        {
            target = part; craftId = part.craftID;
            family = GunRack.On(part).family;
            guns = GunRack.Guns(family);                    // again each time: another gun may have been unlocked
            if (country != "" && !guns.Exists(g => g.country.Contains(country))) country = "";
        }

        public static void Close() { open = false; wanted = null; InputLockManager.RemoveControlLock(Lock); }

        public static void Forget() { target = null; craftId = 0; }

        // the target may be gone: deleted, or made anew by an undo
        static void Find(bool any)
        {
            if (target != null || EditorLogic.fetch == null || EditorLogic.fetch.ship == null) return;
            Part first = null;
            foreach (Part part in EditorLogic.fetch.ship.parts)
            {
                if (GunRack.On(part) == null) continue;
                if (part.craftID == craftId) { Turn(part); return; }
                if (first == null) first = part;
            }
            if (any && first != null) Turn(first);
        }

        /// <summary>Every frame.</summary>
        public static void Update()
        {
            if (!open) return;
            if (Time.realtimeSinceStartup - looked > .5f) { looked = Time.realtimeSinceStartup; Find(false); }
            if (wanted == null) return;
            GunInfo gun = wanted; wanted = null;
            if (target == null) return;
            Part now = GunRack.Exchange(target, gun, out message);
            if (now != null) Turn(now);
        }

        /// <summary>From OnGUI.</summary>
        public static void Draw()
        {
            if (!open) return;
            GUI.skin = WindowStyle.Skin;
            window.height = target == null ? 72 : small ? 104 : Mathf.Min(High, Screen.height - 60);
            window.x = Mathf.Clamp(window.x, 60 - window.width, Screen.width - 60); window.y = Mathf.Clamp(window.y, 0, Mathf.Max(0, Screen.height - 60));
            window = GUI.Window(0x4B45474D, window, Window, "");
            // while the pointer is over the window, clicks must not reach the craft behind it; undo still works
            if (window.Contains(Event.current.mousePosition)) InputLockManager.SetControlLock(ControlTypes.ALLBUTCAMERAS & ~ControlTypes.EDITOR_UNDO_REDO, Lock);
            else InputLockManager.RemoveControlLock(Lock);
        }

        static void Window(int id)
        {
            WindowStyle.Header("Gun Mount");
            if (GUI.Button(new Rect(Wide - 32, 5, 24, 22), new GUIContent("X", "Close this window"))) { Close(); return; }
            if (target == null)
            {
                GUI.Label(new Rect(Pad, 34, Inner, 25), "Place a Tank Gun Mount, or right-click a gun on your craft and press Choose gun.");
                GUI.DragWindow();
                return;
            }
            if (GUI.Button(new Rect(Wide - 90, 5, 54, 22), new GUIContent(small ? "Full" : "Small", small ? "Show all guns" : "Show one line only"))) { small = !small; return; }

            // the gun that is on it now
            int now = guns.FindIndex(g => g.name == target.partInfo.name);
            float y = 34;
            if (small)
            {
                if (GUI.Button(new Rect(Pad, y, 30, 25), "<")) Step(now, -1);
                if (GUI.Button(new Rect(Pad + 34, y, 30, 25), ">")) Step(now, 1);
            }
            GUI.Label(new Rect(Pad + (small ? 74 : 0), y, 330, 25), now < 0 ? "Empty mount: choose a gun" : "<b>" + guns[now].title + "</b>");
            if (now >= 0 && target.variants != null)
            {
                string look = target.variants.SelectedVariant.Name;
                if (Pressed(new Rect(Wide - Pad - 184, y, 90, 25), look == "shield", "Gun Shield")) GunRack.Look(target, "shield");
                if (Pressed(new Rect(Wide - Pad - 90, y, 90, 25), look == "bare", "Bare")) GunRack.Look(target, "bare");
            }
            y += 32;
            if (small) { GUI.Label(new Rect(Pad, y, Inner, 25), message != "" ? Warning(message) : now < 0 ? "" : Figures(guns[now])); GUI.DragWindow(); return; }

            // by country
            var countries = new List<string> { "" };
            foreach (string name in new[] { "USA", "Britain", "Germany", "USSR", "France", "Italy", "Japan" }) if (guns.Exists(g => g.country.Contains(name))) countries.Add(name);
            float width = (Inner - 4 * (countries.Count - 1)) / countries.Count;
            for (int i = 0; i < countries.Count; i++)
                if (Pressed(new Rect(Pad + i * (width + 4), y, width, 25), country == countries[i], i == 0 ? "All" : countries[i])) { country = countries[i]; scroll = Vector2.zero; }
            y += 32;

            List<GunInfo> shown = guns.FindAll(g => country == "" || g.country.Contains(country));
            var frame = new Rect(Pad, y, Inner, window.height - y - 40);
            scroll = GUI.BeginScrollView(frame, scroll, new Rect(0, 0, Inner - 22, shown.Count * Row));
            for (int i = 0; i < shown.Count; i++) DrawGun(shown[i], i * Row, Inner - 24, now >= 0 && shown[i] == guns[now]);
            GUI.EndScrollView();
            GUI.Label(new Rect(Pad, window.height - 34, Inner, 25), message != "" ? Warning(message) : "Click a gun to put it on the mount. Ctrl+Z brings the last one back.");
            GUI.DragWindow();
        }

        static void DrawGun(GunInfo gun, float y, float width, bool mounted)
        {
            GUI.enabled = gun.blocked == null;
            if (GUI.Toggle(new Rect(0, y, width, Row - 4), mounted, "", WindowStyle.Row) && !mounted) wanted = gun;
            GUI.enabled = true;
            Color before = GUI.color;
            if (gun.blocked != null) GUI.color = new Color(1, 1, 1, .4f);
            Texture2D sheet = Sheet(gun.pictures);
            if (sheet != null && gun.picture >= 0)
                GUI.DrawTextureWithTexCoords(new Rect(8, y + (Row - 4 - PictureHigh) / 2, PictureWide, PictureHigh), sheet, new Rect(gun.picture % 2 * .5f, 1 - (gun.picture / 2 + 1f) / gun.pictureRows, .5f, 1f / gun.pictureRows));
            float x = PictureWide + 18, w = width - x - 4;
            GUI.Label(new Rect(x, y + 3, w, 24), "<b>" + gun.title + "</b>");
            GUI.Label(new Rect(x, y + 25, w, 24), gun.blocked != null ? Warning(gun.blocked) : gun.country + " · " + gun.era + " · " + gun.shells);
            GUI.Label(new Rect(x, y + 47, w, 24), Figures(gun));
            GUI.color = before;
        }

        static string Figures(GunInfo gun)
        {
            return gun.rate.ToString("0", Plain) + " a minute · " + gun.low.ToString("0", Plain) + "° to " + gun.high.ToString("0", Plain) + "° · " + gun.tonnes.ToString("0.00", Plain) + " t · " + gun.cost.ToString("0", Plain) + " funds";
        }

        static string Warning(string text) { return "<color=#ff9955>" + text + "</color>"; }

        // a button that stays down while it is the chosen one; true when it is pressed anew
        static bool Pressed(Rect place, bool down, string text) { return GUI.Toggle(place, down, text, GUI.skin.button) && !down; }

        // the next gun that can be had
        static void Step(int now, int way)
        {
            int count = guns.Count;
            for (int i = 1, at = now < 0 && way < 0 ? 0 : now; i <= count; i++)
            {
                at = (at + way + count) % count;
                if (guns[at].blocked == null) { if (at != now) wanted = guns[at]; return; }
            }
        }

        static string sheetName; static Texture2D sheetPicture;
        static Texture2D Sheet(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (name != sheetName) { sheetName = name; sheetPicture = GameDatabase.Instance.GetTexture(name, false); }
            return sheetPicture;
        }
    }
}
