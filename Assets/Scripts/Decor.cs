using System.Collections.Generic;
using UnityEngine;
using static Ozero.Cfg;

namespace Ozero
{
    // Декор за алмазы: неон, вазы, фонари у ямы, картины, гирлянда, диван, камин, ковёр, обои.
    // Координаты как в браузерной версии, по X зеркалятся.
    public class Decor : MonoBehaviour
    {
        Shader lit, unlit;
        Mesh cube, cylM, sphM;
        readonly Dictionary<int, Material> mats = new Dictionary<int, Material>();
        readonly Dictionary<string, GameObject> groups = new Dictionary<string, GameObject>();
        readonly List<Material> wallMats = new List<Material>();
        readonly List<Light> lampLights = new List<Light>();
        readonly Vector4[] lampPos = new Vector4[12], lampCol = new Vector4[12];   // фонари для шейдера земли
        Light neonLight, fireLight;
        int wallShown = -1;
        static readonly int[] WP = { 0xcfe8d8, 0xc9dcf0, 0xf6d9c4, 0xe9d3ee };
        readonly Dictionary<int, Mesh> cones = new Dictionary<int, Mesh>();

        static Color Hex(int h) { return new Color32((byte)(h >> 16), (byte)(h >> 8), (byte)h, 255); }

        static Mesh Prim(PrimitiveType t)
        {
            var g = GameObject.CreatePrimitive(t);
            var m = g.GetComponent<MeshFilter>().sharedMesh;
            Destroy(g);
            return m;
        }

        Material Mat(int hex)
        {
            Material m;
            if (!mats.TryGetValue(hex, out m))
            {
                m = new Material(lit);
                m.SetColor("_BaseColor", Hex(hex));
                m.SetFloat("_Smoothness", .1f);
                mats[hex] = m;
            }
            return m;
        }

