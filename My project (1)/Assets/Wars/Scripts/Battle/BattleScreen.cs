using System;
using System.Collections.Generic;
using UnityEngine;

namespace Wars
{
    /// <summary>
    /// The screen of a battle that the player leads: groups, orders and the end. The war on the map waits until it is over.
    /// Tap a group, then tap the ground (go there) or an enemy (attack). Everything works with a mouse and with one finger.
    /// </summary>
    public class BattleScreen
    {
        private static readonly Color Good = new Color(0.1f, 0.58f, 0.25f), Bad = new Color(0.82f, 0.13f, 0.15f), Sun = new Color(1f, 0.86f, 0.4f);

        public readonly BattleView View;
        private readonly Color Mine, Theirs;
        private readonly LiveWar war;
        private readonly BattlePlan plan;
        private readonly List<Rect> panels = new List<Rect>(), panelsBuilding = new List<Rect>();
        private bool paused = true, begun, aiming, askLeave;
        private LiveWar.BattleGain gain;
        private float endAt = -1f, messageUntil;
        private string message;
        private int fast = 1;

        /// <summary>The player went back to the map.</summary>
        public bool Done { get; private set; }
        /// <summary>The battle has changed the war.</summary>
        public bool Counted { get; private set; }

        public BattleScreen(LiveWar war, BattlePlan plan, Color mine, Color theirs)
        {
            Mine = mine;
            Theirs = theirs;
            this.war = war;
            this.plan = plan;
            View = new BattleView(plan, Mine, Theirs, plan.Me.Nation.Flag, plan.Enemy.Nation.Flag) { Blocked = () => IsOver(GameInput.PointerScreen) || !begun, Speed = 0f };
        }

        public void Close() => View.Destroy();

        private Battle Battle => View.Battle;

        public bool IsOver(Vector2 screen)
        {
            if (WarSound.Covers(screen)) return true;
            var p = new Vector2(screen.x / Ui.Scale, (Screen.height - screen.y) / Ui.Scale);
            foreach (var r in panels) if (r.Contains(p)) return true;
            return false;
        }

        private Rect Panel(Rect r, GUIStyle style = null)
        {
            GUI.Box(r, GUIContent.none, style ?? Ui.Panel);
            if (Event.current.type == EventType.Repaint) panelsBuilding.Add(Ui.Drawn(r));
            return r;
        }

        private void Say(string text) { message = text; messageUntil = Time.unscaledTime + 2.6f; }

        private static GUIStyle White(int size, TextAnchor anchor = TextAnchor.MiddleLeft, FontStyle font = FontStyle.Normal) =>
            new GUIStyle(Ui.Text) { fontSize = size, alignment = anchor, wordWrap = false, fontStyle = font, normal = { textColor = Color.white }, hover = { textColor = Color.white } };

        // ---------- Every frame ----------

        /// <summary>Call it from Update: it plays the battle and listens to the keys.</summary>
        public void Update()
        {
            WarSound.InWar();
            View.Speed = paused || askLeave ? 0f : Battle.Winner >= 0 ? 1f : fast;
            View.Chosen.RemoveWhere(s => !s.Alive);
            View.Aim = aiming && View.GroundAt(GameInput.PointerScreen, out Vector2 at) && !GameInput.ByTouch ? Battle.Inside(at) : (Vector2?)null;
            if (GameInput.CancelPressed) { if (aiming) aiming = false; else if (askLeave) askLeave = false; else View.Chosen.Clear(); }
            if (Battle.Winner >= 0 && endAt < 0f) endAt = Time.unscaledTime + (Battle.Retreated ? 0.4f : 2.2f);
            if (endAt < 0f || Time.unscaledTime < endAt || Counted) return;
            Counted = true;
            gain = war.EndBattle(plan, Battle.Winner, Battle.LostPart(0), Battle.LostPart(1), Battle.Retreated);
            if (gain.Won) WarSound.Win(); else WarSound.Lose();
        }

