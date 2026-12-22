using System.Collections.Generic;
using UnityEngine;

namespace Wars
{
    // Walking through the town on your own feet. The camera follows behind you.
    public partial class Town3D
    {
        /// <summary>Is the player down in the street?</summary>
        public bool Walking { get; private set; }

        /// <summary>The place in front of you that can be opened, or -1.</summary>
        public int Near { get; private set; } = -1;

        /// <summary>How the people feel, from 0 to 100. They say it when you walk by.</summary>
        public float Mood = 60f;

        private Vector2 me, meWay = new Vector2(0f, 1f), meSpeed;
        private float meStep, meWalks, meHigh, meJump, eyeTurn, eyeTilt = 9f, eyeFar = 7f, mix = 1f;
        private Vector3 mixFrom;
        private Quaternion mixTurn;
        private Vector2 eyeAt;
        private int stickFinger = -1;
        private bool standAgain; // the town was built again: is there still a way out from here?
        private Vector2 stickAt, stick;

        /// <summary>Down into the street, or back up into the sky.</summary>
        public void Walk(bool on)
        {
            if (Walking == on) return;
            Walking = on;
            mix = 0f;
            mixFrom = Stage.Cam.transform.position;
            mixTurn = Stage.Cam.transform.rotation;
            stickFinger = -1;
            stick = Vector2.zero;
            Near = -1;
            hover = null;
            held = false;
            if (on)
            {
                me = walk.Stand(new Vector2(spot.x, Mathf.Clamp(spot.y - 12f, -50f, 80f)), Free);
                eyeTurn = turn;
                eyeTilt = 9f;
                eyeFar = 7f;
                meWay = new Vector2(Mathf.Sin(eyeTurn * Mathf.Deg2Rad), Mathf.Cos(eyeTurn * Mathf.Deg2Rad));
                meHigh = meJump = 0f;
                return;
            }
            spot = spotGoal = me;
            turn = Mathf.Clamp(Mathf.DeltaAngle(0f, eyeTurn), -70f, 70f);
            turnGoal = tiltGoal = tilt = 0f;
            far = 40f;
            farGoal = HomeFar;
            flying = false;
        }

        /// <summary>For pictures: walk here and look there.</summary>
        public void WalkAt(float x, float z, float turned, float tilted = 9f)
        {
            Walking = true;
            started = true;
            mix = 1f;
            me = new Vector2(x, z);
            eyeTurn = turned;
            eyeTilt = tilted;
            eyeFar = 7f;
            meWay = new Vector2(Mathf.Sin(turned * Mathf.Deg2Rad), Mathf.Cos(turned * Mathf.Deg2Rad));
            PlaceEye(1f);
        }

        public void Jump() { if (Walking && meHigh <= 0f) meJump = 6.2f; }

        private bool Free(Vector2 p)
        {
            if (p.x < TownWalk.Left + 3f || p.x > 204f || p.y < TownWalk.Front + 3f || p.y > 96f) return false;
            const float r = 0.45f;
            return walk.At(p.x - r, p.y - r) != 0 && walk.At(p.x + r, p.y - r) != 0 && walk.At(p.x - r, p.y + r) != 0 && walk.At(p.x + r, p.y + r) != 0;
        }

