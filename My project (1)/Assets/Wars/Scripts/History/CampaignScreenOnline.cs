using System;
using UnityEngine;

namespace Wars
{
    /// <summary>Online: make a room or join one with its code, pick countries together, and play in one world.</summary>
    public partial class CampaignScreen
    {
        private bool online;      // this screen plays an online game
        private NetGame net;
        private string playerName, roomCode = "";
        private bool joining;

        private bool Guest => online && net != null && !net.IsHost;
        private bool OnlineHost => online && net != null && net.IsHost;

        private void OpenOnline()
        {
            page = Page.Online;
            playerName ??= PlayerPrefs.GetString("OnlineName", "");
            if (View != null) View.gameObject.SetActive(false);
        }

        private void LeaveOnline()
        {
            net?.Leave();
            net = null;
            joining = false;
            NewGame();
            page = Page.Online;
        }

        // Every frame, also while the countries are picked.
        private void UpdateOnline()
        {
            if (net == null) return;
            net.Update(Mathf.Min(Time.unscaledDeltaTime, 0.25f));
            foreach (string line in net.Said) Say(line);
            net.Said.Clear();
            if (net.Problem != null)
            {
                string problem = net.Problem;
                LeaveOnline();
                error = problem;
                return;
            }
            if (net.IsHost || net.Started) return;
            // A guest follows the host: the same year, and the same world when it starts.
            if (net.Year > 0 && (era == null || era.Year != net.Year || page == Page.Online) && loadAt < 0f)
            {
                var next = History.Eras.Find(x => x.Year == net.Year);
                if (next != null && (era != next || page != Page.Country)) { joining = false; Load(next); }
            }
            difficulty = (Difficulty)Mathf.Clamp(net.Diff, 0, 2);
            if (net.StartSeed != 0 && page == Page.Country && era != null && era.Year == net.Year)
            {
                Map.SyncGrid();
                var game = new Campaign(Map, era, difficulty, net.StartSeed);
                net.Begin(game);
                if (game.Player == null) { LeaveOnline(); error = "The game started without a country for you."; return; }
                StartWith(game);
                paused = false;
            }
        }

        // ---------- Making or joining a room ----------

        private void DrawOnline()
        {
            var r = Dialog("Play online with friends", 760f, 520f, false);
            if (Ui.IconButton(new Rect(r.xMax - 150f, r.y + 18f, 122f, 42f), "menu", "Menu")) { LeaveOnline(); GetComponent<MainMenu>().Open(); return; }
            float x = r.x + 32f, y = r.y + 80f, w = r.width - 64f;
            if (net != null)
            {
                Ui.Label(new Rect(x, y + 120f, w, 40f), net.IsHost ? "Making a room..." : "Joining the room...", Ui.Centre);
                if (Ui.IconButton(new Rect(r.center.x - 100f, y + 200f, 200f, 48f), "close", "Cancel")) LeaveOnline();
                return;
            }
            Ui.Label(new Rect(x, y, w, 26f), "Your name", Ui.Text);
            playerName = TypeBox(new Rect(x, y + 30f, w, 46f), playerName ?? "", 20, "Your name");
            y += 100f;
            Ui.Label(new Rect(x, y, w, 50f), "One player makes a room and tells the others its code. Everybody picks a country, and then you play in one world: be allies, or fight each other!", Ui.Small);
            y += 64f;
            bool named = !string.IsNullOrWhiteSpace(playerName);
            GUI.enabled = named;
            if (Ui.IconButton(new Rect(x, y, w, 56f), "plus", "Make a room", true)) Connect(Room.Make());
            y += 82f;
            GUI.enabled = true;
            Ui.Label(new Rect(x, y, 260f, 26f), "Or join with a code", Ui.Text);
            roomCode = TypeBox(new Rect(x, y + 30f, w - 220f, 50f), roomCode ?? "", 6, "Room code").ToUpperInvariant();
            GUI.enabled = named && roomCode.Trim().Length >= 4;
            if (Ui.IconButton(new Rect(x + w - 200f, y + 30f, 200f, 50f), "play", "Join", true)) Connect(Room.Join(roomCode));
            GUI.enabled = true;
            if (!named) Ui.Label(new Rect(x, r.yMax - 46f, w, 26f), "Type your name first.", Ui.SmallCentre);
        }

