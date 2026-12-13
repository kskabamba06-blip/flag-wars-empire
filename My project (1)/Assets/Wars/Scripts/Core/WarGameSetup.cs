using UnityEngine;

namespace Wars
{
    /// <summary>
    /// Put this on one empty GameObject in a scene and press Play: it adds the world map, the game rules,
    /// the HUD and the map camera. (Menu: Wars > Set Up World Map Scene does this for you.)
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class WarGameSetup : MonoBehaviour
    {
        private void Awake()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = camGo.AddComponent<Camera>();
            }
            if (cam.GetComponent<MapCamera>() == null) cam.gameObject.AddComponent<MapCamera>();

            if (FindAnyObjectByType<WorldMapBuilder>() == null) gameObject.AddComponent<WorldMapBuilder>();
            if (FindAnyObjectByType<WarGame>() == null) gameObject.AddComponent<WarGame>();
            if (FindAnyObjectByType<WarHud>() == null) gameObject.AddComponent<WarHud>();
            if (FindAnyObjectByType<WarSound>() == null) gameObject.AddComponent<WarSound>();
            if (FindAnyObjectByType<NewVersion>() == null) gameObject.AddComponent<NewVersion>();
            if (FindAnyObjectByType<MainMenu>() == null) gameObject.AddComponent<MainMenu>();
        }
    }
}