        private void Feet(float dt)
        {
            bool blocked = Blocked != null && Blocked(), run = false;
            Vector2 go = Vector2.zero, look = Vector2.zero;
            if (GameInput.ByTouch)
            {
                bool there = false;
                float round = 80f * Ui.Scale;
                foreach (var t in GameInput.Touches)
                {
                    if (t.Fresh && stickFinger < 0 && !blocked && t.At.x < Screen.width * 0.42f && t.At.y < Screen.height * 0.75f && t.At.y > 80f * Ui.Scale) { stickFinger = t.Id; stickAt = t.At; }
                    if (t.Id == stickFinger) { there = true; stick = Vector2.ClampMagnitude((t.At - stickAt) / round, 1f); }
                    else if (!blocked) look += t.Moved * (150f / Screen.height);
                }
                if (!there) { stickFinger = -1; stick = Vector2.zero; }
                go = stick.magnitude < 0.12f ? Vector2.zero : stick;
                run = stick.magnitude > 0.9f;
            }
            else
            {
                if (!blocked && (GameInput.ClickHeld || GameInput.DragHeld)) look = GameInput.PointerDelta * 0.17f;
                if (!GameInput.Typing && !Paused)
                {
                    go = GameInput.Move;
                    run = GameInput.Fast;
                    look.x += GameInput.TurnKeys.x * 110f * dt;
                    if (GameInput.JumpPressed) Jump();
                }
                float wheel = blocked ? 0f : GameInput.Scroll;
                if (wheel != 0f) eyeFar = Mathf.Clamp(eyeFar * Mathf.Pow(0.9f, wheel), 3.5f, 14f);
            }
            if (Paused) go = Vector2.zero;
            eyeTurn += look.x;
            eyeTilt = Mathf.Clamp(eyeTilt - look.y, -22f, 55f);
            float a = eyeTurn * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a);
            Vector2 want = new Vector2(go.x * c + go.y * s, -go.x * s + go.y * c) * (run ? 10f : 5.2f);
            meSpeed = Vector2.Lerp(meSpeed, want, 1f - Mathf.Exp(-10f * dt));
            if (go != Vector2.zero && look == Vector2.zero) eyeTurn += go.x * 38f * dt; // the camera comes around by itself
            Vector2 move = meSpeed * dt;
            if (standAgain || !Free(me)) me = walk.Stand(me, Free); // something was built here
            standAgain = false;
            if (Free(me + move)) me += move;
            else if (Free(me + new Vector2(move.x, 0f))) me.x += move.x;
            else if (Free(me + new Vector2(0f, move.y))) me.y += move.y;
            else meSpeed = Vector2.zero;
            float quick = meSpeed.magnitude;
            meWalks = Mathf.Lerp(meWalks, Mathf.Clamp01(quick / 3f), 1f - Mathf.Exp(-12f * dt));
            meStep += (4f + quick * 1.1f) * dt * Mathf.Min(1f, quick);
            if (quick > 0.4f) meWay = Vector3.Slerp(meWay, meSpeed.normalized, 1f - Mathf.Exp(-12f * dt));
            if (meJump != 0f || meHigh > 0f)
            {
                meHigh += meJump * dt;
                meJump -= 17f * dt;
                if (meHigh <= 0f) meHigh = meJump = 0f;
            }

            Near = -1;
            float close = 7f;
            foreach (var t in things.Values)
            {
                if (t.Place < 0 || t.R == null) continue;
                float dx = Mathf.Max(0f, Mathf.Max(t.Box.min.x - me.x, me.x - t.Box.max.x)), dz = Mathf.Max(0f, Mathf.Max(t.Box.min.z - me.y, me.y - t.Box.max.z)), d = Mathf.Sqrt(dx * dx + dz * dz);
                if (d < close) { close = d; Near = t.Place; }
            }
        }

        /// <summary>True while a window is open: then nobody walks.</summary>
        public bool Paused;

