using UnityEngine;

namespace Wars
{
    /// <summary>The start screen: play against bots in a historic year, face a legend, or open the map editor.</summary>
    public class MainMenu : MonoBehaviour
    {
        private enum Mode { Menu, Editor, History, Legends }

        private Mode mode;
        private WorldMapBuilder backdrop;
        private MapEditor editor;
        private CampaignScreen history;
        private MapCamera mapCamera;

        private void Start()
        {
            backdrop = FindAnyObjectByType<WorldMapBuilder>();
            mapCamera = FindAnyObjectByType<MapCamera>();
            editor = gameObject.AddComponent<MapEditor>();
            history = gameObject.AddComponent<CampaignScreen>();
            if (backdrop != null) new GameObject("Earth").AddComponent<EarthBackdrop>().Build(backdrop.Rings);
            Show(Mode.Menu);
        }

        private void OnGUI()
        {
            if (mode != Mode.Menu) return;
            Ui.Begin();
            float w = Ui.Width, h = Ui.Height;
            Ui.Fill(new Rect(0, 0, w, h), new Color(0.01f, 0.03f, 0.07f, 0.45f));

            bool update = NewVersion.Number != null;
            var r = Ui.Middle(660f, (CanQuit ? 749f : 679f) + (update ? 72f : 0f));
            GUI.Box(r, GUIContent.none, Ui.Panel);
            GUI.Label(new Rect(r.x, r.y + 14f, r.width, 90f), "FLAG WARS", Ui.Big);
            GUI.Label(new Rect(r.x, r.y + 102f, r.width, 36f), "E  M  P  I  R  E", Ui.Centre);

            Choice(new Rect(r.x + 40f, r.y + 150f, r.width - 80f, 150f), "clock", "You Against the Bots",
                   "Go back to the Ottoman Empire, World War 1, World War 2 and more. Lead any country!", Mode.History);
            Choice(new Rect(r.x + 40f, r.y + 316f, r.width - 80f, 150f), "swords", "Face the Legends",
                   "Khalid ibn al-Walid, Genghis Khan, Alexander or Napoleon comes for you. Can you survive? Very hard!", Mode.Legends);
            Choice(new Rect(r.x + 40f, r.y + 482f, r.width - 80f, 150f), "globe", "World Map Editor",
                   "Change the real world, and watch live wars between any countries you choose.", Mode.Editor);
            if (update && Ui.IconButton(new Rect(r.x + 130f, r.y + 650f, r.width - 260f, 58f), "star", "New version " + NewVersion.Number + ": get it", true)) NewVersion.OpenSite();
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

        /// <summary>Back to the start screen. The edited map waits where you left it.</summary>
        public void Open() => Show(Mode.Menu);

        private void Show(Mode next)
        {
            mode = next;
            if (next == Mode.Editor) editor.Open(); else editor.Close();
            if (next == Mode.History || next == Mode.Legends) history.Open(next == Mode.Legends); else history.Close();
            if (backdrop != null) backdrop.SetVisible(next == Mode.Menu);
            if (mapCamera == null) return;
            mapCamera.enabled = next != Mode.Menu;
            if (next == Mode.Editor) mapCamera.Use(editor.IsPointerOverUi, editor.View, leftDrag: true);
            else if (next == Mode.History || next == Mode.Legends) mapCamera.Use(history.IsPointerOverUi, history.View, leftDrag: true);
            else mapCamera.Use(null, null, leftDrag: false);
        }
    }
}
