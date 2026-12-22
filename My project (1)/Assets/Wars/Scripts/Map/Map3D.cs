using UnityEngine;

namespace Wars
{
    /// <summary>
    /// The world map in 3D: the camera leans over the map, and mountains stand up out of it.
    /// The map lies flat as before (x = longitude, y = latitude), and "up" is towards the camera (-z). The globe still uses the old flat camera.
    /// </summary>
    public static class Map3D
    {
        private const float Fov = 30f;
        private static readonly int LiftId = Shader.PropertyToID("_WarsLift"), EyeId = Shader.PropertyToID("_WarsEye"), InfoId = Shader.PropertyToID("_WarsInfo");

        /// <summary>The middle of the view: longitude and latitude, or 0 on the globe.</summary>
        public static Vector2 Centre { get; private set; }
        /// <summary>Half the height of the view in degrees at its middle, like the size of a flat camera.</summary>
        public static float Size { get; private set; } = 45f;
        /// <summary>How far the camera leans, in degrees. 0 = it looks straight down.</summary>
        public static float Lean { get; private set; }
        /// <summary>How many degrees a mountain of 8 km sticks out of the map.</summary>
        public static float Lift { get; private set; }
        /// <summary>False on the globe.</summary>
        public static bool On { get; private set; }
        /// <summary>From the camera to the middle of the view.</summary>
        public static float Distance { get; private set; } = 100f;
        private static Matrix4x4 view = Matrix4x4.identity;

        /// <summary>Turns a model (y is up) so that it stands on the map.</summary>
        public static readonly Quaternion Stand = Quaternion.Euler(-90f, 0f, 0f);

        /// <summary>How far the player turned the map, in degrees. 0 = north is up.</summary>
        public static float Yaw { get; set; }
        /// <summary>How much more (or less) the player lets the camera lean than it does by itself.</summary>
        public static float Tilt { get; set; }
        public const float MostYaw = 75f, MostLean = 62f;

        public static float LeanFor(float size) => Mathf.Lerp(50f, 7f, Mathf.Pow(Mathf.InverseLerp(3f, 90f, size), 0.62f));

        /// <summary>Puts the camera of the map in its place. cam.orthographicSize keeps the size in 3D too, because many screens ask for it.</summary>
        public static void Place(Camera cam, Vector2 centre, float size, bool globe)
        {
            Centre = centre;
            Size = size;
            On = !globe;
            cam.orthographicSize = size;
            cam.orthographic = globe;
            if (globe)
            {
                Lean = Lift = 0f;
                cam.transform.SetPositionAndRotation(new Vector3(centre.x, centre.y, -10f), Quaternion.identity);
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = 1000f;
            }
            else
            {
                Lean = Mathf.Clamp(LeanFor(size) + Tilt, 0f, MostLean);
                Lift = Mathf.Clamp(size * 0.3f, 0.6f, 6f);
                Distance = size / Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad);
                cam.fieldOfView = Fov;
                var turn = Quaternion.Euler(0f, 0f, Yaw) * Quaternion.Euler(-Lean, 0f, 0f);
                cam.transform.SetPositionAndRotation(new Vector3(centre.x, centre.y, 0f) - turn * Vector3.forward * Distance, turn);
                cam.nearClipPlane = Distance * 0.12f;
                cam.farClipPlane = Distance * 8f + 40f;
            }
            view = cam.projectionMatrix * cam.worldToCameraMatrix;
            Shader.SetGlobalVector(EyeId, new Vector4(Distance, Lean / 50f, On ? 1f : 0f, size));
        }

        /// <summary>Tells the shaders how high the mountains are. step = the distance between two corners of the land, in degrees.</summary>
        public static void TellShaders(float step, int infoWidth) => Shader.SetGlobalVector(LiftId, new Vector4(On ? Lift : 0f, Mathf.Max(0f, Mathf.Log(step * infoWidth / 360f, 2f)), 0f, 0f));

        // ---------- Heights ----------

        private const int Wide = 2048, High = 1024;
        private static byte[] heights;