        // ---------- The screen ----------

        /// <summary>Call it from OnGUI, after Ui.Begin.</summary>
        public void Draw()
        {
            bool repaint = Event.current.type == EventType.Repaint;
            if (repaint) { panelsBuilding.Clear(); View.Want(); }
            if (repaint) DrawPlates();
            bool covered = !begun || askLeave || Counted;
            if (covered && !repaint) GUI.enabled = false;
            DrawTop();
            DrawOrders();
            if (!covered && repaint && Time.unscaledTime < messageUntil)
            {
                var style = White(18, TextAnchor.MiddleCenter);
                float wide = Ui.Size(style, message).x + 60f;
                var r = new Rect((Ui.Width - wide) / 2f, 112f, wide, 44f);
                GUI.Box(r, GUIContent.none, Ui.Dark);
                Ui.Label(r, message, style);
            }
            if (!covered && Event.current.type == EventType.MouseUp && Event.current.button == 0 && !View.Dragged && !IsOver(GameInput.PointerScreen)) Tapped(GameInput.PointerScreen);
            GUI.enabled = true;
            if (Counted) DrawEnd();
            else if (askLeave) DrawAskLeave();
            else if (!begun) DrawStart();
            Ui.Begin();
            if (!repaint) return;
            panels.Clear();
            panels.AddRange(panelsBuilding);
        }

        private void Tapped(Vector2 pixel)
        {
            if (Battle.Winner >= 0) return;
            bool ground = View.GroundAt(pixel, out Vector2 at);
            if (aiming)
            {
                if (!ground) return;
                aiming = false;
                if (Battle.Special(0, at)) Say(Battle.Planes ? "The planes are on their way!" : "The riders charge!");
                return;
            }
            var s = View.At(pixel);
            if (s != null && s.Side == 0)
            {
                if (s.Guest) return;
                bool only = View.Chosen.Count == 1 && View.Chosen.Contains(s);
                View.Chosen.Clear();
                if (!only) View.Chosen.Add(s);
                WarSound.Click();
                return;
            }
            if (View.Chosen.Count == 0) { if (s != null) Say("First choose one of your groups."); return; }
            if (s != null) { foreach (var c in View.Chosen) Battle.Tell(c, Order.Attack, s.At, s); WarSound.Click(); return; }
            if (!ground) return;
            // They go together and keep their places next to each other.
            Vector2 middle = Vector2.zero;
            foreach (var c in View.Chosen) middle += c.At;
            middle /= View.Chosen.Count;
            foreach (var c in View.Chosen) Battle.Tell(c, Order.Move, at + (c.At - middle) * (View.Chosen.Count > 1 ? 0.85f : 0f));
            WarSound.Click();
        }

        // ---------- Over the armies ----------

        private static string IconOf(Arm arm) => arm == Arm.Foot ? "people" : arm == Arm.Spear ? "spear" : arm == Arm.Bow ? "bow" : arm == Arm.Horse ? "horse" : arm == Arm.Gun ? "gun" : "tank";
        private string NameOf(Arm arm)
        {
            int age = plan.Age;
            switch (arm)
            {
                case Arm.Spear: return "Spears";
                case Arm.Bow: return "Archers";
                case Arm.Horse: return "Riders";
                case Arm.Gun: return age == 0 ? "Catapults" : age == 1 ? "Cannons" : "Artillery";
                case Arm.Tank: return "Tanks";
                default: return age == 0 ? "Swords" : age == 1 ? "Muskets" : "Soldiers";
            }
        }

        private readonly List<Rect> plates = new List<Rect>();

