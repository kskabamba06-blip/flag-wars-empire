using System;
using System.Collections.Generic;
using UnityEngine;

namespace Wars
{
    // The screens of "From Zero": choose an empty land, make a flag, and lead ten people from a village that you can see.
    public partial class CampaignScreen
    {
        private static readonly string[] StuffIcons = { "food", "water", "wood", "stone", "sand", "bars", "diamond", "water", "bars" };
        private static readonly Color[] StuffColors =
        {
            new Color(1f, 0.82f, 0.35f), new Color(0.45f, 0.8f, 1f), new Color(0.85f, 0.6f, 0.38f), new Color(0.78f, 0.78f, 0.82f), new Color(1f, 0.9f, 0.62f),
            new Color(0.75f, 0.82f, 0.9f), new Color(0.42f, 0.42f, 0.46f), new Color(0.25f, 0.22f, 0.3f), new Color(1f, 0.78f, 0.2f),
        };
        private static readonly string[] FlagColors = { "FFFFFF", "111111", "C8102E", "F39C12", "FFD700", "1E8449", "7CC36A", "1B4F9C", "5DADE2", "7D3C98" };
        private static readonly string[] FlagBases = { "h {0} {1} {2}", "v {0} {1} {2}", "h {0} {1}", "h {0}", "h {0} {1} {2};tri {3}", "h {0} {1};tri {2}", "h {0};cross {1} .36 .2", "h {0};saltire {1} .09", "h {0};bar {1} .5 .34", "h {0};disc {1} .5 .5 .36" };
        private static readonly string[] FlagSigns = { "", "star {3} .5 .5 .25", "moon {3} .5 .5 .26", "moon {3} .44 .5 .24;star {3} .6 .5 .12", "disc {3} .5 .5 .2", "star {3} .28 .5 .13;star {3} .5 .5 .13;star {3} .72 .5 .13", "wave {3}" };
        private static readonly string[] NameIdeas = { "New Hope", "Sunland", "Falconia", "Freeland", "Goldhaven", "Star Republic", "Lionland", "Desert Rose", "North Star", "Zeroland" };

        private FreeLand land, loadLand;
        private string countryName = "";
        private int flagBase = 8, flagSign = 1;
        private readonly int[] flagColors = { 9, 0, 7, 4 };
        private bool village = true, tankPage, armyTab;
        private static readonly string[] HomeLevels = { "Easy", "Normal", "Hard", "Impossible" };
        private Town3D villageView; // the town in 3D
        private Homeland viewOf;
        private string pickA, pickB, mixText, digText, armyText, peaceText;
        private Thing mixMade;
        private float boomAt = -9f;
        private int paperPage;

        private Homeland Home => Game.Home;

        // ---------- Before the game ----------

        private void DrawFreeLands()
        {
            var r = Dialog("Find a land that nobody wants", 1240f, 700f, false);
            if (Ui.IconButton(new Rect(r.xMax - 150f, r.y + 18f, 122f, 42f), "menu", "Menu")) { GetComponent<MainMenu>().Open(); return; }
            Ui.Label(new Rect(r.x + 28f, r.y + 60f, 980f, 28f), "These places are real! You start with ten people and almost nothing. Where do you want to begin?", Ui.Text);
            const float wide = 384f, high = 430f;
            for (int i = 0; i < FreeLand.All.Count; i++)
            {
                var l = FreeLand.All[i];
                var box = new Rect(r.x + 28f + i * (wide + 16f), r.y + 104f, wide, high);
                bool over = box.Contains(Event.current.mousePosition);
                Ui.Round(box, over ? new Color(0.2f, 0.45f, 1f, 0.16f) : new Color(0.1f, 0.2f, 0.5f, 0.06f));
                var picture = new Rect(box.x + 14f, box.y + 14f, wide - 28f, 150f);
                GUI.DrawTexture(picture, LandPicture(l), ScaleMode.ScaleAndCrop);
                Ui.Label(new Rect(box.x + 16f, box.y + 174f, wide - 32f, 36f), l.Name, new GUIStyle(Ui.Title) { fontSize = 25 });
                float y = box.y + 212f;
                y += Text(box.x + 16f, y, wide - 32f, l.About, Ui.Text);
                y += Text(box.x + 16f, y, wide - 32f, l.Easy, Coloured(Ui.Text, Good));
                Text(box.x + 16f, y, wide - 32f, l.Hard, Coloured(Ui.Text, Bad));
                if (!GUI.Button(box, GUIContent.none, GUIStyle.none)) continue;
                loadLand = l;
                Load(null);
            }
            if (saved != null)
            {
                if (Ui.IconButton(new Rect(r.x + 28f, r.yMax - 92f, 300f, 54f), "play", "Go on with your country", true)) { loadLand = null; Load(null); }
                Ui.Label(new Rect(r.x + 346f, r.yMax - 88f, 800f, 48f), "If you start a new country, it takes the place of this one.", Ui.Small);
            }
            else Ui.Label(new Rect(r.x + 28f, r.yMax - 88f, 1180f, 52f), "You play in the real world of 2026. Countries have their real allies, so think well before you attack somebody. Time goes slowly here, and you can't make it faster.", Ui.Text);
        }

        private readonly Dictionary<string, Texture2D> landPictures = new Dictionary<string, Texture2D>();
        private Texture2D LandPicture(FreeLand l)
        {
            if (!landPictures.TryGetValue(l.Id, out var t) || t == null) landPictures[l.Id] = t = Resources.Load<Texture2D>("Lands/" + l.Id); // a photo of its 3D village
            return t;
        }

        private static float Text(float x, float y, float w, string text, GUIStyle style)
        {
            float h = Ui.HeightOf(style, text, w);
            Ui.Label(new Rect(x, y, w, h), text, style);
            return h + 4f;
        }

        // The map with the new land on it. It is called one frame after the click.
        private void StartHome()
        {
            var l = loadLand;
            loadLand = null;
            if (!MakeMap()) return;
            era = History.Eras.Find(e => e.IsToday);
            Map.AddFreeLand(l);
            Map.SyncGrid();
            land = l;
            if (countryName == "") countryName = NameIdeas[UnityEngine.Random.Range(0, NameIdeas.Length)];
            PaintFlag();
            MakeView();
            View.Names.Quiet(Nobody);
            Selected = null;
            page = Page.Country;
            dirty = true;
            LookAtLand();
        }

        private void LookAtLand()
        {
            mapCamera.South = land.Cold ? -80f : 90f;
            mapCamera.LookAt(land.Cold ? new Vector2(-118f, -80f) : land.Middle + Vector2.right * 3.2f, land.Cold ? 14f : 4.2f);
        }

        private string MyFlag
        {
            get
            {
                string text = FlagBases[flagBase] + (FlagSigns[flagSign] == "" ? "" : ";" + FlagSigns[flagSign]);
                for (int i = 0; i < 4; i++) text = text.Replace("{" + i + "}", FlagColors[flagColors[i]]);
                return "draw:" + text;
            }
        }

        private void PaintFlag()
        {
            var n = Map.NationById(FreeLand.NationId);
            n.Flag = MyFlag;
            n.Name = countryName;
            ColorUtility.TryParseHtmlString("#" + FlagColors[flagColors[0]], out var c);
            n.Color = Color.Lerp(c, Color.white, 0.25f);
            Map.LookChanged();
            dirty = true;
        }

        private void DrawFounder()
        {
            if (Event.current.type == EventType.Repaint) labels.Draw(cam);
            if (Ui.IconButton(new Rect(Panel(new Rect(20f, 20f, 180f, 60f)).x + 12f, 29f, 156f, 42f), "undo", "Other land")) { NewGame(); ReadSave(); GameInput.Typing = false; return; }
            float high = Mathf.Min(930f, Ui.Height - 40f);
            float shrink = Mathf.Min(1f, high / 930f);
            Ui.Shrink(new Vector2(Ui.Width - 20f, 20f), shrink);
            var r = Panel(new Rect(Ui.Width - 560f, 20f, 540f, 930f));
            float x = r.x + 26f, y = r.y + 18f, w = r.width - 52f;
            Ui.Label(new Rect(x, y, w, 36f), "Your new country", Ui.Title);
            Ui.Label(new Rect(x, y + 42f, w, 26f), "What is its name?", Ui.Text);
            GUI.SetNextControlName("country");
            string typed = GUI.TextField(new Rect(x, y + 72f, w - 60f, 44f), countryName, 22, Ui.Field);
            GameInput.Typing = GUI.GetNameOfFocusedControl() == "country";
            if (Ui.IconButton(new Rect(x + w - 50f, y + 72f, 50f, 44f), "reset", "")) { typed = NameIdeas[UnityEngine.Random.Range(0, NameIdeas.Length)]; GUI.FocusControl(null); }
            if (typed != countryName) { countryName = typed; PaintFlag(); }
            y += 130f;

            Ui.Label(new Rect(x, y, w, 26f), "Make your flag", Ui.Text);
            Ui.Flag(new Vector2(x + 110f, y + 106f), 130f, FlagLibrary.Get(MyFlag));
            if (Ui.IconButton(new Rect(x + 244f, y + 40f, 246f, 46f), "reset", "Surprise me"))
            {
                flagBase = UnityEngine.Random.Range(0, FlagBases.Length);
                flagSign = UnityEngine.Random.Range(0, FlagSigns.Length);
                for (int i = 0; i < 4; i++) flagColors[i] = UnityEngine.Random.Range(0, FlagColors.Length);
                PaintFlag();
            }
            if (Ui.IconButton(new Rect(x + 244f, y + 94f, 118f, 42f), null, "Shape")) { flagBase = (flagBase + 1) % FlagBases.Length; PaintFlag(); }
            if (Ui.IconButton(new Rect(x + 372f, y + 94f, 118f, 42f), null, "Sign")) { flagSign = (flagSign + 1) % FlagSigns.Length; PaintFlag(); }
            y += 190f;
            string[] rows = { "Colour 1", "Colour 2", "Colour 3", "Sign" };
            for (int row = 0; row < 4; row++)
            {
                Ui.Label(new Rect(x, y + 6f, 100f, 26f), rows[row], Ui.Text);
                for (int i = 0; i < FlagColors.Length; i++)
                {
                    var box = new Rect(x + 100f + i * 38.5f, y, 34f, 34f);
                    ColorUtility.TryParseHtmlString("#" + FlagColors[i], out var c);
                    Ui.Round(new Rect(box.x - 2f, box.y - 2f, 38f, 38f), flagColors[row] == i ? Ui.Accent : new Color(0f, 0f, 0f, 0.18f));
                    Ui.Round(box, Ui.Exact(c));
                    if (GUI.Button(box, GUIContent.none, GUIStyle.none)) { flagColors[row] = i; PaintFlag(); }
                }
                y += 44f;
            }
            y += 12f;
            Ui.Label(new Rect(x, y, w, 26f), "How hard?", Ui.Text);
            for (int i = 0; i < 4; i++)
                if (Ui.IconButton(new Rect(x + i * (w + 8f) / 4f, y + 32f, (w - 24f) / 4f, 44f), null, HomeLevels[i], (int)difficulty == i)) difficulty = (Difficulty)i;
            y += 84f;
            y += Text(x, y, w, ToWin(difficulty), Coloured(Ui.Small, difficulty == Difficulty.Impossible ? Bad : Ui.Accent));
            y += Text(x, y, w, land.Name + ": " + land.About, Ui.Small);
            Text(x, y, w, land.Easy + " " + land.Hard, Ui.Small);
            string wrong = countryName.Trim() == "" ? "Your country needs a name." : Map.Nations.Exists(n => n.Id != FreeLand.NationId && n.Name.Equals(countryName.Trim(), StringComparison.OrdinalIgnoreCase)) ? "This country exists already." : null;
            if (wrong != null) { Ui.Label(new Rect(x, r.yMax - 66f, w, 30f), wrong, Coloured(Ui.Text, Bad)); return; }
            if (!Ui.IconButton(new Rect(x, r.yMax - 82f, w, 60f), "flag", "Put up your flag!", true)) return;
            countryName = countryName.Trim();
            PaintFlag();
            GameInput.Typing = false;
            GUI.FocusControl(null);
            Map.SyncGrid();
            var game = new Campaign(Map, era, difficulty, 0, null, true);
            game.StartFromZero(land);
            StartWith(game);
            paused = false;
            window = Window.HomeHelp;
        }

