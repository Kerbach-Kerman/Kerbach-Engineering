// The part of the Shape window that puts windows, bubbles and turret spots on a fuselage, and their handles on the part: a ball on each, which is
// dragged over the skin, and arrows on the picked one for its size and height. While it is open, they take the place of the handles for the outline.
using System.Collections.Generic;
using KerbachEngineering.Shapes;
using UnityEngine;

namespace KerbachEngineering
{
    public static partial class ProfileEditor
    {
        const float FitsHigh = 296;
        static bool fits;                                   // the small window shows them
        static int fitted;                                  // the picked one
        static Fitting pulledFitting; static float pulledPlace, pulledShare; static int pulledEnd;

        static bool Fits { get { return target != null && target.CanFit && (small ? fits : shelf == 4); } }

        static string Name(Fitting f) { return f.kind == Fitting.Turret ? "Turret spot" : f.kind == Fitting.Window ? "Window" : f.gun ? "Gun bubble" : "Bubble"; }

        static void Add(Fitting f, float place, bool both)
        {
            f.place = place; f.both = both; f.at = Mathf.Clamp(current.at, .2f, .8f);
            // no larger than the part takes
            float widest = .55f * Mathf.Min(current.width, current.height);
            if (f.kind != Fitting.Turret && f.height > widest) { f.length *= widest / f.height; f.rise *= widest / f.height; f.height = widest; }
            f.length = Mathf.Min(f.length, .6f * target.length);
            int added = target.AddFitting(f);
            if (added < 0) { message = "A part takes up to " + Fitting.Most + " of them."; return; }
            fitted = added; typing.Clear();
            Judge(target.GetFitting(added));
        }

        static void SetFitting(Fitting f) { target.SetFitting(fitted, f); Judge(target.GetFitting(fitted)); }

        // says so if it could not be made
        static void Judge(Fitting f)
        {
            message = target.Spots.Exists(s => s.fitting == fitted && !s.fits) ? f.end > 0 ? EndMessage(f.end) : "No room here, so it is left out: another one, an end, a cut or a sharp corner is in the way." :
                f.HasMount && (f.mount == 0 || f.OnBoth && f.mirrorMount == 0) ? "A part takes up to " + Fitting.Mounts + " guns and turrets. This one has no attachment point." : "";
        }

        static string EndMessage(int end)
        {
            bool front = end == 2;
            return (front ? target.frontJoined : target.rearJoined) ? "Another part is attached to this end, so it is left out." :
                target.hollow && target.IsOpen(front) ? "This end is open, so it is left out. Click its button at Where to close the end." : "No room here, so it is left out: it is too near the edge, or another one is in the way.";
        }

        // onto the skin (0), the rear end (1) or the front end (2)
        static void Move(Fitting f, int end)
        {
            if (end > 0 && !target.CloseEnd(end)) { message = "Another part is attached to this end."; return; }
            if (end != f.end)
            {
                f.end = end;
                f.place = end > 0 || f.kind == Fitting.Turret ? .5f : .25f; f.at = .5f; f.count = end > 0 ? 1 : f.count;
                if (end > 0 && f.kind != Fitting.Turret)        // no larger than the end takes
                {
                    Vector2 size = target.EndSize(end); float less = Mathf.Min(1, Mathf.Min(.6f * size.x / f.length, .6f * size.y / f.height));
                    f.length *= less; f.height *= less; f.rise *= less;
                }
            }
            typing.Clear();
            SetFitting(f);
        }

        // a number with a button on either side
        static bool Stepper(float x, float y, float width, string text, string hint, ref int value, int least, int most)
        {
            int was = value;
            if (Button(x, y, 24, "-", hint) && value > least) value--;
            GUI.Label(new Rect(x + 28, y, width - 54, 25), new GUIContent(value + " " + text, hint));
            if (Button(x + width - 26, y, 24, "+", hint) && value < most) value++;
            return value != was;
        }

