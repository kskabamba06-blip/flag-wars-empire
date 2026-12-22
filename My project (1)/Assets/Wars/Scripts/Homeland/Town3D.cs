using System;
using System.Collections.Generic;
using UnityEngine;

namespace Wars
{
    /// <summary>Everything the 3D town has to know about the country. The game fills it every frame.</summary>
    public class TownPlan
    {
        public string Land = "siga", TankName = "";
        public int[] Levels = new int[Homeland.Places];
        public int Building = -1, Green, Gun = 1, Armour = 1, TankSize = 1, TankColour;
        public double People = 10, Soldiers;
        /// <summary>From 0 (January) to 1 (December).</summary>
        public float Season = 0.5f;
        public bool Mine, Deep, Strife, Tank, Greenhouse, Truck, Drone, Plane, Lamp;
        public readonly List<string> Names = new List<string>();
        public readonly List<int> Jobs = new List<int>();

        public void Read(Homeland h)
        {
            var s = h.S;
            Land = h.Land.Id;
            for (int i = 0; i < Levels.Length; i++) Levels[i] = s.Levels[i];
            Building = s.Building;
            Green = s.Green;
            People = s.People;
            Soldiers = s.Soldiers;
            Mine = false;
            for (int i = 5; i < 9; i++) Mine |= s.Mines[i];
            Deep = s.DeepOpen;
            Strife = s.Fitnah.On;
            Tank = s.Tank.Made;
            TankName = s.Tank.Name;
            Gun = Mathf.Clamp(s.Tank.Gun, 1, 3);
            Armour = Mathf.Clamp(s.Tank.Armour, 1, 3);
            TankSize = s.Tank.Size;
            TankColour = Mathf.Clamp(s.Tank.Colour, 0, VillageView.TankColors.Length - 1);
            Greenhouse = h.Knows("Greenhouse");
            Truck = h.Knows("Truck");
            Drone = h.Knows("Drone");
            Plane = h.Knows("Aircraft");
            Lamp = h.Knows("Lamp");
            Names.Clear();
            Jobs.Clear();
            foreach (var p in s.Leaders) { Names.Add(p.Name); Jobs.Add(p.Job); }
        }

        /// <summary>Changes when something has to be built or taken away.</summary>
        public int Look
        {
            get
            {
                int n = 17;
                foreach (int l in Levels) n = n * 31 + l;
                n = n * 31 + Building;
                n = n * 31 + Green;
                n = n * 31 + (Tank ? 1 + Gun + Armour * 4 + TankSize * 16 + TankColour * 64 : 0);
                foreach (bool b in new[] { Mine, Deep, Greenhouse, Truck, Drone, Plane, Lamp }) n = n * 31 + (b ? 1 : 0);
                return n == 0 ? 1 : n;
            }
        }
    }

    /// <summary>
    /// The town of "From Zero" in 3D: the farms on the left, the town in the middle and the army on the right, next to the water.
    /// This file has the camera, the light of the day, the names and the clicks. Town3DBuild puts up the buildings and Town3DLife makes everything move.
    /// </summary>
    public partial class Town3D
    {
        public const int Layer = 28; // the 3D town has its own layer, so the camera of the map does not see it
        private static readonly float[] LandAt = { -160f, 0f, 141f }, LandZ = { 6f, 11f, 11f };

        public readonly TownPlan Plan = new TownPlan();
        public readonly Stage3D Stage;
        /// <summary>The flag on the pole.</summary>
        public string Flag = "";
        /// <summary>True while the mouse is over a window or a button.</summary>
        public Func<bool> Blocked;

        private readonly TownWalk walk = new TownWalk();
        private readonly Crowd still = new Crowd(), woods = new Crowd { Room = new Bounds(Vector3.zero, Vector3.one * 3000f) }, crowd = new Crowd();
        private readonly Puffs puffs = new Puffs();
        private readonly int kind;
        private DayLook look;
        private float now, dark;

        public Town3D(string land)
        {
            Plan.Land = land;
            kind = land == "tawil" ? 0 : land == "siga" ? 1 : 2;
            Stage = new Stage3D("Town 3D", Layer);
            Stage.Root.gameObject.AddComponent<TownStep>().Town = this;
            spot = LandSpot(Town);
        }

