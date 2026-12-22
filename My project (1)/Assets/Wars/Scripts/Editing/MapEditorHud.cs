using System;
using System.Collections.Generic;
using UnityEngine;

namespace Wars
{
    /// <summary>The map editor's screen: the bar at the bottom, the country card and panel, flag picker, rankings, settings and saved maps.</summary>
    public class MapEditorHud : MonoBehaviour
    {
        private enum Window { None, Flags, Rankings, Saves, Settings, Help, Years }
        private enum SortBy { Area, People, Money, Name }

        private const float BarHeight = 84f;
        private bool editing; // the country panel is open
        public WarScreen War { get; private set; }
        private static readonly Color[] Swatches = MakeSwatches();

        private MapEditor editor;
        private MapLabels labels;
        /// <summary>Show the world in January, with snow.</summary>
        public bool Winter;
        private Camera cam;
        private Window window;
        private SortBy sort;
        private Vector2 scroll;
        private string mapName = "My map", typingIn = "";
        private bool stripesStanding;
        private readonly Color[] stripes = { new Color(0.8f, 0.1f, 0.15f), Color.white, new Color(0.1f, 0.25f, 0.6f) };
        private int stripePicked;
        private List<string> saves = new List<string>(), myFlags = new List<string>();
        private readonly List<Rect> panels = new List<Rect>(), panelsBuilding = new List<Rect>();

        public void Use(MapEditor owner)
        {
            editor = owner;
            labels = new MapLabels(owner);
            War = new WarScreen(owner, labels, Panel);
        }

        public bool IsOver(Vector2 screen)
        {
            var p = new Vector2(screen.x / Ui.Scale, (Screen.height - screen.y) / Ui.Scale);
            foreach (var r in panels)
                if (r.Contains(p)) return true;
            return false;
        }

        public void StopTyping() => typingIn = "";

        private void OnDisable()
        {
            panels.Clear();
            typingIn = "";
        }

        private void OnDestroy() => labels?.Clear();

        private void OnGUI()
        {
            useGUILayout = false; // every place is worked out by hand, so half of the events are not needed
            if (editor == null) return;
            Ui.Begin();
            if (cam == null) cam = Camera.main;
            bool repaint = Event.current.type == EventType.Repaint;
            if (repaint) panelsBuilding.Clear();

            if (editor.Map == null)
            {
                var r = Panel(Ui.Middle(640f, 120f));
                Ui.Label(new Rect(r.x + 20f, r.y + 20f, 600f, 80f), editor.Error ?? "Loading the world...", Ui.Text);
            }
            else
            {
                editor.View.Names.Visible = labels.ShowNames;
                if (repaint && !War.InBattle) labels.Draw(cam);
                if (War.Active) War.Draw(cam);
                else
                {
                    // What lies behind an open window can be seen but not clicked.
                    if ((window != Window.None || War.Busy) && !repaint) GUI.enabled = false;
                    DrawHint();
                    if (editor.Selected == null) editing = false;
                    DrawCorners();
                    DrawBottomBar();
                    if (editor.Selected != null && editor.CurrentTool == MapEditor.Tool.None && window == Window.None) DrawCard(editor.Selected);
                    if (editor.Selected != null && editing && window == Window.None) DrawCountryPanel(editor.Selected);
                    Ui.Begin();
                    GUI.enabled = true;
                    if (window == Window.Flags) DrawFlags();
                    else if (window == Window.Rankings) DrawRankings();
                    else if (window == Window.Saves) DrawSaves();
                    else if (window == Window.Settings) DrawSettings();
                    else if (window == Window.Help) DrawHelp();
                    else if (window == Window.Years) DrawYears();
                    Ui.Begin();
                    War.Draw(cam);
                }
                Ui.Begin();
                if (!War.InBattle) DrawMessage();
            }

            if (repaint)
            {
                panels.Clear();
                panels.AddRange(panelsBuilding);
                GameInput.Typing = !string.IsNullOrEmpty(GUI.GetNameOfFocusedControl());
            }
            // Clicking the map stops typing.
            if (Event.current.type == EventType.MouseDown && !IsOver(GameInput.PointerScreen)) GUI.FocusControl(null);
        }

        // ---------- Corners, bottom bar and country card ----------