        private void DrawPlates()
        {
            plates.Clear();
            foreach (var s in Battle.Squads)
            {
                if (!s.Alive) continue;
                Vector2 middle = Vector2.zero;
                foreach (var m in s.Men) middle += m.At;
                middle /= s.Men.Count;
                if (!View.OnScreen(View.Land.On(middle, s.Arm == Arm.Tank ? 7f : 6.6f), out Vector2 p)) continue;
                bool chosen = View.Chosen.Contains(s);
                float w = chosen ? 78f : 66f, h = chosen ? 32f : 27f;
                var r = new Rect(p.x - w / 2f, p.y - h, w, h);
                for (int i = 0; i < 6 && plates.Exists(o => o.Overlaps(r)); i++) r.y = plates.Find(o => o.Overlaps(r)).y - h - 5f; // one above the other
                plates.Add(r);
                Color c = s.Side == 0 ? Mine : Theirs;
                if (chosen) Ui.Round(new Rect(r.x - 3f, r.y - 3f, r.width + 6f, r.height + 6f), Sun);
                Ui.Round(r, new Color(0.07f, 0.09f, 0.13f, 0.86f));
                Ui.Round(new Rect(r.x, r.y, h, h), c);
                Ui.Icon(new Rect(r.x + 4f, r.y + 4f, h - 8f, h - 8f), IconOf(s.Arm), Color.white);
                Ui.Label(new Rect(r.x + h, r.y - 2f, w - h, h - 3f), s.Men.Count.ToString(), White(chosen ? 18 : 15, TextAnchor.MiddleCenter, FontStyle.Bold));
                float bar = w - h - 8f;
                Ui.Fill(new Rect(r.x + h + 4f, r.yMax - 6f, bar, 3f), new Color(1f, 1f, 1f, 0.2f));
                Ui.Fill(new Rect(r.x + h + 4f, r.yMax - 6f, bar * s.Left, 3f), s.Left > 0.6f ? new Color(0.4f, 0.9f, 0.45f) : s.Left > 0.35f ? new Color(1f, 0.8f, 0.3f) : new Color(1f, 0.35f, 0.3f));
            }
        }

        private void DrawTop()
        {
            const float wide = 620f;
            var r = Panel(new Rect(Ui.Width / 2f - wide / 2f, 16f, wide, 74f), Ui.Dark);
            Ui.Flag(new Vector2(r.x + 40f, r.y + 28f), 28f, FlagLibrary.Get(plan.Me.Nation.Flag));
            Ui.Flag(new Vector2(r.xMax - 40f, r.y + 28f), 28f, FlagLibrary.Get(plan.Enemy.Nation.Flag));
            float mine = Battle.Power(0), theirs = Battle.Power(1), part = mine + theirs > 0f ? mine / (mine + theirs) : 0.5f;
            var bar = new Rect(r.x + 82f, r.y + 18f, wide - 164f, 20f);
            Ui.Fill(new Rect(bar.x, bar.y, bar.width * part, bar.height), Mine);
            Ui.Fill(new Rect(bar.x + bar.width * part, bar.y, bar.width * (1f - part), bar.height), Theirs);
            Ui.Fill(new Rect(bar.x, bar.y, bar.width, 6f), new Color(1f, 1f, 1f, 0.16f));
            Ui.Icon(new Rect(bar.x + bar.width * part - 12f, bar.center.y - 12f, 24f, 24f), "diamond", Color.white);
            int left = Mathf.CeilToInt(Battle.TimeLeft);
            var small = White(15);
            Ui.Label(new Rect(r.x + 14f, r.y + 45f, 220f, 24f), Battle.Count(0).ToString(), new GUIStyle(small) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold });
            Ui.Label(new Rect(r.xMax - 234f, r.y + 45f, 220f, 24f), Battle.Count(1).ToString(), new GUIStyle(small) { alignment = TextAnchor.MiddleRight, fontStyle = FontStyle.Bold });
            Ui.Label(new Rect(r.x + 100f, r.y + 45f, wide - 200f, 24f), "Sunset in " + left / 60 + ":" + (left % 60).ToString("00"), new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });

