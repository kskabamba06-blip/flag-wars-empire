using System;
using System.Collections.Generic;
using UnityEngine;

namespace Wars
{
    /// <summary>What a group of soldiers is: men with swords or rifles, spears, bows, riders, big guns, or tanks.</summary>
    public enum Arm { Foot, Spear, Bow, Horse, Gun, Tank }
    public enum Order { Hold, Move, Attack, Back }

    /// <summary>Everything a battle has to know about the war it belongs to.</summary>
    public class BattlePlan
    {
        public Fighter Me, Enemy;
        public Vector2 At;               // where on the map
        public string Place = "";        // the nearest city, or nothing
        public float[] Land = new float[Ways.Lands];
        public int Year = 2026;
        public float Odds = 1f;          // how much stronger I am than they are
        public int Level = 1;            // 0 easy, 1 normal, 2 hard
        public bool Night;
        public int Seed = 1;

        /// <summary>0 = swords and bows, 1 = rifles and riders, 2 = the first tanks and planes, 3 = today.</summary>
        public int Age => Year < 1500 ? 0 : Year < 1915 ? 1 : Year < 1950 ? 2 : 3;

        /// <summary>The kind of land there is most of, see Ways.</summary>
        public int Mostly
        {
            get
            {
                int best = Ways.Flat;
                float most = 0.33f;
                for (int i = 1; i < Ways.Coast; i++) if (Land[i] > most) { most = Land[i]; best = i; }
                return best;
            }
        }
    }

    /// <summary>
    /// A battle of two small armies on a field of 190 by 150 metres. It has no drawing in it, so it can be tested on its own.
    /// x goes to the right, z away from the player. Every soldier walks, aims and falls by himself; the player only leads the groups.
    /// </summary>
    public class Battle
    {
        public const float Wide = 95f, Deep = 75f, MostTime = 240f;

        public class Kind
        {
            public int Men;
            public float Speed, Range, Reload, Hit, Health, Blast, Melee, Apart;
        }

        public class Man
        {
            public Vector2 At, Way, Aim;
            public float Walk, Step, Health, Next, Look, Shot = -9f, Strike = -9f; // the clock when he last fired, and when he last hit with his sword
            public int Seed;
            internal Man Foe;
            internal Squad Of;
        }

        public class Squad
        {
            public int Side, Number;
            public Arm Arm;
            public Kind Kind;
            public Vector2 At, Way, Goal;
            public Order Order;
            public Squad Target;
            public readonly List<Man> Men = new List<Man>();
            public int Start;
            public float Heart = 1f, Charge = 1f;
            public bool Gone, Guest;   // Gone = beaten or home again. Guest = riders who only came for one charge.
            public float Until;        // when guests ride home
            public float Hurt = -9f;   // the clock when somebody here was last hit
            public bool Fighting;      // hand to hand
            internal float Think, Stuck;
            public bool Alive => !Gone && Men.Count > 0;
            public float Left => Start > 0 ? Men.Count / (float)Start : 0f;
        }

        public struct Shot { public Vector2 From, To; public float High, Born, Time; public int Side; public Arm Arm; public float Blast, Hit; public Squad At; public int Seed; }
        public struct Boom { public Vector2 At; public float Born, Big; public bool Fire; }
        public struct Body { public Vector2 At, Way; public float Born; public Arm Arm; public int Side, Seed; }
        public struct Strike { public int Side; public Vector2 At, Way; public float Born, Lands; public bool Done; }
        /// <summary>Something that stands in the way or gives cover: a wood, a house or a rock.</summary>
        public struct Thing { public Vector2 At; public float R; public bool Solid; }

        public readonly BattlePlan Plan;
        public readonly List<Squad> Squads = new List<Squad>();
        public readonly List<Shot> Shots = new List<Shot>();
        public readonly List<Boom> Booms = new List<Boom>();
        public readonly List<Body> Bodies = new List<Body>();
        public readonly List<Strike> Strikes = new List<Strike>();
        public readonly List<Thing> Things = new List<Thing>();
        /// <summary>How high the ground is. The field gives it.</summary>
        public Func<float, float, float> Height = (x, z) => 0f;
        /// <summary>The generals lead my side too.</summary>
        public bool Auto;

        public float Clock { get; private set; }
        /// <summary>-1 while they fight, then the side that won: 0 = the player, 1 = the enemy.</summary>
        public int Winner { get; private set; } = -1;
        public bool Retreated { get; private set; }
        public bool Sunset { get; private set; }
        public readonly int[] Began = new int[2], Fell = new int[2];
        public readonly int[] Specials = { 2, 1 };
        public readonly float[] NextSpecial = { 12f, 0f };
        public float TimeLeft => Mathf.Max(0f, MostTime - Clock);
        public bool Planes => Plan.Age >= 2;

