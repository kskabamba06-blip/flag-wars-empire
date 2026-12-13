using UnityEngine;

namespace Wars
{
    /// <summary>The start screen: play against bots in a historic year, open the map editor, or play the quick war game.</summary>
    public class MainMenu : MonoBehaviour
    {
        private enum Mode { Menu, War, Editor, History }

        private Mode mode;
        private WarGame war;
        private WarHud warHud;
        private WorldMapBuilder warMap;
        private MapEditor editor;
        private CampaignScreen history;
        private MapCamera mapCamera;

        private void Start()
        {
            war = FindAnyObjectByType<WarGame>();
            warHud = FindAnyObjectByType<WarHud>();
            warMap = FindAnyObjectByType<WorldMapBuilder>();
            mapCamera = FindAnyObjectByType<MapCamera>();
            editor = gameObject.AddComponent<MapEditor>();
            history = gameObject.AddComponent<CampaignScreen>();
            if (warMap != null) new GameObject("Earth").AddComponent<EarthBackdrop>().Build(warMap.Rings);
            Show(Mode.Menu);
        }

        private void OnGUI()
        {
            if (mode != Mode.Menu) return;
            Ui.Begin();
            float w = Ui.Width, h = Ui.Height;
            Ui.Fill(new Rect(0, 0, w, h), new Color(0.01f, 0.03f, 0.07f, 0.45f));

            bool update = NewVersion.Number != null;
            var r = Ui.Middle(660f, (CanQuit ? 765f : 690f) + (update ? 72f : 0f));
            GUI.Box(r, GUIContent.none, Ui.Panel);
            GUI.Label(new Rect(r.x, r.y + 8f, r.width, 90f), "FLAG WARS", Ui.Big);
            GUI.Label(new Rect(r.x, r.y + 98f, r.width, 36f), "E  M  P  I  R  E", Ui.Centre);

            Choice(new Rect(r.x + 40f, r.y + 150f, r.width - 80f, 150f), "clock", "You Against the Bots",
                   "Go back to the Ottoman Empire, World War 1, World War 2 and more. Lead any country!", Mode.History);
            Choice(new Rect(r.x + 40f, r.y + 325f, r.width - 80f, 150f), "globe", "World Map Editor",
                   "Change the real world, and watch live wars between any countries you choose.", Mode.Editor);
            Choice(new Rect(r.x + 40f, r.y + 500f, r.width - 80f, 150f), "swords", "Quick War Game",
                   "Lead one country and conquer half the world before a rival does.", Mode.War);
            if (update && Ui.IconButton(new Rect(r.x + 130f, r.y + 674f, r.width - 260f, 58f), "star", "New version " + NewVersion.Number + ": get it", true)) NewVersion.OpenSite();
            if (CanQuit && Ui.IconButton(new Rect(r.x + 230f, r.yMax - 83f, r.width - 460f, 52f), "close", "Quit")) Application.Quit();
        }

        // Inside Unity and in a web page there is nothing to quit.
        private static bool CanQuit => !Application.isEditor && Application.platform != RuntimePlatform.WebGLPlayer;

        private void Choice(Rect r, string icon, string title, string about, Mode target)
        {
            Ui.Round(r, new Color(0.1f, 0.2f, 0.5f, 0.05f));
            if (Ui.IconButton(new Rect(r.x + 16f, r.y + 14f, r.width - 32f, 64f), icon, title, true)) Show(target);
            GUI.Label(new Rect(r.x + 20f, r.y + 88f, r.width - 40f, 56f), about, Ui.Text);
        }

        /// <summary>Back to the start screen. The war and the edited map both wait where you left them.</summary>
        public void Open() => Show(Mode.Menu);

        private void Show(Mode next)
        {
            mode = next;
            if (next == Mode.Editor) editor.Open(); else editor.Close();
            if (next == Mode.History) history.Open(); else history.Close();
            if (war != null) war.Paused = next != Mode.War;
            if (warHud != null) warHud.enabled = next == Mode.War;
            if (warMap != null) warMap.SetVisible(next == Mode.Menu || next == Mode.War);
            if (mapCamera == null) return;
            mapCamera.enabled = next != Mode.Menu;
            if (next == Mode.Editor) mapCamera.Use(editor.IsPointerOverUi, editor.View, leftDrag: true);
            else if (next == Mode.History) mapCamera.Use(history.IsPointerOverUi, history.View, leftDrag: true);
            else mapCamera.Use(p => warHud != null && warHud.IsPointerOverUi(p), null, leftDrag: Application.isMobilePlatform);
        }
    }
}