        // A text box. On a phone in the browser the game gets no keyboard, so a tap opens the browser's own box.
        private static string TypeBox(Rect r, string now, int most, string question)
        {
            if (!Room.TypesInBrowser) return GUI.TextField(r, now, most, Ui.Field);
            if (GUI.Button(r, now, Ui.Field))
            {
                string typed = Room.AskInBrowser(Lang.T(question), now);
                if (typed != null) now = typed.Trim();
            }
            return now.Length > most ? now.Substring(0, most) : now;
        }

        private void Connect(Room room)
        {
            PlayerPrefs.SetString("OnlineName", playerName.Trim());
            PlayerPrefs.Save();
            net = new NetGame(room, playerName);
            joining = !room.IsHost;
            if (room.IsHost) { NewGame(); page = Page.Year; } // the host picks the year
        }

        // ---------- Picking countries together ----------

        private void DrawLobby()
        {
            if (Event.current.type == EventType.Repaint) labels.Draw(cam);
            var top = Panel(new Rect(Ui.Width / 2f - 330f, 20f, 660f, 76f), Ui.Dark);
            Ui.Label(new Rect(top.x + 10f, top.y + 8f, top.width - 20f, 34f), era.Year + ": " + era.Title, White(24, TextAnchor.MiddleCenter));
            Ui.Label(new Rect(top.x + 10f, top.y + 42f, top.width - 20f, 26f), "Room code: " + (net.Room.Code ?? roomCode) + ". Click the country you want to lead.", White(15, TextAnchor.MiddleCenter));
            if (Ui.IconButton(new Rect(Panel(new Rect(20f, 20f, 170f, 60f)).x + 12f, 29f, 146f, 42f), "close", "Leave")) { LeaveOnline(); return; }

            // who is here
            float rows = net.Players.Count;
            var list = Panel(new Rect(20f, 100f, 330f, 64f + rows * 40f));
            Ui.Label(new Rect(list.x + 18f, list.y + 12f, 300f, 30f), "Players (" + net.Players.Count + " of " + NetGame.MostPlayers + ")", new GUIStyle(Ui.Title) { fontSize = 19 });
            for (int i = 0; i < net.Players.Count; i++)
            {
                var p = net.Players[i];
                var n = Map.NationById(p.nation);
                float y = list.y + 50f + i * 40f;
                if (n != null) Ui.Flag(new Vector2(list.x + 34f, y + 16f), 22f, FlagLibrary.Get(n.Flag));
                Ui.Label(new Rect(list.x + 62f, y, 120f, 32f), p.id == net.Room.MyId ? p.name + " (you)" : p.name, Ui.Text);
                Ui.Label(new Rect(list.x + 184f, y, 140f, 32f), n != null ? n.Name : "picking...", n != null ? Ui.Text : Ui.Small);
            }

            float high = Selected != null ? 238f : 146f;
            var r = Panel(new Rect(Ui.Width / 2f - 430f, Ui.Height - high - 24f, 860f, high));
            float x = r.x + 26f, top2 = r.y + 18f;
            if (net.IsHost)
            {
                Ui.Label(new Rect(x, top2 + 8f, 160f, 28f), "How hard?", Ui.Text);
                for (int i = 0; i < 3; i++)
                    if (Ui.IconButton(new Rect(x + 120f + i * 150f, top2, 140f, 42f), null, Levels[i], (int)difficulty == i)) { difficulty = (Difficulty)i; net.ChooseYear(era.Year, i); }
                bool ready = net.Players.TrueForAll(p => Map.NationById(p.nation) != null);
                GUI.enabled = ready;
                if (Ui.IconButton(new Rect(r.xMax - 226f, top2, 200f, 48f), "play", "Start", true)) { StartOnline(); return; }
                GUI.enabled = true;
                if (!ready) Ui.Label(new Rect(x + 580f, top2 + 50f, 260f, 26f), "Everybody must pick a country.", Ui.Small);
            }
            else
            {
                Ui.Label(new Rect(x, top2 + 8f, 160f, 28f), "How hard?", Ui.Text);
                Ui.Label(new Rect(x + 120f, top2 + 8f, 160f, 28f), Levels[(int)difficulty], Ui.Text);
                Ui.Label(new Rect(x + 290f, top2 + 8f, 520f, 28f), "The host starts the game when everybody is ready.", Ui.Text);
            }
            Ui.Label(new Rect(x, top2 + 52f, r.width - 52f - (net.IsHost ? 270f : 0f), 26f), "Players can be allies or enemies. The bots treat every player the same way.", Ui.Small);
            Ui.Fill(new Rect(x, top2 + 84f, r.width - 52f, 1.5f), new Color(0f, 0f, 0f, 0.12f));
            float y2 = top2 + 98f;
            if (Selected == null)
            {
                Ui.Label(new Rect(x, y2 - 2f, r.width - 52f, 34f), "Now click a country on the map.", Ui.Centre);
                return;
            }
            float left = x;
            if (Ui.Flag(new Vector2(x + 52f, y2 + 46f), 62f, FlagLibrary.Get(Selected.Flag))) left += 128f;
            Ui.Label(new Rect(left, y2, 420f, 36f), Selected.Name, Ui.Title);
            int strength = Campaign.StrengthOf(era, Selected);
            var power = era.Find(Selected.Id);
            double army = power != null && power.Army > 0 ? power.Army * 1000 : Selected.Population * 0.003 + Selected.GdpMillions * 0.4;
            Ui.Label(new Rect(left, y2 + 36f, 460f, 26f), "People: " + Ui.Short(Selected.Population) + "     Soldiers: " + Ui.Short(Math.Max(400, army)), Ui.Text);
            Ui.Label(new Rect(left, y2 + 62f, 460f, 26f), "Money it makes in a year: " + Cash(Selected.GdpMillions) + "     Strength: " + strength, Ui.Text);
            string taken = net.Taken(Selected.Id);
            var me = net.Me;
            if (me != null && me.nation == Selected.Id) Ui.Label(new Rect(r.xMax - 226f, y2 + 30f, 200f, 40f), "Your country", Coloured(Ui.Centre, Good));
            else if (taken != null) Ui.Label(new Rect(r.xMax - 246f, y2 + 30f, 220f, 40f), "Taken by " + taken, Coloured(Ui.SmallCentre, Bad));
            else if (Ui.IconButton(new Rect(r.xMax - 226f, y2 + 20f, 200f, 56f), "check", "Take it", true)) net.Pick(Selected.Id);
        }