        // for the sounds: how much was fired since somebody last listened
        public int HeardGuns, HeardSwords, HeardArrows, HeardCannons;

        private readonly System.Random random;
        private readonly float slow; // deep snow

        public Battle(BattlePlan plan)
        {
            Plan = plan;
            random = new System.Random(plan.Seed);
            slow = 1f - 0.16f * plan.Land[Ways.Snow];
            NextSpecial[1] = 45f + Roll() * 30f;
        }

        private float Roll() => (float)random.NextDouble();

        // ---------- Who fights ----------

        public static Kind KindOf(Arm arm, int age)
        {
            switch (arm)
            {
                case Arm.Spear: return new Kind { Men = 24, Speed = 4.6f, Melee = 0.3f, Health = 1.15f, Apart = 1.7f };
                case Arm.Bow: return new Kind { Men = 20, Speed = 5f, Range = 60f, Reload = 3.3f, Hit = 0.2f, Melee = 0.13f, Health = 0.85f, Apart = 1.9f };
                case Arm.Horse: return new Kind { Men = 14, Speed = 11.5f, Melee = 0.5f, Health = 2f, Apart = 3.2f };
                case Arm.Gun:
                    return age == 0 ? new Kind { Men = 2, Speed = 2.3f, Range = 115f, Reload = 7f, Blast = 4.2f, Hit = 0.75f, Melee = 0.1f, Health = 5f, Apart = 7f }
                        : age == 1 ? new Kind { Men = 3, Speed = 2.6f, Range = 118f, Reload = 6.5f, Blast = 3.8f, Hit = 0.75f, Melee = 0.1f, Health = 4f, Apart = 7f }
                        : new Kind { Men = 2, Speed = 3f, Range = 150f, Reload = 6.5f, Blast = 6f, Hit = 0.8f, Melee = 0.1f, Health = 4f, Apart = 8f };
                case Arm.Tank: return new Kind { Men = 3, Speed = age == 2 ? 5.5f : 7.5f, Range = age == 2 ? 62f : 78f, Reload = 3.8f, Blast = 2.8f, Hit = 0.8f, Melee = 0.4f, Health = age == 2 ? 7f : 9f, Apart = 9f };
                default:
                    return age == 0 ? new Kind { Men = 24, Speed = 5f, Melee = 0.38f, Health = 1.35f, Apart = 1.7f }
                        : age == 1 ? new Kind { Men = 24, Speed = 4.6f, Range = 44f, Reload = 3.8f, Hit = 0.2f, Melee = 0.27f, Health = 1f, Apart = 1.7f }
                        : new Kind { Men = 18, Speed = 5.2f, Range = 54f, Reload = 1.25f, Hit = 0.075f, Melee = 0.25f, Health = 1f, Apart = 2.7f };
            }
        }

        private static readonly Arm[][] Armies =
        {
            new[] { Arm.Foot, Arm.Spear, Arm.Bow, Arm.Foot, Arm.Horse, Arm.Gun },
            new[] { Arm.Foot, Arm.Foot, Arm.Foot, Arm.Horse, Arm.Foot, Arm.Gun },
            new[] { Arm.Foot, Arm.Tank, Arm.Foot, Arm.Foot, Arm.Tank, Arm.Gun },
            new[] { Arm.Foot, Arm.Tank, Arm.Foot, Arm.Foot, Arm.Tank, Arm.Gun },
        };
        // Where each of them stands at the start: x, and how far behind the first line.
        private static readonly Vector2[][] Lines =
        {
            new[] { new Vector2(-14f, 0f), new Vector2(14f, 0f), new Vector2(0f, 13f), new Vector2(-42f, 0f), new Vector2(48f, 4f), new Vector2(26f, 20f) },
            new[] { new Vector2(-14f, 0f), new Vector2(14f, 0f), new Vector2(-42f, 0f), new Vector2(66f, 6f), new Vector2(42f, 0f), new Vector2(0f, 18f) },
            new[] { new Vector2(-15f, 2f), new Vector2(-36f, 0f), new Vector2(15f, 2f), new Vector2(-62f, 4f), new Vector2(38f, 0f), new Vector2(0f, 20f) },
            new[] { new Vector2(-15f, 2f), new Vector2(-36f, 0f), new Vector2(15f, 2f), new Vector2(-62f, 4f), new Vector2(38f, 0f), new Vector2(0f, 20f) },
        };