        private void DrawCorners()
        {
            var n = editor.Selected;
            string title = "World Map Editor", small = "Click a country. Drag to move, scroll to zoom.";
            if (n != null)
            {
                title = n.Name;
                small = editor.ProvincePicked ? $"{editor.Region.Name}: {editor.Region.AreaKm2:N0} km²" : $"{n.AreaKm2:N0} km²";
            }
            var name = new GUIStyle(Ui.Title) { fontSize = 20, wordWrap = false, normal = { textColor = Color.white } };
            var under = new GUIStyle(Ui.Small) { wordWrap = false, normal = { textColor = new Color(0.75f, 0.78f, 0.85f) } };
            float wide = Mathf.Max(Ui.Size(name, title).x, Ui.Size(under, small).x);
            var r = Panel(new Rect(20f, 20f, wide + 96f, 60f), Ui.Dark);
            if (n == null || !Ui.Flag(new Vector2(r.x + 42f, r.center.y), 28f, FlagLibrary.Get(n.Flag)))
                Ui.Icon(new Rect(r.x + 26f, r.center.y - 15f, 30f, 30f), "globe", Color.white);
            Ui.Label(new Rect(r.x + 78f, r.y + 7f, wide + 8f, 28f), title, name);
            Ui.Label(new Rect(r.x + 78f, r.y + 32f, wide + 8f, 22f), small, under);

            float right = Ui.Width - 20f;
            if (editing && n != null) return; // the country panel is there
            if (CornerButton(ref right, "globe", editor.View.Globe ? "Flat map" : "Globe")) editor.ToggleGlobe();
            if (CornerButton(ref right, "ranks", "Rankings")) Toggle(Window.Rankings);
        }

