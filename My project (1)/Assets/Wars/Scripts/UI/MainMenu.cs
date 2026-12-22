using UnityEngine;

namespace Wars
{
    /// <summary>The start screen: play against bots in a historic year, face a legend, or open the map editor.</summary>
    public class MainMenu : MonoBehaviour
    {
        private enum Mode { Menu, Editor, History, Legends, FromZero, Online }

        private Mode mode;
        private bool choosing; // the list of languages is open
        private WorldMapBuilder backdrop;
        private MapEditor editor;
        private CampaignScreen history;
        private MapCamera mapCamera;
        private Town3D city; // a living 3D city behind the menu

        private void Start()
        {
            backdrop = FindAnyObjectByType<WorldMapBuilder>();
            mapCamera = FindAnyObjectByType<MapCamera>();
            editor = gameObject.AddComponent<MapEditor>();
            history = gameObject.AddComponent<CampaignScreen>();
            if (backdrop != null) new GameObject("Earth").AddComponent<EarthBackdrop>().Build(backdrop.Rings);
            Show(Mode.Menu);
        }

        // The camera flies slowly around a big city.
        private void Update()
        {
            if (mode != Mode.Menu) return;
            if (city == null)
            {
                city = new Town3D(new[] { "siga", "tawil", "byrd" }[Random.Range(0, 3)]) { Flag = "draw:h 1E5AA8 FFFFFF F2C230;star 1E5AA8 .5 .5 .2", Blocked = () => true };
                var p = city.Plan;
                for (int i = 0; i < p.Levels.Length; i++) p.Levels[i] = 15;
                p.Green = 7;
                p.People = 3e6;
                p.Soldiers = 60000;
                p.Tank = p.Truck = p.Plane = p.Drone = p.Lamp = p.Greenhouse = p.Mine = true;
                p.Gun = p.Armour = p.TankSize = 3;
            }
            float t = Time.unscaledTime * 0.035f;
            city.Look(30f + 95f * Mathf.Sin(t), 14f + 14f * Mathf.Sin(t * 1.7f), 112f + 22f * Mathf.Sin(t * 1.3f), 26f * Mathf.Sin(t * 0.9f + 0.6f), -6f);
            city.Want();
        }

        private void OnGUI()
        {
            useGUILayout = false; // every place is worked out by hand, so half of the events are not needed
            if (mode != Mode.Menu) return;
            Ui.Begin();
            float w = Ui.Width, h = Ui.Height;
            Ui.Fill(new Rect(0, 0, w, h), new Color(0.01f, 0.03f, 0.07f, city != null ? 0.16f : 0.45f));

            bool canClick = GUI.enabled;
            if (choosing || showQuality) GUI.enabled = false; // the list lies on top
            bool update = NewVersion.Number != null;
            var r = Ui.Middle(1180f, (CanQuit ? 584f : 506f) + (update ? 72f : 0f) + 74f);
            float wide = (r.width - 96f) / 2f, second = r.x + 56f + wide;
            GUI.Box(r, GUIContent.none, Ui.Panel);
            Ui.Label(new Rect(r.x, r.y + 14f, r.width, 90f), "FLAG WARS", Ui.Big);
            Ui.Label(new Rect(r.x, r.y + 102f, r.width, 36f), "E  M  P  I  R  E", Ui.Centre);

            Choice(new Rect(r.x + 40f, r.y + 150f, wide, 154f), "clock", "You Against the Bots",
                   "Go back to the Ottoman Empire, World War 1 or World War 2, or play in the world of today. Lead any country!", Mode.History);
            Choice(new Rect(second, r.y + 150f, wide, 154f), "swords", "Face the Legends",
                   "Khalid ibn al-Walid, Genghis Khan, Alexander or Napoleon comes for you. Can you survive? Very hard!", Mode.Legends);
            Choice(new Rect(r.x + 40f, r.y + 320f, wide, 154f), "home", "From Zero",
                   "Find an empty land, start with ten people and nothing, and build a country. Can it become an empire?", Mode.FromZero);
            Choice(new Rect(second, r.y + 320f, wide, 154f), "globe", "World Map Editor",
                   "Change the real world, and watch live wars between any countries you choose.", Mode.Editor);
            if (Ui.IconButton(new Rect(r.x + 40f, r.y + 490f, r.width - 80f, 60f), "people", "Play online with friends", true)) Show(Mode.Online);
            if (update && Ui.IconButton(new Rect(r.center.x - 200f, r.y + 566f, 400f, 58f), "star", "New version " + NewVersion.Number + ": get it", true)) NewVersion.OpenSite();
            if (CanQuit && Ui.IconButton(new Rect(r.center.x - 100f, r.yMax - 83f, 200f, 52f), "close", "Quit")) Application.Quit();
            GUI.enabled = canClick;
            DrawQuality();
            DrawLanguages();
        }

