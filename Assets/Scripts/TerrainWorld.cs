using UnityEngine;
using UnityEngine.Rendering;
using static Ozero.Cfg;

namespace Ozero
{
    // Карта высот 240x240: яма, копание, меш. Копание считается так же, как в браузерной версии.
    public class TerrainWorld : MonoBehaviour
    {
        public float[] hs, tg;          // hs: текущая высота (0 или ниже), tg: максимальная глубина в точке
        public float total;             // сколько всего земли надо выкопать
        Vector3[] pos, nor;
        Color[] col;
        Vector2[] uv;
        Mesh mesh;
        bool dirty;
        int di0 = int.MaxValue, di1 = -1, dj0 = int.MaxValue, dj1 = -1;
        float nextUpd;

        public void Build(Material mat)
        {
            int n = V * V;
            hs = new float[n]; tg = new float[n];
            pos = new Vector3[n]; nor = new Vector3[n]; col = new Color[n]; uv = new Vector2[n];

            for (int i = 0; i < V; i++)
                for (int j = 0; j < V; j++)
                {
                    int k = i * V + j;
                    float x = i - OF, z = j - OF;
                    float dist = Mathf.Sqrt((x - CX) * (x - CX) + (z - CZ) * (z - CZ));
                    tg[k] = Mathf.Max(0f, Mathf.Min(CD, CD * (CR - dist) / (CR - RB)));
                    total += tg[k];
                    pos[k] = new Vector3(x, 0f, z);
                    nor[k] = Vector3.up;
                    uv[k] = new Vector2(i / 4.5f, j / 4.5f);
                    Colorize(k);
                }

            int[] tri = new int[N * N * 6];
            int t = 0;
            for (int i = 0; i < N; i++)
                for (int j = 0; j < N; j++)
                {
                    int a = i * V + j, b = a + 1, c = a + V, d = c + 1;
                    tri[t++] = a; tri[t++] = b; tri[t++] = c;
                    tri[t++] = b; tri[t++] = d; tri[t++] = c;
                }

            mesh = new Mesh { name = "Terrain", indexFormat = IndexFormat.UInt32 };
            mesh.MarkDynamic();
            mesh.SetVertices(pos);
            mesh.SetNormals(nor);
            mesh.SetColors(col);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(tri, 0, false);
            mesh.bounds = new Bounds(new Vector3(0, -30, 0), new Vector3(N + 20, 140, N + 20));

            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = gameObject.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        // цвет вершины: сочная трава сверху, тёплый грунт внизу (деталь даёт текстура + шейдер)
        void Colorize(int k)
        {
            float d = -hs[k];
            int i = k / V, j = k % V;
            // пространственный шум — пятна на лужайке, не «шахматка» по индексу
            float n1 = Mathf.Abs(Mathf.Sin(i * 0.37f + j * 0.51f + 1.7f));
            float n2 = Mathf.Abs(Mathf.Sin(i * 0.11f + j * 0.19f + 4.2f));
            float n3 = Mathf.Abs(Mathf.Sin(i * 1.3f + j * 1.7f));
            float mottled = n1 * .45f + n2 * .35f + n3 * .2f;

            // чуть более насыщенная зелень, с салатовыми и тёмно-зелёными островками
            Color grass = new Color(
                .28f + .14f * mottled,
                .52f + .22f * mottled,
                .24f + .10f * mottled,
                1f);
            // тёплый суглинок с вариацией
            Color dirt = new Color(
                .62f + .10f * n2,
                .44f + .08f * n1,
                .28f + .06f * n3,
                1f);
            // мягкий переход у кромки ямы
            float dirtBlend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 1.35f, d));
            col[k] = Color.Lerp(grass, dirt, dirtBlend);
        }

        // высота земли в точке (билинейно)
        public float HAt(float x, float z)
        {
            float fx = Mathf.Min(N - .001f, Mathf.Max(0f, x + OF));
            float fz = Mathf.Min(N - .001f, Mathf.Max(0f, z + OF));
            int i = (int)fx, j = (int)fz, k = i * V + j;
            float u = fx - i, v = fz - j;
            return hs[k] * (1 - u) * (1 - v) + hs[k + V] * u * (1 - v) + hs[k + 1] * (1 - u) * v + hs[k + V + 1] * u * v;
        }

