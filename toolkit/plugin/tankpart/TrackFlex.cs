// Wheels, swing arms and belt follow the ground. The physics in KerbachTankTrack feels the ground under every road wheel; this file moves what is drawn. Without KSP, so tests/part.sh can run it.
// All in the part's axes: ahead is +y, down is +z.
using System;
using System.Collections.Generic;
using System.Linq;
using KerbachEngineering.Design;
using UnityEngine;

namespace KerbachEngineering
{
    public class TrackFlex
    {
        // vertices that move: which one, between which two places, and how far from the first to the second
        class Skin { public Vector3[] rest, now; public int[] vertex, place; public float[] share; public float[] drawn; }

        readonly TrackModel model; readonly int n; readonly float[] ahead; readonly float[] ways;     // ways: 0 to n+1 the lower run (both ends stand still), then the same for the upper run
        readonly Skin[] belts; readonly Skin arms;
        /// <summary>m a wheel can rise from where it stands on flat ground, and how far one stays clear of the upper run.</summary>
        public readonly float Most, Clear;
        const float Roof = .03f, Bump = .16f;                               // the upper run may lift this far, and as far as it sags, before it meets the hull; most that any spring gives

        public TrackFlex(TrackModel model)
        {
            this.model = model; n = model.wheels.Count; ways = new float[2 * (n + 2)]; belts = new Skin[model.belts.Length];
            // the places along the track from the front to the rear: a wheel at each end that stands still, the road wheels between them
            bool first = model.drive.y > model.idler.y; Vector3 front = first ? model.drive : model.idler, rear = first ? model.idler : model.drive; ahead = new[] { front.y }.Concat(model.wheels.Select(w => w.y)).Concat(new[] { rear.y }).ToArray();
            float under = model.belts[0].vertices.Where(v => v.y < model.wheels[0].y && v.y > model.wheels[n - 1].y && v.z < model.wheels[0].z).Select(v => v.z).DefaultIfEmpty(-model.rest).Max();
            Clear = Mathf.Max(0, model.wheels[0].z - model.wheelRadius - under); Most = Mathf.Min(Bump, Clear + model.sag + Roof); arms = Arms();
        }

        /// <summary>z of the line between the lower and the upper run at this place along the track.</summary>
        float Middle(int i, float t) { return Mathf.Lerp(High(i), High(i + 1), t); }
        float High(int i) { return i == 0 || i == n + 1 ? (ahead[i] == model.drive.y ? model.drive.z : model.idler.z) : model.wheels[i - 1].z; }

        Skin Belt(PartMesh mesh)
        {
            var s = new Skin { rest = mesh.vertices.ToArray(), now = mesh.vertices.ToArray() }; var vertex = new List<int>(); var place = new List<int>(); var share = new List<float>();
            for (int v = 0; v < s.rest.Length; v++)
            {
                Vector3 p = s.rest[v]; if (p.y >= ahead[0] || p.y <= ahead[n + 1]) continue;
                int i = 0; while (i < n && p.y < ahead[i + 1]) i++; float t = Mathf.Clamp01((ahead[i] - p.y) / Mathf.Max(1e-4f, ahead[i] - ahead[i + 1]));
                bool low = p.z > Middle(i, t); vertex.Add(v); place.Add(low ? i : i + n + 2); share.Add(t * t * (3 - 2 * t));      // level at every wheel
            }
            s.vertex = vertex.ToArray(); s.place = place.ToArray(); s.share = share.ToArray(); return s;
        }

        Skin Arms()
        {
            // an arm only goes along with its own wheel, less the nearer to its pivot
            var s = new Skin { rest = model.arms.vertices.ToArray(), now = model.arms.vertices.ToArray() }; int[] all = Enumerable.Range(0, s.rest.Length).Where(v => model.armWheel[v] >= 0 && model.armSwing[v] > 0).ToArray();
            s.vertex = all; s.place = all.Select(v => model.armWheel[v] + 1).ToArray(); s.share = all.Select(v => model.armSwing[v]).ToArray(); return s;
        }

        /// <summary>How far each wheel stands above its place on flat ground, m; below it: less than 0.</summary>
        public void Set(float[] up)
        {
            for (int i = 0; i < n; i++) { ways[i + 1] = -up[i]; ways[i + n + 3] = -Mathf.Max(0, up[i] - Clear); }
        }

        /// <summary>The belt in this position between two links, or null if what is drawn is still right to 2 mm.</summary>
        public Vector3[] BeltShape(int phase) { Skin s = belts[phase] ?? (belts[phase] = Belt(model.belts[phase])); return Same(s) ? null : Bend(s, false); }
        public Vector3[] ArmShape() { return Same(arms) ? null : Bend(arms, true); }

        bool Same(Skin s)
        {
            if (s.drawn == null) { s.drawn = new float[ways.Length]; }
            for (int i = 0; i < ways.Length; i++) if (Mathf.Abs(ways[i] - s.drawn[i]) > .002f) return false; return true;
        }

        Vector3[] Bend(Skin s, bool arm)
        {
            Array.Copy(ways, s.drawn, ways.Length); int[] vertex = s.vertex, place = s.place; float[] share = s.share; Vector3[] rest = s.rest, now = s.now;
            for (int k = 0; k < vertex.Length; k++) { int v = vertex[k], i = place[k]; float t = share[k]; now[v].z = rest[v].z + (arm ? ways[i] * t : ways[i] + (ways[i + 1] - ways[i]) * t); }
            return now;
        }
    }
}