        /// <summary>What it takes to win "From Zero" at this level.</summary>
        private static string ToWin(Difficulty d)
        {
            switch (d)
            {
                case Difficulty.Easy: return "To win, do all three: 70 countries recognise you, your people are among the 3 richest with 250,000 people, and you hold 3% of the world's land.";
                case Difficulty.Hard: return "To win, do all three: 120 countries recognise you, your people are the richest with 1 million people, and you hold 7% of the world's land.";
                case Difficulty.Impossible: return "To win, do all three: 140 countries recognise you, your people are the richest with 2 million people, and you hold 10% of the world's land. Less food, angry neighbours, and they attack much more!";
                default: return "To win, do all three: 100 countries recognise you, your people are the richest with 500,000 people, and you hold 5% of the world's land.";
            }
        }

        private void OpenVillage()
        {
            village = true;
            pickA = pickB = mixText = digText = armyText = peaceText = null;
            mixMade = null;
            tankPage = false;
        }

        private void HomeLooks()
        {
            if (!Home.WantsPeaceWindow) return;
            Home.WantsPeaceWindow = false;
            window = Window.Peace;
        }

        // ---------- The game ----------

        private void DrawHome(bool repaint)
        {
            if (viewOf != Home) { viewOf = Home; villageView?.Destroy(); villageView = new Town3D(Home.Land.Id) { Blocked = TownBlocked }; }
            if (Home.WantsPeaceWindow && Game.Questions.Count == 0) { Home.WantsPeaceWindow = false; window = Window.Peace; }
            if (Home.Fresh != null && Game.Questions.Count == 0 && window == Window.None && Game.Ending == null) { window = Window.Paper; paperPage = 0; }
            var all = new Rect(0f, 0f, Ui.Width, Ui.Height);
            if (village && repaint)
            {
                villageView.Plan.Read(Home);
                villageView.Plan.Season = Game.Season;
                villageView.Mood = Game.Player.Mood;
                villageView.Paused = window != Window.None || Game.Questions.Count > 0 || Game.Ending != null;
                villageView.Flag = Game.Player.Nation.Flag;
                villageView.Want();
                villageView.Point(Event.current.mousePosition, !TownBlocked());
                if (window == Window.None) villageView.DrawNames();
            }
            if (!village) DrawOnMap(repaint);
            if (!village && repaint) DrawFire();

            bool covered = window != Window.None || Game.Questions.Count > 0 || Game.Ending != null;
            if (covered && !repaint) GUI.enabled = false;
            bool walks = village && villageView.Walking;
            if (walks) DrawWalk();
            else
            {
                DrawHomeTop();
                DrawStocks();
                DrawNews();
                DrawHomeBar();
            }
            if (Game == null) return;
            if (!village) DrawBattleButton();
            if (village && !walks) { DrawLandArrows(); DrawWalkButton(); }
            if (Selected != null && Game.Of(Selected) is Realm gone && gone.Dead) Select(null);
            if (!village && Selected != null && Selected != Game.Player.Nation) DrawHomeCard(Game.Of(Selected));
            if (village && !walks && !covered && !villageView.Dragged && Event.current.type == EventType.MouseUp && Event.current.button == 0)
            {
                bool onPanel = WarSound.Covers(GameInput.PointerScreen);
                foreach (var p in panels) onPanel |= p.Contains(Event.current.mousePosition);
                int place = onPanel ? -1 : villageView.At(Event.current.mousePosition);
                OpenPlace(place);
            }
            GUI.enabled = true;
            if (Game == null || !covered) return;
            if (Game.Ending != null) { DrawEnding(); return; }
            if (Game.Questions.Count > 0) { DrawQuestion(Game.Questions[0]); return; }
            switch (window)
            {
                case Window.Jobs: DrawJobs(); break;
                case Window.Work: DrawWork(); break;
                case Window.Invent: DrawInvent(); break;
                case Window.Dig: DrawDig(); break;
                case Window.Market: DrawMarket(); break;
                case Window.Soldiers: DrawSoldiers(); break;
                case Window.World: DrawHomeWorld(); break;
                case Window.Laws: DrawLaws(); break;
                case Window.Peace: DrawPeace(); break;
                case Window.Paper: DrawPaper(); break;
                case Window.HomeHelp: DrawHomeHelp(); break;
            }
        }

        private void OpenPlace(int place)
        {
            if (place == VillageView.MinePlace) { window = Window.Dig; digText = null; }
            else if (place == (int)Place.Lab) window = Window.Invent;
            else if (place == (int)Place.Market) window = Window.Market;
            else if (place == (int)Place.Barracks) window = Window.Soldiers;
            else if (place >= 0) { window = Window.Work; armyTab = place > (int)Place.Barracks && place < Homeland.Places; }
        }

        // ---------- Walking in the street ----------

        private void DrawWalkButton()
        {
            var r = Panel(new Rect(Ui.Width / 2f - 130f, 94f, 260f, 54f));
            if (Ui.IconButton(new Rect(r.x + 5f, r.y + 4f, r.width - 10f, 44f), "people", "Walk in your town")) { villageView.Walk(true); walkHint = Time.unscaledTime + 9f; }
        }

        private float walkHint;

        private void DrawWalk()
        {
            var r = Panel(new Rect(Ui.Width / 2f - 130f, 20f, 260f, 54f));
            if (Ui.IconButton(new Rect(r.x + 5f, r.y + 4f, r.width - 10f, 44f), "undo", "Stop walking")) { villageView.Walk(false); return; }
            villageView.DrawStick();
            if (GameInput.ByTouch)
            {
                var j = Panel(new Rect(Ui.Width - 140f, Ui.Height - 150f, 104f, 104f), Ui.Dark);
                Ui.Icon(new Rect(j.center.x - 22f, j.y + 12f, 44f, 44f), "north", Color.white);
                Ui.Label(new Rect(j.x, j.y + 62f, j.width, 30f), "Jump", White(17, TextAnchor.MiddleCenter));
                if (GUI.Button(j, GUIContent.none, GUIStyle.none)) villageView.Jump();
            }
            int near = villageView.Near;
            if (near >= 0 && window == Window.None)
            {
                string name = near == VillageView.MinePlace ? "Mine" : near < Homeland.Places ? Homeland.PlaceNames[near] : null;
                if (name != null)
                {
                    var b = Panel(new Rect(Ui.Width / 2f - 150f, Ui.Height - 92f, 300f, 60f));
                    if (Ui.IconButton(new Rect(b.x + 6f, b.y + 5f, b.width - 12f, 48f), "home", name, true)) OpenPlace(near);
                }
            }
            if (Time.unscaledTime > walkHint) return;
            string text = GameInput.ByTouch ? "Left thumb: walk. Right thumb: look around." : "WASD: walk. Shift: run. Space: jump. Hold the mouse button and move it to look around.";
            float wide = Ui.Size(White(18), text).x + 40f;
            var h = new Rect(Ui.Width / 2f - wide / 2f, 86f, wide, 40f);
            GUI.Box(h, GUIContent.none, Ui.Dark);
            Ui.Label(h, text, White(18, TextAnchor.MiddleCenter));
        }

        // Is the mouse over a window or a button? Then it does not move the town.
        private bool TownBlocked()
        {
            if (!village || window != Window.None || Game == null || Game.Questions.Count > 0 || Game.Ending != null || Watching) return true;
            Vector2 screen = GameInput.PointerScreen, p = new Vector2(screen.x / Ui.Scale, (Screen.height - screen.y) / Ui.Scale);
            if (WarSound.Covers(screen)) return true;
            foreach (var r in panels) if (r.Contains(p)) return true;
            return false;
        }

        private void DrawHomeTop()
        {
            var p = Game.Player;
            var s = Home.S;
            var name = White(20);
            name.fontStyle = FontStyle.Bold;
            float wide = Mathf.Max(170f, Ui.Size(name, p.Name).x);
            var r = Panel(new Rect(20f, 20f, wide + 104f, 64f), Ui.Dark);
            Ui.Flag(new Vector2(r.x + 44f, r.center.y), 30f, FlagLibrary.Get(p.Nation.Flag));
            Ui.Label(new Rect(r.x + 84f, r.y + 8f, wide + 10f, 28f), p.Name, name);
            Ui.Label(new Rect(r.x + 84f, r.y + 34f, wide + 10f, 24f), Game.Date, White(15));

            const float each = 222f;
            var bar = Panel(new Rect(Mathf.Max(r.xMax + 16f, Ui.Width / 2f - each * 2f), 20f, each * 4f, 64f));
            Number(new Rect(bar.x, bar.y, each, 64f), "people", Ui.Short(Math.Floor(s.People)) + " people", "room for " + Ui.Short(Home.Room), Ui.Ink, s.People >= Home.Room * 0.98 ? Bad : Ui.Soft, Window.Jobs);
            double gain = p.LastIncome - p.LastCosts;
            Number(new Rect(bar.x + each, bar.y, each, 64f), "coin", Cash(p.Money), (gain >= 0 ? "+" : "") + Cash(gain) + " a month", p.Money < 0 ? Bad : Ui.Ink, gain < 0 ? Bad : Good, Window.Market);
            string feel = p.Mood < 15f ? "furious!" : p.Mood < 30f ? "angry" : p.Mood < 48f ? "not happy" : p.Mood < 70f ? "fine" : "happy";
            Number(new Rect(bar.x + each * 2f, bar.y, each, 64f), "ball", Mathf.RoundToInt(p.Mood) + " / 100", "your people are " + feel, p.Mood < 30f ? Bad : Ui.Ink, p.Mood < 30f ? Bad : Ui.Soft, Window.Laws);
            Number(new Rect(bar.x + each * 3f, bar.y, each, 64f), "globe", Home.Recognised + " countries", "say you are real", Ui.Ink, Ui.Soft, Window.World);
        }