        private bool CornerButton(ref float right, string icon, string text)
        {
            var r = Panel(new Rect(right - 150f, 20f, 150f, 48f), Ui.Dark);
            right -= 162f;
            if (r.Contains(Event.current.mousePosition)) Ui.Round(new Rect(r.x + 5f, r.y + 5f, r.width - 10f, r.height - 10f), new Color(1f, 1f, 1f, 0.12f));
            Ui.Icon(new Rect(r.x + 18f, r.center.y - 12f, 24f, 24f), icon, Color.white);
            Ui.Label(new Rect(r.x + 52f, r.y + 11f, 96f, 26f), text, new GUIStyle(Ui.Text) { normal = { textColor = Color.white } });
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        private void DrawBottomBar()
        {
            const float b = 84f;
            var r = Panel(new Rect(Ui.Width / 2f - 469f, Ui.Height - BarHeight - 18f, 938f, BarHeight));
            float x = r.x + 10f;
            var tool = editor.CurrentTool;
            bool canClick = GUI.enabled;
            if (Bar(ref x, r, b, "menu", "Menu", false)) { GetComponent<MainMenu>().Open(); return; }
            GUI.enabled = canClick && editor.Map.CanUndo;
            if (Bar(ref x, r, b, "undo", "Undo", false)) editor.Map.Undo();
            GUI.enabled = canClick && editor.Map.CanRedo;
            if (Bar(ref x, r, b, "redo", "Redo", false)) editor.Map.Redo();
            GUI.enabled = canClick;
            Line(ref x, r);
            if (Bar(ref x, r, b, "hand", "Select", tool == MapEditor.Tool.None)) editor.UseTool(MapEditor.Tool.None);
            if (Bar(ref x, r, b, "expand", "Take land", tool == MapEditor.Tool.TakeLand))
            {
                if (editor.Selected == null) editor.Say("First click the country that should get more land.");
                else editor.UseTool(tool == MapEditor.Tool.TakeLand ? MapEditor.Tool.None : MapEditor.Tool.TakeLand);
            }
            if (Bar(ref x, r, b, "paint", "Paint", tool == MapEditor.Tool.Paint)) editor.UseTool(tool == MapEditor.Tool.Paint ? MapEditor.Tool.None : MapEditor.Tool.Paint);
            Line(ref x, r);
            if (Bar(ref x, r, b, "clock", "Year", window == Window.Years)) Toggle(Window.Years);
            if (Bar(ref x, r, b, "gear", "Settings", window == Window.Settings)) Toggle(Window.Settings);
            if (Bar(ref x, r, b, "disk", "Maps", window == Window.Saves))
            {
                Toggle(Window.Saves);
                saves = editor.SavedMaps();
            }
            if (Bar(ref x, r, b, "help", "Help", window == Window.Help)) Toggle(Window.Help);
        }

        private static bool Bar(ref float x, Rect bar, float width, string icon, string text, bool on)
        {
            x += width;
            return Ui.BarButton(new Rect(x - width + 2f, bar.y + 8f, width - 4f, bar.height - 16f), icon, text, on);
        }

        private static void Line(ref float x, Rect bar)
        {
            Ui.Fill(new Rect(x + 18f, bar.y + 18f, 1.5f, bar.height - 36f), new Color(0f, 0f, 0f, 0.15f));
            x += 39f;
        }

        private void DrawCard(MapNation n)
        {
            var r = Panel(new Rect(Ui.Width / 2f - 300f, Ui.Height - BarHeight - 100f, 600f, 70f));
            float x = r.x + 24f;
            if (Ui.Flag(new Vector2(x + 26f, r.center.y), 34f, FlagLibrary.Get(n.Flag))) x += 72f;
            Ui.Label(new Rect(x, r.y, r.xMax - 250f - x, r.height), n.Name, new GUIStyle(Ui.Title) { alignment = TextAnchor.MiddleLeft, fontSize = 22, wordWrap = false, clipping = TextClipping.Clip });
            x = r.xMax - 242f;
            if (Ui.BarButton(new Rect(x, r.y + 6f, 56f, 58f), "pencil", null, editing)) editing = !editing;
            if (Ui.BarButton(new Rect(x + 58f, r.y + 6f, 56f, 58f), "flag", null))
            {
                Toggle(Window.Flags);
                myFlags = FlagLibrary.MyFlags();
            }
            if (Ui.BarButton(new Rect(x + 116f, r.y + 6f, 56f, 58f), "bolt", null)) War.Choose(n);
            if (Ui.BarButton(new Rect(x + 174f, r.y + 6f, 56f, 58f), "close", null)) editor.Select(null, null);
            for (int i = 0; i < 4; i++)
            {
                var b = new Rect(x + i * 58f, r.y + 6f, 56f, 58f);
                if (!b.Contains(Event.current.mousePosition)) continue;
                var tip = new Rect(b.center.x - 60f, r.y - 36f, 120f, 30f);
                GUI.Box(tip, GUIContent.none, Ui.Dark);
                Ui.Label(tip, new[] { "Edit", "Change flag", "Start a war", "Close" }[i], new GUIStyle(Ui.Centre) { fontSize = 15, normal = { textColor = Color.white }, hover = { textColor = Color.white } });
            }
        }

        private void Toggle(Window w)
        {
            window = window == w ? Window.None : w;
            scroll = Vector2.zero;
        }

        private void DrawHint()
        {
            string text = null;
            var n = editor.Selected;
            switch (editor.CurrentTool)
            {
                case MapEditor.Tool.TakeLand: text = $"Click land to give it to {n?.Name}."; break;
                case MapEditor.Tool.JoinCountry: text = $"Click the country that {n?.Name} should join."; break;
                case MapEditor.Tool.Cut:
                    text = editor.HasCutStart ? "Now click on the other side." : $"To cut {editor.Region?.Name}, click on one side of it.";
                    break;
            }

            float x = Ui.Width / 2f;
            if (editor.CurrentTool == MapEditor.Tool.Paint)
            {
                var r = Panel(new Rect(x - 300f, Ui.Height - BarHeight - 194f, 600f, 164f));
                Ui.Round(new Rect(r.x + 20f, r.y + 14f, 26f, 26f), editor.PaintColor);
                Ui.Label(new Rect(r.x + 58f, r.y + 15f, 400f, 26f), "Pick a colour, then click countries to paint them.", Ui.Text);
                if (Ui.Flat(new Rect(r.xMax - 52f, r.y + 8f, 40f, 40f), "close")) editor.UseTool(MapEditor.Tool.None);
                editor.PaintColor = SwatchGrid(r.x + 126f, r.y + 60f, editor.PaintColor) ?? editor.PaintColor;
            }
            else if (text != null)
            {
                var r = Panel(new Rect(x - 330f, Ui.Height - BarHeight - 92f, 660f, 60f));
                Ui.Label(new Rect(r.x + 22f, r.y + 18f, 500f, 30f), text, Ui.Text);
                if (Ui.IconButton(new Rect(r.xMax - 128f, r.y + 10f, 112f, 40f), "check", "Done", true)) editor.UseTool(MapEditor.Tool.None);
            }
            if (editor.HasCutStart && labels.OnScreen(cam, editor.CutStart, out Vector2 dot))
                Ui.Fill(new Rect(dot.x - 6f, dot.y - 6f, 12f, 12f), new Color(0.9f, 0.05f, 0.1f));
        }

        private void DrawMessage()
        {
            if (Time.unscaledTime >= editor.MessageUntil) return;
            var style = new GUIStyle(Ui.Centre) { fontSize = 18, normal = { textColor = Color.white }, hover = { textColor = Color.white } };
            float wide = Ui.Size(style, editor.Message).x + 60f;
            var r = new Rect((Ui.Width - wide) / 2f, 92f, wide, 48f);
            GUI.Box(r, GUIContent.none, Ui.Dark);
            Ui.Label(r, editor.Message, style);
        }

        // ---------- Settings and help ----------

        private void DrawSettings()
        {
            var whole = BigWindow("Settings", 1060f, 80f + 6 * 66f + 96f);
            var r = new Rect(whole.x, whole.y, 530f, whole.height);
            float y = r.y + 80f;
            var view = editor.View;
            bool flagMap = view.FlagMap, provinces = view.ShowProvinces, rivers = view.ShowRivers;
            Switch(r, ref y, "fill", "Fill countries with their flags", ref flagMap);
            Switch(r, ref y, "names", "Country names", ref labels.ShowNames);
            Switch(r, ref y, "flag", "Small flags on the map", ref labels.ShowFlags);
            Switch(r, ref y, "ball", "Round flags with eyes", ref labels.BallFlags);
            if (editor.Map.HasProvinces) Switch(r, ref y, "provinces", "Provinces (zoom in to see them)", ref provinces);
            if (view.HasRivers) Switch(r, ref y, "rivers", "Rivers", ref rivers);
            view.ShowRivers = rivers;
            r.x += 530f;
            y = r.y + 80f;
            Switch(r, ref y, "photo", "Realistic ground", ref EarthBackdrop.Real);
            Switch(r, ref y, "city", "Big cities", ref labels.ShowCities);
            Switch(r, ref y, "snow", "Winter", ref Winter);
            Switch(r, ref y, "moon", "Night with city lights", ref EarthBackdrop.Night);
            bool clouds = EarthBackdrop.Clouds;
            Switch(r, ref y, "cloud", "Clouds", ref clouds);
            EarthBackdrop.Clouds = clouds;
            Ui.Icon(new Rect(whole.x + 36f, whole.yMax - 76f, 28f, 28f), "photo", Ui.Ink);
            Ui.Label(new Rect(whole.x + 82f, whole.yMax - 76f, 380f, 28f), "Graphics", Ui.Text);
            Quality.Draw(new Rect(whole.xMax - 524f, whole.yMax - 84f, 500f, 48f));
            if (flagMap == view.FlagMap && provinces == view.ShowProvinces) return;
            view.FlagMap = flagMap;
            view.ShowProvinces = provinces;
            editor.Redraw();
        }

        private static void Switch(Rect r, ref float y, string icon, string text, ref bool on)
        {
            var row = new Rect(r.x + 24f, y, r.width - 48f, 60f);
            if (row.Contains(Event.current.mousePosition)) Ui.Round(row, new Color(0f, 0f, 0f, 0.05f));
            Ui.Icon(new Rect(row.x + 12f, row.center.y - 14f, 28f, 28f), icon, Ui.Ink);
            Ui.Label(new Rect(row.x + 58f, row.y + 18f, 360f, 28f), text, Ui.Text);
            var track = new Rect(row.xMax - 72f, row.center.y - 15f, 58f, 30f);
            GUI.Box(track, GUIContent.none, on ? Ui.ButtonOn : Ui.Button);
            Ui.Icon(new Rect(on ? track.xMax - 27f : track.x + 4f, track.center.y - 11.5f, 23f, 23f), "dot", on ? Color.white : Ui.Soft);
            if (GUI.Button(row, GUIContent.none, GUIStyle.none)) on = !on;
            y += 66f;
        }

        private void DrawHelp()
        {
            var r = BigWindow("How it works", 760f, 700f);
            string[] lines =
            {
                "Click a country to choose it. A small card opens with its flag and name.",
                "The pencil changes its name, colour, people, money and provinces. The flag button changes its flag.",
                "The lightning button starts a war. Pick who fights, then press Start.",
                "In a war, the border moves by itself. More troops, more strength and a good strategy win land.",
                "Fast attack pushes hard, but is weak when attacked. Strong defence is the opposite.",
                "Guerrilla loses few troops. Naval attack sends ships. Air attack fires many missiles.",
                "Guerrilla is strong in mountains and forests, fast attack on flat land and in deserts.",
                "Take land gives one province at a time to your country. Paint colours a country.",
                "Undo works for everything, even a whole war.",
            };
            float y = r.y + 84f;
            foreach (string line in lines)
            {
                Ui.Icon(new Rect(r.x + 32f, y + 4f, 14f, 14f), "dot", Ui.Accent);
                Ui.Label(new Rect(r.x + 60f, y, r.width - 100f, 56f), line, Ui.Text);
                y += 64f;
            }
        }

        // ---------- The selected country ----------

        private void DrawCountryPanel(MapNation n)
        {
            var map = editor.Map;
            const float high = 878f;
            Ui.Shrink(new Vector2(Ui.Width - 20f, 20f), (Ui.Height - 40f) / high);
            var r = Panel(new Rect(Ui.Width - 404f, 20f, 384f, high));
            float x = r.x + 18f, w = r.width - 36f, y = r.y + 14f;

            Ui.Label(new Rect(x, y, w - 50f, 22f), "Country name", Ui.Small);
            if (Ui.Flat(new Rect(r.xMax - 50f, r.y + 6f, 38f, 36f), "close"))
            {
                editing = false;
                return;
            }
            y += 28f;
            n.Name = TextBox(new Rect(x, y, w, 38f), "name", n.Name, 40);
            y += 52f;

            if (!Ui.Flag(new Vector2(x + 64f, y + 38f), 70f, FlagLibrary.Get(n.Flag))) Ui.Label(new Rect(x, y + 24f, 124f, 30f), "No flag", Ui.Text);
            if (Ui.IconButton(new Rect(x + 144f, y, w - 144f, 36f), "flag", "Change flag", true))
            {
                Toggle(Window.Flags);
                myFlags = FlagLibrary.MyFlags();
            }
            if (Ui.IconButton(new Rect(x + 144f, y + 43f, w - 144f, 36f), "fill", "Fill land with flag", editor.View.ShowsFlag(n)))
            {
                map.RememberForUndo();
                bool fill = !editor.View.ShowsFlag(n);
                n.FillWithFlag = fill;
                n.Painted = !fill;
                map.LookChanged();
            }
            y += 94f;

            Ui.Label(new Rect(x, y, w, 22f), "Colour", Ui.Small);
            y += 24f;
            Color? picked = SwatchGrid(x, y, n.Color);
            if (picked != null)
            {
                map.RememberForUndo();
                n.Color = picked.Value;
                n.Painted = true; // a colour instead of the flag
                n.FillWithFlag = false;
                map.LookChanged();
            }
            y += 98f;

            Ui.Label(new Rect(x, y, w / 2f, 22f), "People", Ui.Small);
            Ui.Label(new Rect(x + w / 2f + 5f, y, w / 2f, 22f), "Economy (million $)", Ui.Small);
            y += 24f;
            n.Population = NumberBox(new Rect(x, y, w / 2f - 5f, 36f), "people", n.Population);
            n.GdpMillions = NumberBox(new Rect(x + w / 2f + 5f, y, w / 2f - 5f, 36f), "money", n.GdpMillions);
            y += 50f;

            ToolButton(x, ref y, w, "plus", "Take land", MapEditor.Tool.TakeLand);
            ToolButton(x, ref y, w, "join", "Join another country", MapEditor.Tool.JoinCountry);
            if (Ui.IconButton(new Rect(x, y, w, 38f), "find", "Find on map")) editor.FlyTo(n);
            y += 56f;

            Ui.Fill(new Rect(x, y - 8f, w, 1f), new Color(0f, 0f, 0f, 0.16f));
            var region = editor.Region;
            if (region == null || region.Owner != n)
            {
                Ui.Label(new Rect(x, y, w, 60f), "Click this country on the map to change one piece of its land.", Ui.Small);
                return;
            }
            Ui.Label(new Rect(x, y, w, 22f), map.HasProvinces ? "Province you clicked" : "Land you clicked", Ui.Small);
            y += 26f;
            region.Name = TextBox(new Rect(x, y, w, 36f), "region", region.Name, 40);
            y += 46f;
            if (Ui.IconButton(new Rect(x, y, w, 38f), "flag", "Make it a new country"))
            {
                editor.MakeCountryFromProvince();
                return;
            }
            y += 44f;
            ToolButton(x, ref y, w, "cut", "Cut it in two", MapEditor.Tool.Cut);
            bool capital = n.CapitalRegionId == region.Id;
            if (Ui.IconButton(new Rect(x, y, w, 38f), "star", capital ? "The capital is here" : "Put the capital here", capital))
            {
                map.RememberForUndo();
                n.CapitalRegionId = capital ? "" : region.Id;
                map.LookChanged();
            }
        }

        private void ToolButton(float x, ref float y, float w, string icon, string text, MapEditor.Tool tool)
        {
            bool on = editor.CurrentTool == tool;
            if (Ui.IconButton(new Rect(x, y, w, 38f), icon, text, on)) editor.UseTool(on ? MapEditor.Tool.None : tool);
            y += 44f;
        }

        // Returns the colour that was clicked, if any.
        private static Color? SwatchGrid(float x, float y, Color current)
        {
            Color? clicked = null;
            for (int i = 0; i < Swatches.Length; i++)
            {
                var s = new Rect(x + i % 12 * 29f, y + i / 12 * 29f, 26f, 26f);
                if (Swatches[i] == current) Ui.Round(new Rect(s.x - 2f, s.y - 2f, 30f, 30f), Ui.Ink);
                Ui.Round(new Rect(s.x + 1f, s.y + 1f, 24f, 24f), Swatches[i]);
                if (GUI.Button(s, GUIContent.none, GUIStyle.none)) clicked = Swatches[i];
            }
            return clicked;
        }

        private string TextBox(Rect r, string id, string value, int max)
        {
            GUI.SetNextControlName(id);
            string typed = GUI.TextField(r, value ?? "", max, Ui.Field);
            if (typed == value) return value;
            if (typingIn != id)
            {
                editor.Map.RememberForUndo(); // one undo step for the whole word
                typingIn = id;
            }
            editor.Map.LookChanged();
            return typed;
        }

        private double NumberBox(Rect r, string id, double value)
        {
            string now = value.ToString("0");
            string typed = TextBox(r, id, now, 13);
            if (typed == now) return value;
            string digits = "";
            foreach (char c in typed)
                if (c >= '0' && c <= '9') digits += c;
            return digits.Length == 0 ? 0 : double.Parse(digits);
        }

        // ---------- Flags ----------

        private void DrawFlags()
        {
            var n = editor.Selected;
            if (n == null)
            {
                window = Window.None;
                return;
            }
            var r = BigWindow("Flag for " + n.Name, 900f, Mathf.Min(900f, Ui.Height - 40f));

            // Make your own: three stripes.
            float x = r.x + 20f, y = r.y + 66f;
            Ui.Label(new Rect(x, y, 600f, 26f), "Make a striped flag: click a stripe, then a colour", Ui.Text);
            for (int i = 0; i < 3; i++)
            {
                var s = stripesStanding ? new Rect(x + i * 50f, y + 34f, 50f, 93f) : new Rect(x, y + 34f + i * 31f, 150f, 31f);
                Ui.Fill(s, stripes[i]);
                if (i == stripePicked) Ui.Fill(new Rect(s.center.x - 6f, s.center.y - 6f, 12f, 12f), new Color(0f, 0f, 0f, 0.5f));
                if (GUI.Button(s, GUIContent.none, GUIStyle.none)) stripePicked = i;
            }
            stripes[stripePicked] = SwatchGrid(x + 170f, y + 36f, stripes[stripePicked]) ?? stripes[stripePicked];
            if (Ui.IconButton(new Rect(x + 550f, y + 34f, 190f, 40f), "turn", "Turn stripes")) stripesStanding = !stripesStanding;
            if (Ui.IconButton(new Rect(x + 550f, y + 84f, 190f, 40f), "check", "Use this flag", true))
                PickFlag(n, FlagLibrary.Stripes(stripesStanding, stripes[0], stripes[1], stripes[2]));
            y += 150f;

            var choices = new List<string>(myFlags);
            choices.AddRange(FlagLibrary.Codes);
            Ui.Label(new Rect(x, y, 600f, 26f), choices.Count > 0 ? "Or pick one" : "No flag pictures are installed yet.", Ui.Text);
            if (Ui.IconButton(new Rect(r.xMax - 270f, y - 6f, 250f, 38f), "folder", "Add my own pictures"))
            {
                Application.OpenURL(new Uri(FlagLibrary.MyFlagsFolder).AbsoluteUri);
                editor.Say("Put pictures in this folder, then open this window again.");
            }
            y += 40f;

            const float cell = 104f, line = 72f;
            var area = new Rect(x, y, r.width - 40f, r.yMax - y - 16f);
            int columns = Mathf.Max(1, Mathf.FloorToInt((area.width - 20f) / cell));
            int rows = (choices.Count + columns - 1) / columns;
            scroll = GUI.BeginScrollView(area, scroll, new Rect(0, 0, area.width - 20f, rows * line));
            for (int i = 0; i < choices.Count; i++)
            {
                var spot = new Rect(i % columns * cell, i / columns * line, cell - 8f, line - 8f);
                if (spot.yMax < scroll.y || spot.y > scroll.y + area.height) continue;
                if (n.Flag == choices[i]) Ui.Round(spot, Ui.Accent);
                else if (spot.Contains(Event.current.mousePosition)) Ui.Round(spot, new Color(0f, 0f, 0f, 0.14f));
                Ui.Flag(spot.center, 46f, FlagLibrary.Get(choices[i]));
                if (GUI.Button(spot, GUIContent.none, GUIStyle.none)) PickFlag(n, choices[i]);
            }
            GUI.EndScrollView();
        }

        private void PickFlag(MapNation n, string flag)
        {
            editor.Map.RememberForUndo();
            n.Flag = flag;
            editor.Map.LookChanged();
            window = Window.None;
        }

        // ---------- Rankings ----------

        private void DrawRankings()
        {
            var r = BigWindow("Rankings", 900f, Mathf.Min(900f, Ui.Height - 40f));
            float y = r.y + 64f, x = r.x + 20f;
            string[] names = { "Area", "People", "Economy", "Name" };
            for (int i = 0; i < names.Length; i++)
                if (Ui.IconButton(new Rect(x + i * 128f, y, 120f, 36f), null, names[i], (int)sort == i)) sort = (SortBy)i;
            y += 48f;

            var list = new List<MapNation>(editor.Map.Nations);
            var areas = new Dictionary<MapNation, double>();
            foreach (var n in list) areas[n] = n.AreaKm2;
            switch (sort)
            {
                case SortBy.Area: list.Sort((a, b) => areas[b].CompareTo(areas[a])); break;
                case SortBy.People: list.Sort((a, b) => b.Population.CompareTo(a.Population)); break;
                case SortBy.Money: list.Sort((a, b) => b.GdpMillions.CompareTo(a.GdpMillions)); break;
                default: list.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase)); break;
            }

