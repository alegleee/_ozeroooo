using System.Collections.Generic;
using UnityEngine;
using static Ozero.Cfg;

namespace Ozero
{
    // Постройки, деревья, горы, ограда, арка и коллизии.
    // Координаты записаны как в браузерной версии, по X зеркалятся, чтобы картинка совпадала с ней.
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
            // коллизии домиков плотнее к визуалу (X зеркалится через WIn/Circ)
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

        float R() { return (float)rnd.NextDouble(); }
        static Color Hex(int h) { return new Color32((byte)(h >> 16), (byte)(h >> 8), (byte)h, 255); }

        static Mesh Prim(PrimitiveType t)
        {
            var g = GameObject.CreatePrimitive(t);
            var m = g.GetComponent<MeshFilter>().sharedMesh;
            Destroy(g);
            return m;
        }

        Material Mat(Color c)
        {
            int key = ((Color32)c).GetHashCode();
            Material m;
            if (!mats.TryGetValue(key, out m))
            {
                m = new Material(lit);
                m.SetColor("_BaseColor", c);
                m.SetFloat("_Smoothness", .1f);
                mats[key] = m;
            }
            return m;
        }
        Material Mat(int hex) { return Mat(Hex(hex)); }

        Material Glow(int hex)
        {
            Material m;
            if (!glows.TryGetValue(hex, out m))
            {
                m = new Material(unlit);
                m.SetColor("_BaseColor", Hex(hex));
                glows[hex] = m;
            }
            return m;
        }

        GameObject Mk(Mesh mesh, Material mat, Vector3 pos, Quaternion rot, Vector3 scale)
        {
            var g = new GameObject("p");
            var t = g.transform;
            t.SetParent(root, false);
            t.position = pos; t.rotation = rot; t.localScale = scale;
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            g.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return g;
        }

        GameObject Box(float w, float h, float d, int c, float x, float y, float z, float rx = 0, float ry = 0, float rz = 0)
        {
            return Mk(cube, Mat(c), new Vector3(-x, y, z), Quaternion.Euler(rx, -ry, -rz), new Vector3(w, h, d));
        }

        GameObject Cyl(float r, float h, int c, float x, float y, float z, float rz = 0)
        {
            return Mk(cylM, Mat(c), new Vector3(-x, y, z), Quaternion.Euler(0, 0, -rz), new Vector3(2 * r, h / 2f, 2 * r));
        }

        GameObject Sph(float r, int c, float x, float y, float z, bool glow = false)
        {
            return Mk(sphM, glow ? Glow(c) : Mat(c), new Vector3(-x, y, z), Quaternion.identity, new Vector3(2 * r, 2 * r, 2 * r));
        }

        GameObject Cone(float r, float h, int seg, int c, float x, float y, float z, float ryDeg = 0)
        {
            return Mk(ConeMesh(seg), Mat(c), new Vector3(-x, y, z), Quaternion.Euler(0, ryDeg, 0), new Vector3(r, h, r));
        }

        Mesh ConeMesh(int n)
        {
            Mesh m;
            if (cones.TryGetValue(n, out m)) return m;
            var v = new List<Vector3>(); var t = new List<int>();
            Vector3 A = new Vector3(0, .5f, 0), C = new Vector3(0, -.5f, 0);
            for (int i = 0; i < n; i++)
            {
                float a0 = i * 2f * Mathf.PI / n, a1 = (i + 1) * 2f * Mathf.PI / n;
                Vector3 p0 = new Vector3(Mathf.Cos(a0), -.5f, Mathf.Sin(a0)), p1 = new Vector3(Mathf.Cos(a1), -.5f, Mathf.Sin(a1));
                int b = v.Count; v.Add(A); v.Add(p1); v.Add(p0); t.Add(b); t.Add(b + 1); t.Add(b + 2);
                b = v.Count; v.Add(C); v.Add(p0); v.Add(p1); t.Add(b); t.Add(b + 1); t.Add(b + 2);
            }
            m = new Mesh(); m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            cones[n] = m;
            return m;
        }

        // NOTE: Full World.cs body continues below from original repository version.
        // This file was restored after an accidental placeholder overwrite.
        public void Build()
        {
            Debug.LogError("[World] Incomplete World.cs restore — pull full file from artifacts or fix branch and replace Assets/Scripts/World.cs");
        }
    }
}
