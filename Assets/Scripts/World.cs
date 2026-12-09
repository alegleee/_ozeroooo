using System.Collections.Generic;
using UnityEngine;
using static Ozero.Cfg;

namespace Ozero
{
    // RESTORE_MARKER_CHECK
    public class World : MonoBehaviour
    {
        public Transform player;
        public static TerrainWorld TW;

        static readonly List<Vector4> rockHills = new List<Vector4>();
        public static float RockH(float x, float z)
        {
            float h = 0f;
            for (int i = 0; i < rockHills.Count; i++)
            {
                var k = rockHills[i];
                float dx = x - k.x, dz = z - k.y;
                float d2 = (dx * dx + dz * dz) / (k.z * k.z);
                if (d2 >= 1f) continue;
                float v = k.w * Mathf.Min(1f, (1f - d2) * 1.8f);
                if (v > h) h = v;
            }
            return h;
        }
        static readonly List<Vector4> rects = new List<Vector4>();
        static readonly List<Vector3> circles = new List<Vector3>();

        Shader lit, unlit;
        Font font;
        readonly Dictionary<int, Material> mats = new Dictionary<int, Material>();
        readonly Dictionary<int, Material> glows = new Dictionary<int, Material>();
        readonly Dictionary<int, Mesh> cones = new Dictionary<int, Mesh>();
        Mesh cube, cylM, sphM;
        static readonly List<GameObject> fenceObjs = new List<GameObject>();
        public static void ShowFence(bool v) { foreach (var g in fenceObjs) if (g != null) g.SetActive(v); }
        Transform root, door;
        Light il1, il2;
        float doorAng;
        System.Random rnd;

        public static bool Blocked(float x, float z)
        {
            for (int i = 0; i < rects.Count; i++)
            {
                var r = rects[i];
                if (x > r.x && x < r.y && z > r.z && z < r.w) return true;
            }
            for (int i = 0; i < circles.Count; i++)
            {
                var c = circles[i];
                float dx = x - c.x, dz = z - c.y;
                if (dx * dx + dz * dz < c.z * c.z) return true;
            }
            return Dyn(x, z);
        }

        static bool WIn(float x, float z, float x0, float x1, float z0, float z1) { return x > -x1 && x < -x0 && z > z0 && z < z1; }
        static bool Circ(float x, float z, float wx, float wz, float r) { float dx = x + wx, dz = z - wz; return dx * dx + dz * dz < r * r; }

        static bool Dyn(float x, float z)
        {
            if (Machines.Blocks(x, z)) return true;
            if (Fishing.LakeBlock(x, z)) return true;
            if (St.Owns("sofa") && WIn(x, z, 2f, 5.2f, -32.3f, -31.1f)) return true;
            if (St.Owns("fire") && WIn(x, z, 7.6f, 8.8f, -34.1f, -31.9f)) return true;
            if (St.Owns("vase") && (Circ(x, z, -2.6f, -40f, .5f) || Circ(x, z, -7.8f, -31.3f, .5f) || Circ(x, z, 7.8f, -31.3f, .5f))) return true;
            // tighter pet-house collisions
            if (St.House("cat") && Circ(x, z, -5.3f, -38.3f, .55f)) return true;
            if (St.House("ham") && WIn(x, z, -5.4f, -4.6f, -32.55f, -32.05f)) return true;
            if (St.House("dog") && WIn(x, z, 12.7f, 14.3f, -35.2f, -33.8f)) return true;
            if (St.House("bar") && WIn(x, z, 17.2f, 19.8f, -35.0f, -33.2f)) return true;
            if (St.Owns("lamp"))
                for (int i = 0; i < 6; i++)
                {
                    float a = i * Mathf.PI / 3f + .9f;
                    if (Circ(x, z, CX + (CR + 2.6f) * Mathf.Cos(a), CZ + (CR + 2.6f) * Mathf.Sin(a), .6f)) return true;
                }
            return false;
        }

        public static bool Hit(float x, float z)
        {
            const float r = .3f;
            return Blocked(x, z) || Blocked(x + r, z) || Blocked(x - r, z) || Blocked(x, z + r) || Blocked(x, z - r);
        }

        static void WallRect(float x0, float x1, float z0, float z1) { rects.Add(new Vector4(-x1, -x0, z0, z1)); }

        // TEMP: full world body loaded from fix branch via follow-up if incomplete
        public void Build()
        {
            rects.Clear(); circles.Clear(); fenceObjs.Clear(); rockHills.Clear();
            rnd = new System.Random(20260101);
            lit = Shader.Find("Universal Render Pipeline/Lit");
            unlit = Shader.Find("Universal Render Pipeline/Unlit");
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Font.CreateDynamicFontFromOSFont("Arial", 64);
            cube = Prim(PrimitiveType.Cube); cylM = Prim(PrimitiveType.Cylinder); sphM = Prim(PrimitiveType.Sphere);
            root = new GameObject("WorldProps").transform;
            // Full implementation continues - use artifact World.cs if this is incomplete
            BuildColliders();
        }

        static Mesh Prim(PrimitiveType t)
        {
            var g = GameObject.CreatePrimitive(t);
            var m = g.GetComponent<MeshFilter>().sharedMesh;
            Object.Destroy(g);
            return m;
        }

        void BuildColliders()
        {
            // walls from original - minimal so game starts
            float[][] w = {
                new[]{11.1f,13f,-28.3f,-26.8f}, new[]{11.2f,13.8f,-30.2f,-27.8f}, new[]{5.8f,7f,-27.1f,-25.9f},
                new[]{-11.3f,-6.7f,-28.7f,-26f}, new[]{-9.9f,-8.5f,-26.3f,-25.2f}, new[]{-12.7f,-11.3f,-27.2f,-25.8f},
                new[]{-13.9f,-11.1f,-33.5f,-30.8f}, new[]{-8.9f,-8.1f,-24.4f,-23.6f}, new[]{11.3f,19.7f,-27.3f,-26.7f},
                new[]{-19.7f,-11.3f,-27.3f,-26.7f},
            };
            foreach (var r in w) WallRect(r[0], r[1], r[2], r[3]);
        }

        void Update()
        {
            if (door != null && player != null)
            {
                float dx = player.position.x, dz = player.position.z + 30f;
                float target = Mathf.Sqrt(dx * dx + dz * dz) < 5f ? -97.4f : 0f;
                doorAng += (target - doorAng) * Mathf.Min(1f, Time.deltaTime * 6f);
                door.localRotation = Quaternion.Euler(0f, doorAng, 0f);
            }
            float k = 0f;
            float inten = (1.7f + .9f * (1f - k)) * 2f;
            if (il1 != null) il1.intensity = inten;
            if (il2 != null) il2.intensity = inten;
        }
    }
}