        private void DrawStocks()
        {
            var s = Home.S;
            var show = new List<int> { 0, 1, 2, 3, 4 };
            for (int i = 5; i < 9; i++) if (s.Mines[i] || s.Have[i] >= 1) show.Add(i);
            var r = Panel(new Rect(20f, 100f, 226f, show.Count * 34f + 54f), Ui.Dark);
            float y = r.y + 9f;
            foreach (int i in show)
            {
                double change = Home.Makes((Stuff)i) - Home.Uses((Stuff)i);
                bool bad = i < 2 && (change < 0 && s.Have[i] < -change * 6 || s.Have[i] <= 0);
                Ui.Icon(new Rect(r.x + 14f, y + 4f, 24f, 24f), StuffIcons[i], StuffColors[i]);
                Ui.Label(new Rect(r.x + 46f, y + 3f, 96f, 26f), Homeland.StuffNames[i], White(15));
                var number = White(16, TextAnchor.MiddleRight);
                if (bad) number.normal.textColor = number.hover.textColor = new Color(1f, 0.5f, 0.45f);
                Ui.Label(new Rect(r.x + 96f, y + 3f, 72f, 26f), Few(s.Have[i]), number);
                var small = White(13, TextAnchor.MiddleRight);
                small.normal.textColor = small.hover.textColor = change < -0.05 ? new Color(1f, 0.55f, 0.5f) : new Color(0.6f, 0.95f, 0.6f);
                Ui.Label(new Rect(r.x + 166f, y + 3f, 50f, 26f), (change >= 0 ? "+" : "-") + Few(Math.Abs(change)), small);
                y += 34f;
            }
            Ui.Icon(new Rect(r.x + 14f, y + 6f, 24f, 24f), "flask", new Color(0.8f, 0.7f, 1f));
            Ui.Label(new Rect(r.x + 46f, y + 5f, 96f, 26f), "Ideas", White(15));
            Ui.Label(new Rect(r.x + 96f, y + 5f, 72f, 26f), Few(s.Ideas), White(16, TextAnchor.MiddleRight));
            var green = White(13, TextAnchor.MiddleRight);
            green.normal.textColor = green.hover.textColor = new Color(0.6f, 0.95f, 0.6f);
            Ui.Label(new Rect(r.x + 166f, y + 5f, 50f, 26f), "+" + Few(Home.Output(Job.Scientist)), green);
            if (s.Building >= 0)
            {
                var box = Panel(new Rect(20f, r.yMax + 10f, 226f, 58f), Ui.Dark);
                Ui.Label(new Rect(box.x + 14f, box.y + 6f, 206f, 24f), "Building: " + BuildName(s.Building), White(14));
                var line = new Rect(box.x + 14f, box.y + 36f, 198f, 10f);
                Ui.Round(line, new Color(1f, 1f, 1f, 0.2f));
                float part = s.WorkAll > 0 ? Mathf.Clamp01(1f - (float)(s.WorkLeft / s.WorkAll)) : 1f;
                if (part > 0.06f) Ui.Round(new Rect(line.x, line.y, line.width * part, line.height), new Color(0.45f, 0.8f, 1f));
            }
        }

        private static string BuildName(int what) => Homeland.PlaceNames[what];
        /// <summary>1.5, 26, 4,300 or 12k: short enough for a small box.</summary>
        private static string Few(double n) => n < 9.95 ? n.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) : n < 99500 ? Math.Floor(n).ToString("N0", System.Globalization.CultureInfo.InvariantCulture) : n < 995000 ? Math.Round(n / 1000) + "k" : (n / 1e6).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "m";

        // The arrows at both sides go to the next land: the farms, the town and the army.
        private void DrawLandArrows()
        {
            int land = villageView.Land;
            float y = Ui.Height - 270f;
            for (int side = -1; side <= 1; side += 2)
            {
                int to = land + side;
                if (to < 0 || to >= VillageView.Lands) continue;
                var r = Panel(new Rect(side < 0 ? 20f : Ui.Width - 126f, y, 106f, 104f), Ui.Dark);
                Ui.Icon(new Rect(r.center.x - 24f, r.y + 12f, 48f, 48f), side < 0 ? "left" : "right", r.Contains(Event.current.mousePosition) ? new Color(1f, 0.85f, 0.4f) : Color.white);
                Ui.Label(new Rect(r.x + 4f, r.y + 68f, r.width - 8f, 28f), VillageView.LandNames[to], White(17, TextAnchor.MiddleCenter));
                if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { villageView.Land = to; WarSound.Click(); }
            }
        }

        private void DrawHomeBar()
        {
            bool folks = Home.S.Folks.Count > 0;
            int buttons = folks ? 16 : 15;
            float b = Mathf.Min(84f, (Ui.Width - 64f) / buttons);
            var r = Panel(new Rect(Ui.Width / 2f - b * buttons / 2f - 12f, Ui.Height - 102f, b * buttons + 24f, 84f));
            float x = r.x + 12f;
            bool Button(string icon, string text, bool on)
            {
                x += b;
                return Ui.BarButton(new Rect(x - b + 2f, r.y + 8f, b - 4f, r.height - 16f), icon, text, on);
            }
            void Open(string icon, string text, Window w) { if (Button(icon, text, window == w)) Toggle(w); }
            if (Button("menu", "Menu", false)) { GetComponent<MainMenu>().Open(); return; }
            if (Button(village ? "globe" : "home", village ? "Map" : "Village", false))
            {
                village = !village;
                Select(null);
                if (!village) FlyTo(Game.Player.Nation);
            }
            Open("people", "People", Window.Jobs);
            Open("plus", "Build", Window.Work);
            Open("flask", "Invent", Window.Invent);
            Open("pick", "Dig", Window.Dig);
            Open("coin", "Market", Window.Market);
            Open("swords", "Army", Window.Soldiers);
            Open("flag", "World", Window.World);
            Open("law", "Laws", Window.Laws);
            if (folks) Open(Home.S.Fitnah.On ? "fire" : "dove", "Peace", Window.Peace);
            Open("paper", "News", Window.Paper);
            if (Button("movie", "Movie", false)) SoonMovie();
            if (Button("moon", "Night", EarthBackdrop.Night)) EarthBackdrop.Night = !EarthBackdrop.Night;
            Open("help", "Help", Window.HomeHelp);
            if (Button(paused ? "play" : "pause", paused ? "Go on" : "Pause", paused)) paused = !paused;
        }

        // The cities that the fitnah took burn on the map.
        private void DrawFire()
        {
            var f = Home.S.Fitnah;
            if (!f.On) return;
            for (int i = 0; i < f.Cities.Count; i++)
            {
                if (!labels.OnScreen(cam, f.Cities[i], out Vector2 p)) continue;
                float size = f.Lost[i] ? 34f + 3f * Mathf.Sin(Time.unscaledTime * 6f + i) : 16f;
                if (f.Lost[i]) Ui.Icon(new Rect(p.x - size, p.y - size, size * 2f, size * 2f), "glow", new Color(1f, 0.35f, 0.1f, 0.7f));
                Ui.Icon(new Rect(p.x - size / 2f, p.y - size / 2f, size, size), f.Lost[i] ? "fire" : "dot", f.Lost[i] ? new Color(1f, 0.75f, 0.2f) : new Color(0.5f, 0.9f, 0.5f));
            }
        }

