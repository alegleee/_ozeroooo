using UnityEngine;

namespace Ozero
{
    // Эффекты: куски земли при копании (разлетаются и летят в рюкзак), пыль при приземлении, кольцо-прицел копания
    public class Fx : MonoBehaviour
    {
        public static Fx I;
        public TerrainWorld world;
        public Transform player;

        class Chunk
        {
            public Transform t; public Renderer r;
            public Vector3 v, spin;
            public float size, age, rest;
            public int mode;       // 0 - падает на землю, 1 - летит в рюкзак
            public bool on;
        }

        readonly Chunk[] pool = new Chunk[200];
        Material[] mats;
        int next;
        LineRenderer ring;
        float ringStamp;

        void Awake() { I = this; }

        void Start()
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (lit == null) return;

            Color[] baseC = { new Color(.30f, .20f, .11f), new Color(.52f, .31f, .18f), new Color(.46f, .37f, .31f), new Color(.43f, .43f, .46f) };
            mats = new Material[12];
            for (int c = 0; c < 4; c++)
                for (int v = 0; v < 3; v++)
                {
                    float k = .85f + v * .15f;
                    var m = new Material(lit);
                    m.SetColor("_BaseColor", new Color(baseC[c].r * k, baseC[c].g * k, baseC[c].b * k, 1f));
                    m.SetFloat("_Smoothness", .08f);
                    mats[c * 3 + v] = m;
                }

            for (int i = 0; i < pool.Length; i++)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                var col = go.GetComponent<Collider>();
                if (col != null) Destroy(col);
                go.transform.SetParent(transform, false);
                var r = go.GetComponent<Renderer>();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                go.SetActive(false);
                pool[i] = new Chunk { t = go.transform, r = r };
            }