        private void StartOnline()
        {
            var mine = Map.NationById(net.Me?.nation ?? "");
            if (mine == null) return;
            Map.SyncGrid();
            int seed = UnityEngine.Random.Range(1, int.MaxValue);
            var game = new Campaign(Map, era, difficulty, seed);
            game.ChoosePlayer(mine);
            net.Start(game, seed);
            StartWith(game);
            paused = false;
            window = Window.None;
        }

        /// <summary>The name of the person who leads this country, or null for a bot.</summary>
        private string PlayerName(Realm r)
        {
            if (net == null || r == null) return null;
            var p = net.Players.Find(x => x.nation == r.Nation.Id);
            return p?.name;
        }

        private void DrawOnlineEnding()
        {
            var r = Dialog("", 620f, 330f, false);
            Ui.Flag(new Vector2(r.center.x, r.y + 62f), 64f, FlagLibrary.Get(Game.Player.Nation.Flag));
            Ui.Label(new Rect(r.x + 10f, r.y + 108f, r.width - 20f, 46f), Game.Won ? "You won!" : Game.Over ? "Game over" : "You are out", Coloured(new GUIStyle(Ui.Title) { alignment = TextAnchor.MiddleCenter, fontSize = 32 }, Game.Won ? Good : Bad));
            Ui.Label(new Rect(r.x + 40f, r.y + 160f, r.width - 80f, 60f), Game.Ending.StartsWith("It is") ? Game.Ending : Game.Ending + " It is " + Game.Date + ".", new GUIStyle(Ui.Text) { alignment = TextAnchor.UpperCenter });
            if (!Game.Over && Ui.IconButton(new Rect(r.center.x - 254f, r.yMax - 74f, 246f, 50f), "globe", "Watch the others")) { Game.PlayOn(); return; }
            if (Ui.IconButton(Game.Over ? new Rect(r.center.x - 130f, r.yMax - 74f, 260f, 50f) : new Rect(r.center.x + 8f, r.yMax - 74f, 246f, 50f), "close", "Leave the game")) LeaveOnline();
        }

        private void AskLeave()
        {
            Game.Questions.Insert(0, new Question
            {
                Title = "Leave the online game?", Flag = Game.Player.Nation, Yes = "Leave", No = "Stay",
                Text = net.IsHost ? "You run this world: when you leave, the game ends for everybody." : "A bot leads your country when you leave.",
                OnYes = () => { LeaveOnline(); GetComponent<MainMenu>().Open(); },
            });
        }
    }
}