            var b = Panel(new Rect(Ui.Width - 292f, 16f, 272f, 74f));
            if (Ui.BarButton(new Rect(b.x + 6f, b.y + 5f, 62f, 64f), paused ? "play" : "pause", paused ? "Go on" : "Pause")) paused = !paused;
            if (Ui.BarButton(new Rect(b.x + 71f, b.y + 5f, 62f, 64f), "speed", fast + "x", fast > 1)) fast = fast == 1 ? 2 : fast == 2 ? 4 : 1;
            if (Ui.BarButton(new Rect(b.x + 136f, b.y + 5f, 62f, 64f), "next", "Skip")) { Battle.Finish(); endAt = 0f; }
            if (Ui.BarButton(new Rect(b.x + 201f, b.y + 5f, 66f, 64f), "close", "Leave") && Battle.Winner < 0) askLeave = true;
        }

        // The groups and what they can be told.
        private void DrawOrders()
        {
            var mine = Battle.Squads.FindAll(s => s.Side == 0 && !s.Guest);
            const float each = 92f, order = 88f;
            float wide = mine.Count * each + 5f * order + 44f, left = 150f; // the sound buttons stand in the corner
            float x0 = Mathf.Max(left, (Ui.Width - wide) / 2f);
            var r = Panel(new Rect(x0, Ui.Height - 104f, wide, 88f));
            float x = r.x + 10f;
            for (int i = 0; i < mine.Count; i++, x += each)
            {
                var s = mine[i];
                var box = new Rect(x, r.y + 7f, each - 6f, r.height - 14f);
                bool chosen = View.Chosen.Contains(s);
                bool can = GUI.enabled;
                GUI.enabled = can && s.Alive;
                if (Event.current.type == EventType.Repaint)
                {
                    Ui.Round(box, chosen ? new Color(0.2f, 0.45f, 1f, 0.95f) : new Color(0.1f, 0.2f, 0.5f, s.Alive ? 0.08f : 0.03f));
                    Color ink = chosen ? Color.white : s.Alive ? Ui.Ink : new Color(0.6f, 0.62f, 0.68f);
                    Ui.Icon(new Rect(box.x + 8f, box.y + 8f, 30f, 30f), IconOf(s.Arm), ink);
                    Ui.Label(new Rect(box.x + 40f, box.y + 6f, box.width - 44f, 32f), s.Alive ? s.Men.Count.ToString() : "-", new GUIStyle(White(20, TextAnchor.MiddleCenter, FontStyle.Bold)) { normal = { textColor = ink }, hover = { textColor = ink } });
                    Ui.Label(new Rect(box.x, box.y + 38f, box.width, 20f), NameOf(s.Arm), new GUIStyle(Ui.SmallCentre) { fontSize = 13, wordWrap = false, normal = { textColor = ink }, hover = { textColor = ink } });
                    Ui.Fill(new Rect(box.x + 8f, box.yMax - 11f, box.width - 16f, 4f), new Color(0f, 0f, 0f, 0.15f));
                    if (s.Alive) Ui.Fill(new Rect(box.x + 8f, box.yMax - 11f, (box.width - 16f) * s.Left, 4f), s.Left > 0.6f ? Good : s.Left > 0.35f ? new Color(0.95f, 0.65f, 0.1f) : Bad);
                }
                if (GUI.Button(box, GUIContent.none, GUIStyle.none))
                {
                    WarSound.Click();
                    if (chosen && View.Chosen.Count == 1) View.FlyTo(s.At); // the second tap brings you there
                    View.Chosen.Clear();
                    View.Chosen.Add(s);
                    aiming = false;
                }
                GUI.enabled = can;
            }
            x += 6f;
            Ui.Fill(new Rect(x, r.y + 12f, 1.5f, r.height - 24f), new Color(0f, 0f, 0f, 0.14f));
            x += 8f;
            bool Order(string icon, string text, bool on = false, bool can = true)
            {
                bool before = GUI.enabled;
                GUI.enabled = before && can && Battle.Winner < 0;
                bool pressed = Ui.BarButton(new Rect(x, r.y + 8f, order - 4f, r.height - 16f), icon, text, on);
                GUI.enabled = before;
                x += order;
                return pressed;
            }
            var alive = mine.FindAll(s => s.Alive);
            if (Order("people", "All", alive.Count > 0 && View.Chosen.Count >= alive.Count))
            {
                bool all = View.Chosen.Count >= alive.Count;
                View.Chosen.Clear();
                if (!all) foreach (var s in alive) View.Chosen.Add(s);
            }
            bool some = View.Chosen.Count > 0;
            if (Order("swords", "Attack", false, some))
                foreach (var s in View.Chosen) { var e = Battle.Nearest(s, s.At, 999f); if (e != null) Battle.Tell(s, Wars.Order.Attack, e.At, e); }
            if (Order("shield", "Hold", false, some)) foreach (var s in View.Chosen) Battle.Tell(s, Wars.Order.Hold, s.At);
            if (Order("left", "Fall back", false, some)) foreach (var s in View.Chosen) Battle.Tell(s, Wars.Order.Back, s.At);
            float wait = Battle.NextSpecial[0] - Battle.Clock;
            string special = Battle.Planes ? "Air strike" : "Charge!";
            if (Order(Battle.Planes ? "bomb" : "horse", Battle.Specials[0] <= 0 ? "Used up" : wait > 0f ? special + " " + Mathf.CeilToInt(wait) : special + " x" + Battle.Specials[0], aiming, Battle.SpecialReady(0))) aiming = !aiming;

            string hint = aiming ? (Battle.Planes ? "Tap the place where the bombs should fall." : "Tap the place where the riders should charge.")
                : View.Chosen.Count > 0 ? "Tap the ground to go there, or an enemy to attack." : "Tap one of your groups to lead it.";
            if (begun && Battle.Winner < 0 && Event.current.type == EventType.Repaint) Ui.MapText(new Rect(r.x, r.y - 34f, r.width, 28f), hint, 18, 1f, aiming ? Sun : Color.white);
        }

        // ---------- The windows ----------

        private Rect Window(float width, float height)
        {
            Panel(new Rect(0, 0, Ui.Width, Ui.Height), Ui.Shade);
            return Panel(Ui.Middle(width, height));
        }

        private void DrawStart()
        {
            var r = Window(640f, 400f);
            Ui.Label(new Rect(r.x + 30f, r.y + 22f, 580f, 38f), plan.Place != "" ? "Battle near " + plan.Place : "Battle on the front", new GUIStyle(Ui.Title) { wordWrap = false });
            Ui.Flag(new Vector2(r.x + 200f, r.y + 104f), 58f, FlagLibrary.Get(plan.Me.Nation.Flag));
            Ui.Icon(new Rect(r.center.x - 24f, r.y + 80f, 48f, 48f), "swords", Ui.Ink);
            Ui.Flag(new Vector2(r.xMax - 200f, r.y + 104f), 58f, FlagLibrary.Get(plan.Enemy.Nation.Flag));
            Ui.Label(new Rect(r.x + 90f, r.y + 138f, 220f, 26f), plan.Me.Nation.Name, Ui.Centre);
            Ui.Label(new Rect(r.xMax - 310f, r.y + 138f, 220f, 26f), plan.Enemy.Nation.Name, Ui.Centre);
            string[] land = { "Open land", "Mountains", "Forest", "Desert", "City", "Snow" };
            Ui.Label(new Rect(r.x + 30f, r.y + 176f, 580f, 26f), land[plan.Mostly] + ": " + Tip(plan.Mostly), Ui.Centre);
            Ui.Label(new Rect(r.x + 40f, r.y + 212f, 560f, 76f), "Tap a group, then tap the ground to go there or an enemy to attack. The winner takes some land, and both sides lose soldiers.", new GUIStyle(Ui.Text) { alignment = TextAnchor.UpperCenter });
            if (Ui.IconButton(new Rect(r.x + 30f, r.yMax - 74f, 180f, 50f), "close", "Not now")) { Done = true; return; }
            if (Ui.IconButton(new Rect(r.x + 222f, r.yMax - 74f, 388f, 50f), "swords", "Start the battle!", true)) { begun = true; paused = false; }
        }

        private static string Tip(int land) =>
            land == Ways.Mountains ? "from high ground you hit better." : land == Ways.Forest ? "trees hide your soldiers from shots." : land == Ways.Desert ? "there is nowhere to hide." :
            land == Ways.City ? "stay near houses, they give cover." : land == Ways.Snow ? "everybody walks slowly." : "good for a fast attack.";

        private void DrawAskLeave()
        {
            var r = Window(560f, 236f);
            Ui.Label(new Rect(r.x + 30f, r.y + 22f, 500f, 36f), "Leave the battle?", Ui.Title);
            Ui.Label(new Rect(r.x + 30f, r.y + 66f, 500f, 76f), "Your army goes home. The enemy takes a small piece of land. Or let your generals finish it: press Skip.", Ui.Text);
            if (Ui.IconButton(new Rect(r.x + 30f, r.yMax - 72f, 240f, 48f), "play", "Keep fighting", true)) askLeave = false;
            else if (Ui.IconButton(new Rect(r.xMax - 270f, r.yMax - 72f, 240f, 48f), "left", "Leave")) { askLeave = false; Battle.Withdraw(); }
        }

        private void DrawEnd()
        {
            var r = Window(640f, 372f);
            Ui.Icon(new Rect(r.center.x - 34f, r.y + 20f, 68f, 68f), gain.Won ? "star" : "flag", gain.Won ? new Color(0.95f, 0.72f, 0.12f) : Ui.Soft);
            string title = gain.Won ? "You won the battle!" : Battle.Retreated ? "Your army went home." : "You lost the battle.";
            Ui.Label(new Rect(r.x + 20f, r.y + 92f, 600f, 40f), title, new GUIStyle(Ui.Title) { alignment = TextAnchor.MiddleCenter, fontSize = 29, normal = { textColor = gain.Won ? Good : Bad }, hover = { textColor = gain.Won ? Good : Bad } });
            string why = Battle.Retreated ? "" : Battle.Sunset ? "The sun went down. " + (gain.Won ? "Your army was stronger." : "Their army was stronger.") : gain.Won ? "The enemy ran away." : "";
            Ui.Label(new Rect(r.x + 20f, r.y + 134f, 600f, 26f), why, Ui.Centre);
            void Row(float y, string text, string number, Color c)
            {
                Ui.Label(new Rect(r.x + 60f, y, 360f, 28f), text, Ui.Text);
                Ui.Label(new Rect(r.xMax - 260f, y, 200f, 28f), number, new GUIStyle(Ui.Text) { alignment = TextAnchor.UpperRight, fontStyle = FontStyle.Bold, normal = { textColor = c }, hover = { textColor = c } });
            }
            Row(r.y + 172f, "Soldiers you lost in the war", (gain.MyLoss < 0.5 ? "0" : "-" + Ui.Short(Math.Round(gain.MyLoss))), Bad);
            Row(r.y + 202f, "Soldiers they lost in the war", (gain.TheirLoss < 0.5 ? "0" : "-" + Ui.Short(Math.Round(gain.TheirLoss))), Good);
            Ui.Label(new Rect(r.x + 20f, r.y + 240f, 600f, 28f), gain.Cells == 0 ? "The front did not move." : gain.Won ? "You took a piece of land there." : "They took a small piece of land there.", Ui.Centre);
            if (Ui.IconButton(new Rect(r.center.x - 170f, r.yMax - 76f, 340f, 52f), "globe", "Back to the war", true)) Done = true;
        }
    }
}