        // The picture with the heights can't be read directly, so a smaller copy comes back from the graphics card once.
        private static void ReadHeights()
        {
            heights = new byte[Wide * High];
            var info = Shader.GetGlobalTexture(InfoId);
            if (info == null) { heights = null; return; }
            var small = RenderTexture.GetTemporary(Wide, High, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            var before = RenderTexture.active;
            Graphics.Blit(info, small);
            RenderTexture.active = small;
            var t = new Texture2D(Wide, High, TextureFormat.RGBA32, false, true);
            t.ReadPixels(new Rect(0, 0, Wide, High), 0, 0);
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(small);
            var pixels = t.GetPixels32();
            for (int i = 0; i < heights.Length; i++) heights[i] = pixels[i].r;
            Solid.Kill(t);
        }

        /// <summary>The height of the land, from 0 (the sea) to 1 (8 km).</summary>
        public static float HeightAt(Vector2 lonLat)
        {
            if (heights == null) ReadHeights();
            if (heights == null) return 0f;
            float x = (lonLat.x / 360f + 0.5f) * Wide - 0.5f, y = (lonLat.y / 180f + 0.5f) * High - 0.5f;
            int i = Mathf.FloorToInt(x), k = Mathf.FloorToInt(y);
            float H(int a, int b) => heights[Mathf.Clamp(b, 0, High - 1) * Wide + ((a % Wide + Wide) % Wide)] / 255f;
            float h = Mathf.Lerp(Mathf.Lerp(H(i, k), H(i + 1, k), x - i), Mathf.Lerp(H(i, k + 1), H(i + 1, k + 1), x - i), y - k);
            return Mathf.Max(0f, h - 0.016f); // the same as WarsHeight in WarsProjection.cginc
        }

        /// <summary>A place on the ground of the map, and above it.</summary>
        public static Vector3 At(Vector2 lonLat, float above = 0f) => new Vector3(lonLat.x, lonLat.y, On ? -HeightAt(lonLat) * Lift - above : 0f);

        // ---------- The screen ----------

        /// <summary>Where a place in the world of the map is on the screen, in pixels from the bottom left. False when it is behind the camera.</summary>
        public static bool Pixel(Vector3 world, out Vector2 pixel)
        {
            float w = view.m30 * world.x + view.m31 * world.y + view.m32 * world.z + view.m33;
            pixel = Vector2.zero;
            if (w <= 0.0001f) return false;
            float x = view.m00 * world.x + view.m01 * world.y + view.m02 * world.z + view.m03, y = view.m10 * world.x + view.m11 * world.y + view.m12 * world.z + view.m13;
            pixel = new Vector2((x / w * 0.5f + 0.5f) * Screen.width, (y / w * 0.5f + 0.5f) * Screen.height);
            return true;
        }

        /// <summary>The place on the map under a pixel of the screen.</summary>
        public static Vector2 Ground(Camera cam, Vector2 pixel)
        {
            if (!On) return cam.ScreenToWorldPoint(pixel);
            var ray = cam.ScreenPointToRay(pixel);
            Vector2 p = Hit(ray, 0f);
            for (int i = 0; i < 5; i++) p = Vector2.Lerp(p, Hit(ray, -HeightAt(p) * Lift), 0.8f); // the mountains stand in the way
            return p;
        }

        /// <summary>The same without mountains: for moving the map, so that it never jumps.</summary>
        public static Vector2 Flat(Camera cam, Vector2 pixel) => On ? Hit(cam.ScreenPointToRay(pixel), 0f) : (Vector2)cam.ScreenToWorldPoint(pixel);

        private static Vector2 Hit(Ray ray, float z)
        {
            float t = (z - ray.origin.z) / Mathf.Max(0.02f, ray.direction.z);
            return ray.origin + ray.direction * t;
        }

        /// <summary>The part of the map that can be seen.</summary>
        public static Rect Seen(Camera cam)
        {
            Vector2 a = Flat(cam, Vector2.zero), b = Flat(cam, new Vector2(Screen.width, 0f)), c = Flat(cam, new Vector2(0f, Screen.height)), d = Flat(cam, new Vector2(Screen.width, Screen.height));
            float Least(float p, float q, float r, float s) => Mathf.Min(Mathf.Min(p, q), Mathf.Min(r, s));
            float Most(float p, float q, float r, float s) => Mathf.Max(Mathf.Max(p, q), Mathf.Max(r, s));
            return Rect.MinMaxRect(Least(a.x, b.x, c.x, d.x), Least(a.y, b.y, c.y, d.y) - Lift, Most(a.x, b.x, c.x, d.x), Most(a.y, b.y, c.y, d.y));
        }
    }
}