            var view = new Rect(x, y, r.width - 40f, r.yMax - y - 16f);
            scroll = GUI.BeginScrollView(view, scroll, new Rect(0, 0, view.width - 20f, list.Count * 36f));
            for (int i = 0; i < list.Count; i++)
            {
                var row = new Rect(0, i * 36f, view.width - 20f, 34f);
                if (row.yMax < scroll.y || row.y > scroll.y + view.height) continue;
                var n = list[i];
                if (i % 2 == 0) Ui.Fill(row, new Color(0f, 0f, 0f, 0.05f));
                Ui.Label(new Rect(8f, row.y, 50f, 34f), (i + 1) + ".", Ui.Row);
                Ui.Flag(new Vector2(84f, row.center.y), 22f, FlagLibrary.Get(n.Flag));
                Ui.Label(new Rect(120f, row.y, 250f, 34f), n.Name, Ui.Row);
                Ui.Label(new Rect(380f, row.y, 160f, 34f), areas[n].ToString("N0") + " km²", Ui.Row);
                Ui.Label(new Rect(545f, row.y, 140f, 34f), Ui.Short(n.Population), Ui.Row);
                Ui.Label(new Rect(690f, row.y, 160f, 34f), "$" + Ui.Short(n.GdpMillions * 1e6), Ui.Row);
                if (GUI.Button(row, GUIContent.none, GUIStyle.none))
                {
                    window = Window.None;
                    editor.Select(n, null);
                    editor.FlyTo(n);
                }
            }
            GUI.EndScrollView();
        }

