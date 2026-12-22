using System;
using System.Collections.Generic;
using UnityEngine;

namespace Wars
{
    /// <summary>
    /// Live wars in the map editor: choosing a kind of war and who fights, the war's buttons and scores,
    /// and the flag troops, missiles and ships on the map. The fighting itself is in LiveWar.
    /// </summary>
    public class WarScreen
    {
        private enum Kind { OneOnOne, Alliance, Random, Grand }

        private static readonly Color[] TeamColors = { new Color(0.86f, 0.16f, 0.22f), new Color(0.16f, 0.42f, 0.95f) };
        private static readonly List<MapNation> NoNations = new List<MapNation>();
        private static readonly int[] Speeds = { 1, 2, 4, 8 };

        private readonly MapEditor editor;
        private readonly MapLabels labels;
        private readonly Func<Rect, GUIStyle, Rect> panel;
        private LiveWar war;
        private Kind kind;
        private Fighter open;         // the country whose window is open
        private int openTeam;         // -1 = not in the war
        private bool paused, askEnd;
        private int speed, newsSeen;
        private float namesAt;
        private MapNation chooser;    // choosing a kind of war for this country

        public bool Active => war != null;
        private BattleScreen battle;  // the player leads a battle in 3D
        public bool InBattle => battle != null;
        public bool Busy => Active || chooser != null;

        public WarScreen(MapEditor owner, MapLabels mapLabels, Func<Rect, GUIStyle, Rect> drawPanel)
        {
            editor = owner;
            labels = mapLabels;
            panel = drawPanel;
        }

        // ---------- Starting and ending ----------

        public void Choose(MapNation nation) => chooser = nation;

        private void Begin(Kind which)
        {
            var nation = chooser;
            chooser = null;
            editor.Map.SyncGrid();
            kind = which;
            war = new LiveWar(editor.Map.Grid) { Season = EarthBackdrop.Season };
            war.WithCities(editor.Map.Year);
            war.Fighters.Add(Fighter.For(nation, 0));
            paused = askEnd = false;
            open = null;
            speed = newsSeen = 0;
            editor.Select(null, null);
            if (which != Kind.Random) return;

            var near = Neighbours(nation);
            var all = editor.Map.Nations;
            MapNation rival = near.Count > 0 ? near[UnityEngine.Random.Range(0, Mathf.Min(6, near.Count))] : null;
            for (int i = 0; i < 100 && (rival == null || rival == nation); i++) rival = all[UnityEngine.Random.Range(0, all.Count)];
            if (rival == null || rival == nation) { Finish(false); return; }
            var enemy = Fighter.For(rival, 1);
            do enemy.Strategy = (WarStrategy)UnityEngine.Random.Range(0, Ways.Names.Length);
            while (!Ways.Allowed(enemy.Strategy, editor.Map.Year));
            war.Fighters.Add(enemy);
            editor.Say(nation.Name + " against " + rival.Name + "!");
            StartFighting();
        }

        private void StartFighting()
        {
            open = null;
            war.Start(editor.Map);
            namesAt = 3f;
        }

        /// <summary>Ends the war. The new borders stay (one Undo brings the old ones back), or go away.</summary>
        public void Finish(bool keep)
        {
            battle?.Close();
            battle = null;
            if (war == null) return;
            var ended = war;
            war = null;
            editor.View.Names.Quiet(NoNations);
            open = null;
            askEnd = false;
            if (ended.Started && keep) editor.Map.KeepBorders(ended.Heirs());
            else
            {
                editor.Map.SyncGrid();
                editor.View.Names.Place();
            }
            ended.Close();
            editor.Redraw();
        }

        /// <summary>Leaving the editor in the middle of a war keeps the land taken so far.</summary>
        public void Leave()
        {
            chooser = null;
            Finish(true);
        }

        // Countries with a land border, longest border first.
        private List<MapNation> Neighbours(MapNation nation)
        {
            var map = editor.Map;
            int number = map.Nations.IndexOf(nation) + 1;
            var owner = map.Grid.Owner;
            var length = new Dictionary<int, int>();
            for (int cell = 0; cell < owner.Length; cell++)
            {
                if (owner[cell] != number) continue;
                for (int i = 0; i < 4; i++)
                {
                    int other = owner[LandGrid.Step(cell, i == 0 ? 1 : i == 1 ? -1 : 0, i == 2 ? 1 : i == 3 ? -1 : 0)];
                    if (other == 0 || other == number) continue;
                    length.TryGetValue(other, out int n);
                    length[other] = n + 1;
                }
            }
            var list = new List<int>(length.Keys);
            list.Sort((a, b) => length[b].CompareTo(length[a]));
            return list.ConvertAll(n => map.Nations[n - 1]);
        }