        // ---- копание "вширь": срезаем площадку на одном уровне ----
        public const float WideK = 1.7f;     // во сколько раз шире зона копания (объём за взмах тот же)
        const float Amp = .08f;              // бугристость дна, м
        readonly int[] bk = new int[2048];
        readonly float[] bw = new float[2048], bn = new float[2048];
        int bc;
        float floorLimit;

        static float Smooth(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        static float Noise(int i, int j)
        {
            return .5f * Mathf.Sin(i * .83f + 1.3f) * Mathf.Sin(j * .77f + .4f) + .5f * Mathf.Sin(i * .37f + j * .41f + 2f);
        }

        float Removed(float L)
        {
            float sum = 0f;
            for (int c = 0; c < bc; c++)
            {
                int k = bk[c];
                float t = Mathf.Max(L + bn[c] * Amp, Mathf.Max(-tg[k], floorLimit));
                float r = hs[k] - t;
                if (r > 0f) sum += r * bw[c];
            }
            return sum;
        }

        // ядро: срезает площадку радиуса Re, снимая не больше vol (с учётом твёрдости) и lim; возвращает добытое
        float Cut(float cx, float cz, float Re, float vol, float lim, float floorLim, out float val)
        {
            val = 0f;
            if (lim <= 0f) return 0f;
            floorLimit = floorLim;
            int i0 = Mathf.Max(0, Mathf.FloorToInt(cx + OF - Re)), i1 = Mathf.Min(N, Mathf.CeilToInt(cx + OF + Re));
            int j0 = Mathf.Max(0, Mathf.FloorToInt(cz + OF - Re)), j1 = Mathf.Min(N, Mathf.CeilToInt(cz + OF + Re));
            bc = 0;
            float hiL = -1e9f, sumH = 0f;
            for (int i = i0; i <= i1; i++)
                for (int j = j0; j <= j1; j++)
                {
                    float dx = i - OF - cx, dz = j - OF - cz;
                    float d = Mathf.Sqrt(dx * dx + dz * dz);
                    if (d > Re || bc >= bk.Length) continue;
                    int k = i * V + j;
                    bk[bc] = k;
                    bw[bc] = 1f - Smooth(.55f, 1f, d / Re);
                    bn[bc] = Noise(i, j);
                    if (hs[k] > hiL) hiL = hs[k];
                    sumH += hs[k];
                    bc++;
                }
            if (bc == 0) return 0f;

            float hard = 1f + .5f * Mathf.Floor(-(sumH / bc) / SL);                 // чем глубже, тем тяжелее
            float budget = Mathf.Min(lim, vol / hard);

            float lo = floorLimit - Amp - .01f, hi = hiL + Amp + .01f, L;
            if (Removed(lo) <= budget) L = lo;
            else
            {
                for (int it = 0; it < 18; it++)
                {
                    float mid = .5f * (lo + hi);
                    if (Removed(mid) > budget) lo = mid; else hi = mid;
                }
                L = hi;
            }

            float got = 0f;
            for (int c = 0; c < bc; c++)
            {
                int k = bk[c];
                float t = Mathf.Max(L + bn[c] * Amp, Mathf.Max(-tg[k], floorLimit));
                float r = hs[k] - t;
                if (r <= 1e-6f) continue;
                float dzv = r * bw[c];
                if (dzv <= 1e-6f) continue;
                val += dzv * (1f + .15f * hs[k] * hs[k]);
                got += dzv;
                hs[k] -= dzv;
                pos[k].y = hs[k];
                Colorize(k);
                int ci = k / V, cj = k % V;
                if (ci < di0) di0 = ci; if (ci > di1) di1 = ci;
                if (cj < dj0) dj0 = cj; if (cj > dj1) dj1 = cj;
            }
            if (got > 0f) dirty = true;
            return got;
        }

        // копание лопатой
        public float DigAt(float cx, float cz, float A, float Rr)
        {
            float val;
            float got = Cut(cx, cz, Rr * WideK, A * 1.57f * Rr * Rr * (1f + .12f * St.pw), BG[St.bg].cap - St.bag, -(St.sh + 1) * SL, out val);
            if (got > 0f) { St.bag += got; St.bagVal += val; St.dug += got; }
            return got;
        }

        // копание техникой: в бункер, глубина не ограничена
        public float DigMachine(float cx, float cz, float vol)
        {
            float val;
            float got = Cut(cx, cz, 2.5f * WideK * (1f + .1f * St.mc), vol, St.McCap - St.mb, -CD - 1f, out val);
            if (got > 0f) { St.mb += got; St.mbv += val; St.dug += got; }
            return got;
        }

        // сколько земли ещё осталось выкопать в точке и вокруг неё
        public float Rem(float x, float z)
        {
            int i = Mathf.Clamp(Mathf.RoundToInt(x + OF), 0, N), j = Mathf.Clamp(Mathf.RoundToInt(z + OF), 0, N);
            return HAt(x, z) + tg[i * V + j];
        }
        public float S5(float x, float z)
        {
            return Rem(x, z) + Rem(x + 2f, z) + Rem(x - 2f, z) + Rem(x, z + 2f) + Rem(x, z - 2f);
        }
        public bool MaxRem(out float bx, out float bz)
        {
            float mr = .04f; bx = 0f; bz = 0f; bool found = false;
            for (int i = 0; i <= N; i++)
                for (int j = 0; j <= N; j++)
                {
                    float r2 = hs[i * V + j] + tg[i * V + j];
                    if (r2 > mr) { mr = r2; bx = i - OF; bz = j - OF; found = true; }
                }
            return found;
        }

        // команда end: сразу выкопать всю яму
        public void FinishPit()
        {
            for (int k = 0; k < hs.Length; k++) { hs[k] = -tg[k]; pos[k].y = hs[k]; Colorize(k); }
            RebuildAll();
            St.dug = total;
            St.bag = St.bagVal = St.mb = St.mbv = 0f;
        }

        // загрузка сохранённой карты высот
        public void LoadHeights(float[] a)
        {
            for (int k = 0; k < hs.Length && k < a.Length; k++)
            {
                hs[k] = Mathf.Clamp(a[k], -tg[k] - .01f, 0f);
                pos[k].y = hs[k];
                Colorize(k);
            }
            RebuildAll();
        }

        // новая игра: ровная земля
        public void ResetHeights()
        {
            for (int k = 0; k < hs.Length; k++) { hs[k] = 0f; pos[k].y = 0f; Colorize(k); }
            RebuildAll();
        }

        void RebuildAll()
        {
            for (int i = 0; i <= N; i++)
                for (int j = 0; j <= N; j++)
                {
                    float nx = (H(i - 1, j) - H(i + 1, j)) * .5f;
                    float nz = (H(i, j - 1) - H(i, j + 1)) * .5f;
                    nor[i * V + j] = new Vector3(nx, 1f, nz).normalized;
                }
            di0 = int.MaxValue; di1 = -1; dj0 = int.MaxValue; dj1 = -1;
            dirty = false;
            mesh.SetVertices(pos);
            mesh.SetNormals(nor);
            mesh.SetColors(col);
        }

        float H(int i, int j)
        {
            i = Mathf.Clamp(i, 0, N); j = Mathf.Clamp(j, 0, N);
            return hs[i * V + j];
        }

        void LateUpdate()
        {
            if (!dirty || Time.unscaledTime < nextUpd) return;
            nextUpd = Time.unscaledTime + .05f;
            dirty = false;
            int a0 = Mathf.Max(0, di0 - 1), a1 = Mathf.Min(N, di1 + 1);
            int b0 = Mathf.Max(0, dj0 - 1), b1 = Mathf.Min(N, dj1 + 1);
            for (int i = a0; i <= a1; i++)
                for (int j = b0; j <= b1; j++)
                {
                    float nx = (H(i - 1, j) - H(i + 1, j)) * .5f;
                    float nz = (H(i, j - 1) - H(i, j + 1)) * .5f;
                    nor[i * V + j] = new Vector3(nx, 1f, nz).normalized;
                }
            di0 = int.MaxValue; di1 = -1; dj0 = int.MaxValue; dj1 = -1;
            mesh.SetVertices(pos);
            mesh.SetNormals(nor);
            mesh.SetColors(col);
        }
    }
}
