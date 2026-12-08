using System.Collections;
using UnityEngine;

namespace Ozero
{
    // Подгоняет размер текста вывески под её размер, затем прячет надпись,
    // когда смотрят с обратной стороны или когда её закрывает земля (стандартный шейдер текста не проверяет глубину)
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
            r.enabled = vis;
        }
    }
}
