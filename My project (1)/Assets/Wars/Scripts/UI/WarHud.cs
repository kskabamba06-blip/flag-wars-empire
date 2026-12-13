using System.Collections.Generic;
using UnityEngine;

namespace Wars
{
    /// <summary>
    /// On-screen interface drawn with Unity's immediate-mode GUI (no setup needed):
    /// top bar, country info, battle log, troop numbers on the map, and the start / game-over screens.
    /// Swap it for a uGUI or UI Toolkit interface later if you like.
    /// </summary>
    public class WarHud : MonoBehaviour
    {
        private const float ReferenceHeight = 1080f;

        [SerializeField] private float minLabelPixels = 22f;

        private WarGame game;
        private Camera cam;
        private float scale = 1f;
        private readonly List<Rect> panels = new List<Rect>();
        private readonly List<Rect> panelsBuilding = new List<Rect>();

        private GUIStyle panelStyle, titleStyle, textStyle, smallStyle, logStyle, hintStyle, barStyle, capitalStyle, labelStyle, bigStyle;
        private Texture2D labelTexture, labelOwnTexture, labelCapitalTexture, labelOwnCapitalTexture;

        private void Start()
        {
            game = WarGame.Instance != null ? WarGame.Instance : FindAnyObjectByType<WarGame>();
            cam = Camera.main;
        }

        /// <summary>True when the mouse is over a HUD panel, so map clicks and zoom ignore it.</summary>
        public bool IsPointerOverUi(Vector2 screenPos)
        {
            if (WarSound.Covers(screenPos)) return true;
            var p = new Vector2(screenPos.x / scale, (Screen.height - screenPos.y) / scale);
            foreach (var r in panels)
                if (r.Contains(p)) return true;
            return false;
        }

        private void OnGUI()
        {
            if (game == null) return;
            if (cam == null) cam = Camera.main;
            Ui.Begin();
            EnsureStyles();

            scale = Screen.height / ReferenceHeight;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float width = Screen.width / scale;
            float height = ReferenceHeight;

            bool repaint = Event.current.type == EventType.Repaint;
            if (repaint) panelsBuilding.Clear();

            if (game.CurrentPhase == WarGame.Phase.Loading)
            {
                DrawError(width, height);
            }
            else
            {
                DrawTroopLabels();
                DrawTopBar(width);
                if (game.CurrentPhase == WarGame.Phase.ChooseCountry) DrawChooseCountry(width);
                DrawCountryInfo(width, height);
                DrawLog(height);
                DrawTooltip();
                if (game.CurrentPhase == WarGame.Phase.Won || game.CurrentPhase == WarGame.Phase.Lost)
                    DrawGameOver(width, height);
            }

            if (repaint)
            {
                panels.Clear();
                panels.AddRange(panelsBuilding);
            }
        }

        // ---------- Panels ----------

        private Rect Panel(Rect r, GUIStyle style = null)
        {
            GUI.Box(r, GUIContent.none, style ?? panelStyle);
            if (Event.current.type == EventType.Repaint) panelsBuilding.Add(r);
            return r;
        }

        private void DrawError(float width, float height)
        {
            var r = Panel(new Rect(width / 2f - 360f, height / 2f - 90f, 720f, 180f));
            GUILayout.BeginArea(Shrink(r, 20f));
            GUILayout.Label("World map could not load", titleStyle);
            GUILayout.Label(game.MapError, textStyle);
            GUILayout.EndArea();
        }

