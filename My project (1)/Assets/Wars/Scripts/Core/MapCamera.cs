using System;
using UnityEngine;

namespace Wars
{
    /// <summary>
    /// Map camera: WASD / arrows or right/middle-mouse drag to pan, scroll wheel to zoom toward the cursor.
    /// In the map editor the left button drags too, and on the globe dragging turns the world.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class MapCamera : MonoBehaviour
    {
        public static readonly Color SeaColor = new Color(0.72f, 0.87f, 0.97f);

        [SerializeField] private float startZoom = 45f;
        [SerializeField] private Vector2 startPosition = new Vector2(15f, 25f);
        [SerializeField] private float minZoom = 1.5f;
        [SerializeField] private float maxZoom = 90f;
        [SerializeField] private float zoomStep = 0.12f;
        [SerializeField] private float keyPanSpeed = 1.2f;

        /// <summary>True while (and just after) the left button dragged the map, so it doesn't count as a click.</summary>
        public bool LeftDragged { get; private set; }

        private Camera cam;
        private WorldMapBuilder map;
        private Func<Vector2, bool> overUi;
        private MapEditorView view;
        private bool leftDragPans, leftHeld;
        private Vector2 leftStart;
        private float lastZoom = -1f;

        private void Awake()
        {
            cam = GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = startZoom;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = SeaColor;
            transform.position = new Vector3(startPosition.x, startPosition.y, -10f);
        }

        private void Start()
        {
            map = FindAnyObjectByType<WorldMapBuilder>();
        }

        /// <summary>How far south the view may go. Lower than the map's own edge only for a country in Antarctica.</summary>
        public float South { get; set; } = 90f;

        /// <summary>Which screen is in charge: its panels block the mouse, and the editor's globe is turned by dragging.</summary>
        public void Use(Func<Vector2, bool> pointerOverUi, MapEditorView editorView, bool leftDrag)
        {
            overUi = pointerOverUi;
            bool leavingGlobe = view != null && view.Globe && editorView == null;
            view = editorView;
            if (leavingGlobe) LookAt(startPosition, startZoom); // the flat map needs its own view
            leftDragPans = leftDrag;
            leftHeld = LeftDragged = false;
            if (view != null && view.Globe) LookAt(view.GlobeCentre, cam.orthographicSize);
        }

        public void LookAt(Vector2 lonLat, float zoom)
        {
            bool globe = view != null && view.Globe;
            if (globe) view.GlobeCentre = lonLat;
            Vector2 p = globe ? Vector2.zero : lonLat;
            transform.position = new Vector3(p.x, p.y, -10f);
            cam.orthographicSize = Mathf.Clamp(zoom, minZoom, maxZoom);
        }

        private void LateUpdate()
        {
            float size = cam.orthographicSize;
            Vector2 pointer = GameInput.PointerScreen;
            bool blocked = overUi != null && overUi(pointer);

            // How far to pan this frame, in map units.
            Vector2 pan = GameInput.Typing ? Vector2.zero : GameInput.Move * (size * keyPanSpeed * Time.unscaledDeltaTime);

            if (GameInput.ClickPressed)
            {
                leftHeld = leftDragPans && !blocked;
                leftStart = pointer;
                LeftDragged = false;
            }
            if (leftHeld && (pointer - leftStart).sqrMagnitude > 64f) LeftDragged = true;
            if (!GameInput.ClickHeld) leftHeld = false;

            if (GameInput.DragHeld || (leftHeld && LeftDragged))
                pan -= GameInput.PointerDelta * (2f * size / Mathf.Max(1, Screen.height));

            float scroll = blocked ? 0f : GameInput.Scroll;
            if (GameInput.ByTouch) leftHeld &= !GameInput.DragHeld; // two fingers took over
            bool zooming = Mathf.Abs(scroll) > 0.001f;
            float newSize = zooming ? Mathf.Clamp(size * Mathf.Pow(1f - zoomStep, scroll), minZoom, maxZoom) : size;

            if (view != null && view.Globe)
            {
                cam.orthographicSize = newSize;
                transform.position = new Vector3(0f, 0f, -10f);
                Vector2 turn = pan / MapEditorView.GlobeRadius * Mathf.Rad2Deg;
                turn.x /= Mathf.Max(0.2f, Mathf.Cos(view.GlobeCentre.y * Mathf.Deg2Rad));
                Vector2 c = view.GlobeCentre + turn;
                view.GlobeCentre = new Vector2(Mathf.Repeat(c.x + 180f, 360f) - 180f, Mathf.Clamp(c.y, -85f, 85f));
                return;
            }

            Vector3 pos = transform.position + (Vector3)pan;
            if (zooming)
            {
                // Zoom toward the cursor.
                Vector3 before = cam.ScreenToWorldPoint(pointer);
                cam.orthographicSize = newSize;
                pos += before - cam.ScreenToWorldPoint(pointer);
            }

            // Keep the map on screen.
            Rect bounds = map != null ? map.WorldBounds : new Rect(-180f, -60f, 360f, 145f);
            pos.x = Mathf.Clamp(pos.x, bounds.xMin, bounds.xMax);
            pos.y = Mathf.Clamp(pos.y, Mathf.Min(bounds.yMin, South), bounds.yMax);
            pos.z = -10f;
            transform.position = pos;

            // Borders get thinner as you zoom in so they stay crisp.
            if (map != null && !Mathf.Approximately(newSize, lastZoom))
            {
                lastZoom = newSize;
                map.SetBorderWidth(newSize * 0.0022f);
            }
        }
    }
}