        /// <summary>Puts both armies on the field. Call it when the woods and houses are known.</summary>
        public void Start()
        {
            float more = Mathf.Sqrt(Mathf.Clamp(Plan.Odds, 0.62f, 1.6f));
            for (int side = 0; side < 2; side++)
            {
                float many = side == 0 ? more : 1f / more, front = side == 0 ? -46f : 46f, back = side == 0 ? -1f : 1f;
                for (int i = 0; i < 6; i++)
                {
                    var line = Lines[Plan.Age][i];
                    AddSquad(side, Armies[Plan.Age][i], new Vector2(side == 0 ? line.x : -line.x, front + back * line.y), many, false);
                }
            }
        }

        private Squad AddSquad(int side, Arm arm, Vector2 at, float many, bool guest)
        {
            var kind = KindOf(arm, Plan.Age);
            var s = new Squad { Side = side, Arm = arm, Kind = kind, At = at, Goal = at, Way = side == 0 ? Vector2.up : Vector2.down, Guest = guest, Number = Squads.FindAll(x => x.Side == side).Count, Think = Roll() };
            int men = Mathf.Max(arm == Arm.Gun || arm == Arm.Tank ? 2 : 6, Mathf.RoundToInt(kind.Men * many));
            for (int i = 0; i < men; i++)
                s.Men.Add(new Man { Of = s, Health = kind.Health, Seed = random.Next(1000), Next = Roll() * Mathf.Max(0.5f, kind.Reload), Look = Roll(), Way = s.Way, Aim = s.Way });
            for (int i = 0; i < men; i++) s.Men[i].At = Slot(s, i);
            s.Start = men;
            if (!guest) Began[side] += men;
            Squads.Add(s);
            return s;
        }

        // The place of one soldier in his group: lines of eight, or a wide row for guns and tanks.
        private static Vector2 Slot(Squad s, int i)
        {
            int across = s.Kind.Apart > 5f ? 4 : s.Arm == Arm.Horse ? 7 : s.Men.Count > 16 ? 10 : 8, row = i / across, count = Mathf.Min(across, s.Men.Count - row * across);
            float x = (i % across - (count - 1) * 0.5f) * s.Kind.Apart, back = row * s.Kind.Apart * 1.15f;
            if (s.Kind.Apart > 2.2f && s.Kind.Apart < 5f && i % 2 == 1) back += s.Kind.Apart * 0.4f; // not like a drawn line
            var right = new Vector2(s.Way.y, -s.Way.x);
            return s.At + right * x - s.Way * back;
        }

        // ---------- What the player can say ----------

        public void Tell(Squad s, Order order, Vector2 goal, Squad target = null)
        {
            if (s == null || !s.Alive) return;
            s.Order = order;
            s.Target = target;
            if (order == Order.Hold) s.Goal = s.At;
            else if (order == Order.Back) s.Goal = new Vector2(s.At.x, s.Side == 0 ? -Deep + 6f : Deep - 6f);
            else s.Goal = Inside(goal);
        }

        public static Vector2 Inside(Vector2 p) => new Vector2(Mathf.Clamp(p.x, -Wide, Wide), Mathf.Clamp(p.y, -Deep, Deep));

        public bool SpecialReady(int side) => Winner < 0 && Specials[side] > 0 && Clock >= NextSpecial[side];

        /// <summary>Planes drop bombs there, or before there were planes: fresh riders charge that way.</summary>
        public bool Special(int side, Vector2 at)
        {
            if (!SpecialReady(side)) return false;
            Specials[side]--;
            NextSpecial[side] = Clock + 45f;
            at = Inside(at);
            if (Planes)
            {
                Strikes.Add(new Strike { Side = side, At = at, Way = side == 0 ? new Vector2(0.96f, 0.28f) : new Vector2(-0.96f, -0.28f), Born = Clock, Lands = Clock + (side == 0 ? 2.2f : 3.6f) });
                return true;
            }
            float x = at.x > 0f ? 70f : -70f;
            var s = AddSquad(side, Arm.Horse, new Vector2(x, side == 0 ? -Deep + 2f : Deep - 2f), 0.85f, true);
            s.Until = Clock + 32f;
            var target = Nearest(s, at, 60f);
            if (target != null) Tell(s, Order.Attack, target.At, target); else Tell(s, Order.Move, at);
            return true;
        }

        /// <summary>I leave the field. That is no victory, but most soldiers come home.</summary>
        public void Withdraw() { if (Winner >= 0) return; Retreated = true; Winner = 1; }

        /// <summary>The generals fight it out at once.</summary>
        public void Finish()
        {
            Auto = true;
            for (int i = 0; i < 6000 && Winner < 0; i++) Step(0.08f);
        }

        public int Count(int side) { int n = 0; foreach (var s in Squads) if (s.Side == side && !s.Guest && !s.Gone) n += s.Men.Count; return n; }

