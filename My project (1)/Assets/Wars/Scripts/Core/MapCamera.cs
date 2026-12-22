using System;
using UnityEngine;

namespace Wars
{
    /// <summary>
    /// Map camera: WASD / arrows or right/middle-mouse drag to pan, scroll wheel to zoom toward the cursor.
    /// The left button drags too, and on the globe dragging turns the world. On the flat map the right button (or two fingers) turns and leans the camera.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    [DefaultExecutionOrder(-40)] // before everything that is drawn on the map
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
        private float zoomWait, yawGoal, tiltGoal, twisted, stillFor; // what is still to come: the camera glides there
        private Vector2 glide;                                        // the map keeps moving a little after you let go
        private static MapCamera me;

        private void Awake()
        {
            cam = GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = SeaColor;
            me = this;
            Map3D.Yaw = Map3D.Tilt = 0f;
            Map3D.Place(cam, startPosition, startZoom, false);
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
            North();
            if (view != null && view.Globe) LookAt(view.GlobeCentre, cam.orthographicSize);
        }

        /// <summary>Puts north up again, at once.</summary>
        public void North()
        {
            yawGoal = tiltGoal = Map3D.Yaw = Map3D.Tilt = zoomWait = 0f;
            glide = Vector2.zero;
        }

        /// <summary>Is the map turned or leaned by the player? Then there is a button that puts it back.</summary>
        public static bool Turned => me != null && Map3D.On && (Mathf.Abs(me.yawGoal) > 2f || Mathf.Abs(me.tiltGoal) > 2f);
        public static void TurnBack() { if (me != null) me.yawGoal = me.tiltGoal = 0f; }

        private void Turn(bool blocked, float dt)
        {
            Vector2 keys = GameInput.TurnKeys;
            yawGoal += keys.x * 70f * dt;
            tiltGoal += keys.y * 40f * dt;
            if (GameInput.TurnHeld && !blocked)
            {
                Vector2 moved = GameInput.PointerDelta * (900f / Mathf.Max(1, Screen.height));
                yawGoal += moved.x * 0.16f;
                tiltGoal -= moved.y * 0.12f;
            }
            if (GameInput.ByTouch)
            {
                twisted = GameInput.DragHeld ? twisted + GameInput.Twist : 0f;
                if (Mathf.Abs(twisted) > 9f) yawGoal -= GameInput.Twist; // a small turn while zooming is not meant
                tiltGoal += GameInput.Together * (62f / Mathf.Max(1, Screen.height));
            }
            yawGoal = Mathf.Clamp(yawGoal, -Map3D.MostYaw, Map3D.MostYaw);
            float lean = Map3D.LeanFor(cam.orthographicSize);
            tiltGoal = Mathf.Clamp(tiltGoal, -lean, Map3D.MostLean - lean);
            float soft = 1f - Mathf.Exp(-11f * dt);
            Map3D.Yaw = Mathf.Abs(yawGoal - Map3D.Yaw) < 0.02f ? yawGoal : Mathf.Lerp(Map3D.Yaw, yawGoal, soft);
            Map3D.Tilt = Mathf.Abs(tiltGoal - Map3D.Tilt) < 0.02f ? tiltGoal : Mathf.Lerp(Map3D.Tilt, tiltGoal, soft);
        }

        public void LookAt(Vector2 lonLat, float zoom)
        {
            glide = Vector2.zero;
            zoomWait = 0f;
            bool globe = view != null && view.Globe;
            if (globe) view.GlobeCentre = lonLat;
            Vector2 p = globe ? Vector2.zero : lonLat;
            Map3D.Place(cam, p, Mathf.Clamp(zoom, minZoom, maxZoom), globe);
        }

        private void LateUpdate()
        {
            float size = cam.orthographicSize;
            Vector2 pointer = GameInput.PointerScreen;
            bool blocked = overUi != null && overUi(pointer);

            float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0.0005f, 0.1f);
            bool flat = Map3D.On && !(view != null && view.Globe);
            if (flat) Turn(blocked, dt);