        public void Destroy()
        {
            Hide();
            puffs.Destroy();
            ground?.Destroy();
            foreach (var o in own) Solid.Kill(o);
            Stage.Destroy();
        }

        // ---------- On and off ----------

        private int wanted = -99, maskBefore;
        private Camera mapCam;

        /// <summary>Call this as long as the town should be on the screen.</summary>
        public void Want()
        {
            wanted = Time.frameCount;
            if (Stage.On && mapCam != null) return;
            Stage.On = true;
            mapCam = Camera.main;
            if (mapCam == null || mapCam == Stage.Cam) { mapCam = null; return; }
            maskBefore = mapCam.cullingMask;
            mapCam.cullingMask = 0; // the map is behind the town: nobody sees it
        }

        public void Hide()
        {
            if (mapCam != null) mapCam.cullingMask = maskBefore;
            mapCam = null;
            if (Stage.Root != null) Stage.On = false;
        }

        public class TownStep : MonoBehaviour
        {
            public Town3D Town;
            private void LateUpdate()
            {
                if (Town == null) return;
                if (Time.frameCount - Town.wanted > 2) { Town.Hide(); return; }
                Stage3D.Watch();
                Town.Step(Time.unscaledTime, Mathf.Min(0.1f, Time.unscaledDeltaTime));
            }
        }

        // ---------- One moment ----------

        private int built;

        public void Step(float time, float dt)
        {
            now = time;
            if (built != Plan.Look) { bool first = built == 0; built = Plan.Look; Build(first); }
            MoveCamera(dt);
            dark = Dark(time);
            float day = Mathf.Repeat(time / DayLong + 0.25f, 1f) * 2f; // 0 to 1: the sun is up
            MakeSky(time, dt);
            look = Stage3D.Day(day < 1f ? day : day < 1.5f ? 1f : 0f, dark, kind);
            look = Cloudy(look);
            Stage.Use(look, time, Mathf.Max(0f, cover));
            Stage3D.Prepare(Walking ? 95f : far * 2f + 60f);
            crowd.Clear();
            puffs.Begin(Stage.Cam);
            Live(time, dt);
            still.Draw(Stage.Cam);
            woods.Draw(Stage.Cam, false);
            crowd.Draw(Stage.Cam);
            puffs.Draw(Stage.Cam);
        }