        static void DrawFittings(float x, float y)
        {
            const float row = 26;
            if (Button(x, y, 76, "+ Window", "A window, or a row of them")) Add(Fitting.New(Fitting.Window), .25f, true);
            if (Button(x + 79, y, 74, "+ Bubble", "A glass or metal bubble to look out of, or to cover something")) Add(Fitting.New(Fitting.Blister), .5f, false);
            if (Button(x + 156, y, 100, "+ Gun bubble", "A bubble with an attachment point for a ball mount gun")) { Fitting f = Fitting.New(Fitting.Blister); f.gun = true; Add(f, .25f, true); }
            if (Button(x + 259, y, RightWide - 259, "+ Turret", "A level ring with an attachment point for a turret")) Add(Fitting.New(Fitting.Turret), .5f, false);
            y += row + 2;
            int count = target.FittingCount;
            if (count == 0) { GUI.Label(new Rect(x, y, RightWide, 50), "Add one, then drag it to its place on the part."); return; }
            fitted = Mathf.Clamp(fitted, 0, count - 1);
            if (count > 1)
            {
                int turn = Button(x, y, 26, "<", "The one before") ? -1 : Button(x + 150, y, 26, ">", "The next one") ? 1 : 0;
                if (turn != 0) { fitted = (fitted + turn + count) % count; typing.Clear(); Judge(target.GetFitting(fitted)); }
            }
            Fitting now = target.GetFitting(fitted);
            GUI.Label(new Rect(x + 32, y, 118, 25), Name(now) + (count > 1 ? "  " + (fitted + 1) + "/" + count : ""));
            if (Button(x + RightWide - 70, y, 70, "Remove", "Takes it off the part")) { target.RemoveFitting(fitted); message = ""; typing.Clear(); return; }
            bool changed = false;
            if (!now.IsMiddle)
            {
                bool both = GUI.Toggle(new Rect(x + 182, y, 78, 25), now.both, new GUIContent("Both", "The same on the other side"));
                if (both != now.both) { now.both = both; changed = true; }
            }
            y += row;
            GUI.Label(new Rect(x, y, 60, 25), "Where");
            for (int i = 0; i < 3; i++)
            {
                float wide = (RightWide - 72) / 3;
                bool isHere = now.end == i, press = GUI.Toggle(new Rect(x + 64 + i * (wide + 4), y, wide, 25), isHere, new GUIContent(i == 0 ? "Skin" : i == 1 ? "Rear end" : "Front end",
                    i == 0 ? "On the skin, anywhere round the part" : "On the flat end. Closes the end if it is open"), GUI.skin.button);
                if (press != isHere && (!isHere || i > 0 && target.hollow && target.IsOpen(i == 2))) { Move(now, i); return; }
            }
            y += row;
            float turned = now.place * 360, rear = now.at * target.length;
            if (now.end > 0)
            {
                Vector2 size = target.EndSize(now.end); float side = (now.place - .5f) * size.x, up = (now.at - .5f) * size.y;
                if (Number(x, y, RightWide, "Side", "Distance of its middle from the middle of the end", ref side, -size.x / 2, size.x / 2, -size.x / 2, .025f, "m")) { now.place = Mathf.Clamp01(side / size.x + .5f); changed = true; }
                y += row;
                if (Number(x, y, RightWide, "Up", "How far its middle is above the middle of the end, or below it under 0", ref up, -size.y / 2, size.y / 2, -size.y / 2, .025f, "m")) { now.at = Mathf.Clamp01(up / size.y + .5f); changed = true; }
                y += row;
            }
            else
            {
            if (Number(x, y, RightWide, "Turned", "Where it is: 0 on the belly, 90 on one side, 180 on top, 270 on the other side", ref turned, 0, 355, 0, 5, "\u00b0")) { now.place = Mathf.Repeat(turned / 360, 1); changed = true; }
            y += row;
            if (Number(x, y, RightWide, "Place", "Distance of its middle from the rear end", ref rear, 0, target.length, 0, .025f, "m")) { now.at = Mathf.Clamp01(rear / target.length); changed = true; }
            y += row;
            }
            if (now.kind == Fitting.Turret)
            {
                changed |= Number(x, y, RightWide, "Across", "The width of its ring. A turret put on it sets this by itself", ref now.length, .3f, 2.5f, .1f, .025f, "m"); y += row;
                changed |= Number(x, y, RightWide, "Raised", now.end > 0 ? "How far the ring stands off the end" : "How far the ring stands off the skin", ref now.rise, 0, .6f, 0, .01f, "m"); y += row;
                changed |= Number(x, y, RightWide, "Tilt", now.end > 0 ? "Leans the turret upwards, or down below 0" : "Leans the turret forward, or back below 0", ref now.tilt, -30, 30, -45, 1, "\u00b0");
            }
            else
            {
                changed |= Number(x, y, RightWide, now.end > 0 ? "Wide" : "Long", now.end > 0 ? "Its size across the end" : "Its size along the part", ref now.length, .1f, 2.5f, .08f, .025f, "m"); y += row;
                changed |= Number(x, y, RightWide, "High", now.end > 0 ? "Its size upwards" : "Its size across", ref now.height, .1f, 1.5f, .08f, .025f, "m"); y += row;
                float round = now.round * 100;
                if (Number(x, y, RightWide, "Corners", "0 is square, 100 a round or oval one", ref round, 0, 100, 0, 5, "%")) { now.round = Mathf.Clamp01(round / 100); changed = true; }
                y += row;
                bool blister = now.kind == Fitting.Blister;
                if (blister) changed |= Number(x, y, RightWide, "Out", "How far it stands out", ref now.rise, .03f, .8f, .02f, .01f, "m");
                else if (now.count > 1 && !now.gun) changed |= Number(x, y, RightWide, "Apart", "Between two in the row", ref now.gap, .06f, 1.5f, .06f, .01f, "m");
                y += row;
                if (!now.gun) changed |= Stepper(x, y, 110, "in row", now.end > 0 ? "How many of them, side by side" : "How many of them, one behind the other", ref now.count, 1, 20);
                if (now.glass || !blister)
                {
                    changed |= Stepper(x + 114, y, 106, "bars", "Bars across the glass", ref now.bars, 0, 8);
                    changed |= Stepper(x + 226, y, RightWide - 226, "along", "Bars along the glass", ref now.rails, 0, 4);
                }
                y += row;
                bool gun = GUI.Toggle(new Rect(x, y, 98, 25), now.gun, new GUIContent("Gun mount", "A plate with an attachment point in the middle, for a ball mount gun"));
                if (gun != now.gun) { now.gun = gun; changed = true; }
                if (blister)
                {
                    bool glass = GUI.Toggle(new Rect(x + 114, y, 70, 25), now.glass, new GUIContent("Glass", "Glass, or metal in the color of the skin"));
                    if (glass != now.glass) { now.glass = glass; changed = true; }
                    bool slim = now.end > 0 ? now.slim : GUI.Toggle(new Rect(x + 200, y, 120, 25), now.slim, new GUIContent("Streamlined", "Runs out flat towards the rear"));
                    if (slim != now.slim) { now.slim = slim; changed = true; }
                }
            }
            if (changed) SetFitting(now);
        }