        // ---------- Clicks on the map ----------

        public void Click(MapNation nation)
        {
            if (nation == null || war == null || askEnd || war.Winner >= 0) return;
            var known = war.Find(nation);
            if (war.Started || known != null)
            {
                if (known != null && !known.Out) Open(known, known.Side);
                return;
            }
            if (kind == Kind.OneOnOne || kind == Kind.Alliance)
            {
                war.Fighters.RemoveRange(1, war.Fighters.Count - 1);
                war.Fighters.Add(Fighter.For(nation, 1));
                if (kind == Kind.Alliance) FindAllies();
                return;
            }
            Open(Fighter.For(nation, 1), 1);
        }

        // Each side gets up to three of its neighbours as friends.
        private void FindAllies()
        {
            MapNation red = war.Fighters[0].Nation, blue = war.Fighters[1].Nation;
            List<MapNation> forRed = Neighbours(red), forBlue = Neighbours(blue);
            int[] count = { 0, 0 };
            for (int i = 0; i < 12; i++)
                for (int side = 0; side < 2; side++)
                {
                    var from = side == 0 ? forRed : forBlue;
                    if (i >= from.Count || count[side] >= 3 || war.Find(from[i]) != null) continue;
                    war.Fighters.Add(Fighter.For(from[i], side));
                    count[side]++;
                }
        }

        private void Open(Fighter f, int team)
        {
            open = f;
            openTeam = team;
        }

        // ---------- Every frame ----------

        public void Update()
        {
            if (war == null || !war.Started) return;
            if (battle != null)
            {
                battle.Update();
                if (!battle.Done) return;
                battle.Close();
                battle = null;
                namesAt = 0f;
            }
            if (war.Winner < 0) WarSound.InWar();
            if (!paused && !askEnd && open == null) war.Play(Mathf.Min(Time.unscaledDeltaTime, 0.1f) * Speeds[speed]);
            foreach (var (city, _, by) in war.Taken) editor.Say(by.Nation.Name + " took " + city.NameIn(editor.Map.Year) + ".");
            war.Taken.Clear();
            for (; newsSeen < war.News.Count; newsSeen++) editor.Say(war.News[newsSeen]);

            // Nothing may cover the armies.
            editor.View.Names.Quiet(war.Fighters.ConvertAll(f => f.Nation));
            namesAt -= Time.unscaledDeltaTime;
            if (namesAt > 0f) return;
            namesAt = 3f;
            var moved = new List<MapNation>();
            foreach (var f in war.Fighters)
                if (f.Out) editor.View.Names.Hide(f.Nation); else moved.Add(f.Nation);
            editor.View.Names.Place(moved);
        }

        // ---------- The screen ----------

        public void Draw(Camera cam)
        {
            if (chooser != null) { DrawChooser(); return; }
            if (war == null) return;
            if (battle != null)
            {
                panel(new Rect(0, 0, Ui.Width, Ui.Height), GUIStyle.none); // the map behind it can't be moved
                battle.Draw();
                return;
            }
            if (Event.current.type == EventType.Repaint && war.Started) WarDrawing.Draw(war, labels, cam, TeamColors[0], TeamColors[1]);
            // What lies behind an open window can be seen but not clicked.
            bool window = open != null || askEnd || war.Winner >= 0;
            if (window && Event.current.type != EventType.Repaint) GUI.enabled = false;
            if (war.Started) DrawBalance();
            else DrawHint();
            DrawTeams();
            DrawButtons();
            GUI.enabled = true;
            if (war == null || !window) return;
            if (open != null) DrawFighter();
            else if (askEnd) DrawAskEnd();
            else if (war.Winner >= 0) DrawWinner();
        }

        private void Dim() => panel(new Rect(0, 0, Ui.Width, Ui.Height), Ui.Shade);

        private Rect Dialog(float width, float height)
        {
            Dim();
            return panel(Ui.Middle(width, height), null);
        }