        private void DrawTopBar(float width)
        {
            Panel(new Rect(0f, 0f, width, 60f), Ui.Bar);
            float right = width - 116f;
            if (Ui.IconButton(new Rect(right, 10f, 104f, 38f), "menu", "Menu")) GetComponent<MainMenu>().Open();
            if (game.CurrentPhase == WarGame.Phase.PlayerTurn)
            {
                right -= 204f;
                if (Ui.IconButton(new Rect(right, 10f, 194f, 38f), "next", "End turn (Enter)", true)) game.EndTurn();
                right -= 144f;
                if (Ui.IconButton(new Rect(right, 10f, 134f, 38f), "swords", "Auto turn")) game.AutoTurn();
            }

            GUILayout.BeginArea(new Rect(16f, 12f, Mathf.Max(100f, right - 28f), 40f));
            GUILayout.BeginHorizontal();

            GUILayout.Label("FLAG WARS", titleStyle, GUILayout.Width(175f));

            var state = game.State;
            if (game.Player != null)
            {
                var p = game.Player;
                var rival = state.Leader(includePlayer: false);
                string rivalText = rival != null ? $"{rival.Name} ({rival.Territories.Count})" : "none";
                GUILayout.Label(
                    $"Turn {game.Turn}   |   {p.Name}   |   Countries {p.Territories.Count} / {game.CountriesToWin}" +
                    $"   |   Troops {p.TotalTroops} (+{p.Income}/turn)   |   Top rival: {rivalText}" +
                    $"   |   Nations left {state.AliveNationCount()}",
                    barStyle);
            }
            else
            {
                GUILayout.Label($"{game.Countries.Count} countries at war", barStyle);
            }

            GUILayout.FlexibleSpace();

            if (game.CurrentPhase == WarGame.Phase.AITurn) GUILayout.Label("Enemy nations are moving...", barStyle);

            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private void DrawChooseCountry(float width)
        {
            var r = Panel(new Rect(width / 2f - 300f, 72f, 600f, 176f));
            GUILayout.BeginArea(Shrink(r, 16f));
            GUILayout.Label("Choose your nation", titleStyle);

            var c = game.Selected;
            if (c == null)
            {
                GUILayout.Label("Click any country on the map. Big countries start stronger; small ones are a challenge. It becomes your capital: if it falls, you lose.", textStyle);
            }
            else
            {
                GUILayout.Label($"{c.Name}: {c.Troops} troops, +{c.Production} per turn, {c.Neighbors.Count} neighbours", textStyle);
                GUILayout.Space(8f);
                if (Ui.IconButton(GUILayoutUtility.GetRect(100f, 44f, GUILayout.ExpandWidth(true)), "swords", $"Lead {c.Name} to war", true))
                    game.StartAs(c);
            }
            GUILayout.EndArea();
        }

        private void DrawCountryInfo(float width, float height)
        {
            var c = game.Selected ?? game.Hovered;
            if (c == null) return;

            var r = Panel(new Rect(width - 416f, height - 296f, 400f, 280f));
            GUILayout.BeginArea(Shrink(r, 14f));
            Ui.Flag(new Vector2(r.width - 66f, 22f), 38f, FlagLibrary.Get(c.Owner.Homeland.Flag));
            GUILayout.Label(c.Name, titleStyle);
            GUILayout.Label($"Ruled by: {c.Owner.Name}{(c.Owner.IsPlayer ? " (you)" : "")}", textStyle);
            if (game.State != null && game.State.Settings.CapitalSurrender && game.State.IsCapital(c)
                && (c.Owner.IsPlayer || c.Owner.Territories.Count > 1))
                GUILayout.Label(c.Owner.IsPlayer
                    ? "Your capital: if it falls, your whole nation surrenders."
                    : $"Capital of {c.Owner.Name}: take it and all {c.Owner.Territories.Count} of its countries surrender.", capitalStyle);
            GUILayout.Label($"Troops: {c.Troops}      Production: +{c.Production} / turn", textStyle);
            GUILayout.Label($"Continent: {c.Continent}      Neighbours: {c.Neighbors.Count}", smallStyle);
            if (c.Population > 0) GUILayout.Label($"Population: {c.Population:N0}", smallStyle);

            if (game.IsPlayersTurn && c.Owner == game.Player)
            {
                GUILayout.Space(6f);
                if (c.HasActed) GUILayout.Label("Already acted this turn.", smallStyle);
                else if (c.Troops < 2) GUILayout.Label("Needs at least 2 troops to act.", smallStyle);
                else if (c == game.Selected)
                    GUILayout.Label("Click a red neighbour to attack (Ctrl + click: send half).\nShift + click your own neighbour to move troops.", smallStyle);
            }
            GUILayout.EndArea();
        }

        private void DrawLog(float height)
        {
            var r = Panel(new Rect(16f, height - 260f, 560f, 244f));
            GUILayout.BeginArea(Shrink(r, 14f));
            GUILayout.Label("War report", titleStyle);
            GUILayout.Label("Right-drag or WASD: move map   Scroll: zoom   Esc: deselect", hintStyle);
            GUILayout.Space(4f);
            // Newest first; older lines are cut off at the bottom of the panel.
            int start = Mathf.Max(0, game.Log.Count - 6);
            for (int i = game.Log.Count - 1; i >= start; i--) GUILayout.Label(game.Log[i], logStyle);
            GUILayout.EndArea();
        }

        private void DrawTooltip()
        {
            var c = game.Hovered;
            if (c == null || cam == null) return;

            string text = $"{c.Name}  |  {c.Owner.Name}  |  {c.Troops} troops";
            var sel = game.Selected;
            if (game.IsPlayersTurn && sel != null && sel.Owner == game.Player && game.CanAttack(sel, c))
            {
                // Same armies as WarGame.OnMapClicked: click sends all but one, Ctrl + click sends half.
                bool sea = sel.SeaNeighbors.Contains(c);
                int all = sel.Troops - 1;
                int half = Mathf.Max(1, sel.Troops / 2);
                text += $"\nClick: attack with {all}, about {Percent(all, c.Troops, sea)}% to win" + (sea ? " (sea crossing)" : "");
                if (half < all) text += $"\nCtrl + click: attack with {half}, about {Percent(half, c.Troops, sea)}%";
                var settings = game.State.Settings;
                if (settings.CapitalSurrender && game.State.IsCapital(c) && c.Owner.Territories.Count > 1)
                    text += $"\nCapital! Taking it wins all {c.Owner.Territories.Count} of {c.Owner.Name}'s countries";
                if (game.State.IsCapital(sel) && (settings.CapitalSurrender || game.Player.Territories.Count == 1))
                    text += "\nCareful: this is your capital. Keep troops here: if it falls, you lose.";
            }
            else if (game.IsPlayersTurn && sel != null && game.CanMove(sel, c))
            {
                text += $"\nShift + click to move {sel.Troops - 1} troops here";
            }

            Vector2 mouse = GameInput.PointerScreen;
            var mouseGui = new Vector2(mouse.x / scale, (Screen.height - mouse.y) / scale);
            var size = smallStyle.CalcSize(new GUIContent(text));
            var r = new Rect(mouseGui.x + 18f, mouseGui.y + 12f, size.x + 20f, size.y + 12f);
            // Keep it on screen.
            if (r.xMax > Screen.width / scale) r.x = mouseGui.x - r.width - 12f;
            if (r.yMax > ReferenceHeight) r.y = mouseGui.y - r.height - 12f;
            GUI.Box(r, GUIContent.none, panelStyle); // not added to panels, so it never blocks clicks
            GUI.Label(Shrink(r, 8f), text, smallStyle);
        }

        private void DrawGameOver(float width, float height)
        {
            bool won = game.CurrentPhase == WarGame.Phase.Won;
            var player = game.Player;
            var winner = game.State.Winner;
            string story;
            if (won)
                story = $"{player.Name} rules {player.Territories.Count} countries after {game.Turn} turns.";
            else if (winner != null && !winner.IsPlayer)
                story = $"{winner.Name} conquered {winner.Territories.Count} countries first, on turn {game.Turn}.";
            else
                story = $"{player.Name} was conquered on turn {game.Turn}.";

            var r = Panel(new Rect(width / 2f - 300f, height / 2f - 130f, 600f, 260f));
            GUILayout.BeginArea(Shrink(r, 24f));
            GUILayout.Label(won ? "VICTORY" : "DEFEAT", bigStyle);
            GUILayout.Label(story, textStyle);
            GUILayout.FlexibleSpace();
            if (Ui.IconButton(GUILayoutUtility.GetRect(100f, 46f, GUILayout.ExpandWidth(true)), "reset", "Play again", true)) game.Restart();
            GUILayout.EndArea();
        }

        private void DrawTroopLabels()
        {
            if (cam == null || Event.current.type != EventType.Repaint) return;
            float pixelsPerUnit = Screen.height / (2f * cam.orthographicSize);

            foreach (var c in game.Countries)
            {
                float sizePx = Mathf.Max(c.Bounds.width, c.Bounds.height) * pixelsPerUnit;
                bool important = c == game.Selected || c == game.Hovered;
                if (sizePx < minLabelPixels && !important) continue;

                Vector3 sp = cam.WorldToScreenPoint(c.Center);
                if (sp.x < 0 || sp.y < 0 || sp.x > Screen.width || sp.y > Screen.height) continue;

                var center = new Vector2(sp.x / scale, (Screen.height - sp.y) / scale);
                string text = c.Troops.ToString();

                // Above the number: the flag of the nation ruling here now. Below it: the country's name, where it fits.
                float width = sizePx / scale;
                if (width > 44f || important) Ui.Flag(new Vector2(center.x, center.y - 20f), 17f, FlagLibrary.Get(c.Owner.Homeland.Flag));
                Ui.MapName.fontSize = 14;
                float nameWidth = Ui.MapName.CalcSize(new GUIContent(c.Name)).x;
                if (nameWidth < width * 0.9f || important) Ui.MapText(new Rect(center.x - nameWidth / 2f, center.y + 10f, nameWidth, 20f), c.Name, 14);
                // Gold label = a capital that matters: yours, or one holding a nation of 2+ countries together.
                bool capital = game.State != null && game.State.Settings.CapitalSurrender && game.State.IsCapital(c)
                               && (c.Owner.IsPlayer || c.Owner.Territories.Count > 1);
                labelStyle.normal.background = capital ? (c.Owner.IsPlayer ? labelOwnCapitalTexture : labelCapitalTexture)
                                                       : (c.Owner.IsPlayer ? labelOwnTexture : labelTexture);
                var size = labelStyle.CalcSize(new GUIContent(text));
                var r = new Rect(center.x - size.x / 2f, center.y - size.y / 2f, size.x, size.y);
                GUI.Label(r, text, labelStyle);
            }
        }

        // ---------- Styles ----------

        private static Rect Shrink(Rect r, float by) => new Rect(r.x + by, r.y + by, r.width - by * 2f, r.height - by * 2f);

        private static int Percent(int attackers, int defenders, bool sea) =>
            Mathf.RoundToInt(BattleResolver.EstimateOdds(attackers, defenders, sea) * 100f);

        private void EnsureStyles()
        {
            panelStyle = Ui.Panel;
            if (labelStyle != null) return;

            labelTexture = MakeTexture(new Color(0f, 0f, 0f, 0.6f));
            labelOwnTexture = MakeTexture(new Color(0.05f, 0.25f, 0.6f, 0.85f));
            labelCapitalTexture = MakeTexture(new Color(0.55f, 0.38f, 0.02f, 0.92f));    // gold = capital
            labelOwnCapitalTexture = MakeTexture(new Color(0.85f, 0.6f, 0.05f, 0.95f));

            titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold, normal = { textColor = Ui.Ink } };
            textStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, wordWrap = true, normal = { textColor = Ui.Ink } };
            smallStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, wordWrap = false, normal = { textColor = Ui.Soft } };
            logStyle = new GUIStyle(smallStyle) { wordWrap = true };
            hintStyle = new GUIStyle(smallStyle) { fontSize = 13, normal = { textColor = Ui.Soft } };
            capitalStyle = new GUIStyle(smallStyle) { wordWrap = true, normal = { textColor = new Color(0.62f, 0.4f, 0f) } };
            barStyle = new GUIStyle(GUI.skin.label) { fontSize = 17, wordWrap = false, normal = { textColor = Ui.Ink } };
            bigStyle = new GUIStyle(titleStyle) { fontSize = 48, alignment = TextAnchor.MiddleCenter };
            labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                padding = new RectOffset(5, 5, 1, 1),
                normal = { textColor = Color.white, background = labelTexture },
            };
        }

        private static Texture2D MakeTexture(Color color)
        {
            var t = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
            t.SetPixel(0, 0, color);
            t.Apply();
            return t;
        }

        private void OnDestroy()
        {
            if (labelTexture != null) Destroy(labelTexture);
            if (labelOwnTexture != null) Destroy(labelOwnTexture);
            if (labelCapitalTexture != null) Destroy(labelCapitalTexture);
            if (labelOwnCapitalTexture != null) Destroy(labelOwnCapitalTexture);
        }
    }
}