        Material Glow(int hex)
        {
            var m = new Material(unlit);
            m.SetColor("_BaseColor", Hex(hex));
            return m;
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

        static GameObject Part(Transform parent, Mesh mesh, Material mat, Vector3 pos, Vector3 ls, Vector3 euler)
        {
            var g = new GameObject("part");
            g.transform.SetParent(parent, false);
            g.transform.position = pos; g.transform.eulerAngles = euler; g.transform.localScale = ls;
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            g.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return g;
        }

        // x в координатах браузерной версии (зеркалится)
        GameObject Bx(Transform p, float w, float h, float d, int c, float x, float y, float z)
        { return Part(p, cube, Mat(c), new Vector3(-x, y, z), new Vector3(w, h, d), Vector3.zero); }
        GameObject Cy(Transform p, float r, float h, int c, float x, float y, float z)
        { return Part(p, cylM, Mat(c), new Vector3(-x, y, z), new Vector3(2 * r, h / 2f, 2 * r), Vector3.zero); }
        GameObject Sp(Transform p, float r, int c, float x, float y, float z, bool glow = false)
        { return Part(p, sphM, glow ? Glow(c) : Mat(c), new Vector3(-x, y, z), new Vector3(2 * r, 2 * r, 2 * r), Vector3.zero); }

        GameObject Group(string id)
        {
            var g = new GameObject("Decor_" + id);
            g.transform.SetParent(transform, false);
            g.SetActive(false);
            groups[id] = g;
            return g;
        }

        Light MakeLight(Transform parent, Vector3 pos, Color c, float range, float inten)
        {
            var g = new GameObject("light");
            g.transform.SetParent(parent, false);
            g.transform.position = pos;
            var l = g.AddComponent<Light>();
            l.type = LightType.Point; l.color = c; l.range = range; l.intensity = inten; l.shadows = LightShadows.None;
            return l;
        }

        public void Init()
        {
            lit = Shader.Find("Universal Render Pipeline/Lit");
            unlit = Shader.Find("Universal Render Pipeline/Unlit");
            cube = Prim(PrimitiveType.Cube); cylM = Prim(PrimitiveType.Cylinder); sphM = Prim(PrimitiveType.Sphere);

            // неон
            var g = Group("neon"); var nm = Glow(0xff3df2);
            float[][] nn = { new[]{17.4f,.14f,.1f,0,7.6f,-41.75f}, new[]{.1f,.14f,11.4f,-8.75f,7.6f,-36f}, new[]{.1f,.14f,11.4f,8.75f,7.6f,-36f}, new[]{7.4f,.14f,.1f,-5.3f,7.6f,-30.46f}, new[]{7.4f,.14f,.1f,5.3f,7.6f,-30.46f} };
            foreach (var a in nn) Part(g.transform, cube, nm, new Vector3(-a[3], a[4], a[5]), new Vector3(a[0], a[1], a[2]), Vector3.zero);
            neonLight = MakeLight(g.transform, new Vector3(0, 6.5f, -37f), Hex(0xff3df2), 8f, 2f);

            // вазы
            g = Group("vase");
            float[][] vp = { new[]{-2.6f,1f,-40f}, new[]{-7.8f,0f,-31.3f}, new[]{7.8f,0f,-31.3f} };
            int[] vc = { 0xd9a0c8, 0x8fc7e8, 0xf2c46d }, fcs = { 0xe84a5f, 0xffd166, 0xf78fb3, 0xffffff, 0xb48cf2 };
            for (int i = 0; i < 3; i++)
            {
                float x = vp[i][0], y = vp[i][1], z = vp[i][2];
                Cy(g.transform, .3f, .7f, vc[i], x, y + .35f, z); Cy(g.transform, .04f, .5f, 0x3a9d4a, x, y + .85f, z);
                for (int j = 0; j < 5; j++) Sp(g.transform, .17f, fcs[j], x + Mathf.Cos(j * 1.26f) * .2f, y + .95f + (j % 2) * .15f, z + Mathf.Sin(j * 1.26f) * .2f);
            }

            // фонари у ямы
            g = Group("lamp");
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f + .9f;
                float wx = CX + (CR + 2.6f) * Mathf.Cos(a), wz = CZ + (CR + 2.6f) * Mathf.Sin(a);
                var lg = new GameObject("lamp"); lg.transform.SetParent(g.transform, false);
                lg.transform.position = new Vector3(-wx, 0, wz);
                lg.transform.rotation = Quaternion.Euler(0, Mathf.Atan2(CX * -1f - (-wx), CZ - wz) * Mathf.Rad2Deg, 0);   // фонарь смотрит на яму
                Transform t = lg.transform;
                Part(t, cube, Mat(0x3a3f45), t.position + new Vector3(0, .1f, 0), new Vector3(.9f, .2f, .9f), Vector3.zero);
                Part(t, cylM, Mat(0x3a3f45), t.position + new Vector3(0, 2.6f, 0), new Vector3(.17f, 2.5f, .17f), Vector3.zero);
                Part(t, cube, Mat(0x3a3f45), t.position + t.forward * .5f + new Vector3(0, 5.2f, 0), new Vector3(.15f, .15f, 1.2f), t.eulerAngles);
                Part(t, cube, Mat(0x2a2e33), t.position + t.forward * 1.1f + new Vector3(0, 5.1f, 0), new Vector3(1f, .25f, .7f), t.eulerAngles);
                Part(t, sphM, Glow(0xfff2c0), t.position + t.forward * 1.1f + new Vector3(0, 4.9f, 0), new Vector3(.56f, .56f, .56f), Vector3.zero);
                lampLights.Add(MakeLight(t, t.position + t.forward * 1.1f + new Vector3(0, 4.7f, 0), Hex(0xffe2a8), 30f, 0f));
            }

            // картины
            g = Group("art");
            int[] ac = { 0x6fa8dc, 0xe8a0b4, 0x8fc98f };
            float[] ax = { -4f, 0f, 4f };
            for (int i = 0; i < 3; i++) { Bx(g.transform, 1.8f, 1.3f, .06f, 0x5a3a1c, ax[i], 4.4f, -41.72f); Bx(g.transform, 1.5f, 1f, .05f, ac[i], ax[i], 4.4f, -41.68f); }

            // гирлянда
            g = Group("gar");
            int[] gc = { 0xff5d73, 0xffd166, 0x06d6a0, 0x4cc9f0 };
            for (int i = 0; i < 26; i++) Sp(g.transform, .11f, gc[i % 4], -9f + i * .72f, 8.05f - Mathf.Abs(Mathf.Sin(i * .5f)) * .35f, -29.55f, true);

            // диван
            g = Group("sofa");
            Bx(g.transform, 2.6f, .5f, 1f, 0x7a5a9a, 3.6f, .45f, -31.7f); Bx(g.transform, 2.6f, .9f, .3f, 0x7a5a9a, 3.6f, .85f, -31.3f);
            Bx(g.transform, .3f, .7f, 1f, 0x6a4a8a, 2.3f, .6f, -31.7f); Bx(g.transform, .3f, .7f, 1f, 0x6a4a8a, 4.9f, .6f, -31.7f);
            Bx(g.transform, .7f, .25f, .5f, 0xe8a0b4, 3.0f, .8f, -31.65f);

            // камин
            g = Group("fire");
            Bx(g.transform, 1.2f, 2.4f, 2.2f, 0x8a8a92, 8.2f, 1.2f, -33f); Bx(g.transform, .9f, 1.4f, 1.6f, 0x1a1410, 7.98f, .9f, -33f); Bx(g.transform, 1.4f, .15f, 2.4f, 0x6a6a72, 8.2f, 2.4f, -33f);
            int[] fl = { 0xff6a1a, 0xffa51a, 0xffe08a };
            for (int i = 0; i < 3; i++)
                Part(g.transform, ConeMesh(8), Glow(fl[i]), new Vector3(-(8.2f - .5f), .55f + i * .05f, -33f - .2f + i * .2f), new Vector3(.18f - i * .03f, .5f + i * .15f, .18f - i * .03f), Vector3.zero);
            fireLight = MakeLight(g.transform, new Vector3(-(8.2f - .9f), 1f, -33f), Hex(0xff8a3a), 9f, 3f);

            // ковёр
            g = Group("rug");
            float[] rr = { 2.4f, 1.9f, 1.3f, .7f }; int[] rc = { 0xb04a3a, 0xe8d6a8, 0x3a6f9a, 0xe8d6a8 };
            for (int i = 0; i < 4; i++) Part(g.transform, cylM, Mat(rc[i]), new Vector3(-1.5f, .1f + i * .012f, -36.5f), new Vector3(rr[i] * 2f, .02f, rr[i] * 2f), Vector3.zero);

            // обои
            g = Group("wall");
            float[][] wp = { new[]{.04f,7.5f,11.4f,-8.78f,3.9f,-36.1f}, new[]{.04f,7.5f,11.4f,8.78f,3.9f,-36.1f}, new[]{17.4f,7.5f,.04f,0,3.9f,-41.78f}, new[]{7.2f,7.5f,.04f,-5.1f,3.9f,-30.42f}, new[]{7.2f,7.5f,.04f,5.1f,3.9f,-30.42f} };
            foreach (var a in wp)
            {
                var m = new Material(lit); m.SetColor("_BaseColor", Hex(WP[0])); m.SetFloat("_Smoothness", .05f);
                wallMats.Add(m);
                Part(g.transform, cube, m, new Vector3(-a[3], a[4], a[5]), new Vector3(a[0], a[1], a[2]), Vector3.zero);
            }
        }