        /// <summary>From 0 (day) to 1 (night).</summary>
        private static float Dark(float time) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Cos(time / DayLong * Mathf.PI * 2f) * -1.6f - 0.5f));

        /// <summary>A colour in the light of this moment, for smoke and dust.</summary>
        private Color Lit(Color c, float alpha)
        {
            Color light = look.Above * 1.1f + look.Sun.linear * (look.SunPower * 0.62f);
            Color l = c.linear;
            Color r = new Color(l.r * light.r, l.g * light.g, l.b * light.b).gamma;
            r.a = alpha;
            return r;
        }

        // ---------- The camera ----------

        private int landNow = Town;
        public const int Town = VillageView.Town, Lands = VillageView.Lands;
        private Vector2 spot, spotGoal;
        private float far = 130f, farGoal = 130f, turn, turnGoal, tilt, tiltGoal;
        private bool started, flying, held;
        private Vector2 heldAt, heldGround;

        /// <summary>True while (and just after) the player moved the view with the left button, so it is not a click.</summary>
        public bool Dragged { get; private set; }

        /// <summary>The land on the screen. Set it and the camera flies there.</summary>
        public int Land
        {
            get => landNow;
            set { landNow = Mathf.Clamp(value, 0, Lands - 1); spotGoal = LandSpot(landNow); farGoal = HomeFar; turnGoal = tiltGoal = 0f; flying = true; }
        }

        private static Vector2 LandSpot(int land) => new Vector2(LandAt[land], LandZ[land]);

        // A small village is seen from closer by than a city.
        private float HomeFar { get { int l = Plan.Levels[0]; return landNow != Town ? 128f : l >= Homeland.CityLevel ? 134f : l >= Homeland.TownLevel ? 116f : 84f + l * 7f; } }

        /// <summary>For pictures: puts the camera somewhere at once.</summary>
        public void Look(float x, float z, float distance, float turned = 0f, float tilted = 0f)
        {
            started = true;
            flying = false;
            spot = spotGoal = new Vector2(x, z);
            far = farGoal = distance;
            turn = turnGoal = turned;
            tilt = tiltGoal = tilted;
            PlaceCamera();
        }

        private void PlaceCamera()
        {
            var cam = Stage.Cam;
            float close = Mathf.InverseLerp(26f, 200f, far), down = Mathf.Clamp(Mathf.Lerp(5f, 27f, Mathf.Pow(close, 0.95f)) + tilt, 4f, 78f);
            float high = ground != null ? Mathf.Max(0f, ground.Height(spot.x, spot.y)) : 0f;
            cam.fieldOfView = Mathf.Lerp(44f, 37f, close);
            cam.transform.rotation = Quaternion.Euler(down, turn, 0f);
            Vector3 at = new Vector3(spot.x, high + 2.5f, spot.y) - cam.transform.forward * far;
            float least = (ground != null ? ground.Height(at.x, at.z) : 0f) + 3f;
            if (at.y < least) at.y = least;
            cam.transform.position = at;
            cam.nearClipPlane = Mathf.Max(0.5f, far * 0.2f);
            if (mix < 1f && !Walking) // up from the street
            {
                mix = Mathf.Min(1f, mix + Mathf.Min(0.05f, Time.unscaledDeltaTime) / 1.1f);
                float m = mix * mix * (3f - 2f * mix);
                cam.transform.position = Vector3.Lerp(mixFrom, at, m);
                cam.transform.rotation = Quaternion.Slerp(mixTurn, cam.transform.rotation, m);
                cam.nearClipPlane = 0.5f;
            }
            cam.farClipPlane = 2600f;
        }

        private bool GroundAt(Vector2 pixel, out Vector2 p)
        {
            var ray = Stage.Cam.ScreenPointToRay(pixel);
            p = Vector2.zero;
            if (ray.direction.y > -0.02f) return false;
            float t = -ray.origin.y / ray.direction.y;
            p = new Vector2(ray.origin.x + ray.direction.x * t, ray.origin.z + ray.direction.z * t);
            return t < 900f;
        }

        private void MoveCamera(float dt)
        {
            if (Walking) { if (Application.isPlaying) Feet(dt); PlaceEye(dt); return; }
            if (!started) { started = true; far = farGoal = HomeFar; spot = spotGoal = LandSpot(landNow); }
            if (Application.isPlaying) Hands(dt);
            float quick = 1f - Mathf.Exp(-(flying ? 4.5f : 14f) * dt);
            spot = Vector2.Lerp(spot, spotGoal, quick);
            far = Mathf.Lerp(far, farGoal, quick);
            turn = Mathf.Lerp(turn, turnGoal, quick);
            tilt = Mathf.Lerp(tilt, tiltGoal, quick);
            if (flying && (spot - spotGoal).sqrMagnitude < 0.5f && Mathf.Abs(far - farGoal) < 0.5f) flying = false;
            PlaceCamera();
        }

        // The mouse, the fingers and the keys.
        private void Hands(float dt)
        {
            Vector2 pointer = GameInput.PointerScreen, moved = GameInput.PointerDelta;
            bool blocked = Blocked != null && Blocked();
            if (GameInput.ClickPressed) { held = !blocked && GroundAt(pointer, out heldGround); heldAt = pointer; Dragged = false; }
            if (!GameInput.ClickHeld) held = false;
            if (held && (pointer - heldAt).sqrMagnitude > 90f) Dragged = true;
            if (held && Dragged && GroundAt(pointer, out Vector2 at)) { spotGoal += heldGround - at + (spot - spotGoal); spot = spotGoal; flying = false; }
            if (!blocked && GameInput.DragHeld)
            {
                flying = false;
                if (GameInput.ByTouch) spotGoal -= Along(moved) * (far * 0.7f / Mathf.Max(1, Screen.height));
                else { turnGoal = Mathf.Clamp(turnGoal + moved.x * 0.16f, -70f, 70f); tiltGoal = Mathf.Clamp(tiltGoal - moved.y * 0.12f, -22f, 45f); }
            }
            if (!GameInput.Typing && !blocked)
            {
                Vector2 keys = GameInput.Move;
                if (keys != Vector2.zero) { flying = false; spotGoal += Along(keys) * (far * 0.75f * dt); }
            }
            float wheel = blocked ? 0f : GameInput.Scroll;
            if (Mathf.Abs(wheel) > 0.001f)
            {
                flying = false;
                float to = Mathf.Clamp(farGoal * Mathf.Pow(0.88f, wheel), 26f, 215f);
                if (GroundAt(pointer, out Vector2 p) && to < farGoal) spotGoal = Vector2.Lerp(p, spotGoal, to / farGoal); // towards what you point at
                farGoal = to;
            }
            spotGoal = new Vector2(Mathf.Clamp(spotGoal.x, -232f, 214f), Mathf.Clamp(spotGoal.y, -50f, 100f));
            if (!flying) landNow = spotGoal.x < -82f ? 0 : spotGoal.x < 80f ? 1 : 2;
        }

        // A way on the screen, on the ground.
        private Vector2 Along(Vector2 screen) { float a = turn * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a); return new Vector2(screen.x * c + screen.y * s, -screen.x * s + screen.y * c); }

        // ---------- Names and clicks ----------

        private bool OnScreen(Vector3 p, out Vector2 gui)
        {
            Vector3 s = Stage.Cam.WorldToScreenPoint(p);
            gui = new Vector2(s.x / Ui.Scale, (Screen.height - s.y) / Ui.Scale);
            return s.z > 0f && gui.x > -100f && gui.y > -40f && gui.x < Ui.Width + 100f && gui.y < Ui.Height + 40f;
        }

        /// <summary>Writes the names under the buildings and over the leaders. Call it from OnGUI.</summary>
        public void DrawNames()
        {
            if (Event.current.type != EventType.Repaint || !Stage.On) return;
            UiBatch.Begin();
            try { DrawAllNames(); }
            finally { UiBatch.End(); }
            DrawTalk();
        }

        private void DrawAllNames()
        {
            foreach (var t in things.Values)
            {
                if (t.Name == null || t.R == null) continue;
                var b = t.Box;
                if (Walking)
                {
                    float away = new Vector2(Mathf.Clamp(me.x, b.min.x, b.max.x) - me.x, Mathf.Clamp(me.y, b.min.z, b.max.z) - me.y).magnitude;
                    if (away > 55f || !OnScreen(new Vector3(b.center.x, Mathf.Min(b.max.y + 0.8f, 7f), b.min.z - 0.5f), out Vector2 q)) continue;
                    Ui.MapText(new Rect(q.x - 130f, q.y - 12f, 260f, 24f), t.Name, 17, Mathf.Clamp01((55f - away) / 15f), null);
                    continue;
                }
                if (!OnScreen(t.Above ? new Vector3(b.center.x, b.max.y + 0.6f, b.center.z) : new Vector3(b.center.x, 0.2f, b.min.z - 1.2f), out Vector2 p)) continue;
                Ui.MapText(new Rect(p.x - 110f, t.Above ? p.y - 20f : p.y - 4f, 220f, 20f), t.Name, t == hover ? 16 : 14, 1f, t == hover ? new Color(1f, 0.86f, 0.4f) : (Color?)null);
            }
            foreach (var n in named) if ((!Walking || new Vector2(n.at.x - me.x, n.at.z - me.y).sqrMagnitude < 1600f) && OnScreen(n.at, out Vector2 p)) Ui.MapText(new Rect(p.x - 110f, p.y - 20f, 220f, 20f), n.name, 13, 0.9f, new Color(1f, 0.95f, 0.75f));
        }

        private Thing hover;

        private Thing Pick(Vector2 gui)
        {
            var ray = Stage.Cam.ScreenPointToRay(new Vector3(gui.x * Ui.Scale, Screen.height - gui.y * Ui.Scale, 0f));
            Thing best = null;
            float close = 1e9f;
            foreach (var t in things.Values)
                if (t.Place >= 0 && t.R != null && t.Box.IntersectRay(ray, out float d) && d < close) { close = d; best = t; }
            return best;
        }

        /// <summary>The building under the mouse gets a ring of light.</summary>
        public void Point(Vector2 gui, bool free) => hover = free && !Walking && !GameInput.ByTouch ? Pick(gui) : null;

        /// <summary>What stands at this spot of the screen: a place of Homeland, the mine, or -1.</summary>
        public int At(Vector2 gui) => Pick(gui)?.Place ?? -1;
    }
}
