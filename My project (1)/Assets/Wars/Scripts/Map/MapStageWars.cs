using System.Collections.Generic;
using UnityEngine;

namespace Wars
{
    // The wars of the map in 3D: armies that walk, turn and shoot at each other, ships, planes, missiles, explosions, and what they leave behind.
    // It only shows a war. Nothing here changes one, so everybody online can see small things differently.
    public partial class MapStage
    {
        private class Moves
        {
            public Vector2 At, Speed, Foe;
            public float Turn, Walk, Step, Look, Seen0;
            public int Seen;
            public bool HasFoe;
        }
        private struct Mark { public Vector2 At; public float Born, Big, Turn; public int Number; public bool Wreck, Dust; public string Model; }
        private class Pass { public Vector2 Start, End, Aim; public float Born, Time; public int Planes, Number; public bool Dropped; public Color Paint; public int Year; }

        private readonly Dictionary<LiveWar.Unit, Moves> moves = new Dictionary<LiveWar.Unit, Moves>();
        private readonly HashSet<LiveWar.Blast> known = new HashSet<LiveWar.Blast>();
        private readonly List<Mark> marks = new List<Mark>();                    // burnt ground and wrecks
        private readonly List<LiveWar.Blast> own = new List<LiveWar.Blast>();    // explosions that are only for the eye
        private readonly List<Pass> passes = new List<Pass>();
        private float nextPass;
        private static readonly Vector2[] Places = { new Vector2(0f, -1.1f), new Vector2(-1.7f, 0.7f), new Vector2(1.7f, 0.7f), new Vector2(0f, 2.2f) };
        private int purge;

        private static int Number(object o) => (System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(o) * 7919 & 0x7fffffff) % 9973;

        /// <summary>How big a group of soldiers is on the screen, in the units of Ui.</summary>
        public static float UnitSize => Mathf.Clamp(Screen.height / (2f * Map3D.Size) / Ui.Scale * 0.55f, 9f, 20f) * Mathf.Lerp(1.9f, 1f, Mathf.InverseLerp(2f, 9f, Map3D.Size));

        /// <summary>How high above the ground its flag flies, in degrees.</summary>
        public static float FlagHigh => UnitSize * 1.5f * 2f * Map3D.Size / Screen.height * Ui.Scale;

        /// <summary>Where this army is drawn: it glides after its real place, so that nothing jumps.</summary>
        public static Vector2 PlaceOf(LiveWar.Unit u) => me != null && me.moves.TryGetValue(u, out var m) ? m.At : u.At;

        private static float Rand(int n, int k) => Mathf.Repeat(Mathf.Sin(n * 12.9898f + k * 78.233f) * 43758.547f, 1f);