        // ---------- Saved maps ----------

        private void DrawSaves()
        {
            var r = BigWindow("My maps", 760f, Mathf.Min(700f, Ui.Height - 40f));
            float x = r.x + 20f, y = r.y + 70f, w = r.width - 40f;
            Ui.Label(new Rect(x, y, w, 24f), "Map name", Ui.Small);
            y += 26f;
            GUI.SetNextControlName("map");
            mapName = GUI.TextField(new Rect(x, y, w - 160f, 42f), mapName, 40, Ui.Field);
            if (Ui.IconButton(new Rect(r.xMax - 170f, y, 150f, 42f), "save", "Save", true))
            {
                editor.Save(mapName);
                saves = editor.SavedMaps();
            }
            y += 60f;
            if (Ui.IconButton(new Rect(x, y, 350f, 40f), "reset", "Start again from the real world"))
            {
                editor.Map.Reset();
                editor.Say("Back to the real world. Undo brings your map back.");
                window = Window.None;
            }
            y += 62f;
            Ui.Label(new Rect(x, y, w, 26f), saves.Count > 0 ? "Open a saved map" : "You have no saved maps yet.", Ui.Text);
            y += 34f;
            scroll = GUI.BeginScrollView(new Rect(x, y, w, r.yMax - y - 16f), scroll, new Rect(0, 0, w - 20f, saves.Count * 48f));
            for (int i = 0; i < saves.Count; i++)
            {
                if (!Ui.IconButton(new Rect(0, i * 48f, w - 20f, 42f), "globe", saves[i])) continue;
                mapName = saves[i];
                editor.LoadSaved(saves[i]);
                window = Window.None;
            }
            GUI.EndScrollView();
        }

