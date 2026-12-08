using UnityEngine;
using UnityEngine.InputSystem;
using static Ozero.Cfg;

namespace Ozero
{
    // Игрок от первого лица: ходьба, прыжок, копание, приёмка, магазин, сон, интерфейс
    public class PlayerController : MonoBehaviour
    {
        public TerrainWorld world;
        public Camera cam;

        float yaw, pitch = 8f, jy, jv, fps = 60f, saveT, resetT, lastU, stepT;
        // плавность и анимации
        Vector3 vel;                       // текущая скорость ходьбы (разгон и торможение)
        float gy, gv, lastY;               // сглаженная высота земли под ногами и скорость падения
        float dip, kick, bobPh, bobAmp, rollS, strafeIn, spdNow, swingP = 1f, walkPh;
        bool hit;
        Vector2 handLag, mdLast;
        Vector3 handBase;
        Transform legL, legR, armL, armR;
        float moneyShown, bagShown;
        public static bool Third;                 // вид от третьего лица (V)
        public static Transform AvatarT;          // модель героя
        public static Vector3 HandPos;            // где руки героя (для лески в третьем лице)
        Transform avatar;
        Transform hand;
        GameObject[] shovelVar;    // модели лопат по уровням (shovel_0 ... shovel_9)
        int shovelShown = -2;
        GUIStyle gs, gsSmall, gsCenter;
        // координаты по X зеркальны браузерной версии (так картинка совпадает с ней)
        static readonly Vector2 Crate = new Vector2(-9f, -27f);    // приёмка земли
        static readonly Vector2 Comp = new Vector2(9f, -27f);      // компьютер (магазин)
        static readonly Vector2 Bed = new Vector2(-6.5f, -38.5f);  // кровать

        void Start()
        {
            transform.position = new Vector3(0f, 0f, -24f);
            cam.transform.SetParent(transform, false);
            cam.transform.localPosition = new Vector3(0f, 1.7f, 0f);
            cam.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            hand = MakeShovel();
            handBase = hand.localPosition;
            var fxo = new GameObject("Fx");
            var fx = fxo.AddComponent<Fx>();
            fx.world = world; fx.player = transform;
            moneyShown = St.money; bagShown = St.bag;
            avatar = MakeAvatar();
            AvatarT = avatar; Third = false;
            avatar.gameObject.SetActive(false);
            St.Say("Кликните в окно игры, чтобы управлять мышью. ЛКМ — копать", 6f);
        }

        Transform MakeShovel()
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var root = new GameObject("Shovel").transform;
            root.SetParent(cam.transform, false);
            root.localPosition = new Vector3(.32f, -.12f, .62f);
            // отдельная модель на каждый уровень лопаты: shovel_0 ... shovel_9
            shovelVar = new GameObject[SH.Length];
            bool anyVar = false;
            for (int i = 0; i < SH.Length; i++)
            {
                var mv = Models.TryFit("shovel_" + i, root, 1.0f, true, true);
                if (mv == null) continue;
                mv.gameObject.SetActive(false);
                shovelVar[i] = mv.gameObject; anyVar = true;
            }
            if (anyVar) { root.localPosition = new Vector3(.3f, -.42f, .66f); return root; }   // модели лопат держим ниже
            shovelVar = null;
            if (Models.TryFit("shovel", root, 1.15f, true, true) != null) { root.localPosition = new Vector3(.3f, -.42f, .66f); return root; }   // одна модель на все уровни
            var wood = new Color(.45f, .3f, .15f); var steel = new Color(.72f, .75f, .8f);
            Piece(root, PrimitiveType.Cylinder, new Vector3(0, 0, 0), new Vector3(.04f, .38f, .04f), wood, shader);          // черенок
            Piece(root, PrimitiveType.Cube, new Vector3(0, .4f, 0), new Vector3(.16f, .035f, .035f), wood, shader);          // ручка
            Piece(root, PrimitiveType.Cylinder, new Vector3(0, -.34f, 0), new Vector3(.06f, .07f, .06f), steel, shader);     // втулка
            Piece(root, PrimitiveType.Cube, new Vector3(0, -.5f, 0), new Vector3(.22f, .24f, .025f), steel, shader);          // лопасть
            var tip = Piece(root, PrimitiveType.Cube, new Vector3(0, -.62f, 0), new Vector3(.155f, .155f, .025f), steel, shader); // остриё
            tip.localRotation = Quaternion.Euler(0, 0, 45f);
            return root;
        }