        private void DrawWar(Fight f)
        {
            float metre = UnitSize * one * 1.35f / 2.1f, dt = Application.isPlaying ? Mathf.Clamp(Time.unscaledDeltaTime, 0.001f, 0.1f) : 0.02f;
            bool old = f.War.Old, few = Stage3D.Slow > 0;
            int year = f.Year;
            Color dust = C("B8A27C");
            purge++;
            foreach (var u in f.War.Units)
            {
                int n = Number(u), kind = n % 10;
                bool tank = !old && year >= 1915 && kind >= 5 && kind < 9;
                if (!moves.TryGetValue(u, out var m)) moves[u] = m = new Moves { At = u.At, Turn = Turn(u.Of.Side == 0 ? Vector2.right : Vector2.left), Look = now + Rand(n, 1) * 0.7f, Seen0 = u.Seen };
                bool jumped = u.Seen < m.Seen0 - 0.3f || (u.At - m.At).sqrMagnitude > 16f;
                if (jumped)
                {
                    if (tank && m.Seen0 > 0.7f && seen.Contains(m.At) && marks.Count < 40 && Rand(n, purge) < 0.5f) marks.Add(new Mark { At = m.At, Born = now, Big = metre, Turn = m.Turn, Number = n, Wreck = true, Model = "small/8" });
                    m.At = u.At;
                    m.Speed = Vector2.zero;
                    m.Look = now;
                }
                m.Seen0 = u.Seen;
                m.Seen = purge;
                Vector2 was = m.At;
                m.At = Vector2.SmoothDamp(m.At, u.At, ref m.Speed, 0.3f, 99f, dt);
                Vector2 went = m.At - was;
                float fast = went.magnitude / dt / Mathf.Max(0.001f, metre); // in its own metres a second
                m.Walk = Mathf.MoveTowards(m.Walk, fast > 0.35f ? 1f : 0f, dt * 3f);
                m.Step += dt * 8f * Mathf.Max(0.15f, m.Walk);
                if (!seen.Contains(m.At) || u.Seen < 0.03f) continue;
                if (now >= m.Look) // who stands on the other side?
                {
                    m.Look = now + 0.7f;
                    float best = Mathf.Max(1.5f, metre * 26f);
                    best *= best;
                    m.HasFoe = false;
                    foreach (var o in f.War.Units)
                    {
                        if (o.Of.Side == u.Of.Side || o.Seen < 0.5f) continue;
                        float d = (o.At - m.At).sqrMagnitude;
                        if (d < best) { best = d; m.Foe = o.At; m.HasFoe = true; }
                    }
                }
                if (fast > 0.35f && fast < 200f) m.Turn = Mathf.MoveTowardsAngle(m.Turn, Turn(went), dt * (tank ? 110f : 260f));
                else if (m.HasFoe) m.Turn = Mathf.MoveTowardsAngle(m.Turn, Turn(m.Foe - m.At), dt * (tank ? 60f : 160f));
                float turn = m.Turn, size = metre * Mathf.Lerp(0.3f, 1f, u.Seen), a0 = turn * Mathf.Deg2Rad;
                Color paint = Color.Lerp(u.Of.Side == 0 ? f.Red : f.Blue, year >= 1915 ? C("7C8466") : u.Of.Nation.Color, year >= 1915 ? 0.34f : 0.2f) * (year >= 1915 ? 0.8f : 1f); // red against blue, so you always know who is who
                Vector2 way = new Vector2(-Mathf.Sin(a0), -Mathf.Cos(a0)), side = new Vector2(way.y, -way.x);
                void Group(string a, string b, float each, int count, float wide, float legs = 1f)
                {
                    for (int i = 0; i < count; i++)
                    {
                        Vector2 p = Places[i] * wide;
                        Stand(i % 2 == 0 ? a : b, m.At + (side * p.x - way * p.y) * size, size * each, turn + (i * 37 + n) % 17 - 8f, paint, m.Step + i, m.Walk * legs);
                    }
                }
                bool horses = false;
                if (old)
                {
                    if (kind < 5) Group("small/2", "small/2", 1f, 3, 0.8f);
                    else if (kind < 8) Group("small/3", "small/3", 1f, 3, 0.8f);
                    else { horses = true; Group(n % 3 == 0 ? "small/6" : "small/5/" + n % 3, "small/5/" + (n + 1) % 3, 0.85f, 2, 0.8f); }
                }
                else if (year < 1915)
                {
                    if (kind < 7) Group("small/4", "small/4", 1f, 3, 0.8f);
                    else if (kind == 7) { horses = true; Group("small/5/" + n % 3, "small/5/" + (n + 1) % 3, 0.85f, 2, 0.8f); }
                    else Group("small/7", "small/4", 0.95f, 2, 0.8f);
                }
                else if (kind < 5) Group("small/1", "small/1", 1f, 3, 0.8f);
                else if (tank) Group("small/8", "small/8", 0.52f, 1, 0f);
                else Group("small/9", "small/1", 0.75f, 2, 0.8f);

                if (m.Walk > 0.3f && (tank || horses) && !few) // dust behind everything heavy and fast
                    for (int k = 0; k < 3; k++)
                    {
                        float life = Mathf.Repeat(now * 1.3f + k / 3f + n * 0.13f, 1f);
                        Color c = dust;
                        c.a = 0.42f * (1f - life) * m.Walk;
                        puffs.Add(Map3D.At(m.At - way * (1.2f + life * 2.6f) * size + side * (k - 1) * 0.5f * size, (0.25f + life * 0.7f) * size), (0.5f + life * 1.1f) * size, c, 1f, 1, k + n);
                    }
                if (old || m.Walk > 0.4f) continue;
                Shoot(m, n, size, way, tank || kind >= 5 && year >= 1915, year, few);
            }
            if (purge % 600 == 0) { var gone = new List<LiveWar.Unit>(); foreach (var p in moves) if (purge - p.Value.Seen > 300) gone.Add(p.Key); foreach (var g in gone) moves.Remove(g); }

            foreach (var s in f.War.Shots) DrawShot(s, s.From.Side == 0 ? f.Red : f.Blue, old, year, metre);
            foreach (var b in f.War.Blasts)
            {
                if (!seen.Contains(b.At)) continue;
                if (known.Add(b) && marks.Count < 40) marks.Add(new Mark { At = b.At, Born = now, Big = BlastSize(b), Turn = Number(b), Number = Number(b), Dust = old });
                Blast(b, old);
            }
            if (known.Count > 400) known.Clear();
            if (!old && year >= 1915 && !few) Planes(f, metre);
        }