        private void DrawHomeCard(Realm n)
        {
            var me = Game.Player;
            var r = Panel(new Rect(Ui.Width / 2f - 430f, Ui.Height - 300f, 860f, 186f));
            float x = r.x + 22f;
            if (Ui.Flag(new Vector2(x + 34f, r.y + 36f), 40f, FlagLibrary.Get(n.Nation.Flag))) x += 88f;
            bool friend = Game.AreFriends(me, n), enemy = Game.AreEnemies(me, n);
            Ui.Label(new Rect(x, r.y + 10f, r.xMax - x - 60f, 32f), n.Name, new GUIStyle(Ui.Title) { fontSize = 22, wordWrap = false });
            float feeling = Game.Feeling(me, n);
            string state = enemy ? "At war with you" : friend ? "Your ally" : Home.Knows(n) ? "Recognises you" : "Does not recognise you yet";
            string likes = enemy || friend ? "" : feeling > 35f ? ", likes you" : feeling < -35f ? ", hates you" : "";
            Ui.Label(new Rect(x, r.y + 42f, r.xMax - x - 20f, 24f), state + likes + "     Soldiers: " + Ui.Short(n.Troops) + "     Strength: " + n.Strength + "     People: " + Ui.Short(n.Nation.Population),
                     Coloured(new GUIStyle(Ui.Small) { fontSize = 15, wordWrap = false }, enemy ? Bad : friend ? Good : Ui.Soft));
            if (Ui.Flat(new Rect(r.xMax - 52f, r.y + 8f, 42f, 42f), "close")) { Select(null); return; }

            float w = (r.width - 44f - 24f) / 3f, y = r.y + 78f;
            Rect Spot(int i) => new Rect(r.x + 22f + i % 3 * (w + 12f), y + i / 3 * 50f, w, 42f);
            if (enemy)
            {
                if (!Game.CanAsk(me)) Ui.Label(Spot(0), "Ask again in " + Campaign.Months(me.AskAgain - Game.Month), Ui.SmallCentre);
                else if (Ui.IconButton(Spot(0), "dove", "Ask for peace (" + Mathf.RoundToInt(Game.PeaceChance(me) * 100f) + "%)", true)) { Say(Game.AskForPeace() ? "Peace!" : "They said no."); paused = false; }
                if (Ui.IconButton(Spot(1), "moon", "Night attack")) Say(Home.NightAttack() ?? "Your soldiers are not ready for that yet.");
                Ui.Label(new Rect(Spot(3).x, Spot(3).y + 2f, r.width - 44f, 40f), "Both sides keep the land they hold now.", Ui.Small);
                return;
            }
            if (Home.Knows(n)) Ui.Label(Spot(0), "You are a real country for them", Ui.SmallCentre);
            else if (!Game.CanAsk(n)) Ui.Label(Spot(0), "Ask again in " + Campaign.Months(n.AskAgain - Game.Month), Ui.SmallCentre);
            else if (!Home.CanAskNow(n)) Ui.Label(Spot(0), "Your messenger is travelling. Ask next month.", Ui.SmallCentre);
            else if (Ui.IconButton(Spot(0), "check", "Recognise us! (" + Mathf.RoundToInt(Home.RecogniseChance(n) * 100f) + "%)", true)) Say(Home.AskToRecognise(n) ? n.Name + " says yes!" : n.Name + " says no. Become more famous, or send a gift.");
            if (friend) { if (Ui.IconButton(Spot(1), "close", "End the alliance")) Game.EndFriendship(me, n); }
            else if (n.Tiny) Ui.Label(Spot(1), "Too small to be an ally", Ui.SmallCentre);
            else if (!Home.Knows(n)) Ui.Label(Spot(1), "First they must recognise you", Ui.SmallCentre);
            else if (!Game.CanAsk(n)) Ui.Label(Spot(1), "Ask again in " + Campaign.Months(n.AskAgain - Game.Month), Ui.SmallCentre);
            else if (Ui.IconButton(Spot(1), "people", "Be allies (" + Mathf.RoundToInt(Game.FriendChance(me, n) * 100f) + "%)")) Say(Game.AskToBeFriends(n) ? n.Name + " is your ally now!" : n.Name + " said no. A gift may help.");
            if (Ui.IconButton(Spot(2), "coin", "Gift " + Cash(Game.GiftPrice(n)))) Say(Game.Gift(me, n) ? n.Name + " is happy with your gift." : "You don't have enough money.");
            if (Ui.IconButton(Spot(3), "find", "Send a spy " + Cash(Home.SpyPrice))) Say(Home.SendSpy(n));
            if (Ui.IconButton(Spot(4), "swords", friend ? "Betray them" : "Declare war"))
            {
                string why = Game.WhyNoWar(me, n);
                if (why != null) Say(why);
                else if (Home.S.Soldiers < 10) Say("You need at least 10 soldiers for a war.");
                else AskWar(n, friend);
            }
            Ui.Label(Spot(5), "Spies come back in 40 to 80% of all cases.", Ui.SmallCentre);
        }

        // ---------- Windows ----------

        private static void Bar(Rect r, float part, Color color)
        {
            Ui.Round(r, new Color(0f, 0f, 0f, 0.12f));
            if (part > 0.04f) Ui.Round(new Rect(r.x, r.y, r.width * Mathf.Clamp01(part), r.height), color);
        }

        private void DrawJobs()
        {
            var r = Dialog("Your people", 900f, 700f, true);
            var s = Home.S;
            float x = r.x + 28f, y = r.y + 64f;
            int free = Home.FreeParts;
            Ui.Label(new Rect(x, y, 840f, 26f), "Ten leaders, and each one leads a tenth of your people. " + (free > 0 ? "Without a job: " + free : "Everybody has a job."), Coloured(Ui.Text, free > 0 ? Ui.Accent : Ui.Ink));
            y += 38f;
            for (int i = 0; i < 7; i++)
            {
                var row = new Rect(x, y, 540f, 62f);
                Ui.Round(row, new Color(0.1f, 0.2f, 0.5f, 0.05f));
                Ui.Label(new Rect(row.x + 14f, row.y + 7f, 330f, 26f), Homeland.JobNames[i], new GUIStyle(Ui.Title) { fontSize = 18 });
                Ui.Label(new Rect(row.x + 14f, row.y + 33f, 400f, 24f), Homeland.JobTips[i], new GUIStyle(Ui.Small) { wordWrap = false, fontSize = 13 });
                if (Ui.IconButton(new Rect(row.xMax - 138f, row.y + 11f, 40f, 40f), null, "-") && Home.ChangeJob((Job)i, -1)) changed = true;
                Ui.Label(new Rect(row.xMax - 96f, row.y + 11f, 40f, 40f), s.Jobs[i].ToString(), new GUIStyle(Ui.Title) { alignment = TextAnchor.MiddleCenter, fontSize = 22 });
                if (Ui.IconButton(new Rect(row.xMax - 54f, row.y + 11f, 40f, 40f), null, "+", free > 0) && Home.ChangeJob((Job)i, 1)) changed = true;
                y += 68f;
            }
            Ui.Label(new Rect(x, r.yMax - 84f, 540f, 60f), "People are faster in the job they like. Your people grow when they have food, water, a house and a good mood.", Ui.Small);
            float right = x + 560f;
            y = r.y + 102f;
            foreach (var p in s.Leaders)
            {
                var row = new Rect(right, y, 284f, 46f);
                Ui.Round(row, p.Hero != "" ? new Color(1f, 0.8f, 0.2f, 0.25f) : new Color(0.1f, 0.2f, 0.5f, 0.05f));
                Ui.Icon(new Rect(row.x + 10f, row.y + 10f, 26f, 26f), p.Hero != "" ? "star" : "people", p.Hero != "" ? new Color(0.85f, 0.6f, 0.05f) : Ui.Soft);
                Ui.Label(new Rect(row.x + 46f, row.y + 3f, 230f, 24f), p.Name + (p.Hero != "" ? ", " + p.Hero : ""), new GUIStyle(Ui.Text) { fontSize = 15, fontStyle = FontStyle.Bold, wordWrap = false });
                bool happy = p.Job == p.Talent;
                Ui.Label(new Rect(row.x + 46f, row.y + 23f, 230f, 22f), happy ? "loves this job" : "would like to be with the " + Homeland.JobNames[p.Talent].ToLowerInvariant(), Coloured(new GUIStyle(Ui.Small) { fontSize = 12, wordWrap = false }, happy ? Good : Ui.Soft));
                y += 52f;
            }
        }

        // The 3D model of a place at this level.
        private string PlaceModel(int place, int level)
        {
            string look = "/" + Homeland.LookOf(level);
            switch ((Place)place)
            {
                case Place.Houses: return VillageView.HouseLook(Home.Land, Mathf.Max(1, level)) + "/1/1";
                case Place.Wall: return "watchtower" + look;
                case Place.TankFactory: return "factory" + look;
                case Place.Airfield: return "control";
                case Place.MissileBase: return "missiles" + look;
                default: return VillageView.PlacePictures[place] + look;
            }
        }

        private void DrawWork()
        {
            var r = Dialog("Build", 1000f, 690f, true);
            var s = Home.S;
            float x = r.x + 28f, y = r.y + 64f;
            if (Ui.IconButton(new Rect(r.xMax - 404f, r.y + 14f, 150f, 42f), "bank", "Town", !armyTab)) armyTab = false;
            if (Ui.IconButton(new Rect(r.xMax - 246f, r.y + 14f, 150f, 42f), "swords", "Army", armyTab)) armyTab = true;
            Ui.Label(new Rect(x, y, 900f, 26f), "You have " + Few(s.Have[2]) + " wood and " + Few(s.Have[3]) + " stone. Your builders make one thing at a time.", Ui.Text);
            y += 36f;
            for (int k = 0; k < 8; k++)
            {
                int i = armyTab ? Homeland.FirstArmy + k : k;
                if (i == Homeland.FirstArmy && !armyTab) continue; // the barracks are with the army
                var row = new Rect(x + k % 2 * 478f, y + k / 2 * 104f, 466f, 96f);
                Ui.Round(row, new Color(0.1f, 0.2f, 0.5f, 0.05f));
                var solid = Portrait.Of(PlaceModel(i, s.Levels[i]));
                if (solid != null) GUI.DrawTexture(new Rect(row.x + 4f, row.y + 4f, 88f, 88f), solid);
                Ui.Label(new Rect(row.x + 94f, row.y + 8f, 230f, 28f), Homeland.PlaceNames[i] + ", level " + s.Levels[i], new GUIStyle(Ui.Title) { fontSize = 18, wordWrap = false });
                Ui.Label(new Rect(row.x + 94f, row.y + 36f, 230f, 24f), Homeland.PlaceTips[i], new GUIStyle(Ui.Small) { fontSize = 13, wordWrap = false });
                string why = Home.WhyNotBuild((Place)i);
                double work;
                var price = Home.BuildPrice((Place)i, out work);
                if (s.Building == i) { Bar(new Rect(row.xMax - 140f, row.y + 40f, 124f, 14f), 1f - (float)(s.WorkLeft / Math.Max(0.01, s.WorkAll)), Ui.Accent); Ui.Label(new Rect(row.x + 94f, row.y + 62f, 220f, 24f), "They are working on it.", Coloured(Ui.Small, Ui.Accent)); continue; }
                Ui.Label(new Rect(row.x + 94f, row.y + 62f, 230f, 24f), why ?? "Ready in about " + Campaign.Months(Math.Max(1, (int)Math.Ceiling(work / Math.Max(0.35, Home.Output(Job.Builder))))), Coloured(new GUIStyle(Ui.Small) { fontSize = 13, wordWrap = false }, why == null ? Good : Bad));
                GUI.enabled = why == null;
                if (Ui.IconButton(new Rect(row.xMax - 136f, row.y + 24f, 124f, 48f), "wood", Few(price[0]), why == null)) { Home.StartBuilding((Place)i); changed = true; }
                GUI.enabled = true;
                Ui.Label(new Rect(row.xMax - 136f, row.y + 74f, 124f, 20f), "and " + Few(price[1]) + " stone", new GUIStyle(Ui.SmallCentre) { fontSize = 12 });
            }
            y += 4f * 104f + 6f;
            if (armyTab)
            {
                var box = new Rect(x, y, 944f, 130f);
                Ui.Round(box, new Color(0.8f, 0.2f, 0.2f, 0.08f));
                Ui.Label(new Rect(box.x + 16f, box.y + 8f, 900f, 28f), "Army strength: " + Home.Strength + " of 100", new GUIStyle(Ui.Title) { fontSize = 18, wordWrap = false });
                Ui.Label(new Rect(box.x + 16f, box.y + 40f, 900f, 80f), "New army buildings come with inventions: bricks, the sword, guns, the tank, the aircraft, the ship and the missile. Every level makes your army better. You can't build higher than your houses.", Ui.Text);
                return;
            }
            var left = new Rect(x, y, 466f, 130f);
            Ui.Round(left, new Color(1f, 0.8f, 0.2f, 0.12f));
            Ui.Label(new Rect(left.x + 16f, left.y + 8f, 430f, 28f), "Better buildings", new GUIStyle(Ui.Title) { fontSize = 18, wordWrap = false });
            Ui.Label(new Rect(left.x + 16f, left.y + 38f, 430f, 80f), "Every building changes into a better one at level 7 and again at level 14. Beautiful buildings make people happy, bring money and make you famous.", Ui.Small);
            var right = new Rect(x + 478f, y, 466f, 130f);
            Ui.Round(right, new Color(0.3f, 0.7f, 0.2f, 0.12f));
            Ui.Label(new Rect(right.x + 16f, right.y + 8f, 430f, 28f), "Make the land green, " + s.Green + " of 10", new GUIStyle(Ui.Title) { fontSize = 18, wordWrap = false });
            Ui.Label(new Rect(right.x + 16f, right.y + 36f, 430f, 24f), "Trees make farms better and people happy.", Ui.Small);
            GUI.enabled = Home.CanPlant;
            if (s.Green < 10 && Ui.IconButton(new Rect(right.x + 16f, right.y + 70f, 250f, 46f), "water", "Plant trees: " + Few(Home.GreenPrice), Home.CanPlant)) { Home.PlantTrees(); changed = true; }
            GUI.enabled = true;
            if (s.NextPlan > Game.Month) Ui.Label(new Rect(right.x + 280f, right.y + 82f, 180f, 24f), "Again in " + Campaign.Months(s.NextPlan - Game.Month), Ui.Small);
        }