        private bool showQuality;

        private void DrawQuality()
        {
            if (choosing) showQuality = false;
            var button = new Rect(Ui.Width - 190f, 82f, 160f, 46f);
            if (choosing) return;
            if (Ui.IconButton(button, "photo", "Graphics", showQuality)) showQuality = !showQuality;
            if (!showQuality) return;
            var list = new Rect(Ui.Width - 500f, button.yMax + 8f, 470f, 106f);
            GUI.Box(list, GUIContent.none, Ui.Panel);
            Ui.Label(new Rect(list.x + 20f, list.y + 10f, 430f, 30f), "Auto makes the pictures simpler when the game is slow.", Ui.Small);
            Quality.Draw(new Rect(list.x + 12f, list.y + 46f, list.width - 24f, 48f));
            if (Event.current.type == EventType.MouseDown && !list.Contains(Event.current.mousePosition)) showQuality = false;
        }

        private void DrawLanguages()
        {
            var button = new Rect(Ui.Width - 190f, 28f, 160f, 46f);
            int now = System.Array.IndexOf(Lang.Codes, Lang.Code);
            if (Ui.IconButton(button, "globe", Lang.Names[now])) choosing = !choosing;
            if (!choosing) return;
            var list = new Rect(button.x - 10f, button.yMax + 6f, button.width + 20f, 16f + Lang.Codes.Length * 48f);
            GUI.Box(list, GUIContent.none, Ui.Panel);
            for (int i = 0; i < Lang.Codes.Length; i++)
                if (Ui.IconButton(new Rect(button.x, list.y + 10f + i * 48f, button.width, 42f), null, Lang.Names[i], i == now))
                {
                    Lang.Use(Lang.Codes[i]);
                    choosing = false;
                    return;
                }
            if (Event.current.type == EventType.MouseDown && !list.Contains(Event.current.mousePosition)) choosing = false;
        }

        // Inside Unity and in a web page there is nothing to quit.
        private static bool CanQuit => !Application.isEditor && Application.platform != RuntimePlatform.WebGLPlayer;

        private void Choice(Rect r, string icon, string title, string about, Mode target)
        {
            Ui.Round(r, new Color(0.1f, 0.2f, 0.5f, 0.05f));
            if (Ui.IconButton(new Rect(r.x + 16f, r.y + 14f, r.width - 32f, 64f), icon, title, true)) Show(target);
            Ui.Label(new Rect(r.x + 20f, r.y + 88f, r.width - 40f, 56f), about, Ui.Text);
        }

        /// <summary>Back to the start screen. The edited map waits where you left it.</summary>
        public void Open() => Show(Mode.Menu);

        private void Show(Mode next)
        {
            mode = next;
            if (next != Mode.Menu) { city?.Destroy(); city = null; }
            if (next == Mode.Editor) editor.Open(); else editor.Close();
            bool map = next == Mode.History || next == Mode.Legends || next == Mode.FromZero || next == Mode.Online;
            if (map) history.Open(next == Mode.Legends, next == Mode.FromZero, next == Mode.Online); else history.Close();
            if (backdrop != null) backdrop.SetVisible(next == Mode.Menu);
            if (mapCamera == null) return;
            mapCamera.enabled = next != Mode.Menu;
            if (next == Mode.Editor) mapCamera.Use(editor.IsPointerOverUi, editor.View, leftDrag: true);
            else if (map) mapCamera.Use(history.IsPointerOverUi, history.View, leftDrag: true);
            else mapCamera.Use(null, null, leftDrag: false);
        }
    }
}