        /// <summary>How strong a side still is, from 1 to 0.</summary>
        public float Power(int side)
        {
            float sum = 0f, all = 0f;
            foreach (var s in Squads)
            {
                if (s.Side != side || s.Guest) continue;
                all++;
                if (!s.Gone) sum += s.Left;
            }
            return all > 0f ? sum / all : 0f;
        }

        /// <summary>The part of the soldiers who fell, from 0 to 1.</summary>
        public float LostPart(int side) => Began[side] > 0 ? Mathf.Clamp01(Fell[side] / (float)Began[side]) : 0f;

        // ---------- Every moment ----------

        public void Play(float seconds) { for (seconds = Mathf.Min(seconds, 0.4f); seconds > 0f && Winner < 0; seconds -= 0.05f) Step(Mathf.Min(0.05f, seconds)); }

        private void Step(float dt)
        {
            Clock += dt;
            for (int i = 0; i < Squads.Count; i++)
            {
                var s = Squads[i];
                if (!s.Alive) continue;
                if ((s.Think -= dt) <= 0f)
                {
                    s.Think = 0.7f + Roll() * 0.5f;
                    if (s.Guest) GuestThinks(s);
                    else if (s.Side == 1 || Auto) General(s);
                }
                Lead(s, dt);
                Soldiers(s, dt);
            }
            if (Clock > 3f) { EnemySpecial(1); if (Auto) EnemySpecial(0); }
            Fly();
            for (int i = Booms.Count - 1; i >= 0; i--) if (Clock - Booms[i].Born > 4f) Booms.RemoveAt(i);
            for (int side = 0; side < 2; side++)
            {
                if (Squads.Exists(s => s.Side == side && !s.Guest && s.Alive)) continue;
                Winner = 1 - side;
                return;
            }
            if (Clock < MostTime) return;
            Sunset = true;
            Winner = Power(0) >= Power(1) ? 0 : 1;
        }

        // The group as a whole: where it goes, and whom it fights.
        private void Lead(Squad s, float dt)
        {
            if (s.Target != null && !s.Target.Alive) { s.Target = null; if (s.Order == Order.Attack) { s.Order = Order.Hold; s.Goal = s.At; } }
            s.Heart = Mathf.Min(1f, s.Heart + dt * (s.Order == Order.Back ? 0.05f : 0.012f));
            if (s.Left < 0.45f && s.Heart < 0.3f || s.Left < 0.2f && s.Men.Count > 0 && s.Start > 5) { Break(s); return; }

            Vector2 goal = s.Goal;
            bool shoots = s.Kind.Range > 0f;
            var target = s.Target;
            if (s.Order == Order.Attack && target != null)
            {
                float far = (target.At - s.At).magnitude;
                goal = shoots && far < s.Kind.Range * (s.Arm == Arm.Gun ? 0.97f : 0.82f) ? s.At : target.At;
            }
            else if (s.Order != Order.Back)
            {
                target = Nearest(s, s.At, shoots ? s.Kind.Range : s.Order == Order.Move ? 7f : 20f);
                if (!shoots && target != null) goal = target.At; // they are close: don't stand there and wait
            }
            s.Goal = s.Order == Order.Attack ? goal : s.Goal;

            Vector2 way = goal - s.At;
            float left = way.magnitude, speed = s.Kind.Speed * slow * Ground(s, s.At);
            if (s.Order == Order.Back) speed *= 1.25f;
            if (s.Arm == Arm.Horse && s.Order == Order.Attack && left > 8f) { speed *= 1.25f; s.Charge = Mathf.Min(2.4f, s.Charge + dt * 0.7f); }
            else if (s.Arm == Arm.Horse) s.Charge = Mathf.Max(1f, s.Charge - dt * 0.35f);

            // It waits for the soldiers who can't follow, and in a fight it stays where its men are.
            Vector2 middle = Vector2.zero;
            foreach (var m in s.Men) middle += m.At;
            middle /= s.Men.Count;
            float behind = (middle - s.At).magnitude;
            if (s.Fighting && s.Order != Order.Back) s.At = Vector2.Lerp(s.At, middle + s.Way * s.Kind.Apart, 1f - Mathf.Exp(-1.5f * dt));
            else if (left > 1.2f)
            {
                Vector2 to = way / left;
                to = Around(s.At, to, s.Arm == Arm.Horse ? 9f : 7f);
                s.Way = Turn(s.Way, to, dt * (s.Arm == Arm.Gun ? 1.2f : 2.6f));
                if (behind < 9f + s.Kind.Apart * 1.5f) s.At = Inside(s.At + to * Mathf.Min(left, speed * dt));
            }
            else if (s.Order == Order.Move || s.Order == Order.Back) { s.Order = Order.Hold; s.Goal = s.At; }
            if (left <= 1.2f || s.Fighting)
            {
                var look = target ?? Nearest(s, s.At, 999f);
                if (look != null) s.Way = Turn(s.Way, (look.At - s.At).normalized, dt * 1.6f);
            }
            s.Fighting = false;
        }