        private void DrawInvent()
        {
            var r = Dialog("Invent something", 1060f, 720f, true);
            var s = Home.S;
            float x = r.x + 28f, y = r.y + 62f;
            Ui.Label(new Rect(x, y, 1000f, 26f), "Choose two things and mix them. You have " + Few(s.Ideas) + " ideas. Inventions: " + Home.Invented + " of " + Inventions.All.FindAll(t => t.A != null).Count + ".", Ui.Text);
            y += 36f;
            var view = new Rect(x, y, 600f, r.yMax - y - 24f);
            const float bw = 188f, bh = 46f;
            scroll = GUI.BeginScrollView(view, scroll, new Rect(0f, 0f, 580f, Mathf.Ceil(s.Known.Count / 3f) * (bh + 8f) + 10f));
            for (int i = 0; i < s.Known.Count; i++)
            {
                string thing = s.Known[i];
                var b = new Rect(i % 3 * (bw + 6f), i / 3 * (bh + 8f), bw, bh);
                bool picked = thing == pickA || thing == pickB;
                bool known = !picked && pickA != null && pickB == null && (thing == pickA || Home.WasTried(pickA, thing));
                var old = GUI.color;
                if (known) GUI.color = new Color(1f, 1f, 1f, 0.45f);
                if (Ui.IconButton(b, null, thing, picked))
                {
                    if (picked) { if (thing == pickB) pickB = null; else { pickA = pickB; pickB = null; } }
                    else if (pickA == null) pickA = thing;
                    else pickB = thing;
                    mixText = null;
                    mixMade = null;
                }
                GUI.color = old;
            }
            GUI.EndScrollView();

            var right = new Rect(x + 620f, y, 384f, r.yMax - y - 24f);
            Ui.Round(right, new Color(0.5f, 0.3f, 0.9f, 0.08f));
            var slot = new GUIStyle(Ui.Title) { alignment = TextAnchor.MiddleCenter, fontSize = 20 };
            for (int i = 0; i < 2; i++)
            {
                var box = new Rect(right.x + 20f + i * 192f, right.y + 20f, 152f, 76f);
                Ui.Round(box, new Color(1f, 1f, 1f, 0.9f));
                Ui.Label(box, (i == 0 ? pickA : pickB) ?? "?", slot);
            }
            Ui.Label(new Rect(right.x + 172f, right.y + 20f, 40f, 76f), "+", slot);
            bool ready = pickA != null && pickB != null;
            double price = ready ? Home.MixPrice(pickA, pickB) : 0;
            bool can = ready && s.Ideas >= price && !Home.WasTried(pickA, pickB);
            GUI.enabled = can;
            if (Ui.IconButton(new Rect(right.x + 20f, right.y + 110f, 344f, 56f), "flask", ready ? "Mix them: " + Few(price) + " ideas" : "Mix them", can))
            {
                mixText = Home.TryMix(pickA, pickB, out mixMade);
                if (mixText != null && mixText.StartsWith("BOOM")) boomAt = Time.unscaledTime;
                if (mixMade != null) WarSound.Win();
                pickB = null;
                if (mixMade != null) pickA = null;
                changed = true;
            }
            GUI.enabled = true;
            float ry = right.y + 182f;
            if (mixMade != null)
            {
                Ui.Icon(new Rect(right.center.x - 70f, ry - 10f, 140f, 140f), "glow", new Color(1f, 0.85f, 0.3f, 0.8f));
                Ui.Icon(new Rect(right.center.x - 24f, ry + 30f, 48f, 48f), "star", new Color(0.95f, 0.65f, 0.05f));
                Ui.Label(new Rect(right.x, ry + 92f, right.width, 36f), mixMade.Name + "!", new GUIStyle(slot) { fontSize = 26 });
                Ui.Label(new Rect(right.x + 20f, ry + 130f, 344f, 80f), mixMade.About + (mixMade.WorldFirst ? "" : ""), new GUIStyle(Ui.Text) { alignment = TextAnchor.UpperCenter });
            }
            else if (mixText != null)
            {
                float boom = Time.unscaledTime - boomAt;
                if (boom < 1f) Ui.Icon(new Rect(right.center.x - 160f, ry - 60f, 320f, 320f), "glow", new Color(1f, 0.45f, 0.1f, 1f - boom));
                Ui.Label(new Rect(right.x + 20f, ry + 30f, 344f, 80f), mixText, new GUIStyle(Ui.Text) { alignment = TextAnchor.UpperCenter, fontSize = 19 });
            }
            else if (ready && Home.WasTried(pickA, pickB)) Ui.Label(new Rect(right.x + 20f, ry + 30f, 344f, 60f), "You tried that before.", new GUIStyle(Ui.Text) { alignment = TextAnchor.UpperCenter });
            else if (ready && s.Ideas < price) Ui.Label(new Rect(right.x + 20f, ry + 30f, 344f, 60f), "You need more ideas. Scientists collect them.", new GUIStyle(Ui.Text) { alignment = TextAnchor.UpperCenter });

            var hint = Home.HintThing;
            var low = new Rect(right.x + 20f, right.yMax - 150f, 344f, 130f);
            if (hint != null)
            {
                Ui.Label(new Rect(low.x, low.y + 10f, 344f, 28f), "Can you make this: " + hint.Name + "?", new GUIStyle(Ui.Text) { fontStyle = FontStyle.Bold });
                Ui.Label(new Rect(low.x, low.y + 42f, 344f, 60f), "One of the two things is: " + hint.A, Ui.Text);
            }
            else if (Home.HasHint)
            {
                Ui.Label(new Rect(low.x, low.y + 10f, 344f, 50f), "No idea what to mix? An old book can help you.", Ui.Small);
                GUI.enabled = s.Ideas >= Home.HintPrice;
                if (Ui.IconButton(new Rect(low.x, low.y + 62f, 344f, 48f), "help", "Get a hint: " + Few(Home.HintPrice) + " ideas")) Home.BuyHint();
                GUI.enabled = true;
            }
            else Ui.Label(new Rect(low.x, low.y + 10f, 344f, 80f), "To invent more you need new things. Dig for iron, coal, oil and gold!", Ui.Text);
        }

        private void DrawDig()
        {
            var r = Dialog("Dig in the ground", 820f, 620f, true);
            var s = Home.S;
            if (Ui.IconButton(new Rect(r.xMax - 404f, r.y + 14f, 150f, 42f), "stone", "Near the top", !deepTab)) { deepTab = false; digText = null; }
            if (Ui.IconButton(new Rect(r.xMax - 246f, r.y + 14f, 150f, 42f), "coin", "Very deep", deepTab)) { deepTab = true; digText = null; }
            float x = r.x + 28f, y = r.y + 62f;
            if (deepTab) { DrawDeep(x, y); return; }
            Ui.Label(new Rect(x, y, 764f, 50f), "Iron, coal, oil and gold lie under your land, and maybe something very old. Digging one hole costs " + Few(Home.DigPrice) + " food, and you can dig once a month.", Ui.Text);
            y += 64f;
            const float size = 88f;
            bool can = Home.CanDig;
            for (int i = 0; i < s.Ground.Length; i++)
            {
                var tile = new Rect(x + 14f + i % Homeland.TilesWide * (size + 4f), y + i / Homeland.TilesWide * 72f, size, 68f);
                Color ground = Color.Lerp(Home.Land.Ground, Home.Land.Ground2, Mathf.Repeat(i * 0.37f, 1f));
                Ui.Round(tile, s.Dug[i] ? new Color(0.3f, 0.22f, 0.16f) : can && tile.Contains(Event.current.mousePosition) ? Color.Lerp(ground, Color.white, 0.4f) : ground);
                if (s.Dug[i])
                {
                    int what = s.Ground[i];
                    string icon = what >= 5 && what <= 8 ? StuffIcons[what] : what == 9 ? "water" : what == 10 ? "bank" : what == 11 ? "coin" : "stone";
                    Ui.Icon(new Rect(tile.center.x - 18f, tile.center.y - 24f, 36f, 36f), icon, what >= 5 && what <= 8 ? what == 6 || what == 7 ? new Color(0.65f, 0.62f, 0.7f) : StuffColors[what] : what == 9 ? StuffColors[1] : what >= 10 ? new Color(1f, 0.85f, 0.4f) : new Color(1f, 1f, 1f, 0.25f));
                    if (what >= 5) Ui.Label(new Rect(tile.x, tile.yMax - 22f, tile.width, 20f), what <= 8 ? Homeland.StuffNames[what] : what == 9 ? "Lake" : what == 10 ? "Ruins" : "Treasure", new GUIStyle(White(13, TextAnchor.MiddleCenter)));
                }
                else if (can && GUI.Button(tile, GUIContent.none, GUIStyle.none)) { digText = Home.Dig(i); changed = true; WarSound.Click(); }
            }
            y += 5f * 72f + 12f;
            Ui.Label(new Rect(x, y, 764f, 30f), digText ?? (can ? "Click a place to dig there." : s.LastDig >= Game.Month ? "Your people are tired. You can dig again next month." : "You don't have enough food for that."), new GUIStyle(Ui.Title) { fontSize = 19, alignment = TextAnchor.MiddleCenter });
            bool mine = false;
            for (int i = 5; i < 9; i++) mine |= s.Mines[i];
            if (mine && s.Jobs[(int)Job.Miner] == 0) Ui.Label(new Rect(x, y + 32f, 764f, 26f), "You found something! Give somebody the job of miner in the People window.", Coloured(Ui.Centre, Ui.Accent));
        }

