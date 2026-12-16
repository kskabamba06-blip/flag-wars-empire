using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Wars
{
    /// <summary>
    /// The map editor: click a country to change it, or pick a tool and click land to use it.
    /// The panels and buttons are in MapEditorHud, the edits themselves in EditableMap.
    /// </summary>
    public class MapEditor : MonoBehaviour, IMapScreen
    {
        public enum Tool { None, TakeLand, JoinCountry, Cut, Paint }

        private const string AutosaveName = "Autosave";

        public EditableMap Map { get; private set; }
        public MapEditorView View { get; private set; }
        public MapNation Selected { get; private set; }
        /// <summary>The province that was clicked last.</summary>
        public MapRegion Region { get; private set; }
        /// <summary>A second click on a country picks just the province.</summary>
        public bool ProvincePicked { get; private set; }
        public Tool CurrentTool { get; private set; }
        public bool HasCutStart { get; private set; }
        public Vector2 CutStart { get; private set; }
        public string Message { get; private set; } = "";
        public float MessageUntil { get; private set; }
        public string Error { get; private set; }

        /// <summary>The colour the paint tool uses.</summary>
        public Color PaintColor = new Color(0.61f, 0.48f, 0.3f);
        public WarScreen War => hud != null ? hud.War : null;

        private MapEditorHud hud;
        private MapCamera mapCamera;
        private Camera cam;
        private bool dirty = true, changedSinceSave, pressedHere;
        private int seenShape = -1, seenLook = -1;

        private static string MapsFolder => Path.Combine(Application.persistentDataPath, "Maps");

        // ---------- Opening and closing ----------

        public void Open()
        {
            if (Map == null && Error == null) Load();
            enabled = true;
            pressedHere = false; // the click that opened this screen is not a click on the map
            if (hud != null) hud.enabled = true;
            if (View != null) View.gameObject.SetActive(true);
            dirty = true;
        }

        public void Close()
        {
            War?.Leave();
            if (Map != null && (changedSinceSave || seenShape != Map.ShapeVersion)) Save(AutosaveName);
            GameInput.Typing = false;
            EarthBackdrop.Season = -1f;
            EarthBackdrop.Night = false;
            enabled = false;
            if (hud != null) hud.enabled = false;
            if (View != null) View.gameObject.SetActive(false);
        }

        private void Load()
        {
            hud = gameObject.AddComponent<MapEditorHud>();
            hud.Use(this);
            mapCamera = FindAnyObjectByType<MapCamera>();
            cam = Camera.main;
            try
            {
                var provinces = Resources.Load<TextAsset>("Maps/provinces");
                var countries = Resources.Load<TextAsset>("Maps/countries");
                if (provinces != null) Map = EditableMap.FromProvinces(provinces.bytes);
                else if (countries != null) Map = EditableMap.FromCountries(countries.text);
                else Error = "Map file not found. It should be at Assets/Resources/Maps/countries.json";
            }
            catch (Exception e)
            {
                Error = "Could not read the map file: " + e.Message;
                Debug.LogException(e);
            }
            if (Map == null) return;

            View = new GameObject("Map Editor").AddComponent<MapEditorView>();
            View.transform.SetParent(transform, false);
            View.Build(Map);
            Debug.Log($"[Wars] Map editor ready: {Map.Nations.Count} countries, {Map.Regions.Count} pieces of land.");
        }

        private void OnApplicationFocus(bool focus)
        {
            if (focus || Application.platform != RuntimePlatform.WebGLPlayer) return;
            if (Map != null && changedSinceSave) Save(AutosaveName);
        }

        private void OnApplicationQuit()
        {
            War?.Leave();
            if (Map != null && (changedSinceSave || (seenShape >= 0 && seenShape != Map.ShapeVersion))) Save(AutosaveName);
        }

        // ---------- Every frame ----------

        private void Update()
        {
            if (Map == null) return;
            EarthBackdrop.Season = hud.Winter ? 0.07f : -1f;
            War.Update();
            if (GameInput.CancelPressed && !War.Busy)
            {
                if (CurrentTool != Tool.None) UseTool(Tool.None);
                else Select(null, null);
            }
            if (GameInput.ClickPressed) pressedHere = true;
            if (pressedHere && GameInput.ClickReleased && mapCamera != null && !mapCamera.LeftDragged && !IsPointerOverUi(GameInput.PointerScreen))
                OnMapClicked();

            if (seenShape != Map.ShapeVersion || seenLook != Map.LookVersion)
            {
                if (seenShape >= 0) changedSinceSave = true;
                seenShape = Map.ShapeVersion;
                seenLook = Map.LookVersion;
                FindSelectionAgain();
                dirty = true;
            }
            if (!dirty) return;
            dirty = false;
            View.Refresh(Selected, ProvincePicked ? Region : null);
        }

        public bool IsPointerOverUi(Vector2 screen) => WarSound.Covers(screen) || (hud != null && hud.IsOver(screen));

        private void OnMapClicked()
        {
            Vector2 world = cam.ScreenToWorldPoint(GameInput.PointerScreen);
            bool hit = View.Unproject(world, out Vector2 lonLat);

            if (War.Active)
            {
                War.Click(hit ? Map.NationAt(lonLat) : null);
                return;
            }

            if (CurrentTool == Tool.Cut)
            {
                if (!hit) return;
                if (!HasCutStart) { CutStart = lonLat; HasCutStart = true; return; }
                HasCutStart = false;
                if (Map.Split(Region, CutStart, lonLat))
                {
                    UseTool(Tool.None);
                    Say("Cut in two. Click a half to change it.");
                }
                else Say("The line must cross " + Region?.Name + ". Try again.");
                return;
            }

            var region = hit ? Map.RegionAt(lonLat) : null;
            if (CurrentTool == Tool.TakeLand && Selected != null)
            {
                if (region == null) return;
                if (Map.NationAt(lonLat) == Selected && region.Owner == Selected)
                {
                    Say(region.Name + " already belongs to " + Selected.Name + ".");
                    return;
                }
                Map.Give(region, Selected);
                Say(Selected.Name + " took " + region.Name + ".");
                return;
            }
            if (CurrentTool == Tool.JoinCountry && Selected != null)
            {
                if (region == null || region.Owner == Selected) return;
                var into = region.Owner;
                string from = Selected.Name;
                Map.Merge(Selected, into);
                UseTool(Tool.None);
                Select(into, null);
                Say(from + " joined " + into.Name + ".");
                return;
            }
            var nation = (hit ? Map.NationAt(lonLat) : null) ?? region?.Owner;
            if (CurrentTool == Tool.Paint)
            {
                if (nation == null) return;
                Map.RememberForUndo();
                nation.Color = PaintColor;
                nation.Painted = true;
                nation.FillWithFlag = false;
                Map.LookChanged();
                return;
            }
            Select(nation, region);
        }

        // ---------- Used by the panels ----------

        public void Select(MapNation nation, MapRegion region)
        {
            // Clicking the same country again goes from the country to the province, and back.
            ProvincePicked = nation != null && nation == Selected && region != null && region.Owner == nation && nation.Regions.Count > 1
                             && !(ProvincePicked && Region == region);
            Selected = nation;
            Region = region;
            if (nation == null && CurrentTool != Tool.Paint) UseTool(Tool.None);
            hud.StopTyping();
            dirty = true;
        }

        public void UseTool(Tool tool)
        {
            CurrentTool = tool;
            HasCutStart = false;
        }

        /// <summary>Call when a view button (flag map, provinces) changes.</summary>
        public void Redraw() => dirty = true;

        public void MakeCountryFromProvince()
        {
            var nation = Map.MakeNewNation(Region);
            if (nation == null)
            {
                Say("This country has only one piece of land. Cut it first.");
                return;
            }
            Select(nation, Region);
            Say(nation.Name + " is now a country.");
        }

        public void FlyTo(MapNation nation)
        {
            Rect area = MapEditorView.MainArea(nation);
            float zoom = Mathf.Max(area.height * 0.8f, area.width * 0.8f / Mathf.Max(0.5f, cam.aspect));
            mapCamera.LookAt(area.center, Mathf.Max(zoom, 3f));
        }

        public void ToggleGlobe()
        {
            if (!View.Globe)
            {
                Vector2 centre = cam.transform.position;
                View.SetGlobe(true);
                mapCamera.LookAt(centre, 88f);
            }
            else
            {
                Vector2 centre = View.GlobeCentre;
                View.SetGlobe(false);
                mapCamera.LookAt(centre, 45f);
            }
        }

        public void Say(string message)
        {
            Message = message;
            MessageUntil = Time.unscaledTime + 4f;
        }

        // Undo and loading can replace the country objects, so find them again by id.
        private void FindSelectionAgain()
        {
            if (Selected != null && !Map.Nations.Contains(Selected)) Selected = Map.NationById(Selected.Id);
            if (Region != null && !Map.Regions.Contains(Region)) Region = Map.RegionById(Region.Id) ?? Map.RegionById(Region.Id + "/1");
            if (Region == null || Region.Owner != Selected) ProvincePicked = false;
            if (Selected == null && CurrentTool != Tool.Paint) UseTool(Tool.None);
        }

        // ---------- Saved maps ----------

        public List<string> SavedMaps()
        {
            var names = new List<string>();
            if (Directory.Exists(MapsFolder))
                foreach (var path in Directory.GetFiles(MapsFolder, "*.json")) names.Add(Path.GetFileNameWithoutExtension(path));
            names.Sort();
            return names;
        }

        /// <summary>Changes the whole map to a year from history. One Undo brings the old map back.</summary>
        public void GoTo(Era era)
        {
            Select(null, null);
            Map.GoTo(era);
            Say("Welcome to " + era.Year + ". Undo brings your map back.");
        }

        public void Save(string mapName)
        {
            foreach (char c in Path.GetInvalidFileNameChars()) mapName = mapName.Replace(c, ' ');
            mapName = mapName.Trim(' ', '.');
            if (mapName.Length == 0)
            {
                Say("Type a name for your map first.");
                return;
            }
            try
            {
                Directory.CreateDirectory(MapsFolder);
                File.WriteAllText(Path.Combine(MapsFolder, mapName + ".json"), Map.ToJson());
                changedSinceSave = false;
                Say("Saved \"" + mapName + "\".");
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Say("Could not save: " + e.Message);
            }
        }

        public void LoadSaved(string mapName)
        {
            try
            {
                bool ok = Map.LoadJson(File.ReadAllText(Path.Combine(MapsFolder, mapName + ".json")));
                Say(ok ? "Opened \"" + mapName + "\"." : "That file is not a saved map.");
            }
            catch (IOException e)
            {
                Say("Could not open it: " + e.Message);
            }
        }
    }
}