        private static Vector2 Turn(Vector2 from, Vector2 to, float most)
        {
            if (to.sqrMagnitude < 0.0001f) return from;
            float a = Mathf.Atan2(from.y, from.x) * Mathf.Rad2Deg, b = Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg;
            a = Mathf.MoveTowardsAngle(a, b, most * Mathf.Rad2Deg) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        }

        // Around houses and rocks.
        private Vector2 Around(Vector2 at, Vector2 way, float look)
        {
            foreach (var t in Things)
            {
                if (!t.Solid) continue;
                Vector2 to = t.At - at;
                float along = Vector2.Dot(to, way), r = t.R + 3f;
                if (along < -1f || along > look + r) continue;
                float aside = to.x * way.y - to.y * way.x;
                if (Mathf.Abs(aside) > r) continue;
                Vector2 side = new Vector2(-way.y, way.x) * (aside > 0f ? 1f : -1f);
                way = (way + side * (1.4f * (1f - Mathf.Abs(aside) / r) + 0.35f)).normalized;
            }
            return way;
        }

        private float Ground(Squad s, Vector2 at)
        {
            float k = 1f;
            foreach (var t in Things)
                if (!t.Solid && (t.At - at).sqrMagnitude < t.R * t.R) { k = s.Arm == Arm.Horse || s.Arm == Arm.Tank || s.Arm == Arm.Gun ? 0.55f : 0.82f; break; }
            float up = Height(at.x + s.Way.x * 3f, at.y + s.Way.y * 3f) - Height(at.x, at.y);
            return k * Mathf.Clamp(1f - up * 0.12f, 0.6f, 1.1f);
        }

        /// <summary>Do trees hide this place?</summary>
        public bool Covered(Vector2 at)
        {
            foreach (var t in Things) if ((t.At - at).sqrMagnitude < (t.R + (t.Solid ? 3f : 0f)) * (t.R + (t.Solid ? 3f : 0f))) return true;
            return false;
        }

        public Squad Nearest(Squad of, Vector2 at, float most)
        {
            Squad best = null;
            foreach (var s in Squads)
            {
                if (s.Side == of.Side || !s.Alive) continue;
                float far = (s.At - at).magnitude;
                if (far >= most) continue;
                most = far;
                best = s;
            }
            return best;
        }

        private void Break(Squad s)
        {
            s.Gone = true; // the rest runs home
            foreach (var m in s.Men) Bodies.Add(new Body { At = m.At, Way = s.Side == 0 ? Vector2.down : Vector2.up, Born = Clock, Arm = s.Arm, Side = s.Side, Seed = -1 - m.Seed });
        }