        private bool deepTab;

        // The second layer: a giant drill opens it, and every hole costs millions.
        private void DrawDeep(float x, float y)
        {
            var s = Home.S;
            Ui.Label(new Rect(x, y, 764f, 50f), s.DeepOpen ? "Giant mines and diamonds lie far below. One hole costs " + Cash(Home.DeepPrice) + ", and you can dig one deep hole a month." : "Far below lie giant mines, diamonds and things nobody has ever seen. First you need a giant drill.", Ui.Text);
            y += 64f;
            const float size = 88f;
            bool can = Home.CanDigDeep;
            for (int i = 0; i < s.Deep.Length; i++)
            {
                var tile = new Rect(x + 14f + i % Homeland.TilesWide * (size + 4f), y + i / Homeland.TilesWide * 72f, size, 68f);
                Color rock = Color.Lerp(new Color(0.3f, 0.27f, 0.36f), new Color(0.55f, 0.25f, 0.18f), i / Homeland.TilesWide / 4f + 0.12f * Mathf.Repeat(i * 0.37f, 1f)); // hotter and hotter
                Ui.Round(tile, s.DeepDug[i] ? new Color(0.12f, 0.1f, 0.13f) : can && tile.Contains(Event.current.mousePosition) ? Color.Lerp(rock, Color.white, 0.35f) : rock);
                if (s.DeepDug[i])
                {
                    int what = s.Deep[i];
                    string icon = what >= 5 && what <= 8 ? StuffIcons[what] : what == 12 ? "diamond" : what == 13 ? "fire" : what == 14 ? "flask" : "stone";
                    Ui.Icon(new Rect(tile.center.x - 18f, tile.center.y - 24f, 36f, 36f), icon, what >= 5 && what <= 8 ? what == 6 || what == 7 ? new Color(0.65f, 0.62f, 0.7f) : StuffColors[what] : what == 12 ? new Color(0.6f, 0.95f, 1f) : what == 13 ? new Color(1f, 0.55f, 0.2f) : what == 14 ? new Color(0.95f, 0.92f, 0.8f) : new Color(1f, 1f, 1f, 0.25f));
                    if (what >= 5) Ui.Label(new Rect(tile.x, tile.yMax - 22f, tile.width, 20f), what <= 8 ? Homeland.StuffNames[what] : what == 12 ? "Diamonds" : what == 13 ? "Heat" : "Dinosaur", new GUIStyle(White(13, TextAnchor.MiddleCenter)));
                }
                else if (can && GUI.Button(tile, GUIContent.none, GUIStyle.none)) { digText = Home.DigDeep(i); changed = true; WarSound.Click(); }
            }
            y += 5f * 72f + 12f;
            if (!s.DeepOpen)
            {
                bool rich = Game.Player.Money >= Homeland.DrillPrice;
                GUI.enabled = rich;
                if (Ui.IconButton(new Rect(x + 182f, y, 400f, 48f), "coin", "Buy the giant drill: " + Cash(Homeland.DrillPrice), rich) && Home.BuyDrill()) { changed = true; WarSound.Win(); }
                GUI.enabled = true;
                return;
            }
            Ui.Label(new Rect(x, y, 764f, 30f), digText ?? (can ? "Click a place to dig there." : s.LastDeep >= Game.Month ? "The drill must cool down. You can dig again next month." : "You don't have enough money for that."), new GUIStyle(Ui.Title) { fontSize = 19, alignment = TextAnchor.MiddleCenter });
        }

        private void DrawMarket()
        {
            var r = Dialog("Market and money", 860f, 700f, true);
            var p = Game.Player;
            var s = Home.S;
            float x = r.x + 28f, y = r.y + 64f, w = r.width - 56f;
            Ui.Label(new Rect(x, y, w, 26f), "You have " + Cash(p.Money) + ". The more countries know you, the better your prices are.", Ui.Text);
            y += 36f;
            for (int i = 0; i < 9; i++)
            {
                var row = new Rect(x, y, w, 44f);
                if (i % 2 == 0) Ui.Round(row, new Color(0.1f, 0.2f, 0.5f, 0.05f));
                Ui.Icon(new Rect(row.x + 12f, row.y + 8f, 28f, 28f), StuffIcons[i], Color.Lerp(StuffColors[i], Ui.Ink, 0.35f));
                double lot = Home.Lot((Stuff)i);
                Ui.Label(new Rect(row.x + 54f, row.y + 9f, 260f, 26f), Homeland.StuffNames[i] + ": " + Few(s.Have[i]), Ui.Text);
                Ui.Label(new Rect(row.x + 260f, row.y + 11f, 110f, 24f), "for " + Few(lot), Ui.Small);
                GUI.enabled = s.Have[i] >= lot;
                if (Ui.IconButton(new Rect(row.xMax - 420f, row.y + 3f, 200f, 38f), null, "Sell +" + Cash(Home.TradePrice((Stuff)i, false)))) { Home.Trade((Stuff)i, false); changed = true; }
                GUI.enabled = p.Money >= Home.TradePrice((Stuff)i, true);
                if (Ui.IconButton(new Rect(row.xMax - 208f, row.y + 3f, 200f, 38f), null, "Buy -" + Cash(Home.TradePrice((Stuff)i, true)))) { Home.Trade((Stuff)i, true); changed = true; }
                GUI.enabled = true;
                y += 46f;
            }
            y += 12f;
            Line(x, ref y, w, "Work and taxes every month", "+" + Cash(Home.Income()), Good);
            Line(x, ref y, w, "Soldiers, schools and the rest", "-" + Cash(Home.Costs()), Bad);
            Ui.Label(new Rect(x, y + 4f, w, 46f), "New inventions, a bigger market and more friends in the world bring more money. Without money you can borrow a little, but not much.", Ui.Small);
        }

        private void DrawSoldiers()
        {
            var p = Game.Player;
            var s = Home.S;
            if (tankPage && Home.Knows("Tank")) { DrawTank(); return; }
            var r = Dialog("Army", 720f, 738f, true);
            float x = r.x + 28f, y = r.y + 64f, w = r.width - 56f;
            Ui.Label(new Rect(x, y, w, 26f), "Soldiers: " + Ui.Short(Math.Floor(s.Soldiers)) + " of at most " + Ui.Short(Math.Floor(Home.MostSoldiers)), Ui.Text);
            Ui.Label(new Rect(x + 400f, y, 250f, 26f), "Strength: " + Home.Strength + " of 100", Ui.Text);
            string weapon = "bare hands";
            int best = 3;
            foreach (string k in s.Known) if (Inventions.Find(k) is Thing t && t.Weapon > best) { best = t.Weapon; weapon = t.Name; }
            Ui.Label(new Rect(x, y + 28f, w, 26f), "Best weapon: " + weapon, Ui.Text);
            Ui.Label(new Rect(x, y + 56f, w, 44f), "Give people the job of soldier in the People window. Invent better weapons and build army buildings to make them stronger.", Ui.Small);
            y += 108f;
            string until = s.Traps > Game.Month ? Campaign.Months(s.Traps - Game.Month) + " left" : Few(Home.TrapPrice) + " wood";
            if (Choice(x, ref y, w, "cut", "Traps around your land: you fight better", until, s.Traps <= Game.Month && s.Have[2] >= Home.TrapPrice)) Home.SetTraps();
            until = s.Tunnels > Game.Month ? Campaign.Months(s.Tunnels - Game.Month) + " left" : Few(Home.TrapPrice) + " stone";
            if (Choice(x, ref y, w, "pick", "Tunnels: it is hard to take your last land", until, s.Tunnels <= Game.Month && s.Have[3] >= Home.TrapPrice)) Home.DigTunnels();
            bool night = Game.AtWar(p) && s.NextNight <= Game.Month && s.Soldiers >= 5;
            if (Choice(x, ref y, w, "moon", "Attack in the dark", !Game.AtWar(p) ? "Only in a war" : s.NextNight > Game.Month ? "Wait " + Campaign.Months(s.NextNight - Game.Month) : "Go!", night)) armyText = Home.NightAttack();
            if (Choice(x, ref y, w, "bolt", s.Tank.Made ? "Your tank: " + s.Tank.Name : "Design your own tank", Home.Knows("Tank") ? "Open" : "Invent tanks first", Home.Knows("Tank"))) tankPage = true;
            y += 4f;
            Ui.Label(new Rect(x, y, w, 26f), "How do they fight?", Ui.Text);
            y += 30f;
            string why = WayButtons(x, y, w, p);
            y += 150f;
            if (why != null) Ui.Label(new Rect(x, y, w, 26f), why, Coloured(Ui.Text, Bad));
            else if (armyText != null) Ui.Label(new Rect(x, y, w, 26f), armyText, Coloured(Ui.Text, Ui.Accent));
            else Ui.Label(new Rect(x, y, w, 26f), "Best way to fight here: " + Ways.Names[(int)Game.BestWay(p)], Coloured(Ui.Text, Good));
            Ui.Label(new Rect(x, y + 28f, w, 44f), Ways.LandTips[(int)p.Strategy], Ui.Small);
        }