        // ---- on the part

        static readonly Color SpotColor = new Color(.35f, .9f, .85f);

        static void PlaceFittings(Camera camera)
        {
            Transform body = target.part.transform;
            Spot armed = target.Spots.FindLast(s => s.fitting == fitted && Vector3.Dot(body.TransformDirection(s.normal), camera.transform.position - body.TransformPoint(s.middle)) > 0);      // which one of a row, or of the two sides, has the arrows
            foreach (Spot spot in target.Spots)
            {
                if (only && spot.fitting != fitted) continue;
                Fitting f = target.GetFitting(spot.fitting);
                Vector3 on = spot.middle + spot.normal * (f.kind == Fitting.Window ? 0 : f.rise);
                var ball = new Handle { what = Grab.Spot, corner = spot.fitting, hand = spot.other ? -1 : 1, origin = body.TransformPoint(on), way = body.TransformDirection(spot.normal) };
                if (!SolidHandles.OnScreen(camera, ball.origin, out ball.at)) continue;
                ball.faces = Vector3.Dot(ball.way, camera.transform.position - ball.origin) > 0;
                shown.Add(ball);
                if (spot != armed) continue;
                Vector3 along = spot.along, across = Vector3.Cross(along, spot.normal);
                Arrow(camera, body, Grab.SpotLong, spot.middle + along * f.length / 2, along, 10, 62, spot.fitting);
                if (f.kind != Fitting.Turret) Arrow(camera, body, Grab.SpotHigh, spot.middle + across * f.height / 2, across, 10, 62, spot.fitting);
                if (f.kind != Fitting.Window) Arrow(camera, body, Grab.SpotOut, on, spot.normal, 14, 74, spot.fitting);
            }
        }

        static bool AimAt(Camera camera, int held, out float place, out float at, out int end)
        {
            Transform body = target.part.transform;
            Ray sight = camera.ScreenPointToRay(Input.mousePosition);
            return target.AimAt(body.InverseTransformPoint(sight.origin), body.InverseTransformDirection(sight.direction), held, out place, out at, out end);
        }