        // Every soldier: his place in the group, his enemy, his weapon.
        private void Soldiers(Squad s, float dt)
        {
            var k = s.Kind;
            bool heavy = s.Arm == Arm.Gun || s.Arm == Arm.Tank, away = s.Order == Order.Back;
            Squad aim = k.Range <= 0f || away ? null : s.Order == Order.Attack && s.Target != null && (s.Target.At - s.At).magnitude < k.Range * 1.08f ? s.Target : Nearest(s, s.At, k.Range);
            bool mayShoot = aim != null && (s.Arm == Arm.Tank || Plan.Age >= 2 && s.Arm == Arm.Foot || (s.Goal - s.At).sqrMagnitude < 9f || s.Order == Order.Hold);
            if (s.Fighting || Nearest(s, s.At, 16f) != null) KeepApart(s, dt);
            for (int i = 0; i < s.Men.Count; i++)
            {
                var m = s.Men[i];
                Vector2 to = Slot(s, i);
                if ((m.Look -= dt) <= 0f) { m.Look = 0.3f + Roll() * 0.2f; m.Foe = heavy ? null : FoeNear(s, m, away ? 2.5f : s.Order == Order.Move ? 4f : s.Kind.Range > 0f ? 4.5f : 11f); }
                if (m.Foe != null && (m.Foe.Health <= 0f || m.Foe.Of.Gone)) m.Foe = null;
                float fast = k.Speed * slow * (s.Order == Order.Attack && s.Arm == Arm.Horse ? 1.6f : 1.3f), near = 0.25f;
                Vector2 look = s.Way;
                if (m.Foe != null)
                {
                    s.Fighting = true;
                    Vector2 there = m.Foe.At - m.At;
                    float reach = s.Arm == Arm.Horse ? 2.6f : s.Arm == Arm.Spear ? 2.3f : 1.7f;
                    look = there.normalized;
                    if (there.magnitude < reach) { to = m.At; if ((m.Next -= dt) <= 0f) Hit(s, m); }
                    else to = m.Foe.At - look * (reach * 0.8f);
                }
                Vector2 way = to - m.At;
                float left = way.magnitude;
                if (left > near)
                {
                    Vector2 step = way / left;
                    if (left > 3f) step = Around(m.At, step, 4f);
                    if (s.Arm == Arm.Tank) { m.Way = Turn(m.Way, step, dt * 1.7f); float go = Mathf.Max(0f, Vector2.Dot(m.Way, step)); m.At += m.Way * Mathf.Min(left, fast * go * dt); }
                    else { m.At += step * Mathf.Min(left, fast * Mathf.Clamp(left / 2f, 0.35f, 1f) * dt); m.Way = Turn(m.Way, left > 0.8f ? step : look, dt * (heavy ? 2f : 7f)); }
                    m.Walk = Mathf.MoveTowards(m.Walk, Mathf.Clamp01(left / 1.2f), dt * 5f);
                }
                else { m.Walk = Mathf.MoveTowards(m.Walk, 0f, dt * 4f); if (s.Arm != Arm.Tank) m.Way = Turn(m.Way, look, dt * (heavy ? 1.2f : 5f)); }
                m.Step += dt * (s.Arm == Arm.Horse ? 10f : 9f) * Mathf.Max(0.12f, m.Walk);
                if (m.Foe == null && aim != null)
                {
                    Vector2 a = (aim.At - m.At).normalized;
                    m.Aim = Turn(m.Aim, a, dt * (heavy ? 1.8f : 6f));
                    if (m.Walk < 0.3f && s.Arm != Arm.Tank) m.Way = Turn(m.Way, a, dt * (heavy ? 1.5f : 5f));
                    if ((m.Next -= dt * (m.Walk > 0.5f && s.Arm != Arm.Tank ? 0.35f : 1f)) <= 0f && mayShoot && Vector2.Dot(m.Aim, a) > 0.96f) Fire(s, m, aim);
                }
                else if (m.Foe == null) m.Aim = Turn(m.Aim, m.Way, dt * 1.5f);
            }
        }

        // In a fight nobody stands on top of somebody else.
        private void KeepApart(Squad s, float dt)
        {
            if (s.Kind.Apart > 5f) return;
            foreach (var other in Squads)
            {
                if (!other.Alive || other.Kind.Apart > 5f || other != s && (other.At - s.At).sqrMagnitude > 900f) continue;
                float room = s.Arm == Arm.Horse || other.Arm == Arm.Horse ? 2.3f : 1.25f;
                foreach (var a in s.Men)
                    foreach (var b in other.Men)
                    {
                        if (a == b) continue;
                        float x = a.At.x - b.At.x, y = a.At.y - b.At.y, d = x * x + y * y;
                        if (d >= room * room) continue;
                        d = Mathf.Sqrt(d);
                        Vector2 way = d > 0.01f ? new Vector2(x / d, y / d) : new Vector2(Mathf.Cos(a.Seed), Mathf.Sin(a.Seed));
                        a.At += way * ((room - d) * Mathf.Min(1f, 5f * dt));
                    }
            }
        }

        private Man FoeNear(Squad s, Man m, float most)
        {
            Man best = null;
            float close = most * most;
            foreach (var e in Squads)
            {
                if (e.Side == s.Side || !e.Alive || (e.At - m.At).sqrMagnitude > (most + 18f) * (most + 18f)) continue;
                foreach (var x in e.Men) { float d = (x.At - m.At).sqrMagnitude; if (d < close) { close = d; best = x; } }
            }
            return best;
        }

        private const float Calm = 0.42f; // so that a battle takes a few minutes and there is time to lead it

        private float Level(int side) => Calm * (side == 0 ? 1f : Plan.Level == 0 ? 0.82f : Plan.Level == 2 ? 1.14f : Auto ? 1.04f : 0.96f);