        private void DrawTank()
        {
            var r = Dialog("Your own tank", 720f, 640f, true);
            if (window == Window.None) { tankPage = false; GameInput.Typing = false; return; }
            var s = Home.S;
            var t = s.Tank;
            float x = r.x + 28f, y = r.y + 70f, w = r.width - 56f;
            var picture = new Rect(x, y, w, 210f);
            GUI.DrawTexture(picture, LandPicture(Home.Land), ScaleMode.ScaleAndCrop);
            Ui.Icon(new Rect(picture.center.x - 230f, picture.yMax - 78f, 460f, 74f), "glow", new Color(0f, 0f, 0f, 0.6f)); // its shadow
            var solid = Portrait.Live("tank/" + Mathf.Clamp(t.Gun, 1, 3) + "/" + Mathf.Clamp(t.Armour, 1, 3), VillageView.TankColors[t.Colour], Time.unscaledTime * 26f, 0.94f + t.Size * 0.14f);
            if (solid != null) GUI.DrawTexture(picture, solid, ScaleMode.ScaleAndCrop);
            y += 224f;
            GUI.SetNextControlName("tank");
            t.Name = GUI.TextField(new Rect(x, y, 260f, 44f), t.Name, 14, Ui.Field);
            GameInput.Typing = GUI.GetNameOfFocusedControl() == "tank";
            for (int i = 0; i < VillageView.TankColors.Length; i++)
            {
                var box = new Rect(x + 290f + i * 50f, y + 2f, 40f, 40f);
                Ui.Round(new Rect(box.x - 3f, box.y - 3f, 46f, 46f), t.Colour == i ? Ui.Accent : new Color(0f, 0f, 0f, 0.15f));
                Ui.Round(box, Ui.Exact(VillageView.TankColors[i]));
                if (GUI.Button(box, GUIContent.none, GUIStyle.none)) t.Colour = i;
            }
            y += 58f;
            string[] what = { "Size", "Gun", "Armour" }, words = { "Small", "Medium", "Big" };
            for (int row = 0; row < 3; row++)
            {
                Ui.Label(new Rect(x, y + 9f, 120f, 28f), what[row], Ui.Text);
                int now = row == 0 ? t.Size : row == 1 ? t.Gun : t.Armour;
                for (int i = 1; i <= 3; i++)
                    if (Ui.IconButton(new Rect(x + 130f + (i - 1) * 178f, y, 168f, 42f), null, words[i - 1], now == i))
                    {
                        if (row == 0) t.Size = i; else if (row == 1) t.Gun = i; else t.Armour = i;
                        t.Made = false;
                    }
                y += 48f;
            }
            Ui.Label(new Rect(x, y + 4f, w, 26f), t.Gun == t.Size && t.Armour == t.Size ? "Everything fits together. A great tank!" : "Tip: a gun and armour that fit the size work best.", Coloured(Ui.Small, t.Gun == t.Size && t.Armour == t.Size ? Good : Ui.Soft));
            if (Ui.IconButton(new Rect(x, r.yMax - 66f, 180f, 48f), "undo", "Back")) { tankPage = false; GameInput.Typing = false; }
            GUI.enabled = !t.Made && s.Have[5] >= Home.TankPrice;
            if (Ui.IconButton(new Rect(x + 200f, r.yMax - 66f, w - 200f, 48f), "check", t.Made ? "Your soldiers drive it" : "Build them: " + Few(Home.TankPrice) + " iron", !t.Made)) { if (Home.MakeTank()) WarSound.Win(); changed = true; }
            GUI.enabled = true;
        }

        private void DrawLaws()
        {
            var r = Dialog("Laws and taxes", 760f, 700f, true);
            var p = Game.Player;
            var s = Home.S;
            float x = r.x + 28f, y = r.y + 70f, w = r.width - 56f;
            Bar(new Rect(x, y, w, 22f), p.Mood / 100f, p.Mood < 30f ? Bad : p.Mood < 48f ? new Color(0.93f, 0.6f, 0.1f) : Good);
            var why = new List<string>();
            float goal = Home.MoodGoal(why);
            Ui.Label(new Rect(x, y + 26f, w, 26f), "Happy: " + Mathf.RoundToInt(p.Mood) + " of 100, going to " + Mathf.RoundToInt(goal), Ui.Text);
            y += 58f;
            for (int i = 0; i < Mathf.Min(10, why.Count); i++) Ui.Label(new Rect(x + i % 2 * 350f, y + i / 2 * 24f, 340f, 24f), why[i], Coloured(new GUIStyle(Ui.Small) { fontSize = 15 }, why[i][0] == '-' ? Bad : Good));
            y += Mathf.Ceil(Mathf.Min(10, why.Count) / 2f) * 24f + 14f;
            if (s.People >= 60)
            {
                Ui.Label(new Rect(x, y + 9f, 120f, 26f), "Taxes", Ui.Text);
                string[] taxes = { "Low", "Normal", "High" };
                for (int i = 0; i < 3; i++) if (Ui.IconButton(new Rect(x + 130f + i * 190f, y, 180f, 42f), null, taxes[i], (int)p.Tax == i)) { p.Tax = (Tax)i; changed = true; }
            }
            else Ui.Label(new Rect(x, y + 9f, w, 26f), "Nobody pays taxes in a small village. That starts with 60 people.", Ui.Small);
            y += 56f;
            for (int i = 0; i < 5; i++)
            {
                var row = new Rect(x, y, w, 58f);
                Ui.Round(row, new Color(0.1f, 0.2f, 0.5f, 0.05f));
                Ui.Label(new Rect(row.x + 14f, row.y + 6f, 500f, 26f), Homeland.LawNames[i], new GUIStyle(Ui.Title) { fontSize = 17 });
                Ui.Label(new Rect(row.x + 14f, row.y + 31f, 500f, 24f), Homeland.LawTips[i], Ui.Small);
                if (Ui.IconButton(new Rect(row.xMax - 136f, row.y + 8f, 122f, 42f), s.Laws[i] ? "check" : null, s.Laws[i] ? "Yes" : "No", s.Laws[i])) { s.Laws[i] = !s.Laws[i]; changed = true; }
                y += 64f;
            }
        }

        private void DrawPeace()
        {
            var s = Home.S;
            var f = s.Fitnah;
            var r = Dialog(f.On ? "The fitnah" : "The people you rule", 860f, 690f, true);
            float x = r.x + 28f, y = r.y + 64f, w = r.width - 56f;
            if (f.On)
            {
                string text = (f.Found ? "You know who started it: " : "Who started it? People say: ") + f.Leader + ", from " + f.Folk + ".";
                Ui.Label(new Rect(x, y, w, 26f), text, Ui.Text);
                y += 32f;
                Bar(new Rect(x, y, w, 24f), f.Part, Bad);
                Ui.Label(new Rect(x, y, w, 24f), f.LostCount + " of " + f.Cities.Count + " cities don't obey you", Coloured(Ui.SmallCentre, f.Part > 0.5f ? Color.white : Ui.Ink));
                Ui.Label(new Rect(x, y + 30f, w, 26f), "If it takes all of them, your whole empire is gone.", Coloured(Ui.Text, Bad));
                y += 66f;
                string[] ways = { "Talk with the people", "Be fair: give back what was taken", "Find who started it", "Send soldiers" };
                string[] tips = { "Works better when every faith is respected.", "It costs " + Cash(Home.FairPrice) + ", and it always helps.", "Without a leader the fitnah is much slower.", "Fast, but it makes people angrier." };
                string[] icons = { "people", "coin", "find", "swords" };
                for (int i = 0; i < 4; i++)
                {
                    var row = new Rect(x, y, w, 58f);
                    Ui.Round(row, new Color(0.1f, 0.2f, 0.5f, 0.05f));
                    Ui.Icon(new Rect(row.x + 14f, row.y + 14f, 30f, 30f), icons[i], Ui.Ink);
                    Ui.Label(new Rect(row.x + 60f, row.y + 6f, 500f, 26f), ways[i], new GUIStyle(Ui.Title) { fontSize = 17 });
                    Ui.Label(new Rect(row.x + 60f, row.y + 31f, 520f, 24f), tips[i], Ui.Small);
                    int wait = Home.NextTry(i) - Game.Month;
                    if (i == 2 && f.Found) Ui.Label(new Rect(row.xMax - 170f, row.y + 8f, 156f, 42f), "Found", Ui.SmallCentre);
                    else if (wait > 0) Ui.Label(new Rect(row.xMax - 170f, row.y + 8f, 156f, 42f), "Wait " + Campaign.Months(wait), Ui.SmallCentre);
                    else if (Ui.IconButton(new Rect(row.xMax - 170f, row.y + 8f, 156f, 42f), null, "Do it", true)) { peaceText = Home.AgainstFitnah(i); changed = true; }
                    y += 64f;
                }
                if (peaceText != null) Ui.Label(new Rect(x, y, w, 30f), peaceText, Coloured(Ui.Centre, Ui.Accent));
                y += 34f;
            }
            else
            {
                Ui.Label(new Rect(x, y, w, 50f), "These people did not choose you. If they are treated badly, somebody starts a fitnah, and it spreads from city to city.", Ui.Text);
                y += 60f;
            }
            float end = r.yMax - 20f;
            int fits = Mathf.Max(1, (int)((end - y) / (f.On ? 40f : 108f)));
            if (s.Folks.Count == 0) Ui.Label(new Rect(x, y, w, 30f), "You don't rule other people.", Ui.Centre);
            for (int i = 0; i < Mathf.Min(fits, s.Folks.Count); i++)
            {
                var folk = s.Folks[i];
                Ui.Flag(new Vector2(x + 26f, y + 17f), 26f, FlagLibrary.Get(Map.NationById(folk.Id)?.Flag ?? FlagCodeOf(folk.Id)));
                Ui.Label(new Rect(x + 62f, y + 4f, 330f, 28f), folk.Name + ", " + Ui.Short(folk.People) + " people", new GUIStyle(Ui.Text) { fontStyle = FontStyle.Bold, wordWrap = false });
                Bar(new Rect(x + 400f, y + 8f, 240f, 18f), folk.Calm / 100f, folk.Calm < 30f ? Bad : folk.Calm < 50f ? new Color(0.93f, 0.6f, 0.1f) : Good);
                Ui.Label(new Rect(x + 652f, y + 4f, 150f, 28f), folk.Calm < 30f ? "very angry" : folk.Calm < 50f ? "not calm" : "calm", Ui.Small);
                if (!f.On)
                {
                    var why = new List<string>();
                    Home.CalmGoal(folk, why);
                    for (int k = 0; k < Mathf.Min(6, why.Count); k++) Ui.Label(new Rect(x + 62f + k % 3 * 246f, y + 34f + k / 3 * 24f, 244f, 24f), why[k], Coloured(new GUIStyle(Ui.Small) { wordWrap = false }, why[k][0] == '-' ? Bad : Good));
                }
                y += f.On ? 40f : 92f;
            }
            if (!f.On && s.Folks.Exists(z => z.Holy) && Ui.IconButton(new Rect(x, r.yMax - 64f, w, 46f), s.Pilgrims ? "check" : null, s.Pilgrims ? "You care for the pilgrims" : "Care for the pilgrims in Makkah and Madinah", s.Pilgrims)) s.Pilgrims = !s.Pilgrims;
        }

        // A country that is gone has no flag on the map any more, but its people remember it.
        private string FlagCodeOf(string id) => Map.Regions.Find(q => q.OriginalOwner.Id == id)?.OriginalOwner.Flag ?? "";