        static bool TakeFitting(Handle handle, Camera camera)
        {
            if (handle.what < Grab.Spot) return false;
            if (fitted != handle.corner) { fitted = handle.corner; typing.Clear(); }
            pulled = handle; pulledFitting = target.GetFitting(fitted); Judge(pulledFitting);
            if (handle.what == Grab.Spot ? !AimAt(camera, pulledFitting.end, out pulledPlace, out pulledShare, out pulledEnd) : !Along(camera, out pulledAlong)) pulled = null;
            return true;
        }

        static bool PullFitting(Camera camera)
        {
            if (pulled.what < Grab.Spot) return false;
            if (pulled.corner >= target.FittingCount) { pulled = null; return true; }
            bool fine = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            float step = fine ? .005f : .025f;
            Fitting now = pulledFitting.Clone();
            if (pulled.what == Grab.Spot)
            {
                float place, at; int end;
                if (!AimAt(camera, target.GetFitting(fitted).end, out place, out at, out end)) return true;                 // beside the part: it stays at the last place on it
                // over an edge between the skin and an end it jumps to the pointer; else it moves as far as that
                bool jumps = end != pulledFitting.end || pulledEnd != pulledFitting.end;
                now.end = end;
                now.place = jumps ? pulled.hand < 0 ? 1 - place : place : pulledFitting.place + pulled.hand * (place - pulledPlace);
                now.at = jumps ? at : pulledFitting.at + at - pulledShare;
                if (end > 0)
                {
                    Vector2 size = target.EndSize(end);
                    float side = Step((now.place - .5f) * size.x, step), up = Step((now.at - .5f) * size.y, step);
                    if (!fine && Mathf.Abs(side) <= .04f) side = 0;                 // holds on to the middle
                    now.place = side / size.x + .5f; now.at = up / size.y + .5f;
                    now.Tidy();
                    if (now.ToString() != target.GetFitting(fitted).ToString()) { typing.Clear(); SetFitting(now); }
                    return true;
                }
                float turned = Mathf.Repeat(now.place * 360, 360);
                turned = Step(turned, fine ? .5f : 1);
                float quarter = Step(turned, 90);
                if (!fine && Mathf.Abs(turned - quarter) <= 3) turned = quarter;    // holds on to the belly, the sides and the top
                now.place = Mathf.Repeat(turned / 360, 1);
                now.at = Mathf.Clamp(Step(now.at * target.length, step), 0, target.length) / target.length;
            }
            else
            {
                float along;
                if (!Along(camera, out along)) return true;
                float by = along - pulledAlong;
                if (pulled.what == Grab.SpotLong) now.length = Step(now.length + 2 * by, step);
                else if (pulled.what == Grab.SpotHigh) now.height = Step(now.height + 2 * by, step);
                else now.rise = Step(now.rise + by, fine ? .005f : .01f);
            }
            now.Tidy();
            if (now.ToString() == target.GetFitting(fitted).ToString()) return true;
            typing.Clear();
            SetFitting(now);
            return true;
        }

        static string FittingLabel(Handle handle)
        {
            if (handle.corner >= target.FittingCount) return "";
            Fitting f = target.GetFitting(handle.corner);
            if (handle.what == Grab.SpotLong) return (f.kind == Fitting.Turret ? "Across " : f.end > 0 ? "Wide " : "Long ") + f.length.ToString("0.###", Plain) + " m";
            if (handle.what == Grab.SpotHigh) return "High " + f.height.ToString("0.###", Plain) + " m";
            if (handle.what == Grab.SpotOut) return (f.kind == Fitting.Turret ? "Raised " : "Out ") + f.rise.ToString("0.###", Plain) + " m";
            if (f.end > 0 && pulled == handle) { Vector2 size = target.EndSize(f.end); return Name(f) + ":  " + ((f.place - .5f) * size.x).ToString("0.###", Plain) + " m sideways, " + ((f.at - .5f) * size.y).ToString("0.###", Plain) + " m up"; }
            return Name(f) + (pulled != handle ? "" : ":  " + (f.place * 360).ToString("0.#", Plain) + "\u00b0, " + (f.at * target.length).ToString("0.###", Plain) + " m from the rear");
        }
    }
}