        private void Hit(Squad s, Man m)
        {
            m.Next = 0.75f + Roll() * 0.6f;
            m.Strike = Clock;
            HeardSwords++;
            var e = m.Foe.Of;
            if (m.Foe.Health <= 0f || !e.Alive) { m.Foe = null; return; }
            float hit = s.Kind.Melee * 0.62f * Level(s.Side);
            if (s.Arm == Arm.Spear && e.Arm == Arm.Horse) hit *= 2.3f;
            if (s.Arm == Arm.Horse) { hit *= e.Arm == Arm.Spear ? 0.75f : s.Charge; s.Charge = Mathf.Max(1f, s.Charge - 0.12f); }
            if (e.Order == Order.Hold && s.Arm != Arm.Horse) hit *= 0.88f; // they stand firm
            if (Vector2.Dot(e.Way, (m.At - e.At).normalized) < -0.2f) hit *= 1.35f; // from behind
            if (e.Arm == Arm.Tank) hit *= 0.2f;
            hit *= 1f + Mathf.Clamp((Height(m.At.x, m.At.y) - Height(m.Foe.At.x, m.Foe.At.y)) * 0.08f, -0.2f, 0.25f);
            if (Roll() < hit) Harm(e, m.Foe, 1f, s.Side);
        }

        private void Fire(Squad s, Man m, Squad at)
        {
            var k = s.Kind;
            m.Next = k.Reload * (0.8f + Roll() * 0.4f);
            m.Shot = Clock;
            var man = at.Men[random.Next(at.Men.Count)];
            Vector2 to = man.At;
            float far = (to - m.At).magnitude;
            if (far > k.Range * 1.15f) return;
            float miss = k.Blast > 0f ? far * 0.045f : 0f;
            to += new Vector2(Roll() - 0.5f, Roll() - 0.5f) * 2f * miss;
            bool bullet = s.Arm == Arm.Foot, arrow = s.Arm == Arm.Bow;
            float hit = k.Hit * Level(s.Side) * Mathf.Lerp(1.25f, 0.75f, far / k.Range);
            if (k.Blast <= 0f)
            {
                if (at.Arm == Arm.Tank) hit *= 0.12f;
                else if (at.Arm == Arm.Horse) hit *= 1.15f;
                else if (at.Arm == Arm.Foot && Plan.Age == 0) hit *= 0.75f; // shields
            }
            hit *= 1f + Mathf.Clamp((Height(m.At.x, m.At.y) - Height(to.x, to.y)) * 0.05f, -0.2f, 0.25f);
            if (Covered(to)) hit *= 0.55f;
            float time = bullet ? 0.12f + far / 260f : arrow ? 0.5f + far / 42f : s.Arm == Arm.Tank ? 0.1f + far / 170f : 0.9f + far / 55f;
            if (bullet) HeardGuns++; else if (arrow) HeardArrows++; else HeardCannons++;
            Shots.Add(new Shot { From = m.At, To = to, High = bullet || s.Arm == Arm.Tank ? 0f : arrow ? far * 0.2f : far * (Plan.Age == 1 ? 0.07f : 0.24f), Born = Clock, Time = time, Side = s.Side, Arm = s.Arm, Blast = k.Blast, Hit = hit, At = at, Seed = m.Seed });
        }

        private void Fly()
        {
            for (int i = Shots.Count - 1; i >= 0; i--)
            {
                var b = Shots[i];
                if (Clock - b.Born < b.Time) continue;
                Shots.RemoveAt(i);
                if (b.Blast > 0f)
                {
                    Blast(b.To, b.Blast, b.Hit, b.Side, b.Arm == Arm.Tank ? 3.4f : 1.6f, Plan.Age > 0);
                    continue;
                }
                if (Roll() >= b.Hit) continue;
                Man best = null;
                Squad of = null;
                float close = 9f;
                foreach (var e in Squads)
                {
                    if (e.Side == b.Side || !e.Alive || (e.At - b.To).sqrMagnitude > 900f) continue;
                    foreach (var x in e.Men) { float d = (x.At - b.To).sqrMagnitude; if (d < close) { close = d; best = x; of = e; } }
                }
                if (best != null) Harm(of, best, 1f, b.Side);
            }
            for (int i = 0; i < Strikes.Count; i++)
            {
                var s = Strikes[i];
                if (s.Done || Clock < s.Lands) continue;
                s.Done = true;
                Strikes[i] = s;
                for (int k = 0; k < 7; k++) falling.Add((s.At + s.Way * ((k - 3) * 6.5f) + new Vector2(Roll() - 0.5f, Roll() - 0.5f) * 4f, Clock + k * 0.09f, s.Side));
            }
            for (int i = falling.Count - 1; i >= 0; i--)
            {
                if (Clock < falling[i].when) continue;
                var b = falling[i];
                falling.RemoveAt(i);
                Blast(b.at, 7.5f, 0.8f, b.side, 3.2f, true, 1.5f);
            }
        }

        private readonly List<(Vector2 at, float when, int side)> falling = new List<(Vector2, float, int)>();

