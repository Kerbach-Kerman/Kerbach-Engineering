// The numbers behind the water physics, all in one place, so that better ones can be put in without touching the mathematics (WaterHull.cs).
namespace KerbachEngineering.Water
{
    public static class WaterFigures
    {
        // ---- planing and slamming: the water a V bottom pushes aside (momentum in strips, after Wagner, von Karman and Zarnick)
        public static float PileUp = 1.4f;            // the water rises beside a wedge that goes in: its wet half width is this times the still water's
        public static float AddedMass = 1f;             // share of a half cylinder of water, as wide as the wet bottom, that moves with it
        public static float VeeLoss = .8f;             // a sharper V moves less of it: this share less for every radian of dead rise
        public static float CrossFlow = .6f;             // drag of the bottom pushed straight down once its chines are wet
        public static float TransomReach = .34f;        // how far ahead of a step or transom the pressure falls off: this times beam times speed / sqrt(g beam)

        // ---- a step or transom runs dry: speed / sqrt(g times its depth)
        public static float DryFrom = 1f, DryAt = 2.5f;

        // ---- friction: ITTC 1957 line, and an allowance for rivets, seams and paint
        public static float Rough = .0006f;
        public static float Viscosity = 1.19e-6f;       // m2/s, sea water at 15 degrees

        // ---- drifting sideways
        public static float SideDrag = .9f, SideLift = .8f;     // the flat side's drag; the lift of a hull at a slant, share of a slender wing's

        // ---- bobbing: the waves a heaving or rolling hull sends out, as a share of the damping that would just stop it from swinging
        public static float Heave = .22f;

        // while planing: extra damping of nodding and bouncing, for the inertia of the water that the strips leave out. ESTIMATE
        public static float Calm = .6f;

        // ---- waves of the hull at low speed: drag as a share of the weight the water carries, by speed / sqrt(g times wet length), for a hull whose length is
        // 5 times the cube root of its volume; a stubbier one makes more (squared). The hump of a planing hull is NOT in here: it comes from its trim.
        // ESTIMATE
        public static readonly float[] WaveSpeed = { 0, .2f, .3f, .4f, .5f, .6f, .8f, 1.1f, 1.6f };
        public static readonly float[] WaveDrag = { 0, .002f, .010f, .035f, .070f, .065f, .045f, .020f, 0 };

        public static float Wave(float froude)
        {
            for (int i = 1; i < WaveSpeed.Length; i++)
                if (froude < WaveSpeed[i]) return WaveDrag[i - 1] + (WaveDrag[i] - WaveDrag[i - 1]) * (froude - WaveSpeed[i - 1]) / (WaveSpeed[i] - WaveSpeed[i - 1]);
            return 0;
        }

        // ---- a water rudder, a small flat plate: lift for every radian it stands across the flow, until it stalls. ESTIMATE
        public static float RudderLift = 2.6f, RudderMost = .9f;

        /// <summary>Force on a rudder blade. flow: how the blade moves through the water; degrees: how far it is turned, plus = trailing edge to +x.</summary>
        public static UnityEngine.Vector3 Rudder(UnityEngine.Vector3 flow, float degrees, float area, float density, float most = 0)
        {
            float a = degrees * UnityEngine.Mathf.Deg2Rad, speed = new UnityEngine.Vector2(flow.x, flow.y).magnitude;
            if (speed < .01f) return UnityEngine.Vector3.zero;
            var square = new UnityEngine.Vector3(UnityEngine.Mathf.Cos(a), UnityEngine.Mathf.Sin(a), 0);         // the way its face looks
            float slant = UnityEngine.Vector3.Dot(flow, square) / speed, push = UnityEngine.Mathf.Clamp(slant * RudderLift, -(most > 0 ? most : RudderMost), most > 0 ? most : RudderMost);
            return square * (-.5f * density * speed * speed * area * push);
        }
    }
}