        private void PlaceEye(float dt)
        {
            var cam = Stage.Cam;
            float floor = FloorAt(me) + meHigh;
            var head = new Vector3(me.x, floor + 2.7f, me.y);
            var turned = Quaternion.Euler(eyeTilt, eyeTurn, 0f);
            Vector3 back = turned * Vector3.back;
            float free = eyeFar;
            for (float d = 0.6f; d < eyeFar; d += 0.4f) // a house behind you pushes the camera closer
            {
                Vector3 p = head + back * d;
                bool inside = false;
                foreach (var t in things.Values)
                {
                    if (t.R == null || t.Box.size.y < 2.5f) continue;
                    var b = t.Box;
                    if (p.x > b.min.x - 0.4f && p.x < b.max.x + 0.4f && p.z > b.min.z - 0.4f && p.z < b.max.z + 0.4f && p.y < b.max.y + 0.3f && !(head.x > b.min.x && head.x < b.max.x && head.z > b.min.z && head.z < b.max.z)) { inside = true; break; }
                }
                if (inside) { free = Mathf.Max(1.4f, d - 0.5f); break; }
            }
            nearWall = free < 2.6f; // no room behind you: you look with your own eyes
            if (nearWall) free = 0.15f;
            Vector3 at = head + back * free;
            float least = (ground != null ? ground.Height(at.x, at.z) : 0f) + 0.5f;
            if (at.y < least) at.y = least;
            mix = Mathf.Min(1f, mix + dt / 1.1f);
            float m = mix * mix * (3f - 2f * mix);
            cam.fieldOfView = Mathf.Lerp(42f, 58f, m);
            cam.transform.position = Vector3.Lerp(mixFrom, at, m);
            cam.transform.rotation = Quaternion.Slerp(mixTurn, turned, m);
            eyeAt = new Vector2(cam.transform.position.x, cam.transform.position.z);
            cam.nearClipPlane = Mathf.Lerp(0.8f, 0.25f, m);
            cam.farClipPlane = 2600f;
            spot = spotGoal = me; // the weather and the birds are where you are
            landNow = me.x < -82f ? 0 : me.x < 80f ? 1 : 2;
        }

        private bool nearWall;

        private void Myself()
        {
            if (nearWall && mix > 0.7f) return;
            Figure("leader", me, meWay, FigureSize * 1.04f, C("2F6FDE"), Skins[0], meStep * 1.6f, meWalks, meHigh);
        }

        // ---------- What people say ----------

        private readonly List<(Vector3 at, int who)> close = new List<(Vector3, int)>();
        private static readonly string[] Glad = { "Hello, leader!", "What a nice day!", "Our town is growing!", "Thank you for the houses!", "I love this place.", "Good to see you here!" };
        private static readonly string[] Sad = { "We need more food!", "Life is hard here.", "Please help us!", "When will it get better?" };
        private static readonly string[] Kids = { "Catch me!", "Play with us!", "Look how fast I am!" };
        private static readonly string[] Army = { "Ready, leader!", "We guard the town." };

        private void DrawTalk()
        {
            if (!Walking) return;
            float best = 7.5f;
            int who = 0;
            Vector3 at = default;
            foreach (var c in close)
            {
                float d = new Vector2(c.at.x - me.x, c.at.z - me.y).magnitude;
                if (d < best) { best = d; who = c.who; at = c.at; }
            }
            if (best > 7f || !OnScreen(at + Vector3.up * 3.1f, out Vector2 p)) return;
            int k = who + (int)(now / 9f);
            string text = who >= 900 ? Kids[k % Kids.Length] : who >= 500 ? Army[k % Army.Length] : Mood < 35f ? Sad[k % Sad.Length] : Glad[k % Glad.Length];
            float wide = Ui.Size(Ui.Centre, text).x + 34f;
            var r = new Rect(p.x - wide / 2f, p.y - 40f, wide, 36f);
            GUI.Box(r, GUIContent.none, Ui.Panel);
            Ui.Label(r, text, Ui.Centre);
        }

        /// <summary>The stick under the thumb. Call it from OnGUI.</summary>
        public void DrawStick()
        {
            if (!Walking || !GameInput.ByTouch || Event.current.type != EventType.Repaint) return;
            Vector2 at = stickFinger >= 0 ? new Vector2(stickAt.x / Ui.Scale, (Screen.height - stickAt.y) / Ui.Scale) : new Vector2(170f, Ui.Height - 190f);
            float on = stickFinger >= 0 ? 1f : 0.6f;
            Ui.Icon(new Rect(at.x - 84f, at.y - 84f, 168f, 168f), "dot", new Color(0.05f, 0.08f, 0.14f, 0.32f * on));
            Vector2 knob = at + new Vector2(stick.x, -stick.y) * 80f;
            Ui.Icon(new Rect(knob.x - 38f, knob.y - 38f, 76f, 76f), "dot", new Color(1f, 1f, 1f, 0.75f * on));
        }
    }
}