        private void Blast(Vector2 at, float r, float hit, int side, float power, bool fire, float big = 1f)
        {
            Booms.Add(new Boom { At = at, Born = Clock, Big = (0.6f + r * 0.16f) * big, Fire = fire });
            foreach (var e in Squads)
            {
                if (e.Side == side || !e.Alive || (e.At - at).sqrMagnitude > (r + 30f) * (r + 30f)) continue;
                for (int i = e.Men.Count - 1; i >= 0 && e.Alive; i--)
                {
                    var m = e.Men[i];
                    float d = (m.At - at).magnitude;
                    if (d > r || Roll() > hit * 0.62f * (1.15f - 0.7f * d / r) * (Covered(m.At) ? 0.75f : 1f)) continue;
                    Harm(e, m, e.Arm == Arm.Tank || e.Arm == Arm.Gun ? power : 9f, side);
                }
            }
        }

        private void Harm(Squad of, Man m, float how, int by)
        {
            of.Hurt = Clock;
            if (m.Health <= 0f) return;
            if ((m.Health -= how) > 0f) return;
            of.Men.Remove(m);
            of.Heart -= 1.5f / of.Start;
            if (!of.Guest) Fell[of.Side]++;
            Bodies.Add(new Body { At = m.At, Way = m.Way, Born = Clock, Arm = of.Arm, Side = of.Side, Seed = m.Seed });
            if (Bodies.Count > 260) Bodies.RemoveAt(0);
            if (of.Arm == Arm.Tank && Plan.Age > 0) Booms.Add(new Boom { At = m.At, Born = Clock, Big = 1.3f, Fire = true });
        }

        // ---------- The generals (the computer) ----------

        private void GuestThinks(Squad s)
        {
            if (Clock > s.Until)
            {
                if (s.Order != Order.Back) Tell(s, Order.Back, s.At);
                else if (Mathf.Abs(s.At.y) > Deep - 9f) s.Gone = true;
                if (Clock > s.Until + 25f) s.Gone = true;
                return;
            }
            if (s.Order == Order.Attack && s.Target != null) return;
            var t = Nearest(s, s.At, 70f);
            if (t != null) Tell(s, Order.Attack, t.At, t);
        }

        private void General(Squad s)
        {
            bool waits = s.Side == 1 && !Auto && Plan.Level < 2 && Clock < 14f; // the player gets a moment to look around
            var near = Nearest(s, s.At, 999f);
            if (near == null) return;
            float far = (near.At - s.At).magnitude;
            if (s.Left < 0.4f && s.Heart < 0.5f && s.Order != Order.Back && Mathf.Abs(s.At.y) < Deep - 14f && far > 9f) { Tell(s, Order.Back, s.At); return; }
            if (s.Order == Order.Back && s.Heart < 0.75f) return;
            switch (s.Arm)
            {
                case Arm.Gun:
                    if (far < s.Kind.Range * 0.95f) { if (s.Order != Order.Hold) Tell(s, Order.Hold, s.At); }
                    else if (!waits) Tell(s, Order.Attack, near.At, near);
                    return;
                case Arm.Horse:
                    if (waits || s.Side == 1 && !Auto && Clock < 24f && far > 30f) return;
                    Squad best = null;
                    float good = float.MinValue;
                    foreach (var e in Squads)
                    {
                        if (e.Side == s.Side || !e.Alive) continue;
                        float score = -(e.At - s.At).magnitude * 0.03f + (e.Arm == Arm.Bow || e.Arm == Arm.Gun ? 3f : e.Arm == Arm.Spear ? -3f : 0f) + (1f - e.Left) * 2f + (e.Fighting ? 1.2f : 0f);
                        if (score > good) { good = score; best = e; }
                    }
                    if (best != s.Target || s.Order != Order.Attack) Tell(s, Order.Attack, best.At, best);
                    return;
                case Arm.Bow:
                    if (far < 13f && !near.Fighting) { Tell(s, Order.Move, s.At + (s.At - near.At).normalized * 14f); return; }
                    break;
            }
            if (waits && far > s.Kind.Range + 8f) return;
            if (s.Order == Order.Attack && s.Target != null && (s.Target.At - s.At).magnitude < far * 1.35f + 6f) return;
            Tell(s, Order.Attack, near.At, near);
        }

        private void EnemySpecial(int side)
        {
            if (!SpecialReady(side) || Clock < 45f || side == 0 && Specials[0] < 2 || Roll() > 0.02f) return; // generals use it once, the player twice
            Squad best = null;
            foreach (var e in Squads) if (e.Side != side && e.Alive && !e.Guest && (best == null || e.Men.Count * (e.Arm == Arm.Tank ? 5 : 1) > best.Men.Count * (best.Arm == Arm.Tank ? 5 : 1))) best = e;
            if (best != null) Special(side, best.At);
        }
    }
}