            // How far to pan this frame, in map units.
            Vector2 keys = GameInput.Typing ? Vector2.zero : GameInput.Move * (size * keyPanSpeed * dt), pan = flat ? (Vector2)(Quaternion.Euler(0f, 0f, Map3D.Yaw) * keys) : keys;

            if (GameInput.ClickPressed)
            {
                leftHeld = leftDragPans && !blocked;
                leftStart = pointer;
                LeftDragged = false;
            }
            if (leftHeld && (pointer - leftStart).sqrMagnitude > 64f) LeftDragged = true;
            if (!GameInput.ClickHeld) leftHeld = false;

            bool dragging = GameInput.DragHeld && !(flat && (GameInput.TurnHeld || GameInput.Together != 0f)) || leftHeld && LeftDragged;
            if (dragging)
            {
                Vector2 moved = GameInput.PointerDelta;
                if (Map3D.On) pan += Map3D.Flat(cam, pointer - moved) - Map3D.Flat(cam, pointer); // the ground stays under the finger
                else pan -= moved * (2f * size / Mathf.Max(1, Screen.height));
                stillFor = moved.sqrMagnitude > 0f ? 0f : stillFor + dt;
                glide = Vector2.Lerp(glide, stillFor > 0.06f ? Vector2.zero : pan / dt, 1f - Mathf.Exp(-18f * dt));
            }
            else if (glide.sqrMagnitude > size * size * 1e-5f)
            {
                pan += glide * dt;
                glide *= Mathf.Exp(-5.5f * dt);
            }
            else glide = Vector2.zero;

            float scroll = blocked ? 0f : GameInput.Scroll;
            if (!GameInput.ByTouch) // the wheel turns in steps, the camera glides
            {
                zoomWait = Mathf.Clamp(zoomWait + scroll, -8f, 8f);
                scroll = Mathf.Abs(zoomWait) < 0.01f ? zoomWait : zoomWait * (1f - Mathf.Exp(-13f * dt));
                zoomWait -= scroll;
            }
            if (GameInput.ByTouch) leftHeld &= !GameInput.DragHeld; // two fingers took over
            bool zooming = Mathf.Abs(scroll) > 0.0001f;
            float newSize = zooming ? Mathf.Clamp(size * Mathf.Pow(1f - zoomStep, scroll), minZoom, maxZoom) : size;

            if (view != null && view.Globe)
            {
                Map3D.Place(cam, Vector2.zero, newSize, true);
                Vector2 turn = pan / MapEditorView.GlobeRadius * Mathf.Rad2Deg;
                turn.x /= Mathf.Max(0.2f, Mathf.Cos(view.GlobeCentre.y * Mathf.Deg2Rad));
                Vector2 c = view.GlobeCentre + turn;
                view.GlobeCentre = new Vector2(Mathf.Repeat(c.x + 180f, 360f) - 180f, Mathf.Clamp(c.y, -85f, 85f));
                return;
            }

            Vector2 pos = Map3D.Centre + pan;
            if (zooming)
            {
                // Zoom toward the cursor.
                Vector2 before = Map3D.Flat(cam, pointer);
                Map3D.Place(cam, Map3D.Centre, newSize, false);
                pos += before - Map3D.Flat(cam, pointer);
            }

            // Keep the map on screen.
            Rect bounds = map != null ? map.WorldBounds : new Rect(-180f, -60f, 360f, 145f);
            pos.x = Mathf.Clamp(pos.x, bounds.xMin, bounds.xMax);
            pos.y = Mathf.Clamp(pos.y, Mathf.Min(bounds.yMin, South), bounds.yMax);
            Map3D.Place(cam, pos, newSize, false);

            // Borders get thinner as you zoom in so they stay crisp.
            if (map != null && !Mathf.Approximately(newSize, lastZoom))
            {
                lastZoom = newSize;
                map.SetBorderWidth(newSize * 0.0022f);
            }
        }
    }
}