        private void DrawChooser()
        {
            var r = Dialog(520f, 470f);
            Ui.Label(new Rect(r.x + 30f, r.y + 22f, 400f, 36f), "Start a war", Ui.Title);
            if (Ui.Flat(new Rect(r.xMax - 60f, r.y + 18f, 42f, 42f), "close")) { chooser = null; return; }
            Ui.Label(new Rect(r.x + 30f, r.y + 60f, 460f, 26f), "Who should " + chooser.Name + " fight?", Ui.Text);
            string[] names = { "1 vs 1", "Alliance war", "Random rival", "Grand war" };
            string[] tips = { "You pick one country to fight.", "You pick a rival. Neighbours join both sides.", "A surprise! The war starts at once.", "You pick every country, team and army." };
            for (int i = 0; i < 4; i++)
            {
                float y = r.y + 104f + i * 88f;
                if (Ui.IconButton(new Rect(r.x + 30f, y, r.width - 60f, 48f), "bolt", names[i], true)) { Begin((Kind)i); return; }
                Ui.Label(new Rect(r.x + 30f, y + 52f, r.width - 60f, 24f), tips[i], Ui.SmallCentre);
            }
        }

        private void DrawHint()
        {
            string text = war.Ready ? "Press Start. Click a flag to change its army."
                : kind == Kind.Grand ? "Click countries on the map to add them to the war."
                : "Click the country to fight against.";
            var r = panel(new Rect(Ui.Width / 2f - 260f, 24f, 520f, 46f), null);
            Ui.Label(r, text, Ui.Centre);
        }

        private void DrawBalance()
        {
            var r = panel(new Rect(Ui.Width / 2f - 330f, 24f, 660f, 40f), Ui.Dark);
            float part = war.Balance;
            var bar = new Rect(r.x + 70f, r.y + 12f, r.width - 140f, 16f);
            float middle = bar.width * part;
            Ui.Fill(new Rect(bar.x, bar.y, middle, bar.height), TeamColors[0]);
            Ui.Fill(new Rect(bar.x + middle, bar.y, bar.width - middle, bar.height), TeamColors[1]);
            Ui.Fill(new Rect(bar.x, bar.y, bar.width, 5f), new Color(1f, 1f, 1f, 0.18f));
            Ui.Icon(new Rect(bar.x + middle - 11f, bar.center.y - 11f, 22f, 22f), "diamond", Color.white);
            int percent = Mathf.RoundToInt(part * 100f);
            Ui.MapText(new Rect(r.x + 4f, r.y, 64f, r.height), percent + "%", 17);
            Ui.MapText(new Rect(r.xMax - 68f, r.y, 64f, r.height), 100 - percent + "%", 17);
        }

        private void DrawTeams()
        {
            for (int side = 0; side < 2; side++)
            {
                var team = war.Fighters.FindAll(f => f.Side == side);
                int lines = (Mathf.Max(1, team.Count) + 4) / 5;
                float height = 84f + lines * 40f;
                var r = panel(new Rect(side == 0 ? 20f : Ui.Width - 300f, 24f, 280f, height), null);
                Ui.Icon(new Rect(r.x + 13f, r.y + 14f, 16f, 16f), "dot", TeamColors[side]);
                Ui.Label(new Rect(r.x + 34f, r.y + 10f, 120f, 24f), "Troops lost", Ui.Small);
                double lost = 0, active = 0;
                foreach (var f in team) { lost += f.Lost; active += f.Active; }
                // From 10 million up the number is wider than its place, so make the letters smaller until it fits.
                var right = new GUIStyle(Ui.Title) { alignment = TextAnchor.MiddleRight, wordWrap = false };
                var place = new Rect(r.x + 118f, r.y + 6f, r.width - 134f, 32f);
                string number = lost.ToString("N0");
                while (right.fontSize > 12 && Ui.Size(right, number).x > place.width) right.fontSize--;
                Ui.Label(place, number, right);
                for (int i = 0; i < team.Count; i++)
                {
                    var spot = new Rect(r.x + 14f + i % 5 * 51f, r.y + 42f + i / 5 * 40f, 46f, 34f);
                    var old = GUI.color;
                    if (team[i].Out) GUI.color = new Color(1f, 1f, 1f, 0.3f);
                    Ui.Flag(spot.center, 26f, FlagLibrary.Get(team[i].Nation.Flag));
                    GUI.color = old;
                    if (!team[i].Out && GUI.Button(spot, GUIContent.none, GUIStyle.none)) Open(team[i], side);
                }
                Ui.Label(new Rect(r.x + 14f, r.yMax - 36f, r.width - 28f, 24f),
                          team.Count == 0 ? "Nobody yet" : "Active troops: " + active.ToString("N0"), Ui.Text);
            }
        }

