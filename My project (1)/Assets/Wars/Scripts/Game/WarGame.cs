using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Wars
{
    /// <summary>
    /// Runs the war in the scene: mouse clicks, turn flow, and map colours.
    /// The rules themselves live in WarState.
    /// You pick a country, then each turn your territories raise troops and you attack or move;
    /// then every computer nation does the same. The first nation to own enough of the world wins.
    /// </summary>
    public class WarGame : MonoBehaviour
    {
        public enum Phase { Loading, ChooseCountry, PlayerTurn, AITurn, Won, Lost }

        public static WarGame Instance { get; private set; }

        [SerializeField] private WarSettings settings = new WarSettings();
        [Tooltip("How long the computer nations' moves take to play out on screen, in seconds. 0 = instant.")]
        [SerializeField] private float aiTurnSeconds = 1.5f;
        [SerializeField] private Color playerColor = new Color(0.15f, 0.55f, 1f);

        public Phase CurrentPhase { get; private set; } = Phase.Loading;
        public WarState State { get; private set; }
        public Country Selected { get; private set; }
        public Country Hovered { get; private set; }

        public Nation Player => State?.Player;
        public int Turn => State != null ? State.Turn : 0;
        public int CountriesToWin => State != null ? State.CountriesToWin : 0;
        public List<string> Log => State != null ? State.Log : emptyLog;
        public List<Country> Countries => map != null ? map.Countries : emptyCountries;
        /// <summary>True while the menu or the map editor is open.</summary>
        public bool Paused { get; set; }
        public bool IsPlayersTurn => CurrentPhase == Phase.PlayerTurn;
        public string MapError => map != null ? map.Error : "No WorldMapBuilder found in the scene.";

        private static readonly List<Country> emptyCountries = new List<Country>();
        private static readonly List<string> emptyLog = new List<string>();

        private WorldMapBuilder map;
        private WarHud hud;
        private Camera cam;
        private bool mapDirty = true;
        private int paintedVersion = -1;

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            map = FindAnyObjectByType<WorldMapBuilder>();
            hud = FindAnyObjectByType<WarHud>();
            cam = Camera.main;

            if (map == null || map.Countries.Count == 0)
            {
                Debug.LogError("[Wars] " + MapError);
                return;
            }
            NewGame();
        }

        /// <summary>Resets every country and goes back to choosing a nation. Used by "Play again".</summary>
        public void NewGame()
        {
            if (map == null || map.Countries.Count == 0) return;
            StopAllCoroutines();
            State = new WarState(map.Countries, settings);
            State.AddLog("Choose the country you want to lead.");
            Selected = null;
            CurrentPhase = Phase.ChooseCountry;
            mapDirty = true;
        }

        public void Restart() => NewGame();

        // ---------- Player controls ----------

        private void Update()
        {
            if (State == null) return;
            if (Paused)
            {
                RefreshMap(); // the menu shows the war map behind it
                return;
            }

            if (IsPlayersTurn || CurrentPhase == Phase.AITurn) WarSound.InWar();
            if (CurrentPhase != Phase.Won && CurrentPhase != Phase.Lost)
            {
                if (cam == null) cam = Camera.main;
                Vector2 pointer = GameInput.PointerScreen;
                bool overUi = hud != null && hud.IsPointerOverUi(pointer);

                Country hovered = null;
                if (!overUi && cam != null) hovered = map.CountryAt(cam.ScreenToWorldPoint(pointer));
                if (hovered != Hovered) { Hovered = hovered; mapDirty = true; }

                if (GameInput.CancelPressed) Select(null);
                // A finger can also be dragging the map, so a tap counts when it lifts.
                var view = cam != null ? cam.GetComponent<MapCamera>() : null;
                bool clicked = GameInput.ByTouch ? GameInput.ClickReleased && (view == null || !view.LeftDragged) : GameInput.ClickPressed;
                if (clicked && !overUi) OnMapClicked(hovered);
                if (IsPlayersTurn && GameInput.EndTurnPressed) EndTurn();
            }

            RefreshMap();
        }

        private void OnMapClicked(Country clicked)
        {
            if (!IsPlayersTurn || clicked == null)
            {
                Select(clicked);
                return;
            }

            bool haveOwnSelected = Selected != null && Selected.Owner == Player;
            if (haveOwnSelected && Selected.IsNeighbor(clicked))
            {
                if (clicked.Owner != Player)
                {
                    // Click: attack with all troops but one. Ctrl + click: send only half.
                    int army = GameInput.CtrlHeld ? Mathf.Max(1, Selected.Troops / 2) : Selected.Troops - 1;
                    WarSound.Attack(State.Attack(Selected, clicked, army));
                    UpdatePhaseFromOutcome();
                    return;
                }
                if (GameInput.ShiftHeld)
                {
                    State.Move(Selected, clicked, Selected.Troops - 1);
                    return;
                }
            }

            Select(clicked == Selected ? null : clicked);
        }

        public void Select(Country country)
        {
            if (Selected == country) return;
            Selected = country;
            mapDirty = true;
        }

        public bool CanAttack(Country from, Country to) => State != null && State.CanAttack(from, to);
        public bool CanMove(Country from, Country to) => State != null && State.CanMove(from, to);

        /// <summary>Called by the HUD's "Lead ... to war" button.</summary>
        public void StartAs(Country country)
        {
            if (CurrentPhase != Phase.ChooseCountry || country == null) return;
            State.ChoosePlayer(country, playerColor);
            CurrentPhase = Phase.PlayerTurn;
            Select(country);
            mapDirty = true;
        }

        /// <summary>"Auto turn" button: your generals attack where the odds are good and move spare troops to the front.</summary>
        public void AutoTurn()
        {
            if (!IsPlayersTurn) return;
            Select(null);
            AIController.TakeTurn(Player, State);
            State.AddLog("Your generals made their moves.");
            UpdatePhaseFromOutcome();
        }

        public void EndTurn()
        {
            if (!IsPlayersTurn) return;
            Select(null);
            StartCoroutine(RunComputerTurns());
        }

        // Plays every computer nation, spread over aiTurnSeconds so you can watch the map change.
        private IEnumerator RunComputerTurns()
        {
            CurrentPhase = Phase.AITurn;
            var order = State.ComputerTurnOrder();
            float start = Time.time;
            int done = 0;

            while (done < order.Count)
            {
                int target = order.Count;
                if (aiTurnSeconds > 0f)
                    target = Mathf.CeilToInt(order.Count * Mathf.Clamp01((Time.time - start) / aiTurnSeconds));
                target = Mathf.Clamp(target, done + 1, order.Count);

                for (; done < target; done++) State.PlayComputerNation(order[done]);
                if (UpdatePhaseFromOutcome()) yield break;
                yield return null;
            }

            State.StartNextTurn();
            CurrentPhase = Phase.PlayerTurn;
            UpdatePhaseFromOutcome();
        }

        private bool UpdatePhaseFromOutcome()
        {
            switch (State.Outcome)
            {
                case WarOutcome.PlayerWon: CurrentPhase = Phase.Won; WarSound.Win(); break;
                case WarOutcome.PlayerLost: CurrentPhase = Phase.Lost; WarSound.Lose(); break;
                default: return false;
            }
            StopAllCoroutines();
            mapDirty = true;
            return true;
        }

        // ---------- Map colours ----------

        private void RefreshMap()
        {
            if (State.Version != paintedVersion) { paintedVersion = State.Version; mapDirty = true; }
            if (!mapDirty) return;
            mapDirty = false;

            bool showTargets = IsPlayersTurn && Selected != null && Selected.Owner == Player && !Selected.HasActed;

            foreach (var c in Countries)
            {
                if (c.View == null) continue;
                Color color = c.Owner.Color;

                if (showTargets && Selected.IsNeighbor(c))
                    color = Color.Lerp(color, c.Owner == Player ? Color.white : new Color(1f, 0.2f, 0.15f), 0.35f);

                if (c == Selected) color = Color.Lerp(color, Color.white, 0.45f);
                else if (c == Hovered) color = Color.Lerp(color, Color.white, 0.2f);

                c.View.SetFill(color);
            }
        }
    }
}