        // герой для вида от третьего лица
        Transform MakeAvatar()
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var root = new GameObject("Avatar").transform;
            root.SetParent(transform, false);
            if (Models.TryFit("hero", root, 1.75f) != null) return root;
            var legC = new Color(.2f, .24f, .33f); var bodyC = new Color(.17f, .42f, .69f);
            legL = Limb(root, new Vector3(-.12f, .7f, 0f), new Vector3(0f, -.35f, 0f), new Vector3(.2f, .7f, .22f), legC, shader);
            legR = Limb(root, new Vector3(.12f, .7f, 0f), new Vector3(0f, -.35f, 0f), new Vector3(.2f, .7f, .22f), legC, shader);
            Piece(root, PrimitiveType.Cube, new Vector3(0f, 1.05f, 0f), new Vector3(.52f, .72f, .3f), new Color(.17f, .42f, .69f), shader);
            armL = Limb(root, new Vector3(-.36f, 1.37f, 0f), new Vector3(0f, -.32f, 0f), new Vector3(.16f, .64f, .16f), bodyC, shader);
            armR = Limb(root, new Vector3(.36f, 1.37f, 0f), new Vector3(0f, -.32f, 0f), new Vector3(.16f, .64f, .16f), bodyC, shader);
            Piece(root, PrimitiveType.Sphere, new Vector3(0f, 1.62f, 0f), new Vector3(.4f, .4f, .4f), new Color(.94f, .79f, .63f), shader);
            Piece(root, PrimitiveType.Cylinder, new Vector3(0f, 1.82f, 0f), new Vector3(.62f, .02f, .62f), new Color(.79f, .63f, .15f), shader);
            Piece(root, PrimitiveType.Cylinder, new Vector3(0f, 1.9f, 0f), new Vector3(.34f, .08f, .34f), new Color(.79f, .63f, .15f), shader);
            return root;
        }

        static Transform Limb(Transform parent, Vector3 pivotPos, Vector3 off, Vector3 size, Color c, Shader sh)
        {
            var pv = new GameObject("Limb").transform;
            pv.SetParent(parent, false);
            pv.localPosition = pivotPos;
            Piece(pv, PrimitiveType.Cube, off, size, c, sh);
            return pv;
        }

        static Transform Piece(Transform parent, PrimitiveType type, Vector3 lp, Vector3 ls, Color c, Shader sh)
        {
            var go = GameObject.CreatePrimitive(type);
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = lp;
            go.transform.localScale = ls;
            var m = new Material(sh);
            m.SetColor("_BaseColor", c);
            go.GetComponent<Renderer>().sharedMaterial = m;
            return go.transform;
        }

        static bool Near(Vector2 p, Vector3 pos)
        {
            return Vector2.Distance(new Vector2(pos.x, pos.z), p) < 4f;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            fps += (1f / Mathf.Max(dt, .0001f) - fps) * .05f;
            if (St.toastT > 0f) St.toastT -= dt;
            if (resetT > 0f) resetT -= dt;
            moneyShown = Mathf.Abs(moneyShown - St.money) < .5f ? St.money : Mathf.Lerp(moneyShown, St.money, 1f - Mathf.Exp(-dt * 9f));
            bagShown = Mathf.Abs(bagShown - St.bag) < .02f ? St.bag : Mathf.Lerp(bagShown, St.bag, 1f - Mathf.Exp(-dt * 12f));
            saveT += dt;
            if (saveT > 20f) { saveT = 0f; SaveSys.Save(); }

            var kb = Keyboard.current; var ms = Mouse.current;
            if (kb == null || ms == null) return;

            if (St.ph == "cut") return;
            if (St.menu) return;
            if (St.sleep > 0f) return;
            if (St.shop)
            {
                if (kb.eKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame) Shop.Close();
                return;
            }
            if (St.con) return;
            if (Fishing.Busy) return;

            if (Cursor.lockState != CursorLockMode.Locked)
            {
                if (ms.leftButton.wasPressedThisFrame) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
                return;
            }
            if (kb.escapeKey.wasPressedThisFrame) { SaveSys.Save(); MenuUI.Open(false); return; }

            // служебные клавиши
            if (kb.f3Key.wasPressedThisFrame) { World.DebugCol = !World.DebugCol; St.Say(World.DebugCol ? "Показ коллизий включён (в окне Game включите Gizmos)" : "Показ коллизий выключен", 4f); }
            if (kb.f9Key.wasPressedThisFrame) { St.money += 100000f; St.xp += 500f; St.Say("Тест: +$1000 и +500 опыта"); }
            if (kb.f8Key.wasPressedThisFrame)
            {
                if (resetT > 0f) ResetAll();
                else { resetT = 3f; St.Say("Нажмите F8 ещё раз за 3 секунды, чтобы начать игру заново (сохранение удалится)", 3f); }
            }

            // взгляд
            Vector2 md = ms.delta.ReadValue();
            yaw += md.x * Settings.Sens;
            pitch = Mathf.Clamp(pitch - md.y * Settings.Sens, -89f, 89f);
            mdLast = md;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            if (kb.vKey.wasPressedThisFrame)
            {
                Third = !Third;
                avatar.gameObject.SetActive(Third);
                if (Pets.I != null) Pets.I.Rehold();
            }

            // ходьба: плавный разгон и торможение
            float f = (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f);
            float r = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
            strafeIn = r;
            Vector3 p = transform.position;
            Vector3 wantV = Vector3.zero;
            if (f != 0f || r != 0f) wantV = (transform.forward * f + transform.right * r).normalized * St.Ws;
            vel = Vector3.MoveTowards(vel, wantV, (wantV.sqrMagnitude > 0f ? 38f : 30f) * dt);
            spdNow = vel.magnitude;
            if (spdNow > .02f)
            {
                Vector3 mv = vel * dt;
                bool inside = World.Hit(p.x, p.z);                       // если уже "внутри", даём выйти
                if (inside || !World.Hit(p.x + mv.x, p.z)) p.x += mv.x; else vel.x = 0f;
                if (inside || !World.Hit(p.x, p.z + mv.z)) p.z += mv.z; else vel.z = 0f;
                if (jy < .05f && gv <= .01f)
                {
                    stepT -= dt * (spdNow / Mathf.Max(St.Ws, .1f));
                    if (stepT <= 0f) { stepT = .5f / (St.Ws / 5f); Sfx.Play("step"); }
                }
            }
            p.x = Mathf.Clamp(p.x, -175f, 175f);
            p.z = Mathf.Clamp(p.z, -150f, 200f);

            // прыжок
            if (kb.spaceKey.wasPressedThisFrame && jy <= .001f && gv <= .01f) jv = 6.5f;
            jv -= 18f * dt; jy += jv * dt;
            if (jy < 0f) { if (jv < -5f) Land(-jv); jy = 0f; jv = 0f; }

            // земля под ногами: подъём плавный, а если землю выкопали под тобой, ты падаешь
            float target = Fishing.Gnd(world, p.x, p.z);
            if (Mathf.Abs(transform.position.y - lastY) > .05f) { gy = target; gv = 0f; jy = 0f; jv = 0f; vel = Vector3.zero; }   // игрока перенесли извне
            if (target >= gy)
            {
                gy = Mathf.MoveTowards(gy, target, (16f + (target - gy) * 8f) * dt);
                gv = 0f;
            }
            else if (gy - target < .3f && gv <= .01f) gy = target;                    // спуск по склону
            else
            {
                gv += 24f * dt; gy -= gv * dt;
                if (gy <= target) { Land(gv); gy = target; gv = 0f; }
            }
            p.y = gy + jy;
            transform.position = p;
            lastY = p.y;
            St.depthNow = -Fishing.Gnd(world, p.x, p.z);
            Quests.Max("depth", St.depthNow);
            if (St.sh >= MID) St.mu = true;
            Quests.Tick(dt);

            // взаимодействие (E)
            if (kb.eKey.wasPressedThisFrame)
            {
                bool carrying = Pets.I != null && Pets.I.Carrying;
                if (Near(Crate, p)) Sell();
                else if (Near(Comp, p)) Shop.Open();
                else if (Near(Bed, p) && !(carrying && Pets.I.CanPut(p))) GoSleep();
                else if (carrying) { if (Pets.I.CanPut(p)) Pets.I.Put(); else Pets.I.Drop(p, transform.forward); }
                else if (Pets.I != null) { var pk = Pets.I.NearPet(p, transform.forward); if (pk != null) Pets.I.Take(pk); }
            }

            if (kb.fKey.wasPressedThisFrame && Pets.I != null) Pets.I.Stroke();

            // яма готова?
            if (St.ph == "dig" && St.dug >= .985f * world.total && St.bag < .5f && St.mb < .5f)
            {
                St.ph = "ready";
                St.Say("Яма готова! Купите насос на компьютере", 6f);
                SaveSys.Save();
            }

            // копание: замах - удар - возврат; земля берётся в момент удара
            bool wantDig = ms.leftButton.isPressed && St.ph == "dig";
            float dur = St.Tired ? .56f : .25f;
            if (swingP >= .8f && wantDig) { swingP = 0f; hit = false; }
            if (swingP < 1f)
            {
                swingP = Mathf.Min(1f, swingP + dt / dur);
                if (!hit && swingP >= .5f) { hit = true; if (TryDig()) kick = 1f; else kick = .35f; }
            }
            if (St.ph == "dig" && Fx.I != null)
            {
                Vector3 ap;
                if (Aim(out ap)) Fx.I.Ring(ap, SH[St.sh].R);
            }
            float sx = SwingX(swingP);
            float push = swingP < 1f ? Mathf.Sin(Mathf.Clamp01((swingP - .25f) / .4f) * Mathf.PI) : 0f;
            handLag = Vector2.Lerp(handLag, new Vector2(Mathf.Clamp(-mdLast.y * .15f, -7f, 7f), Mathf.Clamp(mdLast.x * .15f, -7f, 7f)), 1f - Mathf.Exp(-dt * 12f));
            hand.localRotation = Quaternion.Euler(sx + handLag.x, handLag.y, -12f);
            hand.localPosition = handBase + new Vector3(Mathf.Sin(bobPh) * .012f * bobAmp, -Mathf.Abs(Mathf.Sin(bobPh)) * .02f * bobAmp - dip * .6f - push * .06f, push * .1f);
            hand.gameObject.SetActive(St.ph != "fish" && St.ph != "cut" && !Third);
            if (shovelVar != null)
            {
                int want = Mathf.Clamp(St.sh, 0, shovelVar.Length - 1), pick = -1;
                for (int k = want; k >= 0 && pick < 0; k--) if (shovelVar[k] != null) pick = k;       // нет модели этого уровня - берём ближайшую слабее
                for (int k = want + 1; k < shovelVar.Length && pick < 0; k++) if (shovelVar[k] != null) pick = k;
                if (pick != shovelShown)
                {
                    for (int k = 0; k < shovelVar.Length; k++) if (shovelVar[k] != null) shovelVar[k].SetActive(k == pick);
                    shovelShown = pick;
                }
            }
            CameraFx(dt);
            AnimAvatar(dt);
            HandPos = transform.position + Vector3.up * 1.3f + transform.forward * .6f;
        }

        void Sell()
        {
            if (St.ph == "fish") { Fishing.SellFish(); return; }
            float tot = St.bag + St.mb;
            if (tot <= 0f) return;
            float g = (St.bagVal + St.mbv) * St.Pm;
            St.money += g; St.earn += g; St.sold += tot;
            St.xp += Mathf.Round(tot);
            Quests.Add("deliver", tot);
            St.Say("Продано земли: " + tot.ToString("0.0") + " м³, +" + Fm(g));
            Sfx.Play("sell");
            St.bag = 0f; St.bagVal = 0f; St.mb = 0f; St.mbv = 0f;
            SaveSys.Save();
        }

        void GoSleep()
        {
            if (St.sleep > 0f) return;
            if (St.tm < .5f) { St.Say("Спать можно только вечером, после 18:00"); return; }
            St.sleep = 2.4f; St.slept = false;
        }

        public void NewGame() { ResetAll(); }

        void ResetAll()
        {
            SaveSys.Delete();
            if (Pets.I != null) Pets.I.ForceDrop();
            if (Finale.I != null) Finale.I.ResetAll();
            if (Fishing.I != null) Fishing.I.ResetAll();
            St.Reset();
            Quests.Reset(); Quests.Refill();
            if (Gems.I != null) Gems.I.ResetAll();
            world.ResetHeights();
            transform.position = new Vector3(0f, 0f, -24f);
            yaw = 0f; pitch = 8f; jy = jv = 0f; resetT = 0f;
            St.Say("Новая игра", 3f);
        }

        // после финала: игрок снова на берегу, смотрит на озеро
        public void ResetView()
        {
            yaw = 0f; pitch = 11.5f; jy = jv = 0f;
            transform.position = new Vector3(0f, 0f, -24f);
        }

        void LateUpdate()
        {
            if (!Third || cam == null || world == null) return;
            Vector3 cp = cam.transform.position;
            float gh = Fishing.Gnd(world, cp.x, cp.z) + .3f;
            if (cp.y < gh) { cp.y = gh; cam.transform.position = cp; }
        }

        void OnApplicationQuit() { SaveSys.Save(); }

        static float Ease(float t) { return 1f - (1f - t) * (1f - t); }

        // угол лопаты в руке: покой, замах назад, удар вперёд-вниз, возврат
        static float SwingX(float p)
        {
            if (p >= 1f) return -55f;
            if (p < .3f) return Mathf.Lerp(-55f, -88f, Ease(p / .3f));
            if (p < .55f) { float t = (p - .3f) / .25f; return Mathf.Lerp(-88f, -8f, t * t); }
            return Mathf.Lerp(-8f, -55f, Ease((p - .55f) / .45f));
        }

        // приземление: камера слегка проседает, поднимается пыль
        void Land(float impact)
        {
            if (impact < 3.5f) return;
            dip = Mathf.Max(dip, Mathf.Min(.32f, (impact - 3f) * .045f));
            Sfx.Play("step");
            if (Fx.I != null && impact > 6f) Fx.I.Puff(transform.position, Mathf.Min(1f, impact / 14f));
        }

        // камера: покачивание при ходьбе, наклон при движении вбок, удар при копании и приземлении
        void CameraFx(float dt)
        {
            kick = Mathf.MoveTowards(kick, 0f, dt * 7f);
            dip *= Mathf.Exp(-dt * 7f);
            float sp = Mathf.Clamp01(spdNow / Mathf.Max(St.Ws, .1f));
            float grounded = (jy < .05f && gv <= .01f) ? 1f : 0f;
            bobAmp = Mathf.Lerp(bobAmp, sp * grounded, 1f - Mathf.Exp(-dt * 10f));
            bobPh += spdNow * dt * 1.7f;
            rollS = Mathf.Lerp(rollS, -strafeIn * 1.4f * sp, 1f - Mathf.Exp(-dt * 8f));
            if (Third)
            {
                cam.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
                cam.transform.localPosition = new Vector3(0f, 1.7f, 0f) + cam.transform.localRotation * new Vector3(0f, .4f, -4f);
                return;
            }
            cam.transform.localPosition = new Vector3(Mathf.Sin(bobPh) * .022f * bobAmp, 1.7f + Mathf.Sin(bobPh * 2f) * .035f * bobAmp - dip, 0f);
            cam.transform.localRotation = Quaternion.Euler(pitch + kick * 1.3f, 0f, rollS + Mathf.Sin(bobPh) * .5f * bobAmp);
        }

        // герой в третьем лице: ходьба и копание
        void AnimAvatar(float dt)
        {
            if (legL == null || !Third) return;
            float sp = Mathf.Clamp01(spdNow / Mathf.Max(St.Ws, .1f));
            walkPh += spdNow * dt * 1.7f;
            float w = Mathf.Sin(walkPh) * 38f * sp;
            legL.localRotation = Quaternion.Euler(w, 0f, 0f);
            legR.localRotation = Quaternion.Euler(-w, 0f, 0f);
            armL.localRotation = Quaternion.Euler(-w * .8f, 0f, 0f);
            armR.localRotation = Quaternion.Euler(St.ph == "dig" ? SwingX(swingP) * .9f : w * .8f, 0f, 0f);
        }

        bool Aim(out Vector3 pt)
        {
            Vector3 o = cam.transform.position, d = cam.transform.forward;
            float maxT = 6f + (St.sh + 1);
            for (float t = 0f; t < maxT; t += .2f)
            {
                Vector3 q = o + d * t;
                if (q.y <= world.HAt(q.x, q.z)) { pt = q; return true; }
            }
            pt = Vector3.zero;
            return false;
        }

        bool TryDig()
        {
            Vector3 pt;
            if (!Aim(out pt)) return false;
            return DigPoint(pt);
        }

        bool DigPoint(Vector3 pt)
        {
            var sv = SH[St.sh];
            float cap = BG[St.bg].cap;
            if (St.bag >= cap - .02f) { St.Say("Рюкзак полон: отнесите землю к ящику (E)"); return false; }
            float A = Mathf.Min(St.sh + 1, Mathf.Max(.3f, cap * .35f / (1.57f * sv.R * sv.R)));
            float got = world.DigAt(pt.x, pt.z, A, sv.R);
            if (got > .001f)
            {
                Sfx.Play("dig");
                if (Fx.I != null) Fx.I.Burst(pt, got, sv.R, -pt.y);
            }
            if (got < .001f && -world.HAt(pt.x, pt.z) >= (St.sh + 1) * SL - .05f)
                St.Say("Эта лопата копает до уровня " + (St.sh + 1) + " (" + ((St.sh + 1) * SL).ToString("0") + " м). Нужна лучше");
            return got > .001f;
        }

        string Hint(Vector3 p)
        {
            if (St.ph == "fish" && Fishing.State != "idle") return Fishing.Msg();
            if (Near(Crate, p)) return St.ph == "fish" ? (St.fn > 0 ? "E — продать улов: " + St.fn + " шт. (+" + Fm(St.fv * St.Pm) + ")" : "Приёмка рыбы") : St.bag + St.mb > 0f ? "E — сдать землю (+" + Fm((St.bagVal + St.mbv) * St.Pm) + ")" : "Приёмка земли";
            if (Near(Comp, p)) return "E — компьютер (магазин)";
            if (Near(Bed, p)) return "E — лечь спать (после 18:00, +60 опыта)";
            if (Pets.I != null) { var ph = Pets.I.Hint(p, transform.forward); if (ph != null) return ph; }
            if (St.ph == "fish") { var fmz = Fishing.Msg(); if (!string.IsNullOrEmpty(fmz) && !St.Tired) return fmz; }
            if (St.Tired) return "Вы голодны или хотите пить: двигаетесь медленнее";
            if (St.ph == "ready") return "Яма готова! Купите насос на компьютере";
            if (St.bag >= BG[St.bg].cap - .02f && St.ph == "dig") return "Рюкзак полон: отнесите землю к ящику";
            return "";
        }

        void Styles(float u)
        {
            if (gs != null && Mathf.Abs(u - lastU) < .01f) return;
            lastU = u;
            gs = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(20 * u), fontStyle = FontStyle.Bold };
            gs.normal.textColor = Color.white;
            gsSmall = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(14 * u) };
            gsSmall.normal.textColor = new Color(1f, 1f, 1f, .9f);
            gsCenter = new GUIStyle(gs) { alignment = TextAnchor.MiddleCenter };
        }

        void OnGUI()
        {
            float u = Ui;
            Styles(u);
            if (St.ph == "cut") return;
            var p = transform.position;
            float depth = -world.HAt(p.x, p.z);
            GUI.Label(new Rect(14 * u, 6 * u, 1800 * u, 32 * u), St.ph == "fish" ? Fishing.Hud() : (St.cheat ? "∞" : Fm(moneyShown)) + "    Опыт: " + St.xp.ToString("0") + "    Алмазы: " + (St.cheat ? "∞" : St.gm.ToString()) + "    Рюкзак: " + bagShown.ToString("0.0") + " / " + BG[St.bg].cap + (St.mc >= 0 ? "    Бункер: " + St.mb.ToString("0") + " / " + St.McCap.ToString("0") : "") + "    Глубина: " + depth.ToString("0.0") + " м", gs);
            GUI.Label(new Rect(14 * u, 36 * u, 1800 * u, 26 * u), St.ph == "fish" ? Fishing.Hud2() : SH[St.sh].n + " (до " + ((St.sh + 1) * SL).ToString("0") + " м)   " + BG[St.bg].n + "   Выкопано: " + (100f * St.dug / world.total).ToString("0.0") + "%", gsSmall);
            GUI.Label(new Rect(14 * u, 58 * u, 1800 * u, 26 * u), "Голод: " + Mathf.RoundToInt(St.hun) + "   Жажда: " + Mathf.RoundToInt(St.thi) + "   День " + St.day + ", " + St.Clock() + (St.PetNeed ? "   Покормите питомца!" : ""), gsSmall);
            GUI.Label(new Rect(14 * u, Screen.height - 30 * u, 2000 * u, 26 * u), "WASD ходьба · Space прыжок · ЛКМ копать · E действие · F погладить · Esc курсор · F8 новая игра · F9 тестовые деньги · FPS " + fps.ToString("0"), gsSmall);

            string msg = St.toastT > 0f ? St.toast : Hint(p);
            if (!string.IsNullOrEmpty(msg) && !St.shop)
                GUI.Label(new Rect(0, Screen.height - 90 * u, Screen.width, 34 * u), msg, gsCenter);
            GUI.Box(new Rect(Screen.width / 2f - 2, Screen.height / 2f - 2, 4, 4), GUIContent.none);

            if (St.sleep > 0f)
            {
                float al = St.sleep > 1.2f ? (2.4f - St.sleep) / 1.2f : St.sleep / 1.2f;
                GUI.color = new Color(0, 0, 0, Mathf.Clamp01(al));
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
        }
    }
}