        private void DrawButtons()
        {
            bool started = war.Started;
            var r = panel(new Rect(Ui.Width / 2f - (started ? 261f : 210f), Ui.Height - 106f, started ? 522f : 420f, 84f), null);
            float x = r.x + 10f;
            bool canClick = GUI.enabled;
            string label = !war.Started ? "Start" : paused ? "Go on" : "Pause";
            GUI.enabled = canClick && (war.Ready || war.Started);
            if (Ui.BarButton(new Rect(x, r.y + 8f, 94f, 68f), !war.Started || paused ? "play" : "pause", label))
            {
                if (!war.Started) StartFighting();
                else paused = !paused;
            }
            GUI.enabled = canClick;
            if (Ui.BarButton(new Rect(x + 102f, r.y + 8f, 94f, 68f), "speed", Speeds[speed] + "x")) speed = (speed + 1) % Speeds.Length;
            if (Ui.BarButton(new Rect(x + 204f, r.y + 8f, 94f, 68f), "gear", "Setup"))
            {
                var first = war.Fighters.Find(f => !f.Out);
                if (first != null) Open(first, first.Side);
            }
            if (started)
            {
                GUI.enabled = canClick && war.Clock >= war.NextBattle;
                if (Ui.BarButton(new Rect(x + 306f, r.y + 8f, 94f, 68f), "tank", "Battle"))
                {
                    var me = war.Fighters.Find(f => f.Side == 0 && !f.Out);
                    Vector2 looksAt = editor.View.Unproject(Map3D.Centre, out Vector2 at) ? at : Vector2.zero;
                    var plan = war.PlanBattle(me, looksAt, editor.Map.Year);
                    if (plan == null) editor.Say("There is no front on land for a battle now.");
                    else { plan.Night = EarthBackdrop.Night; battle = new BattleScreen(war, plan, TeamColors[0], TeamColors[1]); }
                }
                GUI.enabled = canClick;
                x += 102f;
            }
            if (Ui.BarButton(new Rect(x + 306f, r.y + 8f, 94f, 68f), "stop", "End"))
            {
                if (war.Started) askEnd = true;
                else Finish(false);
            }
        }

        private void DrawFighter()
        {
            var f = open;
            bool started = war.Started;
            var r = Dialog(560f, 722f);
            float x = r.x + 30f, w = r.width - 60f, y = r.y + 24f;
            Ui.Flag(new Vector2(x + 34f, y + 20f), 40f, FlagLibrary.Get(f.Nation.Flag));
            Ui.Label(new Rect(x + 84f, y + 2f, w - 84f, 36f), f.Nation.Name, Ui.Title);
            y += 56f;
            Ui.Label(new Rect(x, y, w, 24f), $"Strength: {f.Strength} / 100        Troops lost: {f.Lost:N0}", Ui.Text);
            y += 28f;
            f.Strength = Mathf.RoundToInt(GUI.HorizontalSlider(new Rect(x, y, w, 20f), f.Strength, 1f, 100f));
            y += 30f;

            Ui.Label(new Rect(x, y, w / 2f, 22f), "Active troops", Ui.Small);
            Ui.Label(new Rect(x + w / 2f + 8f, y, w / 2f, 22f), "Reserve troops", Ui.Small);
            y += 24f;
            f.Active = Number(new Rect(x, y, w / 2f - 8f, 40f), "active", f.Active);
            f.Reserve = Number(new Rect(x + w / 2f + 8f, y, w / 2f - 8f, 40f), "reserve", f.Reserve);
            y += 56f;

            Ui.Label(new Rect(x, y, w, 24f), "War strategy", Ui.Text);
            y += 28f;
            string why = null;
            for (int i = 0; i < Ways.Names.Length; i++)
            {
                var b = new Rect(x + i % 4 * (w + 8f) / 4f, y + i / 4 * 46f, (w - 24f) / 4f, 40f);
                bool can = Ways.Allowed((WarStrategy)i, editor.Map.Year);
                GUI.enabled = can || (int)f.Strategy == i;
                if (Ui.IconButton(b, null, Ways.Names[i], (int)f.Strategy == i)) f.Strategy = (WarStrategy)i;
                GUI.enabled = true;
                if (!can && b.Contains(Event.current.mousePosition)) why = Ways.Years[i];
            }
            y += 140f;
            Ui.Label(new Rect(x, y, w, 24f), why ?? Ways.Tips[(int)f.Strategy], Ui.Small);
            Ui.Label(new Rect(x, y + 24f, w, 24f), Ways.LandTips[(int)f.Strategy], Ui.Small);
            y += 60f;

            Ui.Label(new Rect(x, y, w, 24f), "In its team", Ui.Text);
            y += 28f;
            if (Ui.IconButton(new Rect(x, y, w / 2f - 5f, 40f), null, "Fights for itself", !f.Supports)) f.Supports = false;
            if (Ui.IconButton(new Rect(x + w / 2f + 5f, y, w / 2f - 5f, 40f), null, "Helps its team", f.Supports)) f.Supports = true;
            y += 56f;

            bool main = war.Fighters.Count > 0 && war.Fighters[0] == f; // the country that started the war is always red
            if (!started && !main)
            {
                float third = (w - 16f) / 3f;
                if (Ui.IconButton(new Rect(x, y, third, 42f), null, "Red team", openTeam == 0)) openTeam = 0;
                if (Ui.IconButton(new Rect(x + third + 8f, y, third, 42f), null, "Blue team", openTeam == 1)) openTeam = 1;
                if (Ui.IconButton(new Rect(x + third * 2f + 16f, y, third, 42f), null, "Not in it", openTeam < 0)) openTeam = -1;
            }
            else Ui.Label(new Rect(x, y + 8f, w, 24f), f.Side == 0 ? "Red team" : "Blue team", Ui.Centre);

            if (!Ui.IconButton(new Rect(x, r.yMax - 70f, w, 46f), "check", "Done", true)) return;
            GUI.FocusControl(null);
            open = null;
            if (started || main) return;
            if (openTeam < 0) war.Fighters.Remove(f);
            else
            {
                f.Side = openTeam;
                if (!war.Fighters.Contains(f)) war.Fighters.Add(f);
            }
        }

