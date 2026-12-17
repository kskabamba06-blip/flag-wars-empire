using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace Wars
{
    /// <summary>
    /// The game against bots on the screen: choose a year, how hard it is and a country, then lead it.
    /// It also shows Face the Legends: choose a conqueror and one of the biggest rivals, then survive.
    /// The rules are in Campaign.
    /// </summary>
    public class CampaignScreen : MonoBehaviour, IMapScreen
    {
        private enum Page { Year, Country, Play }
        private enum Window { None, Build, Money, People, Army, World, Help }

        private static readonly Color Ours = new Color(0.16f, 0.55f, 0.95f), Theirs = new Color(0.88f, 0.16f, 0.2f), Good = new Color(0.1f, 0.58f, 0.25f), Bad = new Color(0.82f, 0.13f, 0.15f);
        private static readonly int[] Speeds = { 1, 2, 4 }; // "What if?" goes two times as fast as that
        private static readonly MapNation[] Nobody = { };
        private static readonly string[] BuildNames = { "Bank", "Military base", "Hospital" };
        private static readonly string[] BuildTips =
        {
            "Earns money every month. The next bank costs more.",
            "Room for more soldiers, and all of them fight better.",
            "Healthy people are happy people.",
        };
        private static readonly string[] BuildIcons = { "bank", "base", "hospital" };
        private static readonly string[] Levels = { "Easy", "Normal", "Hard" };
        private static readonly string[] LevelTips =
        {
            "More money, more soldiers, calm bots, and help when things go wrong.",
            "A fair fight. You are saved once if you go bankrupt.",
            "Rich and angry bots, allies who betray you, and nobody saves you.",
        };

        public EditableMap Map { get; private set; }
        public MapEditorView View { get; private set; }
        public MapNation Selected { get; private set; }
        public Campaign Game { get; private set; }

        private Page page;
        private Window window;
        private Era era;
        private Difficulty difficulty = Difficulty.Normal;
        private Build? placing;
        private bool paused, pressedHere, dirty, changed;
        private int speed, newsSeen, landSeen;
        private float namesAt, loadAt = -1f;
        private bool wasClose, endHeard;
        private Era loadEra;
        private string error, message = "", saveError;
        private float messageUntil;
        private Vector2 scroll;
        private Campaign.Saved saved;
        private MapLabels labels;
        private MovieScreen movie;
        private float movieAt = -1f;
        private MapCamera mapCamera;
        private Camera cam;
        private readonly List<string> log = new List<string>();
        private readonly List<Rect> panels = new List<Rect>(), panelsBuilding = new List<Rect>();

        private static readonly Color LegendColor = new Color(0.66f, 0.13f, 0.15f), RivalColor = new Color(0.3f, 0.56f, 0.92f);
        private bool legends;  // Face the Legends
        private Legend legend; // the one the player stands against
        private bool whatIf;   // nobody plays: one country tries to conquer the world by itself
        private bool follow;   // the camera goes where that country fights
        private int leader = 1;
        private float lookAgain;
        private Rect lookAt;
        private static readonly string[] Leaders = { "Normal leader", "Great leader", "A genius" };
        private static readonly string[] LeaderTips =
        {
            "Its army fights just like in real life. Anything can happen.",
            "With a great leader its soldiers fight as if they were many more.",
            "A leader the world has never seen. Even a small country can become an empire.",
        };

        private string SavePath => Path.Combine(Application.persistentDataPath, legends ? "Legend.json" : "Campaign.json");
        private static Era EraOf(Campaign.Saved s) => string.IsNullOrEmpty(s.legend) ? History.Eras.Find(x => x.Year == s.year) : Legend.Find(s.legend)?.Era;
        private static bool Beaten(Legend l) => PlayerPrefs.GetInt("Beat " + l.Id, 0) == 1;

        // ---------- Opening and closing ----------

        public void Open(bool withLegends, bool asWhatIf = false)
        {
            enabled = true;
            pressedHere = false;
            error = null;
            if (withLegends != legends || asWhatIf != whatIf) // the other game is safe in its own file
            {
                NewGame();
                legends = withLegends;
                whatIf = asWhatIf;
            }
            cam = Camera.main;
            mapCamera = FindAnyObjectByType<MapCamera>();
            if (Game == null)
            {
                page = Page.Year;
                ReadSave();
            }
            else paused = true;
            if (View != null) View.gameObject.SetActive(page != Page.Year);
        }

        public void Close()
        {
            if (Watching) movie.Close();
            Save();
            enabled = false;
            EarthBackdrop.Season = -1f;
            EarthBackdrop.Night = false;
            if (View != null) View.gameObject.SetActive(false);
        }

        private void OnApplicationQuit() => Save();

        // A web page or phone app can be closed without warning, so it saves whenever you look away.
        private void OnApplicationFocus(bool focus) { if (!focus) Save(); }
        private void OnApplicationPause(bool pause) { if (pause) Save(); }

        private void Save()
        {
            if (Game == null || !changed || Watching || whatIf) return;
            changed = false;
            try
            {
                if (Game.Ending != null && !Game.Won) { if (File.Exists(SavePath)) File.Delete(SavePath); return; }
                File.WriteAllText(SavePath, Game.ToJson());
                saveError = null;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { saveError = "Could not save the game: " + e.Message; }
        }

        private void ReadSave()
        {
            saved = null;
            if (whatIf) return;
            try
            {
                if (File.Exists(SavePath)) saved = JsonUtility.FromJson<Campaign.Saved>(File.ReadAllText(SavePath));
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException) { Debug.LogWarning("[Wars] Could not read the saved game: " + e.Message); }
            if (saved != null && (string.IsNullOrEmpty(saved.map) || EraOf(saved) == null)) saved = null;
        }

        private bool MakeMap()
        {
            if (Map != null) return true;
            var file = Resources.Load<TextAsset>("Maps/provinces");
            if (file == null) { error = "The game against bots needs the provinces map: Assets/Resources/Maps/provinces.bytes"; return false; }
            try { Map = EditableMap.FromProvinces(file.bytes); }
            catch (Exception e)
            {
                error = "Could not read the map file: " + e.Message;
                Debug.LogException(e);
                return false;
            }
            labels = new MapLabels(this);
            return true;
        }

        private void MakeView()
        {
            if (View == null)
            {
                View = new GameObject("History Map").AddComponent<MapEditorView>();
                View.transform.SetParent(transform, false);
                View.Build(Map);
            }
            View.gameObject.SetActive(true);
            mapCamera.Use(IsPointerOverUi, View, leftDrag: true);
        }

        private void GoTo(Era next)
        {
            if (!MakeMap()) return;
            era = next;
            Map.GoTo(era);
            if (legend != null) Paint(Map.NationById(legend.Nation), LegendColor);
            MakeView();
            View.Names.Quiet(Nobody);
            Selected = null;
            page = Page.Country;
            dirty = true;
            mapCamera.LookAt(new Vector2(22f, 38f), 30f);
            if (legend == null) return;
            Select(Map.NationById(legend.Rivals[0]));
            LookAtBoth(Selected, 100f, 290f);
        }

        private void Paint(MapNation nation, Color color)
        {
            if (nation == null) return;
            nation.Color = color;
            Map.LookChanged();
        }

        // Where a country's home is. In Face the Legends that is the part it must defend: Russia is much wider than the war.
        private Rect HomeOf(MapNation nation)
        {
            Rect home = legend != null ? legend.HomeOf(nation.Id) : default;
            return home.width > 0f ? home : MapEditorView.HomeArea(nation);
        }

        // The legend and the rival together, in the part of the screen that is not under a panel.
        private void LookAtBoth(MapNation rival, float over, float under)
        {
            Rect area = MapRegion.Union(MapEditorView.HomeArea(Map.NationById(legend.Nation)), HomeOf(rival));
            float free = Mathf.Max(200f, Ui.Height - over - under);
            float zoom = Mathf.Clamp(Mathf.Max(area.height * 0.55f * Ui.Height / free, area.width * 0.55f / Mathf.Max(0.5f, cam.aspect)), 12f, 50f);
            mapCamera.LookAt(area.center + Vector2.down * ((under - over) * zoom / Ui.Height), zoom);
        }

        private void Continue()
        {
            if (!MakeMap() || saved == null || !Map.LoadJson(saved.map)) { error = "The saved game could not be opened."; saved = null; return; }
            era = EraOf(saved);
            legend = Legend.Find(saved.legend);
            Map.SyncGrid();
            var game = new Campaign(Map, era, saved);
            if (game.Player == null || game.Player.Dead) { error = "The saved game could not be opened."; saved = null; return; }
            MakeView();
            StartWith(game);
        }

        private void StartWith(Campaign game)
        {
            Game = game;
            difficulty = game.Difficulty;
            page = Page.Play;
            window = Window.None;
            placing = null;
            Selected = null;
            paused = true;
            changed = true;
            speed = newsSeen = 0;
            endHeard = false;
            namesAt = 0f;
            landSeen = game.LandVersion;
            log.Clear();
            dirty = true;
            if (game.Foe != null && !game.Foe.Dead) LookAtBoth(game.Player.Nation, 90f, 110f); else FlyTo(game.Player.Nation);
        }

        private void NewGame()
        {
            Game = null;
            legend = null;
            page = Page.Year;
            window = Window.None;
            Selected = null;
            if (View != null) { View.Names.Quiet(Nobody); View.gameObject.SetActive(false); }
            saved = null;
        }

        private void FlyTo(MapNation nation)
        {
            Rect area = HomeOf(nation);
            mapCamera.LookAt(area.center, Mathf.Clamp(Mathf.Max(area.height * 0.9f, area.width * 0.9f / Mathf.Max(0.5f, cam.aspect)), 5f, 45f));
        }

        private void Say(string text)
        {
            message = text;
            messageUntil = Time.unscaledTime + 4f;
        }

        // ---------- The movie of your war ----------

        private bool Watching => movie != null && movie.IsOpen;

        private void WatchMovie()
        {
            window = Window.None;
            Selected = null;
            placing = null;
            Save(); // while the movie plays, other countries stand on the map
            if (movie == null) movie = gameObject.AddComponent<MovieScreen>();
            movie.Open(Game, View, mapCamera, () =>
            {
                paused = true;
                dirty = true;
                namesAt = 0f;
                mapCamera.Use(IsPointerOverUi, View, leftDrag: true);
                if (!Game.Player.Dead) FlyTo(Game.Player.Nation);
            });
        }

        // ---------- Every frame ----------

        private void Update()
        {
            if (Watching) return;
            if (movieAt >= 0f && Time.unscaledTime > movieAt) { movieAt = -1f; if (Game != null) WatchMovie(); return; }
            if (loadAt >= 0f && Time.unscaledTime > loadAt) // one frame later, so that "Loading" can be seen
            {
                loadAt = -1f;
                if (loadEra != null) GoTo(loadEra); else Continue();
            }
            if (Map == null || View == null || page == Page.Year) { EarthBackdrop.Season = -1f; return; }
            EarthBackdrop.Season = page == Page.Play ? Game.Season : (era.Month - 0.5f) / 12f;

            if (GameInput.CancelPressed)
            {
                if (placing != null) placing = null;
                else if (window != Window.None) window = Window.None;
                else if (Selected != null) Select(null);
            }
            if (GameInput.ClickPressed) pressedHere = true;
            if (pressedHere && GameInput.ClickReleased && mapCamera != null && !mapCamera.LeftDragged && !IsPointerOverUi(GameInput.PointerScreen)) OnMapClicked();

            if (page == Page.Play) PlayOn();
            if (!dirty) return;
            dirty = false;
            View.Refresh(Selected, null);
        }

        private bool ZoomedIn => cam.orthographicSize < 34f; // from farther away the names show, and the numbers don't

        private bool Waiting => paused || window != Window.None || placing != null || Game.Questions.Count > 0 || Game.Ending != null;

        private void PlayOn()
        {
            Game.DropOldQuestions();
            if (whatIf && follow) Follow();
            if (Game.Ending == null) { if (Game.AtWar(Game.Player)) WarSound.InWar(); }
            else if (!endHeard) { if (Game.Won) WarSound.Win(); else WarSound.Lose(); }
            endHeard = Game.Ending != null;
            if (Game.Ending != null && Game.Won && legend != null && !Beaten(legend)) { PlayerPrefs.SetInt("Beat " + legend.Id, 1); PlayerPrefs.Save(); }
            if (!Waiting)
            {
                Game.Play(Mathf.Min(Time.unscaledDeltaTime, 0.1f) * Speeds[speed] * (whatIf ? 2f : 1f));
                changed = true;
            }
            for (; newsSeen < Game.News.Count; newsSeen++) log.Add(Game.News[newsSeen]);
            if (log.Count > 40) log.RemoveRange(0, log.Count - 40);

            if (landSeen != Game.LandVersion)
            {
                landSeen = Game.LandVersion;
                View.LandMoved(Game.Moved, Selected);
                Game.Moved.Clear();
            }
            if (Selected != null && Game.Of(Selected).Dead) Select(null);

            // While you look at a war from close by, nothing may cover the armies.
            namesAt -= Time.unscaledDeltaTime;
            bool close = ZoomedIn;
            if (namesAt > 0f && close == wasClose) return;
            namesAt = 2f;
            wasClose = close;
            var fighting = new List<MapNation>();
            var hidden = new List<MapNation>();
            foreach (var war in Game.Wars)
                foreach (var f in war.Fighters) (f.Out ? hidden : fighting).Add(f.Nation); // beaten countries have no land left for a name
            if (close) hidden.AddRange(fighting);
            View.Names.Quiet(hidden);
            if (!close && fighting.Count > 0 && !Waiting) View.Names.PlaceSoon(fighting[UnityEngine.Random.Range(0, fighting.Count)]);
        }

        // The camera slowly goes to the land of the country and its enemies, until somebody moves the map.
        private void Follow()
        {
            if (mapCamera.LeftDragged || GameInput.DragHeld || GameInput.Move != Vector2.zero || Mathf.Abs(GameInput.Scroll) > 0.001f && !IsPointerOverUi(GameInput.PointerScreen)) { follow = false; return; }
            if (Time.unscaledTime > lookAgain)
            {
                lookAgain = Time.unscaledTime + 1.5f;
                lookAt = MapEditorView.HomeArea(Game.Player.Nation);
                if (Game.WarOf(Game.Player) is LiveWar war)
                    foreach (var f in war.Fighters)
                        if (!f.Out && Game.AreEnemies(Game.Player, Game.Of(f.Nation)))
                        {
                            Rect more = MapRegion.Union(lookAt, MapEditorView.HomeArea(f.Nation));
                            if (more.height < 75f && more.width < 130f) lookAt = more;
                        }
            }
            float zoom = Mathf.Clamp(Mathf.Max(lookAt.height * 0.75f, lookAt.width * 0.6f / Mathf.Max(0.5f, cam.aspect)), 7f, 55f), part = 1f - Mathf.Exp(-Time.unscaledDeltaTime * 1.2f);
            Vector2 to = lookAt.center;
            float half = Mathf.Min(170f, zoom * cam.aspect); // don't show what is past the edge of the map
            to.x = Mathf.Clamp(to.x, half - 180f, 180f - half);
            mapCamera.LookAt(Vector2.Lerp(cam.transform.position, to, part), Mathf.Lerp(cam.orthographicSize, zoom, part));
        }

        public bool IsPointerOverUi(Vector2 screen)
        {
            if (WarSound.Covers(screen)) return true;
            var p = new Vector2(screen.x / Ui.Scale, (Screen.height - screen.y) / Ui.Scale);
            foreach (var r in panels)
                if (r.Contains(p)) return true;
            return false;
        }

        private void OnMapClicked()
        {
            Vector2 world = cam.ScreenToWorldPoint(GameInput.PointerScreen);
            bool hit = View.Unproject(world, out Vector2 lonLat);
            var nation = hit ? Map.NationAt(lonLat) : null;
            if (page == Page.Play && placing is Build what)
            {
                if (nation != Game.Player.Nation) { Say("Click a place inside your own country."); return; }
                if (Game.PutUp(Game.Player, what, lonLat)) Say("Your new " + BuildNames[(int)what].ToLowerInvariant() + " is ready!");
                else Say("You don't have enough money.");
                placing = null;
                changed = true;
                return;
            }
            if (page == Page.Country && legend != null && (nation == null || Array.IndexOf(legend.Rivals, nation.Id) < 0)) return;
            Select(nation);
        }

        private void Select(MapNation nation)
        {
            Selected = nation;
            dirty = true;
        }

        // ---------- The screen ----------

        private void OnGUI()
        {
            if (Watching) return;
            Ui.Begin();
            if (cam == null) cam = Camera.main;
            bool repaint = Event.current.type == EventType.Repaint;
            if (repaint) panelsBuilding.Clear();

            if (error != null) DrawError();
            else if (loadAt >= 0f || movieAt >= 0f) Ui.Label(Panel(Ui.Middle(400f, 90f)), movieAt >= 0f ? "Making your movie..." : "Going back in time...", Ui.Centre);
            else if (page == Page.Year) { if (legends) DrawLegends(); else DrawYears(); }
            else if (page == Page.Country) DrawChooseCountry();
            else DrawPlay(repaint);
            Ui.Begin();

            if (Time.unscaledTime < messageUntil)
            {
                var style = White(18, TextAnchor.MiddleCenter);
                float wide = Ui.Size(style, message).x + 60f;
                var r = new Rect((Ui.Width - wide) / 2f, 108f, wide, 46f);
                GUI.Box(r, GUIContent.none, Ui.Dark);
                Ui.Label(r, message, style);
            }
            if (!repaint) return;
            panels.Clear();
            panels.AddRange(panelsBuilding);
        }

        private static GUIStyle White(int size, TextAnchor anchor = TextAnchor.MiddleLeft) =>
            new GUIStyle(Ui.Text) { fontSize = size, alignment = anchor, wordWrap = false, normal = { textColor = Color.white }, hover = { textColor = Color.white } };

        private static GUIStyle Coloured(GUIStyle from, Color color) => new GUIStyle(from) { normal = { textColor = color }, hover = { textColor = color } };

        private Rect Panel(Rect r, GUIStyle style = null)
        {
            GUI.Box(r, GUIContent.none, style ?? Ui.Panel);
            if (Event.current.type == EventType.Repaint) panelsBuilding.Add(Ui.Drawn(r));
            return r;
        }

        private Rect Dialog(string title, float width, float height, bool canClose)
        {
            Panel(new Rect(0, 0, Ui.Width, Ui.Height), Ui.Shade);
            var r = Panel(Ui.Middle(width, height));
            Ui.Label(new Rect(r.x + 28f, r.y + 20f, width - 120f, 36f), title, Ui.Title);
            if (canClose && Ui.Flat(new Rect(r.xMax - 60f, r.y + 14f, 44f, 44f), "close")) window = Window.None;
            return r;
        }

        private void DrawError()
        {
            var r = Dialog("Something went wrong", 620f, 220f, false);
            Ui.Label(new Rect(r.x + 28f, r.y + 70f, r.width - 56f, 60f), error, Ui.Text);
            if (!Ui.IconButton(new Rect(r.x + 28f, r.yMax - 66f, 180f, 44f), "check", "OK", true)) return;
            error = null;
            if (Map == null) GetComponent<MainMenu>().Open();
        }

        // ---------- Before the game: the year, how hard, the country ----------

        private void DrawYears()
        {
            float tall = Mathf.Min(746f, Ui.Height);
            var r = Dialog(whatIf ? "What if one country tried to conquer the world?" : "Which year do you want to go to?", 1396f, tall, false);
            if (Ui.IconButton(new Rect(r.xMax - 150f, r.y + 18f, 122f, 42f), "menu", "Menu")) { GetComponent<MainMenu>().Open(); return; }
            float y = r.y + 80f;
            var eras = History.Eras;
            const float wide = 436f;
            float high = (tall - 80f - 2f * 14f - 22f) / 3f;
            for (int i = 0; i < eras.Count; i++)
            {
                var box = new Rect(r.x + 28f + i % 3 * (wide + 16f), y + i / 3 * (high + 14f), wide, high);
                bool over = box.Contains(Event.current.mousePosition);
                Ui.Round(box, over ? new Color(0.2f, 0.45f, 1f, 0.16f) : new Color(0.1f, 0.2f, 0.5f, 0.06f));
                Ui.Label(new Rect(box.x + 18f, box.y + 12f, 120f, 50f), eras[i].Year.ToString(), Coloured(new GUIStyle(Ui.Title) { fontSize = 38 }, Ui.Accent));
                Ui.Label(new Rect(box.x + 126f, box.y + 20f, wide - 130f, 36f), eras[i].Title, new GUIStyle(Ui.Title) { fontSize = 21 });
                Ui.Label(new Rect(box.x + 18f, box.y + 70f, wide - 36f, high - 76f), eras[i].About, Ui.Text);
                if (GUI.Button(box, GUIContent.none, GUIStyle.none)) Load(eras[i]);
            }
            var last = new Rect(r.x + 28f + eras.Count % 3 * (wide + 16f), y + eras.Count / 3 * (high + 14f), wide, high);
            if (saved != null)
            {
                string who = "your country";
                var old = History.Eras.Find(x => x.Year == saved.year)?.Find(saved.player);
                if (old != null) who = old.Name;
                Ui.Label(new Rect(last.x + 4f, last.y + 6f, wide, 28f), "You still have a game as " + who + ", from " + saved.year + ".", Ui.Text);
                if (Ui.IconButton(new Rect(last.x, last.y + 40f, 300f, 52f), "play", "Go on with it", true)) Load(null);
                Ui.Label(new Rect(last.x + 4f, last.y + 102f, wide - 8f, 50f), "If you start a new game, it takes the place of this one.", Ui.Small);
            }
            else if (whatIf) Ui.Label(new Rect(last.x + 4f, last.y + 8f, wide - 8f, high - 10f), "Choose a year and then a country. It tries to conquer the whole world by itself, and the world fights back. You just watch!", Ui.Text);
            else Ui.Label(new Rect(last.x + 4f, last.y + 8f, wide - 8f, 110f), "The old borders follow today's provinces, so they are close to the real ones but not exact.", Ui.Small);
        }

        private void DrawLegends()
        {
            var r = Dialog("Who do you want to stand against?", 1120f, 760f, false);
            if (Ui.IconButton(new Rect(r.xMax - 150f, r.y + 18f, 122f, 42f), "menu", "Menu")) { GetComponent<MainMenu>().Open(); return; }
            Ui.Label(new Rect(r.x + 28f, r.y + 60f, 860f, 26f), "They conquered the world. You lead their biggest rival. Can you survive? This is very hard!", Ui.Text);
            const float wide = 524f, high = 258f;
            var all = Legend.All;
            for (int i = 0; i < all.Count; i++)
            {
                var l = all[i];
                var box = new Rect(r.x + 28f + i % 2 * (wide + 16f), r.y + 100f + i / 2 * (high + 14f), wide, high);
                bool over = box.Contains(Event.current.mousePosition);
                Ui.Round(box, over ? new Color(0.75f, 0.15f, 0.15f, 0.16f) : new Color(0.1f, 0.2f, 0.5f, 0.06f));
                Ui.Flag(new Vector2(box.x + 64f, box.y + 46f), 54f, FlagLibrary.Get(l.Era.Find(l.Nation).Flag ?? FlagOf(l.Nation)));
                Ui.Label(new Rect(box.x + 126f, box.y + 14f, wide - 140f, 36f), l.Name, new GUIStyle(Ui.Title) { fontSize = 25, wordWrap = false });
                Ui.Label(new Rect(box.x + 126f, box.y + 50f, wide - 140f, 28f), l.Era.YearText() + "     " + l.Era.Find(l.Nation).Name, Coloured(new GUIStyle(Ui.Text) { fontStyle = FontStyle.Bold, wordWrap = false }, Ui.Accent));
                Ui.Label(new Rect(box.x + 18f, box.y + 92f, wide - 36f, 78f), l.About, Ui.Text);
                Ui.Label(new Rect(box.x + 18f, box.y + 176f, wide - 36f, 28f), "You lead " + Legend.The(l.Era.Find(l.Rivals[0]).Name) + " or " + Legend.The(l.Era.Find(l.Rivals[1]).Name), new GUIStyle(Ui.Text) { fontStyle = FontStyle.Bold, wordWrap = false });
                Ui.Label(new Rect(box.x + 18f, box.y + 208f, wide - 190f, 26f), "Survive for " + LongTime(l.Last) + ".", Ui.Text);
                if (Beaten(l))
                {
                    Ui.Icon(new Rect(box.xMax - 128f, box.y + 206f, 26f, 26f), "star", new Color(0.95f, 0.7f, 0.1f));
                    Ui.Label(new Rect(box.xMax - 96f, box.y + 208f, 90f, 26f), "Beaten!", Coloured(Ui.Text, Good));
                }
                if (!GUI.Button(box, GUIContent.none, GUIStyle.none)) continue;
                legend = l;
                Load(l.Era);
            }
            float y = r.y + 100f + 2f * (high + 14f) + 14f;
            if (saved != null)
            {
                var old = Legend.Find(saved.legend);
                if (Ui.IconButton(new Rect(r.x + 28f, y, 300f, 52f), "play", "Go on with your game", true)) Load(null);
                Ui.Label(new Rect(r.x + 346f, y + 2f, 740f, 26f), "You lead " + Legend.The(old.Era.Find(saved.player).Name) + " against " + old.Name + ".", Ui.Text);
                Ui.Label(new Rect(r.x + 346f, y + 28f, 740f, 26f), "If you start a new game, it takes the place of this one.", Ui.Small);
            }
            else Ui.Label(new Rect(r.x + 28f, y + 4f, 1060f, 50f), "More legends will come later. The old borders follow today's provinces, and many small peoples are put together, so they are close to the real ones but not exact.", Ui.Small);
        }

        private static string FlagOf(string nation) => nation == "FRA" ? "fr" : nation == "RUS" ? "ru" : nation == "GBR" ? "gb" : "";

        /// <summary>"8 years and 3 months"</summary>
        private static string LongTime(int months)
        {
            int years = months / 12;
            string text = years == 0 ? "" : years + (years == 1 ? " year" : " years");
            if (months % 12 > 0 || years == 0) text += (years > 0 ? " and " : "") + Campaign.Months(months % 12);
            return text;
        }

        private void DrawChooseRival()
        {
            if (Event.current.type == EventType.Repaint) labels.Draw(cam);
            var top = Panel(new Rect(Ui.Width / 2f - 330f, 20f, 660f, 76f), Ui.Dark);
            Ui.Label(new Rect(top.x + 10f, top.y + 8f, top.width - 20f, 34f), era.YearText() + ": " + era.Title, White(24, TextAnchor.MiddleCenter));
            Ui.Label(new Rect(top.x + 10f, top.y + 42f, top.width - 20f, 26f), legend.Name + " leads " + Legend.The(Map.NationById(legend.Nation).Name) + ". Who are you?", White(15, TextAnchor.MiddleCenter));
            if (Ui.IconButton(new Rect(Panel(new Rect(20f, 20f, 190f, 60f)).x + 12f, 29f, 166f, 42f), "undo", "Other legend")) { NewGame(); ReadSave(); return; }

            var r = Panel(new Rect(Ui.Width / 2f - 480f, Ui.Height - 286f, 960f, 262f));
            for (int i = 0; i < 2; i++)
            {
                var nation = Map.NationById(legend.Rivals[i]);
                var box = new Rect(r.x + 20f + i * 468f, r.y + 18f, 452f, 156f);
                bool on = Selected == nation;
                Ui.Round(box, on ? new Color(0.2f, 0.45f, 1f, 0.22f) : new Color(0.1f, 0.2f, 0.5f, 0.06f));
                Ui.Flag(new Vector2(box.x + 56f, box.y + 40f), 42f, FlagLibrary.Get(nation.Flag));
                Ui.Label(new Rect(box.x + 110f, box.y + 8f, 336f, 34f), nation.Name, new GUIStyle(Ui.Title) { fontSize = 22, wordWrap = false });
                var p = era.Find(nation.Id);
                Ui.Label(new Rect(box.x + 110f, box.y + 44f, 336f, 26f), "Soldiers: " + Ui.Short(p.Army * 1000) + "     People: " + Ui.Short(nation.Population), Ui.Text);
                Ui.Label(new Rect(box.x + 16f, box.y + 84f, 420f, 66f), legend.RivalTips[i], Ui.Text);
                if (!GUI.Button(box, GUIContent.none, GUIStyle.none)) continue;
                Select(nation);
                LookAtBoth(nation, 100f, 290f);
            }
            string how = "Survive for " + LongTime(legend.Last) + ", or take " + legend.CapitalName + " and hold it. Time goes slowly here, and you can't make it faster.";
            if (Selected != null) how = LikeMore(era.Find(legend.Nation).Army * 1000, legend.Power[legend.RivalNumber(Selected.Id)]) + " " + how;
            Ui.Label(new Rect(r.x + 24f, r.y + 184f, 690f, 74f), how, Ui.Text);
            if (Selected == null || !Ui.IconButton(new Rect(r.xMax - 226f, r.y + 188f, 200f, 56f), "play", "Start", true)) return;
            Paint(Selected, RivalColor);
            Map.SyncGrid();
            var game = new Campaign(Map, era, Difficulty.Normal, 0, legend);
            game.ChoosePlayer(Selected);
            StartWith(game);
            paused = false;
            window = Window.Help;
        }

        // "Napoleon has 600k soldiers, but with him in command they fight like 2m."
        private string LikeMore(double soldiers, float times)
        {
            double step = Math.Pow(10, Math.Max(0, Math.Floor(Math.Log10(Math.Max(1, soldiers * times))) - 1)); // 130,000, not 130,217
            return legend.Name + " has " + Ui.Short(soldiers) + " soldiers" + (times < 1.15f ? "." : ", and with him in command they fight like " + Ui.Short(Math.Round(soldiers * times / step) * step) + ".");
        }

        private void DrawCapital()
        {
            if (Game.Foe.Dead || !labels.OnScreen(cam, legend.Capital, out Vector2 p)) return;
            Ui.Icon(new Rect(p.x - 24f, p.y - 24f, 48f, 48f), "glow", new Color(0f, 0f, 0f, 0.7f));
            Ui.Icon(new Rect(p.x - 13f, p.y - 13f, 26f, 26f), "star", new Color(1f, 0.8f, 0.25f));
            Ui.MapText(new Rect(p.x - 80f, p.y + 12f, 160f, 24f), legend.CapitalName, 16, 1f, new Color(1f, 0.9f, 0.6f));
        }

        private void Load(Era next)
        {
            loadEra = next;
            loadAt = Time.unscaledTime + 0.05f;
        }

        private void DrawChooseCountry()
        {
            if (legend != null) { DrawChooseRival(); return; }
            if (Event.current.type == EventType.Repaint) labels.Draw(cam);
            var top = Panel(new Rect(Ui.Width / 2f - 330f, 20f, 660f, 76f), Ui.Dark);
            Ui.Label(new Rect(top.x + 10f, top.y + 8f, top.width - 20f, 34f), era.Year + ": " + era.Title, White(24, TextAnchor.MiddleCenter));
            Ui.Label(new Rect(top.x + 10f, top.y + 42f, top.width - 20f, 26f), whatIf ? "Click the country that will try to conquer the world." : "Click the country you want to lead. Drag to move, scroll to zoom.", White(15, TextAnchor.MiddleCenter));
            if (Ui.IconButton(new Rect(Panel(new Rect(20f, 20f, 170f, 60f)).x + 12f, 29f, 146f, 42f), "undo", "Other year")) { NewGame(); ReadSave(); return; }

            float high = Selected != null ? 238f : 146f;
            var r = Panel(new Rect(Ui.Width / 2f - 430f, Ui.Height - high - 24f, 860f, high));
            float x = r.x + 26f, y = r.y + 18f;
            Ui.Label(new Rect(x, y + 8f, 160f, 28f), whatIf ? "Who leads it?" : "How hard?", Ui.Text);
            for (int i = 0; i < 3; i++)
            {
                if (!whatIf && Ui.IconButton(new Rect(x + 120f + i * 150f, y, 140f, 42f), null, Levels[i], (int)difficulty == i)) difficulty = (Difficulty)i;
                if (whatIf && Ui.IconButton(new Rect(x + 150f + i * 190f, y, 180f, 42f), null, Leaders[i], leader == i)) leader = i;
            }
            Ui.Label(new Rect(x, y + 52f, r.width - 52f, 26f), whatIf ? LeaderTips[leader] : LevelTips[(int)difficulty], Ui.Small);
            Ui.Fill(new Rect(x, y + 84f, r.width - 52f, 1.5f), new Color(0f, 0f, 0f, 0.12f));
            y += 98f;
            if (Selected == null)
            {
                Ui.Label(new Rect(x, y - 2f, r.width - 52f, 34f), "Now click a country on the map.", Ui.Centre);
                return;
            }
            float left = x;
            if (Ui.Flag(new Vector2(x + 52f, y + 46f), 62f, FlagLibrary.Get(Selected.Flag))) left += 128f;
            Ui.Label(new Rect(left, y, 420f, 36f), Selected.Name, Ui.Title);
            var p = era.Find(Selected.Id);
            int strength = Campaign.StrengthOf(era, Selected);
            double army = p != null && p.Army > 0 ? p.Army * 1000 : Selected.Population * 0.003 + Selected.GdpMillions * 0.4;
            Ui.Label(new Rect(left, y + 36f, 460f, 26f), "People: " + Ui.Short(Selected.Population) + "     Soldiers: " + Ui.Short(Math.Max(400, army)), Ui.Text);
            Ui.Label(new Rect(left, y + 62f, 460f, 26f), "Money it makes in a year: " + Cash(Selected.GdpMillions) + "     Strength: " + strength, Ui.Text);
            if (!Ui.IconButton(new Rect(r.xMax - 226f, y + 20f, 200f, 56f), "play", "Start", true)) return;
            Map.SyncGrid();
            var game = whatIf ? new Campaign(Map, era, Difficulty.Normal, 0, null, leader) : new Campaign(Map, era, difficulty);
            game.ChoosePlayer(Selected);
            StartWith(game);
            paused = false;
            if (whatIf) follow = true; else window = Window.Help;
        }

        /// <summary>Money as people read it. The game counts in millions.</summary>
        private static string Cash(double millions) => (millions < 0 ? "-$" : "$") + Ui.Short(Math.Round(Math.Abs(millions) * 1e6));

        private static string Percent(float part) => (part * 100f).ToString(part < 0.01f ? "0.00" : "0.0", CultureInfo.InvariantCulture) + "%";

        // ---------- The game ----------

        private void DrawPlay(bool repaint)
        {
            if (repaint)
            {
                labels.Draw(cam);
                DrawBuildings();
                if (legend != null) DrawCapital();
                foreach (var war in Game.Wars)
                {
                    var me = war.Find(Game.Player.Nation);
                    bool flip = me != null && me.Side == 0;
                    if (cam.orthographicSize < 75f) WarDrawing.Draw(war, labels, cam, flip ? Ours : Theirs, flip ? Theirs : Ours, ZoomedIn);
                }
            }
            bool covered = window != Window.None || Game.Questions.Count > 0 || Game.Ending != null;
            if (covered && !repaint) GUI.enabled = false; // what lies behind an open window can be seen but not clicked
            DrawTop();
            DrawNews();
            DrawBar();
            if (placing != null) DrawPlacing();
            else if (Selected != null && whatIf) DrawFacts(Game.Of(Selected));
            else if (Selected != null && Selected != Game.Player.Nation) DrawCard(Game.Of(Selected));
            GUI.enabled = true;
            if (Game == null || !covered) return;
            if (Game.Ending != null) DrawEnding();
            else if (Game.Questions.Count > 0) DrawQuestion(Game.Questions[0]);
            else if (window == Window.Build) DrawBuild();
            else if (window == Window.Money) DrawMoney();
            else if (window == Window.People) DrawPeople();
            else if (window == Window.Army) DrawArmy();
            else if (window == Window.World) DrawWorld();
            else if (window == Window.Help) DrawHelp();
        }

        private void DrawBuildings()
        {
            float perDegree = Screen.height / (2f * cam.orthographicSize) / Ui.Scale;
            float size = Mathf.Clamp(perDegree * 1.1f, 0f, 30f);
            foreach (var b in Game.Buildings)
            {
                if (whatIf && perDegree < 42f) break;
                bool mine = !whatIf && Map.NationAt(b.At) == Game.Player.Nation;
                if (perDegree < (mine ? 7.5f : 42f) || !labels.OnScreen(cam, b.At, out Vector2 p)) continue;
                float s = Mathf.Max(size, 17f);
                Ui.Icon(new Rect(p.x - s / 2f - 2f, p.y - s / 2f - 2f, s + 4f, s + 4f), "dot", new Color(0f, 0f, 0f, 0.65f));
                Ui.Icon(new Rect(p.x - s / 2f, p.y - s / 2f, s, s), "dot", mine ? Color.white : new Color(0.86f, 0.87f, 0.9f));
                float i = s * 0.62f;
                Ui.Icon(new Rect(p.x - i / 2f, p.y - i / 2f, i, i), BuildIcons[(int)b.Kind], b.Kind == Build.Bank ? new Color(0.12f, 0.45f, 0.2f) : b.Kind == Build.Base ? new Color(0.25f, 0.27f, 0.32f) : Bad);
            }
        }

        private void DrawTop()
        {
            var p = Game.Player;
            var name = White(20);
            name.fontStyle = FontStyle.Bold;
            float wide = Mathf.Max(170f, Ui.Size(name, p.Name).x);
            var r = Panel(new Rect(20f, 20f, wide + 104f, 64f), Ui.Dark);
            if (!Ui.Flag(new Vector2(r.x + 44f, r.center.y), 30f, FlagLibrary.Get(p.Nation.Flag))) Ui.Icon(new Rect(r.x + 28f, r.center.y - 15f, 30f, 30f), "globe", Color.white);
            Ui.Label(new Rect(r.x + 84f, r.y + 8f, wide + 10f, 28f), p.Name, name);
            Ui.Label(new Rect(r.x + 84f, r.y + 34f, wide + 10f, 24f), Game.Date, White(15));
            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) FlyTo(p.Nation);

            if (whatIf) { DrawDream(r.xMax); return; }
            double gain = Game.Income(p, p.Tax) - Game.Costs(p);
            const float each = 238f;
            var bar = Panel(new Rect(Mathf.Max(r.xMax + 16f, Ui.Width / 2f - each * 2f), 20f, each * 4f, 64f));
            Number(new Rect(bar.x, bar.y, each, 64f), "coin", Cash(p.Money), (gain >= 0 ? "+" : "") + Cash(gain) + " a month", p.Money < 0 ? Bad : Ui.Ink, gain < 0 ? Bad : Good, Window.Money);
            Number(new Rect(bar.x + each, bar.y, each, 64f), "swords", Ui.Short(p.Troops), "soldiers, strength " + p.Strength, Ui.Ink, Ui.Soft, Window.Army);
            string feel = p.Mood < 15f ? "furious!" : p.Mood < 30f ? "angry" : p.Mood < 48f ? "not happy" : p.Mood < 70f ? "fine" : "happy";
            Number(new Rect(bar.x + each * 2f, bar.y, each, 64f), "people", Mathf.RoundToInt(p.Mood) + " / 100", "your people are " + feel, p.Mood < 30f ? Bad : Ui.Ink, p.Mood < 30f ? Bad : Ui.Soft, Window.People);
            if (legend != null)
            {
                int left = Game.MonthsLeft;
                float home = Game.HomeLeft;
                Number(new Rect(bar.x + each * 3f, bar.y, each, 64f), "clock", left >= 12 ? left / 12 + " y " + left % 12 + " m left" : left > 0 ? Campaign.Months(left) + " left" : "You survived!",
                       home < 1f ? "you hold " + Mathf.RoundToInt(home * 100f) + "% of your land" : "survive, or take " + legend.CapitalName, Ui.Ink, home < 0.5f ? Bad : Ui.Soft, Window.World);
            }
            else Number(new Rect(bar.x + each * 3f, bar.y, each, 64f), "globe", Percent(Game.PlayerShare) + " of the world", "you win at " + Mathf.RoundToInt(Game.Goal * 100f) + "%", Ui.Ink, Ui.Soft, Window.World);
        }

        private void DrawDream(float left)
        {
            var p = Game.Player;
            const float each = 268f;
            var bar = Panel(new Rect(Mathf.Max(left + 16f, Ui.Width / 2f - each * 1.5f), 20f, each * 3f + 30f, 64f));
            float grown = Game.PlayerShare / Mathf.Max(0.0001f, Game.StartShare);
            Number(new Rect(bar.x, bar.y, each, 64f), "globe", Percent(Game.PlayerShare) + " of the world", "at the start: " + Percent(Game.StartShare), grown > 1.02f ? Good : grown < 0.98f ? Bad : Ui.Ink, Ui.Soft, Window.World);
            Number(new Rect(bar.x + each, bar.y, each, 64f), "swords", Ui.Short(p.Troops), "soldiers, strength " + p.Strength, Ui.Ink, Ui.Soft, Window.World);
            int enemies = Game.Realms.FindAll(x => !x.Dead && Game.AreEnemies(p, x)).Count, left_ = Mathf.Max(0, Campaign.WhatIfYears * 12 - Game.Month);
            Number(new Rect(bar.x + each * 2f, bar.y, each + 30f, 64f), "clock", enemies == 0 ? "At peace" : enemies == 1 ? "At war with 1 country" : "At war with " + enemies + " countries", (left_ + 11) / 12 + " years left", enemies > 0 ? Bad : Ui.Ink, Ui.Soft, Window.World);
        }

        // In "What if?" you can look at a country, but you can't tell it what to do.
        private void DrawFacts(Realm n)
        {
            var me = Game.Player;
            var r = Panel(new Rect(Ui.Width / 2f - 400f, Ui.Height - 190f, 800f, 76f));
            float x = r.x + 22f;
            if (Ui.Flag(new Vector2(x + 34f, r.y + 37f), 40f, FlagLibrary.Get(n.Nation.Flag))) x += 88f;
            bool friend = Game.AreFriends(me, n), enemy = Game.AreEnemies(me, n);
            Ui.Label(new Rect(x, r.y + 8f, r.xMax - x - 60f, 32f), n.Name, new GUIStyle(Ui.Title) { fontSize = 22, wordWrap = false });
            string state = enemy ? "Enemy" : friend ? "Ally" : Game.AtWar(n) ? "At war" : "At peace";
            Ui.Label(new Rect(x, r.y + 41f, r.xMax - x - 20f, 24f),
                      state + "     Soldiers: " + Ui.Short(n.Troops) + "     Strength: " + n.Strength + "     People: " + Ui.Short(n.Nation.Population),
                      Coloured(new GUIStyle(Ui.Small) { fontSize = 15, wordWrap = false }, enemy ? Bad : friend ? Good : Ui.Soft));
            if (Ui.Flat(new Rect(r.xMax - 52f, r.y + 8f, 42f, 42f), "close")) Select(null);
        }

        private void Number(Rect r, string icon, string big, string small, Color bigColor, Color smallColor, Window opens)
        {
            if (GUI.enabled && r.Contains(Event.current.mousePosition)) Ui.Round(new Rect(r.x + 5f, r.y + 5f, r.width - 10f, r.height - 10f), new Color(0f, 0f, 0f, 0.06f));
            Ui.Icon(new Rect(r.x + 16f, r.center.y - 14f, 28f, 28f), icon, Ui.Ink);
            Ui.Label(new Rect(r.x + 54f, r.y + 8f, r.width - 56f, 28f), big, Coloured(new GUIStyle(Ui.Text) { fontStyle = FontStyle.Bold, fontSize = 18, wordWrap = false }, bigColor));
            Ui.Label(new Rect(r.x + 54f, r.y + 34f, r.width - 56f, 22f), small, Coloured(new GUIStyle(Ui.Small) { wordWrap = false }, smallColor));
            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) window = opens;
        }

        private void DrawNews()
        {
            int lines = Mathf.Min(6, log.Count);
            if (lines == 0 && saveError == null) return;
            var style = new GUIStyle(White(14)) { wordWrap = true, alignment = TextAnchor.UpperLeft };
            float height = 18f;
            for (int i = log.Count - lines; i < log.Count; i++) height += Ui.HeightOf(style, log[i], 296f) + 5f;
            var r = new Rect(Ui.Width - 340f, 100f, 320f, height);
            GUI.Box(r, GUIContent.none, Ui.Dark); // the map under the news can still be clicked
            float y = r.y + 10f;
            for (int i = log.Count - lines; i < log.Count; i++)
            {
                float h = Ui.HeightOf(style, log[i], 296f);
                if (log[i].Contains(Game.Player.Name) || log[i].StartsWith("You")) Ui.Fill(new Rect(r.x + 6f, y + 2f, 3f, h - 4f), new Color(1f, 0.8f, 0.25f));
                Ui.Label(new Rect(r.x + 14f, y, 296f, h), log[i], style);
                y += h + 5f;
            }
            if (saveError != null) Ui.Label(new Rect(r.x, r.yMax + 4f, 320f, 44f), saveError, Coloured(Ui.Small, Bad));
        }

        private void DrawBar()
        {
            const float b = 88f;
            int buttons = whatIf ? 8 : legend != null ? 10 : 11; // in Face the Legends time can't go faster
            var r = Panel(new Rect(Ui.Width / 2f - b * buttons / 2f - 12f, Ui.Height - 102f, b * buttons + 24f, 84f));
            float x = r.x + 12f;
            bool Button(string icon, string text, bool on)
            {
                x += b;
                return Ui.BarButton(new Rect(x - b + 2f, r.y + 8f, b - 4f, r.height - 16f), icon, text, on);
            }
            if (Button("menu", "Menu", false)) { GetComponent<MainMenu>().Open(); return; }
            if (whatIf)
            {
                if (Button("globe", "World", window == Window.World)) Toggle(Window.World);
                if (Button("find", "Follow", follow)) { follow = !follow; lookAgain = 0f; }
                if (Button("moon", "Night", EarthBackdrop.Night)) EarthBackdrop.Night = !EarthBackdrop.Night;
                if (Button("movie", "Movie", false)) SoonMovie();
                if (Button(paused ? "play" : "pause", paused ? "Go on" : "Pause", paused)) paused = !paused;
                if (Button("speed", Speeds[speed] + "x", false)) speed = (speed + 1) % Speeds.Length;
                if (Button("reset", "Again", false)) NewGame();
                return;
            }
            if (Button("bank", "Build", window == Window.Build)) Toggle(Window.Build);
            if (Button("coin", "Money", window == Window.Money)) Toggle(Window.Money);
            if (Button("people", "People", window == Window.People)) Toggle(Window.People);
            if (Button("swords", "Army", window == Window.Army)) Toggle(Window.Army);
            if (Button("globe", "World", window == Window.World)) Toggle(Window.World);
            if (Button("movie", "Movie", false)) SoonMovie();
            if (Button("moon", "Night", EarthBackdrop.Night)) EarthBackdrop.Night = !EarthBackdrop.Night;
            if (Button("help", "Help", window == Window.Help)) Toggle(Window.Help);
            if (Button(paused ? "play" : "pause", paused ? "Go on" : "Pause", paused)) paused = !paused;
            if (legend == null && Button("speed", Speeds[speed] + "x", false)) speed = (speed + 1) % Speeds.Length;
        }

        private void SoonMovie() => movieAt = Time.unscaledTime + 0.05f; // one frame later, so that the message can be seen

        private void Toggle(Window w)
        {
            window = window == w ? Window.None : w;
            placing = null;
            scroll = Vector2.zero;
        }

        private void DrawPlacing()
        {
            var r = Panel(new Rect(Ui.Width / 2f - 320f, Ui.Height - 178f, 640f, 62f));
            Ui.Label(new Rect(r.x + 22f, r.y + 18f, 440f, 28f), "Click a place in your country for the " + BuildNames[(int)placing.Value].ToLowerInvariant() + ".", Ui.Text);
            if (Ui.IconButton(new Rect(r.xMax - 140f, r.y + 10f, 122f, 42f), "close", "Cancel")) placing = null;
        }

        private void DrawCard(Realm n)
        {
            var me = Game.Player;
            var r = Panel(new Rect(Ui.Width / 2f - 400f, Ui.Height - 246f, 800f, 132f));
            float x = r.x + 22f;
            if (Ui.Flag(new Vector2(x + 34f, r.y + 36f), 40f, FlagLibrary.Get(n.Nation.Flag))) x += 88f;
            bool friend = Game.AreFriends(me, n), enemy = Game.AreEnemies(me, n);
            Ui.Label(new Rect(x, r.y + 10f, r.xMax - x - 60f, 32f), n.Name, new GUIStyle(Ui.Title) { fontSize = 22, wordWrap = false });
            string state = enemy ? "At war with you" : friend ? "Your ally" : Game.AtWar(n) ? "Fighting another war" : "At peace";
            float feeling = Game.Feeling(me, n);
            string likes = enemy ? "" : friend ? feeling > 70f ? ", very loyal" : feeling > 45f ? ", loyal" : ", may betray you" : feeling > 35f ? ", likes you" : feeling < -35f ? ", hates you" : "";
            Ui.Label(new Rect(x, r.y + 42f, r.xMax - x - 20f, 24f),
                      state + likes + "     Soldiers: " + Ui.Short(n.Troops) + "     Strength: " + n.Strength + "     People: " + Ui.Short(n.Nation.Population),
                      Coloured(new GUIStyle(Ui.Small) { fontSize = 15, wordWrap = false }, enemy ? Bad : friend ? Good : Ui.Soft));
            if (Ui.Flat(new Rect(r.xMax - 52f, r.y + 8f, 42f, 42f), "close")) { Select(null); return; }

            float w = (r.width - 44f - 24f) / 3f, y = r.y + 76f;
            Rect Spot(int i) => new Rect(r.x + 22f + i * (w + 12f), y, w, 42f);
            if (n == Game.Foe)
            {
                string no = Game.WhyNoWar(me, n);
                if (!enemy && Ui.IconButton(Spot(0), "swords", "Declare war"))
                {
                    if (no != null) Say(no);
                    else AskWar(n, false);
                }
                Ui.Label(new Rect(enemy ? Spot(0).x : Spot(1).x, y + 2f, enemy ? w * 3f : w * 2f + 12f, 40f), LikeMore(n.Troops, n.Lead) + " He never makes peace. Survive, or take " + legend.CapitalName + "!", Ui.Small);
                return;
            }
            if (enemy && Game.Foe != null && Game.AreEnemies(me, Game.Foe))
            {
                Ui.Label(new Rect(r.x + 22f, y + 2f, r.width - 44f, 40f), "They fight for " + legend.Name + ", and he never makes peace.", Ui.Small);
                return;
            }
            if (enemy)
            {
                if (!Game.CanAsk(me)) Ui.Label(Spot(0), "Ask again in " + Campaign.Months(me.AskAgain - Game.Month), Ui.SmallCentre);
                else if (Ui.IconButton(Spot(0), "flag", "Ask for peace (" + Mathf.RoundToInt(Game.PeaceChance(me) * 100f) + "%)", true))
                {
                    Say(Game.AskForPeace() ? "Peace!" : "They said no.");
                    paused = false;
                }
                Ui.Label(new Rect(Spot(1).x, y + 2f, w * 2f + 12f, 40f), "Both sides keep the land they hold now.", Ui.Small);
                return;
            }
            string why = Game.WhyNoWar(me, n);
            if (Ui.IconButton(Spot(0), "swords", friend ? "Betray them" : "Declare war"))
            {
                if (why != null) Say(why);
                else AskWar(n, friend);
            }
            if (friend) { if (Ui.IconButton(Spot(1), "close", "End the alliance")) Game.EndFriendship(me, n); }
            else if (n.Tiny) Ui.Label(Spot(1), "Too small to be an ally", Ui.SmallCentre);
            else if (Game.FollowsLegend(n)) Ui.Label(Spot(1), "Marches with " + legend.Name, Ui.SmallCentre);
            else if (!Game.CanAsk(n)) Ui.Label(Spot(1), "Ask again in " + Campaign.Months(n.AskAgain - Game.Month), Ui.SmallCentre);
            else if (Ui.IconButton(Spot(1), "people", "Be allies (" + Mathf.RoundToInt(Game.FriendChance(me, n) * 100f) + "%)"))
                Say(Game.AskToBeFriends(n) ? n.Name + " is your ally now!" : n.Name + " said no. A gift may help.");
            if (Ui.IconButton(Spot(2), "coin", "Gift " + Cash(Game.GiftPrice(n))))
                Say(Game.Gift(me, n) ? n.Name + " is happy with your gift." : "You don't have enough money.");
        }

        private void AskWar(Realm n, bool friend)
        {
            var helpers = Game.FriendsOf(n);
            string text = n.Name + " has " + Ui.Short(n.Troops) + " soldiers. You have " + Ui.Short(Game.Player.Troops) + ". A war costs money, and your people get tired of it.";
            if (helpers.Count > 0) text += " Its allies may help: " + string.Join(", ", helpers.GetRange(0, Mathf.Min(4, helpers.Count)).ConvertAll(f => f.Name)) + (helpers.Count > 4 ? " and more." : ".");
            if (friend) text += " They trust you, and everybody will remember this.";
            Game.Questions.Add(new Question { Title = friend ? "Betray " + n.Name + "?" : "War with " + n.Name + "?", Flag = n.Nation, Text = text, Yes = "Attack!", No = "Not now", OnYes = () => { Game.DeclareWar(Game.Player, n); Select(null); paused = false; } });
        }

        // ---------- Windows ----------

        private void DrawBuild()
        {
            var r = Dialog("Build", 760f, 440f, true);
            var p = Game.Player;
            Ui.Label(new Rect(r.x + 28f, r.y + 58f, 600f, 26f), "You have " + Cash(p.Money) + ". Spend it wisely!", Ui.Text);
            int[] count = { p.Banks, p.Bases, p.Hospitals };
            for (int i = 0; i < 3; i++)
            {
                var row = new Rect(r.x + 24f, r.y + 100f + i * 106f, r.width - 48f, 94f);
                Ui.Round(row, new Color(0.1f, 0.2f, 0.5f, 0.05f));
                Ui.Icon(new Rect(row.x + 18f, row.center.y - 22f, 44f, 44f), BuildIcons[i], Ui.Ink);
                Ui.Label(new Rect(row.x + 82f, row.y + 14f, 380f, 30f), BuildNames[i] + "   (you have " + count[i] + ")", new GUIStyle(Ui.Title) { fontSize = 19 });
                string more = i == 0 ? " About " + Cash(Campaign.BankPays(p)) + " a month." : "";
                Ui.Label(new Rect(row.x + 82f, row.y + 42f, 400f, 46f), BuildTips[i] + more, Ui.Small);
                double price = Game.Price(p, (Build)i);
                GUI.enabled = p.Money >= price;
                if (Ui.IconButton(new Rect(row.xMax - 212f, row.center.y - 24f, 196f, 48f), "plus", Cash(price), p.Money >= price))
                {
                    placing = (Build)i;
                    window = Window.None;
                    FlyTo(p.Nation);
                }
                GUI.enabled = true;
            }
        }

        private void DrawMoney()
        {
            var r = Dialog("Money", 620f, 412f, true);
            var p = Game.Player;
            float x = r.x + 28f, y = r.y + 70f, w = r.width - 56f;
            Ui.Label(new Rect(x, y, w, 26f), "How much tax do your people pay?", Ui.Text);
            string[] taxes = { "Low", "Normal", "High" };
            for (int i = 0; i < 3; i++)
                if (Ui.IconButton(new Rect(x + i * (w + 10f) / 3f, y + 32f, (w - 20f) / 3f, 44f), null, taxes[i], (int)p.Tax == i)) { p.Tax = (Tax)i; changed = true; }
            Ui.Label(new Rect(x, y + 82f, w, 24f), p.Tax == Tax.Low ? "Less money, but happy people." : p.Tax == Tax.High ? "Lots of money, but the people get angry." : "The people think this is fair.", Ui.Small);
            y += 122f;
            double income = Game.Income(p, p.Tax), costs = Game.Costs(p);
            Line(x, ref y, w, "Taxes and banks (" + p.Banks + ") every month", "+" + Cash(income), Good);
            Line(x, ref y, w, Game.AtWar(p) ? "Army and buildings, and war is expensive" : "Army and buildings", "-" + Cash(costs), Bad);
            Line(x, ref y, w, "Left over every month", (income >= costs ? "+" : "") + Cash(income - costs), income >= costs ? Good : Bad);
            y += 12f;
            Line(x, ref y, w, "You have", Cash(p.Money), p.Money < 0 ? Bad : Ui.Ink);
            string warning = "You can borrow up to " + Cash(-Game.DebtLimit(p)) + ". If you owe more, you go bankrupt.";
            if (income < costs)
            {
                double months = (p.Money - Game.DebtLimit(p)) / (costs - income);
                warning += " At this speed that is in " + Campaign.Months(Math.Max(1, (int)months)) + "!";
            }
            Ui.Label(new Rect(x, y + 4f, w, 48f), warning, Coloured(Ui.Small, income < costs || p.Money < 0 ? Bad : Ui.Soft));
        }

        private static void Line(float x, ref float y, float w, string text, string value, Color color)
        {
            Ui.Label(new Rect(x, y, w - 180f, 28f), text, Ui.Text);
            Ui.Label(new Rect(x + w - 190f, y, 190f, 28f), value, Coloured(new GUIStyle(Ui.Text) { alignment = TextAnchor.UpperRight, fontStyle = FontStyle.Bold }, color));
            y += 34f;
        }

        private void DrawPeople()
        {
            var r = Dialog("Your people", 560f, 440f, true);
            var p = Game.Player;
            float x = r.x + 28f, y = r.y + 72f, w = r.width - 56f;
            var bar = new Rect(x, y, w, 22f);
            Ui.Round(bar, new Color(0f, 0f, 0f, 0.12f));
            Color color = p.Mood < 30f ? Bad : p.Mood < 48f ? new Color(0.93f, 0.6f, 0.1f) : Good;
            if (p.Mood > 4f) Ui.Round(new Rect(bar.x, bar.y, bar.width * p.Mood / 100f, bar.height), color);
            var why = new List<string>();
            float goal = Game.MoodGoal(p, why);
            Ui.Label(new Rect(x, y + 30f, w, 26f), "Happy: " + Mathf.RoundToInt(p.Mood) + " of 100, going to " + Mathf.RoundToInt(goal), Ui.Text);
            y += 70f;
            foreach (string line in why)
            {
                Ui.Label(new Rect(x, y, w, 26f), line, Coloured(Ui.Text, line[0] == '-' ? Bad : Good));
                y += 27f;
            }
            if (why.Count == 0) Ui.Label(new Rect(x, y, w, 26f), "Nothing special makes them happy or angry.", Ui.Text);
            Ui.Label(new Rect(x, r.yMax - 84f, w, 66f), "Angry people work less, so you earn less. If they stay furious for too long, they throw you out! Low taxes, hospitals and peace make them happy.", Ui.Small);
        }

        private string landText;
        private int landMonth;
        private bool landWar;
        private WarStrategy landWay, landBest;

        private void DrawArmy()
        {
            bool land = legend == null; // in Face the Legends the land makes no difference
            var r = Dialog("Army", 680f, land ? 584f : 444f, true);
            var p = Game.Player;
            float x = r.x + 28f, y = r.y + 66f, w = r.width - 56f;
            Ui.Label(new Rect(x, y, w, 26f), "Soldiers: " + Ui.Short(p.Troops) + " of at most " + Ui.Short(Campaign.MostTroops(p)) + "     Strength: " + p.Strength + " of 100", Ui.Text);
            Ui.Label(new Rect(x, y + 26f, w, 24f), "Soldiers cost money every month. Military bases make room for more.", Ui.Small);
            y += 62f;
            double more = Math.Min(Game.RecruitCount(p), Campaign.MostTroops(p) - p.Troops);
            if (Choice(x, ref y, w, "plus", "Get " + Ui.Short(Math.Max(0, more)) + " soldiers", Cash(Game.RecruitPrice(p)), more >= 1 && p.Money >= Game.RecruitPrice(p))) Game.Recruit(p);
            if (Choice(x, ref y, w, "star", "Train them: strength +2", p.Training >= 40 || p.Strength >= 100 ? "Best" : Cash(Game.TrainPrice(p)), p.Money >= Game.TrainPrice(p) && p.Training < 40 && p.Strength < 100)) Game.Train(p);
            if (Choice(x, ref y, w, "hand", "Send some soldiers home", "Free", Game.CanSendHome(p))) Game.SendHome(p);
            y += 10f;
            Ui.Label(new Rect(x, y, w, 26f), "How do they fight?", Ui.Text);
            y += 30f;
            for (int i = 0; i < 6; i++)
            {
                var b = new Rect(x + i % 3 * (w + 8f) / 3f, y + i / 3 * 48f, (w - 16f) / 3f, 42f);
                if (Ui.IconButton(b, null, Ways.Names[i], (int)p.Strategy == i)) p.Strategy = (WarStrategy)i;
            }
            if (!land) return;
            y += 104f;
            Ui.Label(new Rect(x, y, w, 24f), Ways.Tips[(int)p.Strategy], Ui.Small);
            Ui.Label(new Rect(x, y + 24f, w, 24f), Ways.LandTips[(int)p.Strategy], Ui.Small);
            if (landText == null || landMonth != Game.Month || landWay != p.Strategy || landWar != Game.AtWar(p))
            {
                landMonth = Game.Month;
                landWay = p.Strategy;
                landWar = Game.AtWar(p);
                landText = (landWar ? "Where you fight: " : "Your country: ") + Ways.Describe(Game.LandOf(p));
                landBest = Game.BestWay(p);
            }
            Ui.Label(new Rect(x, y + 60f, w, 26f), landText, Ui.Text);
            Ui.Label(new Rect(x, y + 88f, w, 26f), "Best way to fight here: " + Ways.Names[(int)landBest], Coloured(Ui.Text, landBest == p.Strategy ? Good : Ui.Accent));
        }

        private static bool Choice(float x, ref float y, float w, string icon, string text, string price, bool can)
        {
            Ui.Icon(new Rect(x + 6f, y + 8f, 28f, 28f), icon, Ui.Ink);
            Ui.Label(new Rect(x + 50f, y + 10f, w - 250f, 28f), text, Ui.Text);
            GUI.enabled = can;
            bool pressed = Ui.IconButton(new Rect(x + w - 190f, y, 190f, 44f), null, price, can);
            GUI.enabled = true;
            y += 54f;
            return pressed;
        }

        private void DrawWorld()
        {
            var r = Dialog("The world", 760f, Mathf.Min(700f, Ui.Height - 40f), true);
            var p = Game.Player;
            float x = r.x + 28f, w = r.width - 56f;
            if (whatIf) Ui.Label(new Rect(x, r.y + 58f, w, 26f), p.Name + " holds " + Percent(Game.PlayerShare) + " of the world's land.", Ui.Text);
            else Ui.Label(new Rect(x, r.y + 58f, w, 26f), "You hold " + Percent(Game.PlayerShare) + " of the world's land. " + (legend == null ? "You win at " + Mathf.RoundToInt(Game.Goal * 100f) + "%."
                : legend.Name + " holds " + Percent(Game.ShareOfWorld(Game.Foe)) + "."), Ui.Text);
            float top = r.y + 96f;
            if (legend != null)
            {
                Ui.Label(new Rect(x, r.y + 84f, w, 24f), "You lose when only a fifth of " + HomeName + " is left.", Ui.Small);
                top += 20f;
            }

            var rows = new List<(string text, Realm realm, Color color)> { (whatIf ? "Its allies" : "Your allies", null, Good) };
            foreach (var f in Game.FriendsOf(p)) rows.Add((f.Name, f, Ui.Ink));
            if (rows.Count == 1) rows.Add((whatIf ? "Nobody" : "Nobody yet. Click a country on the map to ask.", null, Ui.Soft));
            foreach (var war in Game.Wars)
            {
                rows.Add(("War, month " + Mathf.Max(1, (int)(war.Clock / Game.MonthSeconds)), null, Bad));
                for (int side = 0; side < 2; side++)
                {
                    foreach (var f in war.Fighters)
                        if (f.Side == side) rows.Add((f.Nation.Name + (f.Out ? " (beaten)" : ", " + Ui.Short(f.Active + f.Reserve) + " soldiers"), Game.Of(f.Nation), f.Out ? Ui.Soft : Ui.Ink));
                    if (side == 0) rows.Add(("against", null, Ui.Soft));
                }
            }
            rows.Add(("Biggest armies", null, Ui.Accent));
            var big = Game.Realms.FindAll(q => !q.Dead);
            big.Sort((a, b) => b.Troops.CompareTo(a.Troops));
            for (int i = 0; i < Mathf.Min(10, big.Count); i++) rows.Add((i + 1 + ". " + big[i].Name + ", " + Ui.Short(big[i].Troops) + " soldiers, strength " + big[i].Strength, big[i], Ui.Ink));

            var view = new Rect(x, top, w, r.yMax - 20f - top);
            scroll = GUI.BeginScrollView(view, scroll, new Rect(0, 0, w - 20f, rows.Count * 34f));
            for (int i = 0; i < rows.Count; i++)
            {
                var row = new Rect(0, i * 34f, w - 20f, 32f);
                bool title = rows[i].realm == null;
                if (!title) Ui.Flag(new Vector2(row.x + 26f, row.center.y), 20f, FlagLibrary.Get(rows[i].realm.Nation.Flag));
                var style = Coloured(new GUIStyle(Ui.Text) { wordWrap = false, fontStyle = title ? FontStyle.Bold : FontStyle.Normal }, rows[i].color);
                Ui.Label(new Rect(row.x + (title ? 4f : 60f), row.y + 5f, row.width - 60f, 26f), rows[i].text, style);
                if (title || rows[i].realm.Dead || !GUI.Button(row, GUIContent.none, GUIStyle.none)) continue;
                window = Window.None;
                Select(rows[i].realm.Nation);
                FlyTo(rows[i].realm.Nation);
            }
            GUI.EndScrollView();
        }

        private string HomeName => legend.HomeNames != null ? legend.HomeNames[legend.RivalNumber(Game.Player.Nation.Id)] : "your land";

        private void DrawHelp()
        {
            var r = Dialog("How to play", 760f, legend == null ? 620f : 560f, true);
            string[] lines =
            {
                "You lead " + Game.Player.Name + ". All other countries are bots, and time goes on by itself.",
                "Build banks to earn money. Build military bases for a bigger and stronger army. Build hospitals to make people happy.",
                "Watch your money! If you owe too much, your country goes bankrupt.",
                "Watch your people! High taxes and long wars make them angry, and furious people throw you out.",
                "Click another country to declare war, make an alliance or send a gift. Click an enemy to ask for peace.",
                "Allies help you in a war, but an ally can betray you. Keep them happy with gifts.",
                "Choose how you fight in the Army window. Guerrilla is strong in mountains and forests, and fast attack on flat land and in deserts.",
                "Win wars to take land. You win the game when you hold " + Mathf.RoundToInt(Game.Goal * 100f) + "% of the world's land.",
                "The Pause button stops time. Your game is saved when you go to the menu or close the game.",
            };
            if (legend != null)
                lines = new[]
                {
                    "You lead " + Legend.The(Game.Player.Name) + " against " + legend.Name + ", the leader of " + Legend.The(Game.Foe.Name) + ". He never stops, and he will come for you.",
                    "You win when you survive for " + LongTime(Game.MonthsLeft) + ", or when you take " + legend.CapitalName + " and the land around it and hold it.",
                    "Get ready fast! Get soldiers, train them and build military bases. \"Strong defence\" in the Army window helps you hold your land.",
                    "You lose when only a fifth of " + HomeName + " is left. But your people fight harder when the enemy is deep in your country. Don't give up!",
                    "Find allies: click a country to ask, and send gifts. Allies can save you.",
                    "Watch your money and your people. If you owe too much or they get furious, it is over.",
                    "Time goes slowly, and you can't make it faster. The story tells you what really happened.",
                    "The Pause button stops time. Your game is saved when you go to the menu or close the game.",
                };
            float y = r.y + 68f;
            foreach (string line in lines)
            {
                float h = Ui.HeightOf(Ui.Text, line, r.width - 84f);
                Ui.Icon(new Rect(r.x + 30f, y + 7f, 10f, 10f), "dot", Ui.Accent);
                Ui.Label(new Rect(r.x + 54f, y, r.width - 84f, h), line, Ui.Text);
                y += h + 9f;
            }
            if (Ui.IconButton(new Rect(r.center.x - 110f, r.yMax - 66f, 220f, 48f), "play", "Play", true)) window = Window.None;
        }

        // ---------- Questions and the end ----------

        private void DrawQuestion(Question q)
        {
            string words = q.Words;
            float textHeight = Ui.HeightOf(Ui.Text, words, 504f);
            var r = Dialog("", 560f, 250f + textHeight, false);
            Ui.Flag(new Vector2(r.center.x, r.y + 52f), 52f, q.Flag != null ? FlagLibrary.Get(q.Flag.Flag) : null);
            Ui.Label(new Rect(r.x + 10f, r.y + 90f, r.width - 20f, 40f), q.Title, new GUIStyle(Ui.Title) { alignment = TextAnchor.MiddleCenter });
            Ui.Label(new Rect(r.x + 28f, r.y + 140f, r.width - 56f, textHeight + 4f), words, new GUIStyle(Ui.Text) { alignment = TextAnchor.UpperCenter });
            bool two = !string.IsNullOrEmpty(q.No);
            float y = r.yMax - 72f;
            bool yes = Ui.IconButton(two ? new Rect(r.center.x + 8f, y, 236f, 48f) : new Rect(r.center.x - 130f, y, 260f, 48f), "check", q.Yes, true);
            bool no = two && Ui.IconButton(new Rect(r.center.x - 244f, y, 236f, 48f), "close", q.No);
            if (!yes && !no) return;
            Game.Questions.Remove(q);
            changed = true;
            (yes ? q.OnYes : q.OnNo)?.Invoke();
            Game.DropOldQuestions();
        }

        private void DrawEnding()
        {
            var r = Dialog("", legend != null ? 720f : 620f, 386f, false);
            Ui.Flag(new Vector2(r.center.x, r.y + 62f), 64f, FlagLibrary.Get(Game.Player.Nation.Flag));
            Ui.Label(new Rect(r.x + 10f, r.y + 108f, r.width - 20f, 46f), whatIf ? Game.Won ? "A new empire!" : "The dream is over" : Game.Won ? legend != null ? "You survived " + legend.Name + "!" : "You won!" : "Game over", Coloured(new GUIStyle(Ui.Title) { alignment = TextAnchor.MiddleCenter, fontSize = 32 }, Game.Won ? Good : Bad));
            Ui.Label(new Rect(r.x + 40f, r.y + 160f, r.width - 80f, 60f), Game.Ending.StartsWith("It is") ? Game.Ending : Game.Ending + " It is " + Game.Date + ".", new GUIStyle(Ui.Text) { alignment = TextAnchor.UpperCenter });
            if (Ui.IconButton(new Rect(r.center.x - 190f, r.yMax - 142f, 380f, 54f), "movie", "Watch the movie of your war", true)) { SoonMovie(); return; }
            if (Game.Won && Ui.IconButton(new Rect(r.center.x - 254f, r.yMax - 74f, 246f, 50f), "play", "Play on")) { Game.PlayOn(); return; }
            if (!Ui.IconButton(Game.Won ? new Rect(r.center.x + 8f, r.yMax - 74f, 246f, 50f) : new Rect(r.center.x - 130f, r.yMax - 74f, 260f, 50f), "reset", whatIf ? "Try another country" : "New game")) return;
            if (whatIf) { NewGame(); return; }
            try { if (File.Exists(SavePath)) File.Delete(SavePath); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Debug.LogWarning("[Wars] " + e.Message); }
            NewGame();
        }

        private void OnDestroy() => labels?.Clear();
    }
}
