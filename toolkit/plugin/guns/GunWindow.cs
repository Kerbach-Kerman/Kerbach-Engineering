// The window that chooses the gun on a mount: pictures and figures of every gun that fits, and shield or bare.
// Sorted like the parts tab: era, type and country with the same buttons and rules (../catalog/Catalog.cs, Choices.cs). "Small" folds it to one line.
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace KerbachEngineering
{
    public static class GunWindow
    {
        const string Lock = "KerbachGunWindow";
        const float Wide = 600, Pad = 12, Inner = Wide - 2 * Pad, High = 720, Row = 80, PictureWide = 236, PictureHigh = 59;
        static readonly CultureInfo Plain = CultureInfo.InvariantCulture;

        static Part target;
        static uint craftId;                                // the target's, to find it again after an undo, which makes every part anew
        static bool open, small;
        static string family = "", country = "", message = "";       // country: a title in Catalog.Countries, or "" for all; the QA test sets it
        static int era = Catalog.All, type = Catalog.All;
        static bool older;
        static bool[] types = new bool[Catalog.Types.Length];       // those that this family of guns has
        static List<GunInfo> guns = new List<GunInfo>();
        static GunInfo wanted;                              // clicked; exchanged in the next Update, outside the drawing
        const int Id = 0x4B45474D;
        static Rect window = new Rect(140, 80, Wide, High);
        static Vector2 put;                                 // where PartsList.Beside left it
        static Vector2 scroll;
        static float looked = -1;

        public static bool IsOpen { get { return open; } }

        /// <summary>Opens the window for this mount or gun. Null: the one shown last, or the first on the craft.</summary>
        public static void Open(Part part)
        {
            PartsList.Beside(Id, ref window, ref put);
            open = true; message = "";
            if (part == null) { Find(true); return; }
            Turn(part);
        }

        static void Turn(Part part)
        {
            target = part; craftId = part.craftID;
            family = GunRack.On(part).family;
            guns = GunRack.Guns(family);                    // again each time: another gun may have been unlocked
            types = Catalog.Used(guns.ConvertAll(g => g.entry));
            if (Count(era, type, Country) == 0) All();       // the choices stay from mount to mount, but never leave an empty list
        }

        static int Country { get { return System.Array.FindIndex(Catalog.Countries, c => c.title == country); } }        // -1 is Catalog.All

        static void All() { era = type = Catalog.All; country = ""; scroll = Vector2.zero; }

        static bool Narrowed { get { return era != Catalog.All || type != Catalog.All || country != ""; } }

        static List<GunInfo> Shown() { int land = Country; return guns.FindAll(g => Catalog.Fits(g.entry, era, type, land, older)); }

        static int Count(int era, int type, int country)
        {
            int count = 0;
            foreach (GunInfo gun in guns) if (Catalog.Fits(gun.entry, era, type, country, older)) count++;
            return count;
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
            Resize.Keep(Id, ref window);
            window = GUI.Window(Id, window, Window, "");
            // while the pointer is over the window, clicks must not reach the craft behind it; undo still works
            if (Resize.Over(Id, window)) InputLockManager.SetControlLock(ControlTypes.ALLBUTCAMERAS & ~ControlTypes.EDITOR_UNDO_REDO, Lock);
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
            if (small) { GUI.Label(new Rect(Pad, y, Inner - (Narrowed ? 150 : 0), 25), message != "" ? Warning(message) : now < 0 ? "" : Figures(guns[now])); if (Narrowed) GUI.Label(new Rect(Wide - Pad - 140, y, 140, 25), "Among " + Shown().Count + " of " + guns.Count + " guns"); GUI.DragWindow(); return; }

            // the same choices as in the parts tab
            List<GunInfo> shown = Shown();
            GUI.Label(new Rect(Pad, y, 170, 25), "<b>" + (era == Catalog.All ? "All eras" : Catalog.Eras[era].title) + "</b>: " + (shown.Count == 1 ? "1 gun" : shown.Count + " guns"));
            bool before = older;
            older = GUI.Toggle(new Rect(Pad + 180, y, 280, 25), older, " Also show guns from earlier eras");
            GUI.enabled = Narrowed;
            if (GUI.Button(new Rect(Wide - Pad - 80, y, 80, 25), "Show all")) All();
            GUI.enabled = true;
            y += Choices.Step;
            int wasEra = era, wasType = type, land = Country, wasLand = land;
            era = Choices.Draw(Pad, ref y, Inner, "All eras", Choices.Titles(Catalog.Eras), null, 6, false, era, i => Count(i, type, land));
            if (Choices.Buttons(types.Length, types) > 2) type = Choices.Draw(Pad, ref y, Inner, "All types", new List<string>(Catalog.Types), types, 4, true, type, i => Count(era, i, land));
            land = Choices.Draw(Pad, ref y, Inner, "All", Choices.Titles(Catalog.Countries), null, 8, false, land, i => Count(era, type, i));
            if (land != wasLand) country = land == Catalog.All ? "" : Catalog.Countries[land].title;
            if (older != before || era != wasEra || type != wasType || land != wasLand) scroll = Vector2.zero;
            y += 4;

            shown = Shown();
            var frame = new Rect(Pad, y, Inner, window.height - y - 40);
            scroll = GUI.BeginScrollView(frame, scroll, new Rect(0, 0, Inner - 22, shown.Count * Row));
            for (int i = 0; i < shown.Count; i++) DrawGun(shown[i], i * Row, Inner - 24, now >= 0 && shown[i] == guns[now]);
            GUI.EndScrollView();
            if (shown.Count == 0) GUI.Label(new Rect(Pad, y, Inner, 25), "No gun fits these choices.");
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
            if (mounted) GUI.contentColor = new Color(.12f, .13f, .11f);      // dark words on the yellow row
            float x = PictureWide + 18, w = width - x - 4;
            GUI.Label(new Rect(x, y + 3, w, 24), "<b>" + gun.title + "</b>");
            GUI.Label(new Rect(x, y + 25, w, 24), gun.blocked != null ? Warning(gun.blocked) : gun.country + " · " + gun.era + " · " + gun.shells);
            GUI.Label(new Rect(x, y + 47, w, 24), Figures(gun));
            GUI.color = before; GUI.contentColor = Color.white;
        }

        static string Figures(GunInfo gun)
        {
            return gun.rate.ToString("0", Plain) + " a minute · " + gun.low.ToString("0", Plain) + "° to " + gun.high.ToString("0", Plain) + "° · " + gun.tonnes.ToString("0.00", Plain) + " t · " + gun.cost.ToString("0", Plain) + " funds";
        }

        static string Warning(string text) { return "<color=#ff9955>" + text + "</color>"; }

        // a button that stays down while it is the chosen one; true when it is pressed anew
        static bool Pressed(Rect place, bool down, string text) { return GUI.Toggle(place, down, text, GUI.skin.button) && !down; }

        // the next gun that can be had, among those that the choices show
        static void Step(int now, int way)
        {
            List<GunInfo> shown = Shown();
            int count = shown.Count, at = now < 0 ? -1 : shown.IndexOf(guns[now]);
            if (at < 0 && way < 0) at = 0;
            for (int i = 1; i <= count; i++)
            {
                at = (at + way + count) % count;
                if (shown[at].blocked == null) { if (now < 0 || shown[at] != guns[now]) wanted = shown[at]; return; }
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