        private void DrawYears()
        {
            var eras = History.Eras.FindAll(e => !e.IsToday); // "Start again from the real world" does that
            var r = BigWindow("Go to another year", 960f, 112f + (eras.Count + 1) / 2 * 58f);
            Ui.Label(new Rect(r.x + 24f, r.y + 62f, r.width - 48f, 26f), "The whole map changes to the countries of that time.", Ui.Text);
            float half = (r.width - 60f) / 2f;
            for (int i = 0; i < eras.Count; i++)
            {
                var era = eras[i];
                if (!Ui.IconButton(new Rect(r.x + 24f + i % 2 * (half + 12f), r.y + 104f + i / 2 * 58f, half, 48f), "clock", era.Year + "   " + era.Title)) continue;
                editor.GoTo(era);
                window = Window.None;
            }
        }

        private Rect BigWindow(string title, float width, float height)
        {
            Panel(new Rect(0, 0, Ui.Width, Ui.Height), Ui.Shade);
            var r = Panel(Ui.Middle(width, height));
            Ui.Label(new Rect(r.x + 24f, r.y + 20f, width - 120f, 36f), title, Ui.Title);
            if (Ui.Flat(new Rect(r.xMax - 60f, r.y + 14f, 44f, 44f), "close")) window = Window.None;
            return r;
        }

        private Rect Panel(Rect r, GUIStyle style = null)
        {
            GUI.Box(r, GUIContent.none, style ?? Ui.Panel);
            if (Event.current.type == EventType.Repaint) panelsBuilding.Add(Ui.Drawn(r));
            return r;
        }

        private static Color[] MakeSwatches()
        {
            var list = new Color[36];
            for (int i = 0; i < 11; i++)
            {
                float hue = i / 11f;
                list[i] = Color.HSVToRGB(hue, 0.3f, 0.97f);
                list[12 + i] = Color.HSVToRGB(hue, 0.6f, 0.9f);
                list[24 + i] = Color.HSVToRGB(hue, 0.9f, 0.65f);
            }
            list[11] = Color.white;
            list[23] = new Color(0.6f, 0.6f, 0.62f);
            list[35] = new Color(0.1f, 0.1f, 0.12f);
            return list;
        }
    }
}