        void Update()
        {
            foreach (var kv in groups)
            {
                bool own = St.Owns(kv.Key);
                if (kv.Value.activeSelf != own) kv.Value.SetActive(own);
            }
            if (wallShown != St.wall)
            {
                wallShown = St.wall;
                foreach (var m in wallMats) m.SetColor("_BaseColor", Hex(WP[Mathf.Abs(St.wall) % WP.Length]));
            }
            // фонари горят ночью
            float k = Mathf.Clamp01(Mathf.Sin(St.tm * 6.283f) * 2f + .35f);
            float li = (1f - k) * 5f;
            int ln = 0;
            foreach (var l in lampLights)
            {
                l.intensity = li;
                if (ln >= 12 || !l.gameObject.activeInHierarchy) continue;
                Vector3 lpw = l.transform.position;
                lampPos[ln] = new Vector4(lpw.x, lpw.y, lpw.z, l.range);
                Color lc = l.color.linear * li;
                lampCol[ln] = new Vector4(lc.r, lc.g, lc.b, 0f);
                ln++;
            }
            Shader.SetGlobalFloat("_OzLampN", ln);
            Shader.SetGlobalVectorArray("_OzLampPos", lampPos);
            Shader.SetGlobalVectorArray("_OzLampCol", lampCol);
            if (fireLight != null) fireLight.intensity = 2.6f + Mathf.Sin(Time.time * 9f) * .4f;
        }
    }
}