        // Rifles send quick streaks of light, big guns a shell that throws up earth where it falls.
        private void Shoot(Moves m, int n, float size, Vector2 way, bool heavy, int year, bool few)
        {
            float beat = Mathf.Repeat(now * (heavy ? 0.33f : 0.42f) + n * 0.618f, 1f);
            Vector3 from = Map3D.At(m.At + way * (heavy ? 3.1f : 1f) * size, (heavy ? 1.1f : 1.2f) * size);
            if (beat < 0.035f)
            {
                puffs.Add(from, size * (heavy ? 1.5f : 0.6f), new Color(1f, 0.8f, 0.35f, 0.95f), 0.1f, 0);
                if (heavy && Map3D.Size < 16f) puffs.Flat(Map3D.At(m.At + way * 3f * size, 0.06f * size), size * 2.6f, size * 2.6f, new Color(1f, 0.7f, 0.3f, 0.35f * Mathf.Lerp(0.6f, 1f, dark)));
            }
            else if (beat < 0.3f && (heavy || year < 1915)) puffs.Add(from + (Vector3)(way * beat * 3f * size) + Vector3.back * beat * 3f * size, size * (0.4f + beat * 3f), new Color(0.85f, 0.84f, 0.8f, 0.5f * (1f - beat / 0.3f)), 1f, 1, n);
            if (!m.HasFoe || few) return;
            int shot = Mathf.FloorToInt(now * (heavy ? 0.33f : 0.42f) + n * 0.618f);
            Vector2 aim = m.Foe + new Vector2(Rand(n, shot) - 0.5f, Rand(shot, n) - 0.5f) * size * 5f;
            Vector3 to = Map3D.At(aim, 0.5f * size);
            if (year < 1915) return; // a musket ball cannot be seen
            if (!heavy)
            {
                for (int k = 0; k < 4; k++)
                {
                    float t = beat * 7f - k * 0.3f;
                    if (t <= 0f || t >= 1f) continue;
                    Vector3 p = Vector3.Lerp(from, to, t), q = Vector3.Lerp(from, to, Mathf.Min(1f, t + 0.16f));
                    puffs.Line(p, q, size * 0.075f, new Color(1f, 0.82f, 0.42f, 0.95f));
                }
                return;
            }
            float fly = beat / 0.07f;
            if (fly < 1f) { puffs.Line(Vector3.Lerp(from, to, fly), Vector3.Lerp(from, to, Mathf.Min(1f, fly + 0.2f)), size * 0.13f, new Color(1f, 0.72f, 0.35f, 1f)); return; }
            float after = (beat - 0.07f) / 0.4f;
            if (after >= 1f || !seen.Contains(aim)) return;
            if (after < 0.16f) puffs.Add(to, size * 2f, new Color(1f, 0.72f, 0.3f, 1f - after / 0.16f), 0.1f, 0);
            for (int k = 0; k < 4; k++)
                puffs.Add(Map3D.At(aim + new Vector2(Rand(n, k) - 0.5f, Rand(k, n) - 0.5f) * size * (1f + after * 2f), size * (0.4f + after * (1.5f + k * 0.7f))), size * (0.6f + after * 1.1f), new Color(0.42f, 0.34f, 0.25f, 0.7f * (1f - after)), 1f, 1, k + n);
        }

        // ---------- Planes that fly over the front ----------

