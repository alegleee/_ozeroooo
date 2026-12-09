using System.Collections;
using UnityEngine;

namespace Ozero
{
    // Подгоняет размер текста и прячет надпись, когда она за стеной/землёй или с обратной стороны.
    public class SignFit : MonoBehaviour
    {
        public float w, h;
        MeshRenderer r;
        Camera cam;
        int tick;

        IEnumerator Start()
        {
            yield return null;
            yield return null;
            r = GetComponent<MeshRenderer>();
            if (r != null)
            {
                var mat = r.material;
                if (mat != null)
                    mat.SetInt("_ZTest", (int)UnityEngine.Rendering.CompareFunction.LessEqual);
                Vector3 s = Vector3.Scale(r.localBounds.size, transform.localScale);
                if (s.x > .001f && s.y > .001f)
                    transform.localScale *= Mathf.Min(w * .88f / s.x, h * .62f / s.y);
            }
        }

        void LateUpdate()
        {
            if (r == null) return;
            if (cam == null) { cam = Camera.main; if (cam == null) return; }
            if ((tick++ & 1) != 0) return;
            Vector3 c = cam.transform.position, p = transform.position;
            Vector3 v = c - p;
            bool vis = v.sqrMagnitude < 90f * 90f && Vector3.Dot(transform.rotation * Vector3.back, v) > 0f;
            if (vis && World.TW != null)
            {
                for (int i = 1; i < 14; i++)
                {
                    Vector3 q = Vector3.Lerp(p, c, i / 14f);
                    if (World.TW.HAt(q.x, q.z) > q.y + .05f) { vis = false; break; }
                }
            }
            if (vis)
            {
                for (int i = 1; i < 12; i++)
                {
                    float t = i / 12f;
                    Vector3 q = Vector3.Lerp(p, c, t);
                    if (World.Blocked(q.x, q.z) && Mathf.Abs(q.y - p.y) < 3.5f)
                    {
                        vis = false;
                        break;
                    }
                }
            }
            r.enabled = vis;
        }
    }
}