        private static double Number(Rect r, string id, double value)
        {
            GUI.SetNextControlName(id);
            string now = Math.Round(value).ToString("0"), typed = GUI.TextField(r, now, 8, Ui.Field);
            if (typed == now) return value;
            string digits = "";
            foreach (char c in typed)
                if (c >= '0' && c <= '9') digits += c;
            return digits.Length == 0 ? 0 : double.Parse(digits);
        }

        private void DrawAskEnd()
        {
            var r = Dialog(560f, 230f);
            Ui.Label(new Rect(r.x + 30f, r.y + 24f, 500f, 36f), "End the war?", Ui.Title);
            Ui.Label(new Rect(r.x + 30f, r.y + 72f, 500f, 60f), "The land that was taken stays on the map. The Undo button brings the old borders back.", Ui.Text);
            if (Ui.IconButton(new Rect(r.x + 30f, r.yMax - 72f, 240f, 46f), "play", "Keep fighting")) askEnd = false;
            else if (Ui.IconButton(new Rect(r.xMax - 270f, r.yMax - 72f, 240f, 46f), "stop", "End war", true)) Finish(true);
        }

        private void DrawWinner()
        {
            var r = Dialog(600f, 300f);
            var winners = war.Fighters.FindAll(f => f.Side == war.Winner);
            string team = winners.Count > 1 ? (war.Winner == 0 ? "The red team" : "The blue team") : winners[0].Nation.Name;
            Ui.Flag(new Vector2(r.center.x, r.y + 54f), 56f, FlagLibrary.Get(winners[0].Nation.Flag));
            Ui.Label(new Rect(r.x + 20f, r.y + 92f, r.width - 40f, 40f), team + " won the war!", new GUIStyle(Ui.Title) { alignment = TextAnchor.MiddleCenter });
            double lost = 0;
            foreach (var f in war.Fighters) lost += f.Lost;
            Ui.Label(new Rect(r.x + 20f, r.y + 144f, r.width - 40f, 30f), $"Troops lost on both sides: {lost:N0}", Ui.Centre);
            if (Ui.IconButton(new Rect(r.x + 30f, r.yMax - 76f, 262f, 48f), "undo", "Old borders back")) Finish(false);
            else if (Ui.IconButton(new Rect(r.xMax - 292f, r.yMax - 76f, 262f, 48f), "check", "Keep new borders", true)) Finish(true);
        }
    }
}