        private void DrawPaper()
        {
            var s = Home.S;
            Panel(new Rect(0, 0, Ui.Width, Ui.Height), Ui.Shade);
            var r = Panel(Ui.Middle(680f, 760f));
            Ui.Fill(new Rect(r.x + 12f, r.y + 12f, r.width - 24f, r.height - 24f), new Color(0.97f, 0.945f, 0.88f));
            if (Ui.Flat(new Rect(r.xMax - 62f, r.y + 16f, 44f, 44f), "close")) { window = Window.None; Home.Fresh = null; return; }
            float x = r.x + 40f, w = r.width - 80f;
            var old = new GUIStyle(Ui.Title) { alignment = TextAnchor.MiddleCenter, fontSize = 40 };
            Ui.Label(new Rect(x, r.y + 26f, w, 54f), "THE WORLD NEWS", old);
            int at = s.Papers.Count - 1 - paperPage;
            if (at < 0) { Ui.Label(new Rect(x, r.y + 150f, w, 60f), "Nobody wrote about you yet.", Ui.Centre); return; }
            var p = s.Papers[at];
            Ui.Fill(new Rect(x, r.y + 84f, w, 2f), Ui.Ink);
            Ui.Label(new Rect(x, r.y + 88f, w, 28f), Game.DateOf(p.Month), Ui.Centre);
            Ui.Fill(new Rect(x, r.y + 118f, w, 2f), Ui.Ink);
            float y = r.y + 130f;
            var head = new GUIStyle(Ui.Title) { alignment = TextAnchor.UpperCenter, fontSize = 34, wordWrap = true };
            float h = Ui.HeightOf(head, p.Title, w);
            Ui.Label(new Rect(x, y, w, h), p.Title, head);
            y += h + 14f;
            var picture = new Rect(x + 40f, y, w - 80f, 230f);
            GUI.DrawTexture(picture, LandPicture(Home.Land), ScaleMode.ScaleAndCrop);
            Ui.Flag(new Vector2(picture.center.x, picture.center.y + 6f), 120f, FlagLibrary.Get(Game.Player.Nation.Flag));
            Ui.Fill(picture, new Color(0.5f, 0.38f, 0.2f, 0.22f)); // an old photo
            y += 246f;
            y += Text(x, y, w, p.Text, new GUIStyle(Ui.Text) { fontSize = 19, alignment = TextAnchor.UpperCenter }) + 10f;
            Ui.Fill(new Rect(x, y, w, 1.5f), new Color(0f, 0f, 0f, 0.3f));
            Ui.Label(new Rect(x, y + 8f, w, 26f), "Also: " + (at > 0 ? s.Papers[at - 1].Title : "The weather stays the same."), Ui.Centre);
            if (at > 0 && Ui.IconButton(new Rect(x, r.yMax - 74f, 180f, 46f), "undo", "Older")) paperPage++;
            if (paperPage > 0 && Ui.IconButton(new Rect(r.xMax - 220f, r.yMax - 74f, 180f, 46f), "redo", "Newer")) paperPage--;
            if (paperPage == 0 && Ui.IconButton(new Rect(r.xMax - 220f, r.yMax - 74f, 180f, 46f), "play", "Play", true)) { window = Window.None; Home.Fresh = null; }
        }

        private void DrawHomeWorld()
        {
            var r = Dialog("You and the world", 800f, Mathf.Min(740f, Ui.Height - 40f), true);
            var p = Game.Player;
            float x = r.x + 28f, y = r.y + 64f, w = r.width - 56f;
            Ui.Label(new Rect(x, y, w, 26f), "To win, do all three. Done: " + Home.GoalsDone + " of 3 (" + HomeLevels[(int)Game.Difficulty] + ")", Ui.Text);
            y += 32f;
            void Way(string icon, string text, float part, bool done)
            {
                Ui.Icon(new Rect(x + 2f, y + 2f, 26f, 26f), done ? "check" : icon, done ? Good : Ui.Ink);
                Ui.Label(new Rect(x + 40f, y + 2f, 470f, 26f), text, Coloured(Ui.Text, done ? Good : Ui.Ink));
                Bar(new Rect(x + w - 220f, y + 7f, 220f, 16f), done ? 1f : part, done ? Good : Ui.Accent);
                y += 36f;
            }
            var s = Home.S;
            Way("flag", "United Nations: " + Home.Recognised + " of " + Home.ToJoinUn + " countries recognise you", Home.Recognised / (float)Home.ToJoinUn, s.WonUn);
            int rank = Home.RichRank;
            bool few = Home.AllPeople < Home.RichPeople;
            Way("coin", few ? "Money: you need " + Ui.Short(Home.RichPeople) + " people first" : Home.RichPlace > 1 ? "Money: your people are number " + rank + " in the world, and the top 3 is enough" : "Money: your people are number " + rank + " in the world",
                few ? (float)(Home.AllPeople / Home.RichPeople) * 0.5f : Mathf.Min(1f, Home.RichPlace / (float)rank), s.WonRich);
            Way("globe", "Empire: you hold " + Percent(Game.PlayerShare) + " of the land, and you need " + Mathf.RoundToInt(Home.LandGoal * 100f) + "%", Game.PlayerShare / Home.LandGoal, s.WonEmpire);
            Ui.Label(new Rect(x, y + 2f, w, 26f), "How famous you are: " + Mathf.RoundToInt(Home.Fame) + " of 100. Inventions, better buildings and more people make you famous.", Ui.Small);
            y += 36f;

            var rows = new List<(string text, Realm realm, Color color)> { ("Your allies", null, Good) };
            foreach (var f in Game.FriendsOf(p)) rows.Add((f.Name, f, Ui.Ink));
            if (rows.Count == 1) rows.Add(("Nobody yet. Click a country on the map to ask.", null, Ui.Soft));
            foreach (var war in Game.Wars)
            {
                rows.Add(("War, month " + Mathf.Max(1, (int)(war.Clock / Game.MonthSeconds)), null, Bad));
                foreach (var f in war.Fighters) rows.Add((f.Nation.Name + (f.Out ? " (beaten)" : ", " + Ui.Short(f.Active + f.Reserve) + " soldiers"), Game.Of(f.Nation), f.Out ? Ui.Soft : f.Side == 0 ? Theirs : Ours));
            }
            rows.Add(("Your neighbours", null, Ui.Accent));
            foreach (var q in Game.Realms) if (q != p && !q.Dead && Game.AreNeighbours(q, p)) rows.Add((q.Name, q, Ui.Ink));
            rows.Add(("Countries that recognise you", null, Ui.Accent));
            for (int i = Home.S.Friendly.Count - 1; i >= 0; i--) if (Game.Of(Map.NationById(Home.S.Friendly[i])) is Realm q && !q.Dead) rows.Add((q.Name, q, Ui.Ink));
            rows.Add(("Biggest armies", null, Ui.Accent));
            var big = Game.Realms.FindAll(q => !q.Dead);
            big.Sort((a, b) => b.Troops.CompareTo(a.Troops));
            for (int i = 0; i < Mathf.Min(10, big.Count); i++) rows.Add((i + 1 + ". " + big[i].Name + ", " + Ui.Short(big[i].Troops) + " soldiers, strength " + big[i].Strength, big[i], Ui.Ink));
            var view = new Rect(x, y, w, r.yMax - 20f - y);
            scroll = GUI.BeginScrollView(view, scroll, new Rect(0, 0, w - 20f, rows.Count * 34f));
            for (int i = 0; i < rows.Count; i++)
            {
                var row = new Rect(0, i * 34f, w - 20f, 32f);
                if (row.yMax < scroll.y || row.y > scroll.y + view.height) continue;
                bool title = rows[i].realm == null;
                if (!title) Ui.Flag(new Vector2(row.x + 26f, row.center.y), 20f, FlagLibrary.Get(rows[i].realm.Nation.Flag));
                Ui.Label(new Rect(row.x + (title ? 4f : 60f), row.y + 5f, row.width - 60f, 26f), rows[i].text, Coloured(new GUIStyle(Ui.Text) { wordWrap = false, fontStyle = title ? FontStyle.Bold : FontStyle.Normal }, rows[i].color));
                if (title || rows[i].realm.Dead || rows[i].realm == p || !GUI.Button(row, GUIContent.none, GUIStyle.none)) continue;
                window = Window.None;
                village = false;
                Select(rows[i].realm.Nation);
                FlyTo(rows[i].realm.Nation);
            }
            GUI.EndScrollView();
        }

        private void DrawHomeHelp()
        {
            string[] lines =
            {
                "You lead ten people in " + Home.Land.Name + ". Nobody in the world knows " + Game.Player.Name + " yet.",
                GameInput.ByTouch ? "Drag to move around your town, and use two fingers to come closer. Tap a building to open it. Or walk through it yourself!" : "Drag to move around your town, and scroll to come closer. Hold the right mouse button to turn. Click a building to open it. Or walk through it yourself!",
                "First they need food and water. Give people jobs in the People window. If the numbers on the left are red, change something fast!",
                "Build more houses, and more people come. Wood and stone come from your gatherers. The arrows at the sides go to your farms and to your army.",
                "Mix two things in the Invent window. Sand and fire make glass. What do stone and wood make?",
                "Dig every month to find iron, coal, oil and gold. You need them for swords, machines, tanks and aircraft. A rich country can also dig very deep.",
                "Every 3 to 7 months you must choose something. Your people and the world remember it.",
                "Open the map and click a country: ask it to recognise you, become allies, send a spy or declare war. Big countries have real allies who help them!",
                "When you take another country, respect its people and their faith. If you don't, a fitnah begins, and you can lose everything.",
                "To win you must do all three: the United Nations, money and an empire. Look in the World window. Harder levels need more. Your country is saved when you go to the menu.",
            };
            float tall = 150f;
            foreach (string line in lines) tall += Ui.HeightOf(Ui.Text, line, 696f) + 10f;
            var r = Dialog("How to play", 780f, tall, true);
            float y = r.y + 68f;
            foreach (string line in lines)
            {
                float h = Ui.HeightOf(Ui.Text, line, 696f);
                Ui.Icon(new Rect(r.x + 30f, y + 7f, 10f, 10f), "dot", Ui.Accent);
                Ui.Label(new Rect(r.x + 54f, y, 696f, h), line, Ui.Text);
                y += h + 10f;
            }
            if (Ui.IconButton(new Rect(r.center.x - 110f, r.yMax - 64f, 220f, 48f), "play", "Play", true)) window = Window.None;
        }
    }
}