            if (unlit != null)
            {
                var rg = new GameObject("DigRing");
                rg.transform.SetParent(transform, false);
                ring = rg.AddComponent<LineRenderer>();
                ring.positionCount = 49;
                ring.useWorldSpace = true;
                ring.loop = false;
                ring.widthMultiplier = .032f;
                ring.alignment = LineAlignment.View;
                ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                ring.receiveShadows = false;
                var rm = new Material(unlit);
                rm.SetColor("_BaseColor", new Color(.38f, .44f, .28f, 1f));  // muted olive, less bright
                ring.sharedMaterial = rm;
                ring.enabled = false;
            }
        }

        static int DepthClass(float depth) { return depth < 2f ? 0 : depth < 10f ? 1 : depth < 30f ? 2 : 3; }

        Chunk Take()
        {
            var c = pool[next];
            next = (next + 1) % pool.Length;
            return c;
        }

        void Spawn(Chunk c, Vector3 pos, Vector3 vel, float size, int cls, int mode)
        {
            c.t.position = pos;
            c.t.rotation = Random.rotation;
            c.v = vel; c.size = size; c.age = 0f; c.rest = 0f; c.mode = mode; c.on = true;
            c.spin = new Vector3(Random.Range(-400f, 400f), Random.Range(-400f, 400f), Random.Range(-400f, 400f));
            c.t.localScale = Vector3.one * size;
            c.r.sharedMaterial = mats[cls * 3 + Random.Range(0, 3)];
            c.t.gameObject.SetActive(true);
        }

        // удар лопатой: земля разлетается, часть кусков летит в рюкзак
        public void Burst(Vector3 p, float amount, float radius, float depth)
        {
            if (mats == null) return;
            int n = Mathf.Clamp(Mathf.RoundToInt(8f + amount * 5f), 10, 42);
            int cls = DepthClass(depth);
            for (int i = 0; i < n; i++)
            {
                float a = Random.value * 6.283f, rad = Random.value * radius * .6f, sp = 1.5f + Random.value * 3f;
                Spawn(Take(), p + new Vector3(Mathf.Cos(a) * rad, .15f, Mathf.Sin(a) * rad),
                    new Vector3(Mathf.Cos(a) * sp * .7f, 3.5f + Random.value * 4f, Mathf.Sin(a) * sp * .7f),
                    .05f + Random.value * .11f, cls, 0);
            }
            int m = Mathf.Min(5, 2 + n / 10);
            for (int i = 0; i < m; i++)
                Spawn(Take(), p + new Vector3(Random.Range(-.3f, .3f), .3f, Random.Range(-.3f, .3f)),
                    new Vector3(Random.Range(-2f, 2f), 3f, Random.Range(-2f, 2f)), .07f + Random.value * .06f, cls, 1);
        }

        // пыль при приземлении
        public void Puff(Vector3 pos, float strength)
        {
            if (mats == null) return;
            int n = Mathf.RoundToInt(6f + strength * 12f);
            for (int i = 0; i < n; i++)
            {
                float a = Random.value * 6.283f, sp = 1.5f + Random.value * 2.5f;
                Spawn(Take(), pos + Vector3.up * .1f, new Vector3(Mathf.Cos(a) * sp, 1.5f + Random.value * 1.5f, Mathf.Sin(a) * sp),
                    .04f + Random.value * .05f, Random.value < .5f ? 0 : 2, 0);
            }
        }

        // кольцо на земле: сколько захватит лопата
        public void Ring(Vector3 pt, float radius)
        {
            if (ring == null || world == null) return;
            ringStamp = Time.time;
            ring.enabled = true;
            float rr = radius * (1f + Mathf.Sin(Time.time * 5f) * .03f);
            int n = ring.positionCount;
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)(n - 1) * 6.283f;
                float x = pt.x + Mathf.Cos(a) * rr, z = pt.z + Mathf.Sin(a) * rr;
                ring.SetPosition(i, new Vector3(x, world.HAt(x, z) + .07f, z));
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (ring != null && ring.enabled && Time.time - ringStamp > .12f) ring.enabled = false;
            for (int i = 0; i < pool.Length; i++)
            {
                var c = pool[i];
                if (c == null || !c.on) continue;
                c.age += dt;
                if (c.mode == 1)
                {
                    Vector3 tp = player != null ? player.position + Vector3.up * 1.15f : c.t.position;
                    c.v = Vector3.Lerp(c.v, (tp - c.t.position).normalized * (7f + c.age * 14f), 1f - Mathf.Exp(-dt * 6f));
                    c.t.position += c.v * dt;
                    c.t.Rotate(c.spin * dt, Space.Self);
                    if ((tp - c.t.position).sqrMagnitude < .12f || c.age > 1.5f) Off(c);
                    continue;
                }
                if (c.rest > 0f)
                {
                    c.rest += dt;
                    float k = 1f - Mathf.Clamp01((c.rest - .25f) / .35f);
                    c.t.localScale = Vector3.one * c.size * k;
                    if (k <= 0f) Off(c);
                    continue;
                }
                c.v.y -= 22f * dt;
                Vector3 pos = c.t.position + c.v * dt;
                float gh = world != null ? world.HAt(pos.x, pos.z) : 0f;
                if (pos.y < gh + c.size * .5f)
                {
                    pos.y = gh + c.size * .5f;
                    if (c.v.y < -2.5f) c.v = new Vector3(c.v.x * .5f, -c.v.y * .3f, c.v.z * .5f);
                    else { c.rest = .001f; c.v = Vector3.zero; }
                }
                c.t.position = pos;
                c.t.Rotate(c.spin * dt, Space.Self);
                if (c.age > 4f) Off(c);
            }
        }

        static void Off(Chunk c) { c.on = false; c.t.gameObject.SetActive(false); }
    }

    // лёгкое покачивание деревьев на ветру
    public class Sway : MonoBehaviour
    {
        Quaternion baseRot;
        float ph, amp;

        void Start()
        {
            baseRot = transform.rotation;
            ph = Random.value * 6.283f;
            amp = .9f + Random.value * .8f;
        }

        void Update()
        {
            float t = Time.time;
            float w = Mathf.Sin(t * .8f + ph) * .6f + Mathf.Sin(t * 2.1f + ph * 1.7f) * .25f;
            transform.rotation = baseRot * Quaternion.Euler(w * amp * 1.6f, 0f, w * amp * 1.1f);
        }
    }
}