        private void Planes(Fight f, float metre)
        {
            if (Map3D.Size < 26f && now > nextPass && passes.Count < 2)
            {
                nextPass = now + 5f + Random.value * 6f;
                LiveWar.Unit from = null;
                Moves at = null;
                int seenNow = 0;
                foreach (var u in f.War.Units) // one of the armies that stand at the front in this view
                    if (moves.TryGetValue(u, out var m) && m.HasFoe && seen.Contains(m.At) && Random.Range(0, ++seenNow) == 0) { from = u; at = m; }
                if (from != null)
                {
                    Vector2 way = at.Foe - at.At;
                    way = (way.sqrMagnitude > 1e-6f ? way.normalized : Vector2.right) + Random.insideUnitCircle * 0.7f;
                    way.Normalize();
                    float far = Mathf.Max(metre * 45f, Map3D.Size * 1.5f);
                    passes.Add(new Pass { Start = at.Foe - way * far, End = at.Foe + way * far, Aim = at.Foe, Born = now, Time = f.Year < 1950 ? 6.5f : 4.2f, Planes = 1 + Random.Range(0, 3), Number = Random.Range(0, 999), Paint = from.Of.Side == 0 ? f.Red : f.Blue, Year = f.Year });
                }
            }
        }

        private void DrawPass(Pass p, float metre)
        {
            float t = (now - p.Born) / p.Time;
            Vector2 way = p.End - p.Start;
            float length = way.magnitude;
            Vector3 d = new Vector3(way.x, way.y, 0f) / length;
            Vector2 across = new Vector2(d.y, -d.x);
            for (int i = 0; i < p.Planes; i++)
            {
                float u = t - (i + 1) / 2 * 0.022f;
                if (u <= 0f || u >= 1f) continue;
                float dive = 1f - Mathf.Clamp01(Mathf.Abs(u - 0.5f) * 3.2f); // it comes down over the front and climbs again
                Vector2 ground = Vector2.Lerp(p.Start, p.End, u) + across * ((i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * metre * (p.Year < 1950 ? 9f : 5.5f));
                if (!seen.Contains(ground)) continue;
                Vector3 at = new Vector3(ground.x, ground.y, Map3D.At(p.Aim).z) + Vector3.back * metre * Mathf.Lerp(11f, 5.5f, Mathf.SmoothStep(0f, 1f, dive));
                float climb = Mathf.Clamp((u - 0.5f) * 60f, -10f, 10f) * dive;
                crowd.Add(Models.Get(p.Year < 1950 ? "bomber" : "jet"), Matrix4x4.TRS(at, Quaternion.LookRotation(-d, Vector3.back) * Quaternion.Euler(climb, 0f, Mathf.Sin(now * 2.3f + i + p.Number) * 8f), Vector3.one * metre * (p.Year < 1950 ? 0.38f : 0.55f)), Color.Lerp(p.Paint, C("AEBBC6"), 0.55f), Color.white);
                if (p.Year < 1950) continue;
                for (int k = 1; k < 9; k++) puffs.Line(at - d * metre * (1.6f + k * 1.5f), at - d * metre * (1.6f + (k + 1) * 1.5f), metre * (0.16f + k * 0.035f), new Color(1f, 1f, 1f, 0.42f * (1f - k / 9f)), 1f);
                puffs.Add(at - d * metre * 2f, metre * 0.8f, new Color(1f, 0.6f, 0.25f, 0.8f), 0f, 0);
            }
            if (!p.Dropped && t > 0.52f)
            {
                p.Dropped = true;
                for (int i = 0; i < 3 + p.Planes; i++) own.Add(new LiveWar.Blast { At = p.Aim + (Vector2)d * (i - 2) * metre * 2.6f + across * (Rand(p.Number, i) - 0.5f) * metre * 3f, Age = -i * 0.12f });
            }
        }

        // ---------- What stays ----------

        private void Leftovers()
        {
            float dt = Application.isPlaying ? Mathf.Clamp(Time.unscaledDeltaTime, 0.001f, 0.1f) : 0.05f, metre = UnitSize * one * 1.35f / 2.1f;
            if (fights.Count == 0) { marks.Clear(); own.Clear(); passes.Clear(); known.Clear(); return; }
            for (int i = passes.Count - 1; i >= 0; i--)
                if (now - passes[i].Born > passes[i].Time || now < passes[i].Born - 1f) passes.RemoveAt(i); else DrawPass(passes[i], metre);
            for (int i = own.Count - 1; i >= 0; i--)
            {
                var b = own[i];
                if ((b.Age += dt) > 1.6f) { own.RemoveAt(i); continue; }
                if (b.Age <= 0f || !seen.Contains(b.At)) continue;
                if (known.Add(b) && marks.Count < 40) marks.Add(new Mark { At = b.At, Born = now, Big = BlastSize(b), Turn = Number(b), Number = Number(b) });
                Blast(b, false);
            }
            for (int i = marks.Count - 1; i >= 0; i--)
            {
                var m = marks[i];
                float age = now - m.Born, most = m.Wreck ? 16f : 11f;
                if (age > most || age < -1f) { marks.RemoveAt(i); continue; }
                if (!seen.Contains(m.At)) continue;
                float left = Mathf.Clamp01((most - age) / 3f);
                if (m.Wreck)
                {
                    float s = metre;
                    Stand(m.Model, m.At, s * 0.52f, m.Turn, C("1C1A18"), 0f, 0f, -(1f - left) * s * 1.2f);
                    puffs.Flat(Map3D.At(m.At, 0.05f * s), 2.4f * s, 2.4f * s, new Color(0.05f, 0.04f, 0.03f, 0.55f * left), 0f, 1f);
                    for (int k = 0; k < 2; k++) puffs.Add(Map3D.At(m.At + new Vector2(k * 0.5f - 0.25f, 0f) * s, (1.1f + 0.2f * Mathf.Sin(now * 9f + k * 2f + m.Number)) * s), s * (0.7f + 0.15f * Mathf.Sin(now * 13f + k)), new Color(1f, 0.5f, 0.14f, 0.85f * left), 0.25f, 1, now * 0.6f + k);
                    int count = Stage3D.Slow > 0 ? 3 : 6;
                    for (int k = 0; k < count; k++)
                    {
                        float up = Mathf.Repeat(now * 0.28f + k / (float)count + m.Number * 0.1f, 1f);
                        puffs.Add(Map3D.At(m.At + new Vector2(up * up * 2.4f, up * 0.5f) * s, (1.4f + up * 5.5f) * s), (0.8f + up * 2f) * s, new Color(0.1f, 0.09f, 0.09f, 0.9f * (1f - up) * left), 1f, 1, k + m.Number);
                    }
                    continue;
                }
                if (!m.Dust) puffs.Flat(Map3D.At(m.At, m.Big * 0.03f), m.Big * 0.75f, m.Big * 0.62f, new Color(0.06f, 0.05f, 0.04f, 0.6f * left * Mathf.Clamp01(age * 4f)), m.Turn * 7f, 1f);
                if (m.Dust || age > 6f) continue;
                for (int k = 0; k < 3; k++) // thin smoke for a while
                {
                    float up = Mathf.Repeat(age * 0.3f + k / 3f, 1f);
                    puffs.Add(Map3D.At(m.At + new Vector2(up * 0.5f, 0f) * m.Big, m.Big * (0.15f + up * 1.6f)), m.Big * (0.16f + up * 0.4f), new Color(0.24f, 0.22f, 0.21f, 0.42f * (1f - up) * Mathf.Clamp01((6f - age) / 2.5f) * Mathf.Clamp01(age)), 1f, 1, k + m.Number);
                }
            }
        }

        private void DrawShot(LiveWar.Shot s, Color team, bool old, int year, float metre)
        {
            Vector2 way = s.End - s.Start;
            float length = way.magnitude, t = Mathf.Clamp01(s.T);
            if (length < 0.001f) return;
            Vector2 at = Vector2.Lerp(s.Start, s.End, t);
            int n = Number(s);
            Color paint = Color.Lerp(team, s.From.Nation.Color, 0.25f);
            if (s.March)
            {
                for (int i = 0; i < 5; i++)
                {
                    Vector2 p = Vector2.Lerp(s.Start, s.End, Mathf.Clamp01(s.T * 1.2f - i * 0.05f));
                    if (seen.Contains(p)) Stand(old ? i == 0 ? "small/5/1" : "small/2" : year < 1915 ? "small/4" : "small/1", p, metre, Turn(way), paint, now * 8f + i, 1f);
                }
                return;
            }
            if (s.Ship)
            {
                if (!seen.Contains(at)) return;
                string ship = year < 1890 || old ? "sailship" : n % 3 == 0 ? "cargo" : "warship";
                if (!old && s.T > 0.45f) Broadside(s, at, way / length, metre, n);
                float size = metre * 0.42f, bob = Mathf.Sin(now * 2f + n) * 0.1f;
                crowd.Add(Models.Get(ship), Matrix4x4.TRS(new Vector3(at.x, at.y, -bob * size), Map3D.Stand * Quaternion.Euler(Mathf.Sin(now * 1.7f + n) * 3f, Turn(way), Mathf.Sin(now * 1.3f + n) * 4f), Vector3.one * size), Color.Lerp(paint, C("8E9AA6"), ship == "warship" ? 0.6f : 0.1f), Color.white);
                Vector2 d = way / length, across = new Vector2(d.y, -d.x);
                if (s.T > 0.12f && Map3D.Size < 24f) // a smaller one sails behind it
                {
                    Vector2 behind = at - d * 13f * size + across * 4.5f * size;
                    crowd.Add(Models.Get(year < 1890 || old ? "sailship" : "warship"), Matrix4x4.TRS(new Vector3(behind.x, behind.y, bob * size), Map3D.Stand * Quaternion.Euler(Mathf.Sin(now * 1.9f + n) * 3f, Turn(way), Mathf.Sin(now * 1.5f + n) * 4f), Vector3.one * size * 0.72f), Color.Lerp(paint, C("8E9AA6"), 0.5f), Color.white);
                }
                for (int k = 0; k < 10; k++)
                    foreach (int side in new[] { -1, 1 })
                        puffs.Flat((Vector3)(at - d * (3f + k * 2.2f) * size + across * side * (0.9f + k * 0.4f) * size) + Vector3.back * 0.05f * size, 1.1f * size, 2f * size, new Color(1f, 1f, 1f, 0.5f * (1f - k / 10f) * Mathf.Lerp(1f, 0.4f, dark)), Mathf.Atan2(-d.x, d.y) * Mathf.Rad2Deg, 1f);
                return;
            }
            float high = Mathf.Min(length * 0.42f, Map3D.Size * 0.55f), z0 = Map3D.At(s.Start).z, z1 = Map3D.At(s.End).z;
            Vector3 On(float u, float top) { Vector2 p = Vector2.LerpUnclamped(s.Start, s.End, u); return new Vector3(p.x, p.y, Mathf.Lerp(z0, z1, u) - top * 4f * u * (1f - u)); }
            if (old) // a cloud of arrows
            {
                for (int i = 0; i < 12; i++)
                {
                    float u = s.T * 1.25f - i % 4 * 0.05f - i * 0.011f;
                    if (u <= 0f || u >= 1f) continue;
                    var aside = new Vector3((i * 5 % 9 - 4) * 0.9f, (i * 7 % 9 - 4) * 0.7f, 0f) * metre;
                    Vector3 p = On(u, high), q = On(u + 0.02f, high);
                    crowd.Add(Models.Get("arrow"), Matrix4x4.TRS(p + aside, Quaternion.LookRotation(p - q, Vector3.back), Vector3.one * metre * 1.5f), Color.white, Color.white);
                }
                return;
            }
            if (year >= 1915 && n % 3 == 0) // a plane flies there and drops its bombs
            {
                float top = Mathf.Max(metre * 7f, length * 0.06f);
                Vector3 p = On(t, 0f) + Vector3.back * top * Mathf.SmoothStep(0.5f, 1f, Mathf.Min(1f, t * 3f)), d = new Vector3(way.x, way.y, 0f) / length;
                crowd.Add(Models.Get(year < 1950 ? "bomber" : "jet"), Matrix4x4.TRS(p, Quaternion.LookRotation(-d, Vector3.back) * Quaternion.Euler(0f, 0f, Mathf.Sin(now * 2f + n) * 9f), Vector3.one * metre * (year < 1950 ? 0.5f : 0.62f)), Color.Lerp(paint, C("AEBBC6"), 0.55f), Color.white);
                for (int k = 1; k < 16; k++) { float u = t - k * 0.012f; if (u > 0f) puffs.Add(p - d * (length * k * 0.012f + metre * 1.6f), metre * (0.25f + k * 0.03f), new Color(1f, 1f, 1f, 0.5f * (1f - k / 16f)), 1f, 0); }
                return;
            }
            Vector3 tip = On(t, high), next = On(t + 0.015f, high);
            bool rocket = year >= 1944;
            if (rocket) crowd.Add(Models.Get("missile"), Matrix4x4.TRS(tip, Quaternion.FromToRotation(Vector3.up, next - tip), Vector3.one * metre * 0.62f), team, Color.white);
            else crowd.Add(Models.Get("shell"), Matrix4x4.TRS(tip, Quaternion.LookRotation(tip - next, Vector3.back), Vector3.one * metre * 0.6f), Color.white, Color.white);
            for (int k = 0; rocket && k < 34; k++) // one long soft trail
            {
                float u = t - k * 0.013f;
                if (u <= 0f) break;
                puffs.Line(On(Mathf.Max(0f, u - 0.0145f), high), On(u, high), metre * (0.2f + k * 0.02f), new Color(0.95f, 0.95f, 0.95f, 0.75f * (1f - k / 34f)), 1f);
            }
            if (!rocket) puffs.Add(tip, metre * 0.7f, new Color(1f, 0.7f, 0.35f, 0.8f), 0f, 0);
            for (int k = 0; k < (rocket ? 30 : 9); k++)
            {
                float u = t - k * 0.013f, fade = 1f - k / (rocket ? 30f : 9f);
                if (u <= 0f) break;
                puffs.Add(On(u, high), metre * (0.32f + (1f - fade) * 0.75f), new Color(0.93f, 0.93f, 0.93f, (rocket ? 0.35f : 0.62f) * fade), 1f, 1, k + n);
            }
            if (rocket) puffs.Add(tip, metre * 1.5f, new Color(1f, 0.62f, 0.22f, 0.8f), 0f, 0);
        }

        // The guns of a ship before its soldiers land.
        private void Broadside(LiveWar.Shot s, Vector2 at, Vector2 way, float metre, int n)
        {
            for (int g = 0; g < 2; g++)
            {
                float beat = Mathf.Repeat(now * 0.7f + g * 0.5f + n * 0.31f, 1f);
                int shot = Mathf.FloorToInt(now * 0.7f + g * 0.5f + n * 0.31f);
                Vector2 aim = s.End + new Vector2(Rand(n, shot) - 0.5f, Rand(shot, n) - 0.5f) * metre * 9f;
                Vector3 from = new Vector3(at.x, at.y, -metre * 1.1f) + (Vector3)(way * (1.5f - g * 2f) * metre), to = Map3D.At(aim, metre * 0.3f);
                if (beat < 0.07f) puffs.Add(from, metre * 2f, new Color(1f, 0.8f, 0.4f, 1f), 0.1f, 0);
                if (beat < 0.45f) puffs.Add(from + (Vector3)(way * beat * 3f * metre) + Vector3.back * beat * 2f * metre, metre * (0.6f + beat * 2.6f), new Color(0.86f, 0.86f, 0.84f, 0.6f * (1f - beat / 0.45f)), 1f, 1, n + g);
                float fly = beat / 0.3f;
                Vector3 On(float u) => Vector3.Lerp(from, to, u) + Vector3.back * ((to - from).magnitude * 0.7f * u * (1f - u));
                if (fly < 1f) puffs.Line(On(fly), On(Mathf.Min(1f, fly + 0.09f)), metre * 0.14f, new Color(1f, 0.75f, 0.4f, 1f));
                else
                {
                    float after = (beat - 0.3f) / 0.7f;
                    if (after < 0.1f) puffs.Add(to, metre * 2.4f, new Color(1f, 0.7f, 0.3f, 1f - after * 10f), 0.1f, 0);
                    for (int k = 0; k < 4; k++) puffs.Add(to + new Vector3(Rand(n, k) - 0.5f, Rand(k, n) - 0.5f, -0.4f - after * (1f + k * 0.5f)) * metre * 1.7f, metre * (0.6f + after * 1.4f), new Color(0.3f, 0.27f, 0.24f, 0.7f * (1f - after)), 1f, 1, k + n);
                }
            }
        }

        private float BlastSize(LiveWar.Blast b) => (b.Big ? 46f : 27f) * one * Mathf.Clamp(Screen.height / (2f * Map3D.Size) / Ui.Scale / 14f, 0.7f, 1.6f);

        private void Blast(LiveWar.Blast b, bool old)
        {
            float t = Mathf.Clamp01(b.Age / 1.6f), big = BlastSize(b);
            int n = Number(b);
            if (old) // only dust
            {
                for (int k = 0; k < 6; k++) { float a = k * 1.05f + n; puffs.Add(Map3D.At(b.At + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * big * 0.5f * (0.3f + t), big * 0.35f * t), big * (0.3f + t * 0.4f), new Color(0.72f, 0.6f, 0.43f, 0.6f * (1f - t)), 1f, 1, k + n); }
                return;
            }
            puffs.Flat(Map3D.At(b.At, big * 0.04f), big * (0.4f + t * 1.7f), big * (0.4f + t * 1.7f), new Color(1f, 0.85f, 0.6f, 0.6f * Mathf.Clamp01(1f - t * 3f)), 0f, 0.2f, 2); // a ring runs over the ground
            if (t < 0.4f) puffs.Flat(Map3D.At(b.At, big * 0.05f), big * 2.2f, big * 2.2f, new Color(1f, 0.6f, 0.25f, 0.5f * (1f - t / 0.4f) * Mathf.Lerp(0.55f, 1f, dark))); // the ground lights up
            for (int k = 0; k < 9; k++) // dust runs away over the ground
            {
                float a = k * 0.698f + n, far = 0.25f + 1.15f * Mathf.Sqrt(t);
                puffs.Add(Map3D.At(b.At + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * big * far, big * 0.1f), big * (0.18f + t * 0.3f), new Color(0.62f, 0.54f, 0.42f, 0.5f * (1f - t)), 1f, 1, k + n);
            }
            for (int k = 0; k < 6; k++) // pieces of earth and iron
            {
                float a = k * 1.05f + n * 1.7f, far = t * (0.8f + (k * 5 % 4) * 0.35f), high = t * (2.6f + k % 3 * 0.5f) - t * t * 4.2f, next = t + 0.03f, high1 = next * (2.6f + k % 3 * 0.5f) - next * next * 4.2f;
                if (high < 0f || high1 < 0f) continue;
                var to = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * big;
                puffs.Line(Map3D.At(b.At + to * far, big * high), Map3D.At(b.At + to * (far + 0.03f), big * high1), big * 0.035f, new Color(0.1f, 0.08f, 0.07f, 1f), 1f);
            }
            for (int k = 0; k < 8; k++) // smoke goes up
            {
                float a = k * 0.785f + n, up = t * (0.6f + (k * 7 % 5) * 0.22f), wide = 0.18f + t * 0.42f;
                puffs.Add(Map3D.At(b.At + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * big * wide, big * (0.15f + up * 1.5f)), big * (0.34f + t * 0.42f), new Color(0.2f, 0.18f, 0.17f, 0.78f * (1f - t)), 1f, 1, k + n);
            }
            if (t < 0.55f)
                for (int k = 0; k < 6; k++)
                {
                    float a = k * 1.05f + n * 2f, f = 1f - t / 0.55f;
                    puffs.Add(Map3D.At(b.At + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * big * 0.25f * (0.4f + t * 2f), big * (0.2f + t * 1.1f)), big * 0.5f * (0.5f + f * 0.6f), new Color(1f, 0.38f + 0.35f * f, 0.1f, 0.95f * f), 0.35f, 1, k + n);
                }
            if (t < 0.16f) puffs.Add(Map3D.At(b.At, big * 0.3f), big * 1.5f, new Color(1f, 0.95f, 0.75f, 1f - t / 0.16f), 0f, 0);
            for (int k = 0; k < 7; k++) // sparks
            {
                float a = k * 0.9f + n * 3f, far = t * (0.9f + (k % 3) * 0.4f), high = t * 2.4f - t * t * 3.4f;
                if (high > 0f) puffs.Add(Map3D.At(b.At + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * big * far, big * high), big * 0.07f, new Color(1f, 0.75f, 0.3f, 1f - t), 0f, 0);
            }
        }
    }
}
