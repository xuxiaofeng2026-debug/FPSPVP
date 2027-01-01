using UnityEngine;

namespace BR
{
    /// <summary>输入层：移动端触摸（摇杆 / 拖拽 / 按钮）+ 桌面键鼠（编辑器调试）</summary>
    public static class Inp
    {
        public const int Fire = 1, Ads = 2, Jump = 3, Crouch = 4, Reload = 5, Inspect = 6, Pickup = 7,
            Grenade = 8, Smoke = 9, Heal = 10, View = 11, Swap = 12, Slot1 = 13, Slot2 = 14, Slot3 = 15,
            Start = 20, Restart = 21, Pause = 22, Help = 23, Quit = 24;

        public static readonly bool[] held = new bool[32];
        public static readonly bool[] down = new bool[32];
        public static readonly Rect[] btnRect = new Rect[32];
        public static readonly bool[] btnOn = new bool[32];
        public static Rect joyRect;
        public static float joyRadius = 92f;

        public static Vector2 move;          // 摇杆（-1..1）
        public static Vector2 look;          // 本帧视角增量（已乘灵敏度）
        public static Vector2 joyKb;         // 键盘方向
        public static float joyX, joyY;      // 摇杆中心偏移（屏幕像素），用于 HUD 显示

        static readonly int[] fRole = new int[12];      // 0 无 / 1 摇杆 / 2 视角 / 3 按钮
        static readonly int[] fBtn = new int[12];
        static readonly Vector2[] fStart = new Vector2[12];
        static readonly Vector2[] fLast = new Vector2[12];

        // look 累计"输入量"，再由玩家逻辑 *0.4 转成弧度：触摸 0.012 弧度/像素，鼠标约 0.09（配合 Mouse X 轴 0.1 灵敏度）
        public static float touchSens = 0.012f;
        public static float mouseSens = 0.09f;
        static int mouseBtn = 0;
        /// <summary>本帧有一次"点在空白处"的点击（未被任何 HUD 按钮命中），供菜单做兜底</summary>
        public static bool tapMiss;

        public static void Reset()
        {
            for (int i = 0; i < held.Length; i++) { held[i] = false; down[i] = false; }
            for (int i = 0; i < fRole.Length; i++) { fRole[i] = 0; fBtn[i] = 0; }
            move = Vector2.zero; look = Vector2.zero; joyX = 0f; joyY = 0f;
        }

        public static bool Pressed(int id) { return down[id]; }

        public static void Update()
        {
            look = Vector2.zero;
            tapMiss = false;
            // ---------------- 键鼠（编辑器 / PC 调试） ----------------
            float kx = 0f, ky = 0f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) kx -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) kx += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) ky -= 1f;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) ky += 1f;
            joyKb = new Vector2(kx, ky);
            if (joyKb.sqrMagnitude > 1f) joyKb.Normalize();

            float mx = 0f, my = 0f;
            if (Input.GetMouseButton(1) || Cursor.lockState == CursorLockMode.Locked)
            {
                mx = Input.GetAxisRaw("Mouse X") * mouseSens;
                my = Input.GetAxisRaw("Mouse Y") * mouseSens;
            }
            look += new Vector2(mx, my);

            // 鼠标左键：点在 HUD 按钮上等价于触摸该按钮，否则视为开火
            if (Input.GetMouseButtonDown(0))
            {
                int hit = HitButton(Input.mousePosition);
                if (hit > 0) { mouseBtn = hit; KeyDown(hit); }
                else { KeyDown(Fire); tapMiss = true; }
            }
            if (Input.GetMouseButtonUp(0))
            {
                if (mouseBtn > 0) { KeyUp(mouseBtn); mouseBtn = 0; }
                KeyUp(Fire);
            }
            if (Input.GetMouseButtonDown(1)) KeyDown(Ads);
            if (Input.GetMouseButtonUp(1)) KeyUp(Ads);
            if (Input.GetKeyDown(KeyCode.Space)) KeyDown(Jump);
            if (Input.GetKeyDown(KeyCode.C) || Input.GetKeyDown(KeyCode.LeftControl)) KeyDown(Crouch);
            if (Input.GetKeyDown(KeyCode.R)) KeyDown(Reload);
            if (Input.GetKeyDown(KeyCode.I)) KeyDown(Inspect);
            if (Input.GetKeyDown(KeyCode.F)) KeyDown(Pickup);
            if (Input.GetKeyDown(KeyCode.G)) KeyDown(Grenade);
            if (Input.GetKeyDown(KeyCode.T)) KeyDown(Smoke);
            if (Input.GetKeyDown(KeyCode.H)) KeyDown(Heal);
            if (Input.GetKeyDown(KeyCode.V)) KeyDown(View);
            if (Input.GetKeyDown(KeyCode.Tab)) KeyDown(Swap);
            if (Input.GetKeyDown(KeyCode.Alpha1)) KeyDown(Slot1);
            if (Input.GetKeyDown(KeyCode.Alpha2)) KeyDown(Slot2);
            if (Input.GetKeyDown(KeyCode.Alpha3)) KeyDown(Slot3);
            if (Input.GetKeyDown(KeyCode.Escape)) KeyDown(Pause);

            // ---------------- 触摸 ----------------
            int n = Input.touchCount;
            for (int i = 0; i < n; i++)
            {
                Touch t = Input.GetTouch(i);
                int f = t.fingerId % 12;
                if (f < 0) f += 12;
                if (t.phase == TouchPhase.Began)
                {
                    Vector2 p = t.position;
                    int hit = HitButton(p);
                    if (hit > 0)
                    {
                        fRole[f] = 3; fBtn[f] = hit; fStart[f] = p; fLast[f] = p;
                        KeyDown(hit);
                    }
                    else if (joyRect.width > 0f && joyRect.Contains(p))
                    {
                        fRole[f] = 1; fStart[f] = p; fLast[f] = p;
                    }
                    else if (BRGame.hudActive)
                    {
                        fRole[f] = 2; fStart[f] = p; fLast[f] = p;
                    }
                    else { fRole[f] = 0; tapMiss = true; }
                }
                else if (t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary)
                {
                    if (fRole[f] == 1)
                    {
                        Vector2 d = t.position - fStart[f];
                        Vector2 c = Vector2.ClampMagnitude(d, joyRadius);
                        joyX = c.x; joyY = c.y;
                    }
                    else if (fRole[f] == 2)
                    {
                        Vector2 d = t.position - fLast[f];
                        look += d * touchSens;
                        fLast[f] = t.position;
                    }
                    else if (fRole[f] == 3 && fBtn[f] > 0)
                    {
                        // 手指滑出按钮范围则松开
                        if (btnOn[fBtn[f]] && !btnRect[fBtn[f]].Contains(t.position)) KeyUp(fBtn[f]);
                    }
                }
                else
                {
                    Release(f);
                }
            }

            // 摇杆合成
            Vector2 j = new Vector2(joyX, joyY) / joyRadius;
            if (fRole[FindJoy()] != 1) { j = Vector2.zero; joyX = 0f; joyY = 0f; }
            move = j + joyKb;
            if (move.sqrMagnitude > 1f) move.Normalize();
        }

        static int FindJoy()
        {
            for (int i = 0; i < fRole.Length; i++) if (fRole[i] == 1) return i;
            return 0;
        }

        static void Release(int f)
        {
            if (fRole[f] == 3 && fBtn[f] > 0) KeyUp(fBtn[f]);
            fRole[f] = 0; fBtn[f] = 0;
        }

        static int HitButton(Vector2 p)
        {
            for (int i = 1; i < 32; i++)
                if (btnOn[i] && btnRect[i].width > 0f && btnRect[i].Contains(p) && !held[i]) return i;
            return 0;
        }

        static bool OverUI(Vector2 p)
        {
            for (int i = 1; i < 32; i++)
                if (btnOn[i] && btnRect[i].width > 0f && btnRect[i].Contains(p)) return true;
            return false;
        }

        static void KeyDown(int id) { if (!held[id]) down[id] = true; held[id] = true; }
        static void KeyUp(int id) { held[id] = false; }

        public static void EndFrame()
        {
            for (int i = 0; i < down.Length; i++) down[i] = false;
        }

        /// <summary>每帧结束时调用：清理已消失触点的占位</summary>
        public static void LateSync()
        {
            int n = Input.touchCount;
            if (n == 0)
            {
                for (int i = 0; i < fRole.Length; i++)
                    if (fRole[i] != 0) Release(i);
            }
        }
    }

    public class WeaponState
    {
        public WeaponDef def;
        public int ammo;
    }

    /// <summary>玩家：第一/第三人称镜头、移动、射击、换弹、检视、投掷、治疗</summary>
    public static class BRPlayer
    {
        public static GameObject go;
        public static CharacterController cc;
        public static CharRig rig;

        public static Vector3 pos, vel;
        public static float yaw, pitch;
        public static bool dead, grounded = true;
        public static float hp = 100f, armorHp, helmetHp;
        public static int armor, helmet;
        public static float adsK;
        public static readonly WeaponState[] slots = new WeaponState[3];
        public static int cur = -1;
        public static readonly int[] ammo = new int[3];
        public static int bandage, medkit, grenade, smoke;
        public static float reloadT = -1f, inspectT = -1f, fireCd, healT = -1f, healDur, throwT = -1f, equipT, boltT;
        public static float recPitch, recYaw, kick, hurtFlash;
        public static bool crouch;
        public static GunView gunView;
        public static Transform gunRoot;
        public static int viewMode;              // 0 第三人称 1 第一人称
        public static float curFov = 72f;
        public static int kills;
        public static float damageDealt;
        public static float zoneTickT, stepT, landT, swapT;
        public static float healKind;            // 0 绷带 1 急救包
        public static int throwKind;             // 0 破片 1 烟雾
        public static bool inWater;
        public static float airTime;
        public static float speedNow;
        public static bool chuteOpen;
        public static Vector3 eyePos;
        public static Quaternion aimRot = Quaternion.identity;
        static MeshRenderer[] fbRenderers;

        public const int LayerPlayer = 9;
        public const int LayerChar = 8;
        public const int HitMask = (1 << 0) | (1 << LayerChar);

        public static void Init(Transform parent)
        {
            go = new GameObject("Player");
            go.transform.SetParent(parent, false);
            go.layer = LayerPlayer;
            cc = go.AddComponent<CharacterController>();
            cc.radius = 0.34f; cc.height = K.CharH; cc.center = new Vector3(0f, K.CharH * 0.5f, 0f);
            cc.stepOffset = 0.45f; cc.slopeLimit = 50f; cc.skinWidth = 0.03f;
            rig = CharRig.Create("character-medium", "adventurer", Color.white, go.transform);
            gunRoot = new GameObject("GunRoot").transform;
            ResetMatch();
        }

        public static void ResetMatch()
        {
            hp = 100f; armor = 0; helmet = 0; armorHp = 0f; helmetHp = 0f;
            for (int i = 0; i < 3; i++) { slots[i] = null; ammo[i] = 0; }
            bandage = 0; medkit = 0; grenade = 0; smoke = 0;
            cur = -1; reloadT = -1f; inspectT = -1f; healT = -1f; throwT = -1f; fireCd = 0f; equipT = 0f; boltT = 0f;
            recPitch = 0f; recYaw = 0f; kick = 0f; adsK = 0f; crouch = false; hurtFlash = 0f;
            dead = false; kills = 0; damageDealt = 0f; viewMode = 0; curFov = 72f; landT = 0f; swapT = 0f;
            chuteOpen = false; airTime = 0f; vel = Vector3.zero; speedNow = 0f; zoneTickT = 0f;
            if (gunView != null) { gunView.Destroy(); gunView = null; }
            rig.go.SetActive(false);          // 机舱/菜单阶段不显示角色本体
            rig.Reset();
            pvpCleanup();
        }

        static void pvpCleanup() { }

        // ------------------------------------------------------------ 武器
        public static WeaponState CurWeapon { get { return (cur >= 0 && cur < 3) ? slots[cur] : null; } }

        public static bool Give(string key)
        {
            WeaponDef def = Weapons.Get(key);
            int idx;
            if (def.slot == 0) idx = slots[0] == null ? 0 : (slots[1] == null ? 1 : -1);
            else idx = slots[2] == null ? 2 : -1;
            if (idx < 0) return false;
            slots[idx] = new WeaponState { def = def, ammo = Mathf.RoundToInt(def.magSize) };
            if (cur < 0) Select(idx);
            return true;
        }

        public static void Select(int idx)
        {
            if (idx < 0 || idx > 2 || slots[idx] == null) return;
            cur = idx;
            reloadT = -1f; inspectT = -1f; healT = -1f; fireCd = 0.12f; swapT = 0.35f; equipT = 0.4f;
            BuildGun();
        }

        /// <summary>把当前武器退回成物资（换枪时）</summary>
        public static void DropCurrent()
        {
            WeaponState ws = CurWeapon;
            if (ws == null) return;
            BRLoot.SpawnAt(ws.def.key, pos + M.Dir(yaw, 0f) * 0.8f);
            slots[cur] = null;
            if (gunView != null) { gunView.Destroy(); gunView = null; }
            cur = -1;
            for (int i = 0; i < 3; i++) if (slots[i] != null) { Select(i); return; }
        }

        static void BuildGun()
        {
            if (gunView != null) { gunView.Destroy(); gunView = null; }
            WeaponState ws = CurWeapon;
            if (ws == null) return;
            gunView = GunView.Build(ws.def);
            gunView.root.transform.SetParent(gunRoot, false);
        }

        // ------------------------------------------------------------ 主更新
        public static void Update(float dt)
        {
            if (BRGame.phase == BRGame.Phase.Menu || BRGame.phase == BRGame.Phase.Result)
            {
                // 菜单阶段仅让角色待机（不显示）
                return;
            }
            if (dead) { UpdateCameraDead(dt); return; }

            // 视角
            float sens = 1f;
            yaw += Inp.look.x * 0.4f * sens;
            pitch -= Inp.look.y * 0.4f * sens;
            pitch = Mathf.Clamp(pitch, -1.25f, 1.15f);

            if (BRGame.phase == BRGame.Phase.Plane)
            {
                UpdatePlanePhase(dt);
                return;
            }
            if (BRGame.phase == BRGame.Phase.Freefall || BRGame.phase == BRGame.Phase.Chute)
            {
                UpdateAirPhase(dt);
                return;
            }

            // ---------------- 地面 ----------------
            UpdateGround(dt);
        }

        // ------------------------------------------------------------ 机舱内
        static void UpdatePlanePhase(float dt)
        {
            pos = Air.pos;
            go.transform.position = pos;
            rig.go.SetActive(false);
            if (gunView != null) gunView.root.SetActive(false);
            // 机舱视角：贴着机身侧后方看海岛
            Vector3 p = Air.pos + new Vector3(-Mathf.Cos(Air.yaw) * 11f, 5.2f, Mathf.Sin(Air.yaw) * 11f);
            Quaternion look = Quaternion.LookRotation((pos + new Vector3(0, -1.2f, 0) + M.Dir(Air.yaw, 0f) * 8f - p).normalized);
            SetCamera(p, look, 70f);
            Sfx.SetAmbience(0.55f, 0f);

            if (Inp.Pressed(Inp.Jump))
            {
                if (Air.progress < 0.12f) BRGame.Toast("即将飞临岛屿上空，稍候再跳伞");
                else BRGame.JumpFromPlane();
            }
        }

        // ------------------------------------------------------------ 跳伞
        static void UpdateAirPhase(float dt)
        {
            rig.go.SetActive(true);
            if (gunView != null) gunView.root.SetActive(false);
            airTime += dt;

            if (BRGame.phase == BRGame.Phase.Freefall)
            {
                float agl = pos.y - Terrain.Ground(pos.x, pos.z);
                // 水平操控
                Vector3 wish = M.Dir(yaw, 0f) * Inp.move.y + Quaternion.Euler(0f, yaw * Mathf.Rad2Deg, 0f) * Vector3.right * Inp.move.x;
                float hs = 21f;
                vel.x = M.Damp(vel.x, wish.x * hs, 2.4f, dt);
                vel.z = M.Damp(vel.z, wish.z * hs, 2.4f, dt);
                float targetVy = Inp.move.y > 0.75f ? -68f : (Inp.move.y < -0.5f ? -36f : -52f);
                vel.y = M.Damp(vel.y, targetVy, 1.6f, dt);
                pos += vel * dt;
                float gy = Terrain.Ground(pos.x, pos.z);
                if (pos.y < gy + 1.4f) { pos.y = gy + 1.4f; BRGame.OpenChute(); }
                else if (agl < K.ChuteAutoAgl || Inp.Pressed(Inp.Jump)) BRGame.OpenChute();

                rig.mode = 1;
                rig.go.transform.position = pos;
                rig.go.transform.rotation = Quaternion.Euler(0f, yaw * Mathf.Rad2Deg, 0f);
                rig.PoseAir(dt, 40f, 1);
                // 追尾镜头
                Quaternion r = Quaternion.Euler(0f, yaw * Mathf.Rad2Deg, 0f);
                Vector3 want = pos - r * Vector3.forward * 6.2f + Vector3.up * 2.1f + r * Vector3.right * 1.1f;
                Vector3 look = pos + r * Vector3.forward * 10f - Vector3.up * 2.5f;
                SetCamera(want, Quaternion.LookRotation((look - want).normalized), 76f);
                Sfx.SetAmbience(0f, 0.5f);
            }
            else
            {
                // 开伞滑翔
                float hs = K.ChuteMove;
                float spd = Inp.move.y >= 0f ? Mathf.Lerp(hs * 0.45f, hs, Inp.move.y) : Mathf.Lerp(hs * 0.45f, hs * 0.2f, -Inp.move.y);
                Quaternion r = Quaternion.Euler(0f, yaw * Mathf.Rad2Deg, 0f);
                Vector3 wish = r * Vector3.forward * spd + r * Vector3.right * (Inp.move.x * 4.5f);
                vel.x = M.Damp(vel.x, wish.x, 1.5f, dt);
                vel.z = M.Damp(vel.z, wish.z, 1.5f, dt);
                vel.y = M.Damp(vel.y, -K.ChuteFall, 2f, dt);
                pos += vel * dt;
                float gy = Terrain.Ground(pos.x, pos.z);
                if (pos.y <= gy + 0.05f)
                {
                    pos.y = gy;
                    vel = Vector3.zero;
                    BRGame.Land();
                    return;
                }
                rig.mode = 2;
                rig.go.transform.position = pos;
                rig.go.transform.rotation = Quaternion.Euler(0f, yaw * Mathf.Rad2Deg, 0f);
                rig.PoseAir(dt, 8f, 2);
                BRGame.chuteRoot.position = pos + Vector3.up * 1.75f;
                Vector3 want = pos - r * Vector3.forward * 8.5f + Vector3.up * 4.2f + r * Vector3.right * 1.6f;
                Vector3 look = pos + r * Vector3.forward * 6f - Vector3.up * 1.5f;
                SetCamera(want, Quaternion.LookRotation((look - want).normalized), 74f);
                Sfx.SetAmbience(0f, 0.22f);
            }
            eyePos = pos + Vector3.up * 1.5f;
            aimRot = Quaternion.Euler(-pitch * Mathf.Rad2Deg, yaw * Mathf.Rad2Deg, 0f);
        }

        // ------------------------------------------------------------ 地面
        static void UpdateGround(float dt)
        {
            landT = Mathf.Max(0f, landT - dt);
            hurtFlash = Mathf.Max(0f, hurtFlash - dt * 2.5f);
            SwapAndSlots();

            // 下蹲
            if (Inp.Pressed(Inp.Crouch)) crouch = !crouch;
            float crouchK = crouch ? 1f : 0f;

            // 开镜
            bool wantAds = Inp.held[Inp.Ads] && CurWeapon != null && reloadT < 0f && throwT < 0f && healT < 0f;
            adsK = M.Damp(adsK, wantAds ? 1f : 0f, 1f / Mathf.Max(0.08f, CurWeapon != null ? CurWeapon.def.adsTime : 0.2f), dt);

            // 移动
            float baseSpeed = crouch ? 2.5f : 5.2f;
            bool sprint = !crouch && adsK < 0.25f && Inp.move.y > 0.9f && Mathf.Abs(Inp.move.x) < 0.35f && !Inp.held[Inp.Fire];
            if (sprint) baseSpeed = 6.3f;
            if (adsK > 0.5f) baseSpeed *= 0.62f;
            if (healT >= 0f) baseSpeed *= 0.6f;
            if (reloadT >= 0f) baseSpeed *= 0.85f;
            WeaponState ws = CurWeapon;
            if (ws != null) baseSpeed *= ws.def.moveMul;
            inWater = pos.y < K.WaterY + 0.25f && Terrain.Height(pos.x, pos.z) < K.WaterY;
            if (inWater) baseSpeed *= 0.5f;

            Quaternion yr = Quaternion.Euler(0f, yaw * Mathf.Rad2Deg, 0f);
            Vector3 wish = yr * new Vector3(Inp.move.x, 0f, Inp.move.y);
            Vector3 targetVel = Vector3.ClampMagnitude(wish, 1f) * baseSpeed;
            float accel = grounded ? 14f : 4f;
            vel.x = M.Damp(vel.x, targetVel.x, accel, dt);
            vel.z = M.Damp(vel.z, targetVel.z, accel, dt);

            // 跳跃 / 重力
            if (Inp.Pressed(Inp.Jump) && grounded && !inWater)
            {
                vel.y = 5.6f; grounded = false; Sfx.Play(Sfx.whoosh, pos, 0.25f, 1.4f, false);
            }
            if (!grounded) vel.y -= 19f * dt;
            else if (vel.y < 0f) vel.y = -2f;

            cc.Move(vel * dt);
            bool wasGrounded = grounded;
            grounded = cc.isGrounded;
            pos = go.transform.position;
            // 兜底：低于地形时归位
            float gy = Terrain.Ground(pos.x, pos.z);
            if (pos.y < gy - 0.6f)
            {
                pos.y = gy;
                cc.enabled = false; go.transform.position = pos; cc.enabled = true;
                vel.y = 0f; grounded = true;
            }
            if (grounded && !wasGrounded) { landT = 0.18f; Sfx.Play(Sfx.whoosh, pos, 0.3f, 0.8f, false); }
            speedNow = Mathf.Sqrt(vel.x * vel.x + vel.z * vel.z);

            // 脚步
            if (grounded && speedNow > 1.4f)
            {
                stepT -= dt * speedNow * (sprint ? 0.22f : 0.18f);
                if (stepT <= 0f)
                {
                    stepT = 1f;
                    Sfx.Play(Sfx.whoosh, pos, 0.16f, Random.Range(0.55f, 0.75f), false);
                }
            }

            go.transform.rotation = yr;

            // 武器动作
            UpdateWeaponTimers(dt);

            // 姿态
            Vector3 gunPos = Vector3.zero; Vector3 gunDir = yr * Vector3.forward;
            ComputeGunPose(out gunPos, out gunDir);
            rig.go.transform.position = pos;
            rig.go.transform.rotation = yr;
            rig.PoseGround(dt, speedNow, crouch, pitch + recPitch, gunPos, gunDir, ws != null, sprint);
            SetCharVisible();
            UpdateGunView(dt, ws, gunPos, gunDir);

            // 镜头
            eyePos = pos + Vector3.up * (K.EyeH - crouchK * 0.52f);
            aimRot = Quaternion.Euler(-(Mathf.Clamp(pitch + recPitch, -1.35f, 1.3f)) * Mathf.Rad2Deg, yaw * Mathf.Rad2Deg, 0f);
            UpdateCamera(dt, ws);

            // 信号区伤害
            if (Zone.Outside(pos) && !BRGame.godMode)
            {
                zoneTickT += dt;
                if (zoneTickT >= 0.5f)
                {
                    zoneTickT = 0f;
                    Hurt(Zone.Dps * 0.5f, pos, false, true);
                }
            }
            else zoneTickT = 0f;
        }

        static void SwapAndSlots()
        {
            if (Inp.Pressed(Inp.View)) viewMode = 1 - viewMode;
            if (Inp.Pressed(Inp.Swap))
            {
                if (slots[0] != null && slots[1] != null) Select(cur == 0 ? 1 : 0);
                else if (slots[2] != null && cur != 2) Select(2);
                else if (slots[0] != null) Select(0);
            }
            if (Inp.Pressed(Inp.Slot1) && slots[0] != null) Select(0);
            if (Inp.Pressed(Inp.Slot2) && slots[1] != null) Select(1);
            if (Inp.Pressed(Inp.Slot3) && slots[2] != null) Select(2);
        }

        static void UpdateWeaponTimers(float dt)
        {
            if (fireCd > 0f) fireCd -= dt;
            if (equipT > 0f) equipT -= dt;
            if (swapT > 0f) swapT -= dt;
            if (boltT > 0f) boltT -= dt;
            WeaponState ws = CurWeapon;

            // 后坐力回弹
            recPitch = M.Damp(recPitch, 0f, 7f, dt);
            recYaw = M.Damp(recYaw, 0f, 7f, dt);
            kick = M.Damp(kick, 0f, 12f, dt);

            // 换弹
            if (reloadT >= 0f)
            {
                float prev = reloadT;
                reloadT -= dt;
                if (prev > 0.25f && reloadT <= 0.25f) Sfx.Play(Sfx.reloadIn, pos, 0.5f, 1f, false);
                if (prev > 0.12f && reloadT <= 0.12f && ws != null && ws.def.bolt) Sfx.Play(Sfx.bolt, pos, 0.45f, 1f, false);
                if (reloadT <= 0f)
                {
                    reloadT = -1f;
                    if (ws != null)
                    {
                        int need = Mathf.RoundToInt(ws.def.magSize) - ws.ammo;
                        int take = Mathf.Min(need, ammo[ws.def.ammoType]);
                        ws.ammo += take; ammo[ws.def.ammoType] -= take;
                    }
                }
            }
            // 检视
            if (inspectT >= 0f)
            {
                inspectT -= dt;
                if (inspectT <= 0f) inspectT = -1f;
            }
            // 治疗
            if (healT >= 0f)
            {
                healT -= dt;
                if (healT <= 0f)
                {
                    healT = -1f;
                    if (healKind == 0f) hp = Mathf.Min(75f, hp + 18f);
                    else hp = Mathf.Min(100f, hp + 62f);
                }
            }
            // 投掷
            if (throwT >= 0f)
            {
                float prev = throwT;
                throwT -= dt;
                if (prev > 0.34f && throwT <= 0.34f)
                {
                    Vector3 dir = aimRot * Vector3.forward;
                    Vector3 from = eyePos + dir * 0.5f + aimRot * Vector3.right * 0.2f - Vector3.up * 0.1f;
                    BRGame.ThrowProjectile(throwKind, from, dir * 15f + Vector3.up * 3.2f + vel * 0.5f);
                    Sfx.Play(Sfx.whoosh, pos, 0.5f, 1.1f, false);
                }
                if (throwT <= 0f) throwT = -1f;
            }
            // 栓动上膛
            if (boltT > 0f && boltT - dt <= 0f && ws != null && ws.def.bolt)
            {
                Sfx.Play(Sfx.bolt, pos, 0.45f, 1f, false);
            }

            if (BRLoot.nearIdx >= 0 && Inp.Pressed(Inp.Pickup)) BRLoot.TryPickup();

            // 按键：换弹 / 检视 / 治疗 / 投掷
            if (Inp.Pressed(Inp.Reload)) TryReload();
            if (Inp.Pressed(Inp.Inspect)) TryInspect();
            if (Inp.Pressed(Inp.Heal)) TryHeal();
            if (Inp.Pressed(Inp.Grenade)) TryThrow(0);
            if (Inp.Pressed(Inp.Smoke)) TryThrow(1);

            // 开火
            if (ws != null && !dead)
            {
                bool trigger = Inp.held[Inp.Fire];
                if (trigger && (ws.def.auto || Inp.Pressed(Inp.Fire))) TryFire();
            }
        }

        public static void TryReload()
        {
            WeaponState ws = CurWeapon;
            if (ws == null || reloadT >= 0f || throwT >= 0f || healT >= 0f) return;
            if (ws.ammo >= Mathf.RoundToInt(ws.def.magSize)) return;
            if (ammo[ws.def.ammoType] <= 0) return;
            reloadT = ws.def.reload;
            inspectT = -1f;
            Sfx.Play(Sfx.reloadOut, pos, 0.5f, 1f, false);
        }

        public static void TryInspect()
        {
            WeaponState ws = CurWeapon;
            if (ws == null || reloadT >= 0f || throwT >= 0f || healT >= 0f || inspectT >= 0f) return;
            inspectT = ws.def.inspectTime;
        }

        public static void TryHeal()
        {
            if (healT >= 0f || reloadT >= 0f || throwT >= 0f) return;
            if (hp >= 100f) return;
            if (medkit > 0 && hp < 60f) { medkit--; healDur = 4.0f; healKind = 1f; }
            else if (bandage > 0 && hp < 75f) { bandage--; healDur = 2.0f; healKind = 0f; }
            else if (medkit > 0) { medkit--; healDur = 4.0f; healKind = 1f; }
            else if (bandage > 0) { bandage--; healDur = 2.0f; healKind = 0f; }
            else return;
            healT = healDur;
            Sfx.Play(Sfx.heal, pos, 0.4f, 1f, false);
        }

        public static void TryThrow(int kind)
        {
            if (reloadT >= 0f || healT >= 0f || throwT >= 0f) return;
            if (kind == 0 && grenade <= 0) return;
            if (kind == 1 && smoke <= 0) return;
            if (kind == 0) grenade--; else smoke--;
            throwKind = kind;
            throwT = 0.9f;
            inspectT = -1f;
        }

        public static void TryFire()
        {
            WeaponState ws = CurWeapon;
            if (ws == null) return;
            if (fireCd > 0f || reloadT >= 0f || throwT >= 0f || healT >= 0f || boltT > 0f || swapT > 0.1f) return;
            if (ws.ammo <= 0)
            {
                TryReload();
                return;
            }
            WeaponDef def = ws.def;
            ws.ammo--;
            fireCd = 60f / Mathf.Max(30f, def.rpm);
            BRGame.shotsFired++;

            // 散布
            float sp = Mathf.Lerp(def.spreadHip, def.spreadAds, adsK);
            if (grounded && speedNow > 2f) sp *= 1.35f;
            if (!grounded) sp *= 1.8f;
            if (crouch) sp *= 0.78f;

            Vector3 origin = viewMode == 1 ? eyePos : (rig.HeadPos + aimRot * new Vector3(0.12f, -0.05f, 0.3f));
            Vector3 baseDir = aimRot * Vector3.forward;
            Vector3 muzzle = gunView != null ? gunView.muzzle.position : origin + baseDir;
            Vector3 endPoint = origin + baseDir * def.range;
            bool anyHit = false, anyHead = false, anyKill = false;

            for (int i = 0; i < def.pellets; i++)
            {
                Vector2 rnd = Random.insideUnitCircle * Mathf.Tan(sp * Mathf.Deg2Rad);
                Vector3 d = (baseDir + aimRot * new Vector3(rnd.x, rnd.y, 0f)).normalized;
                RaycastHit hit;
                if (Physics.Raycast(origin, d, out hit, def.range, HitMask, QueryTriggerInteraction.Collide))
                {
                    if (hit.collider.gameObject.layer == LayerChar)
                    {
                        Bot b = BRBots.FindByCollider(hit.collider);
                        if (b != null && b.alive)
                        {
                            float dist = Vector3.Distance(origin, hit.point);
                            float fall = dist > 55f ? Mathf.Lerp(1f, 0.62f, Mathf.Clamp01((dist - 55f) / Mathf.Max(1f, def.range - 55f))) : 1f;
                            bool isHead = hit.point.y > b.pos.y + 1.36f;
                            float dmg = def.dmg * fall * (isHead ? def.headMul : 1f);
                            BRBots.Hurt(b, dmg, pos, isHead, def.name, true);
                            FX.Blood(hit.point);
                            anyHit = true; anyHead |= isHead; anyKill |= !b.alive;
                            if (i == 0) endPoint = hit.point;
                        }
                    }
                    else
                    {
                        if (i == 0 || def.pellets > 1)
                        {
                            FX.Impact(hit.point, hit.normal, false);
                        }
                        if (i == 0) endPoint = hit.point;
                    }
                }
            }
            FX.Muzzle(muzzle, baseDir, C.Hex(0xFFD070));
            FX.Tracer(muzzle, endPoint, def.pellets > 1 ? 0.6f : 1f);
            FX.Shell(gunPos(), aimRot * Vector3.right);
            PlayShot(def);
            BRGame.shotsHitCount += anyHit ? 1 : 0;
            if (anyHit) { BRGame.hitMarkT = 0.16f; BRGame.hitMarkKill = anyKill; BRGame.hitMarkHead = anyHead; if (anyKill) Sfx.Play(Sfx.killTick, pos, 0.5f, 1f, false); }

            // 后坐力
            kick = def.kick;
            recPitch += def.recoil * 0.016f * (1f - adsK * 0.35f) * (crouch ? 0.85f : 1f);
            recYaw += Random.Range(-1f, 1f) * def.recoil * 0.006f;
            if (def.bolt) boltT = 60f / Mathf.Max(1f, def.rpm) * 0.85f;
        }

        static Vector3 gunPos()
        {
            return gunView != null ? gunView.root.transform.position : pos + Vector3.up * 1.3f;
        }

        public static void PlayShot(WeaponDef def)
        {
            AudioClip clip = Sfx.shotRifle;
            float vol = 0.55f;
            if (def.key == "ump" || def.key == "vector") { clip = Sfx.shotSmg; vol = 0.45f; }
            else if (def.key == "m24") { clip = Sfx.shotSniper; vol = 0.85f; }
            else if (def.key == "s686") { clip = Sfx.shotShotgun; vol = 0.8f; }
            else if (def.key == "p92") { clip = Sfx.shotPistol; vol = 0.42f; }
            Sfx.Play(clip, pos, vol, Random.Range(0.94f, 1.06f), false);
            // 远处的回声也给周围 AI 一个提示（由 BRBots 监听射击事件）
            BRBots.OnPlayerShot(pos, 140f);
        }

        // ------------------------------------------------------------ 镜头与枪模
        static void ComputeGunPose(out Vector3 gunPos, out Vector3 gunDir)
        {
            gunDir = aimRot * Vector3.forward;
            gunPos = eyePos + aimRot * new Vector3(0.2f, -0.26f, 0.5f);
        }

        public static void SetCamera(Vector3 p, Quaternion r, float fov)
        {
            if (BRGame.Cam == null) return;
            BRGame.Cam.transform.position = p;
            BRGame.Cam.transform.rotation = r;
            curFov = M.Damp(curFov, fov, 14f, Time.unscaledDeltaTime > 0f ? Time.deltaTime : 0.016f);
            BRGame.Cam.fieldOfView = curFov;
        }

        static void UpdateCamera(float dt, WeaponState ws)
        {
            float zoom = ws != null ? Mathf.Lerp(1f, ws.def.zoom, adsK) : 1f;
            float fov = 72f / zoom;
            if (viewMode == 1)
            {
                Vector3 cp = eyePos + aimRot * new Vector3(0f, 0f, 0.04f);
                BRGame.Cam.transform.position = cp;
                BRGame.Cam.transform.rotation = aimRot;
                curFov = M.Damp(curFov, fov, 16f, dt);
                BRGame.Cam.fieldOfView = curFov;
                return;
            }
            // 第三人称
            Vector3 pivot = eyePos + aimRot * new Vector3(0.46f, 0.12f, 0f) - Vector3.up * (crouch ? 0.1f : 0f);
            float dist = Mathf.Lerp(3.35f, 1.45f, adsK);
            Vector3 dir = -(aimRot * Vector3.forward);
            float use = dist;
            RaycastHit hit;
            if (Physics.Linecast(pivot, pivot + dir * dist, out hit, 1 << 0, QueryTriggerInteraction.Ignore))
                use = Mathf.Max(0.35f, hit.distance - 0.22f);
            Vector3 cp2 = pivot + dir * use + Vector3.up * 0.12f;
            float minY = Terrain.Ground(cp2.x, cp2.z) + 0.3f;
            if (cp2.y < minY) cp2.y = minY;
            BRGame.Cam.transform.position = cp2;
            BRGame.Cam.transform.rotation = aimRot;
            curFov = M.Damp(curFov, fov, 16f, dt);
            BRGame.Cam.fieldOfView = curFov;
        }

        static void UpdateCameraDead(float dt)
        {
            // 死亡后镜头缓慢升空
            Vector3 p = BRGame.Cam.transform.position + Vector3.up * dt * 0.9f;
            BRGame.Cam.transform.position = p;
            Sfx.SetAmbience(0f, 0f);
        }

        static void SetCharVisible()
        {
            rig.go.SetActive(viewMode == 0);
        }

        static void UpdateGunView(float dt, WeaponState ws, Vector3 gunPos, Vector3 gunDir)
        {
            if (gunView == null) return;
            gunView.root.SetActive(true);
            float ads = adsK;
            Vector3 baseLocal = Vector3.Lerp(new Vector3(0.18f, -0.17f, 0.4f), new Vector3(0f, -gunView.sightY, 0.26f), ads);
            Vector3 euler = new Vector3(0f, 0f, 0f);
            // 换弹 / 检视 / 投掷 / 治疗 / 后坐 姿态偏移
            float rl = 0f;
            if (reloadT >= 0f && ws != null)
            {
                rl = 1f - Mathf.Clamp01(reloadT / Mathf.Max(0.1f, ws.def.reload));
                float t = rl;
                float w = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t * 1.15f));
                euler.x += 0.42f * w; euler.z -= 0.4f * w * (ws.def.slot == 1 ? 0.6f : 1f);
                baseLocal.y -= 0.05f * w; baseLocal.x -= 0.05f * w; baseLocal.z -= 0.04f * w;
                // 弹匣
                if (gunView.magDrop != null)
                {
                    bool showMag = t > 0.12f && t < 0.72f;
                    gunView.magDrop.gameObject.SetActive(showMag);
                    if (showMag)
                    {
                        float k = Mathf.InverseLerp(0.12f, 0.72f, t);
                        float drop = Mathf.Sin(k * Mathf.PI);
                        gunView.magDrop.localPosition = new Vector3(0f, -0.13f - drop * 0.22f, -0.02f * gunView.length);
                        gunView.magDrop.localRotation = Quaternion.Euler(drop * 35f, 0f, drop * 10f);
                    }
                }
                if (gunView.boltHandle != null)
                {
                    bool showBolt = t > 0.78f && t < 0.97f;
                    gunView.boltHandle.gameObject.SetActive(showBolt);
                    if (showBolt)
                    {
                        float k = Mathf.InverseLerp(0.78f, 0.97f, t);
                        float pull = Mathf.Sin(k * Mathf.PI);
                        gunView.boltHandle.localPosition = new Vector3(0.042f, gunView.topY * 0.45f, -0.1f * gunView.length - pull * 0.07f);
                    }
                }
            }
            else
            {
                if (gunView.magDrop != null && gunView.magDrop.gameObject.activeSelf) gunView.magDrop.gameObject.SetActive(false);
                if (gunView.boltHandle != null && gunView.boltHandle.gameObject.activeSelf) gunView.boltHandle.gameObject.SetActive(false);
            }
            if (inspectT >= 0f && ws != null)
            {
                float t = 1f - Mathf.Clamp01(inspectT / Mathf.Max(0.1f, ws.def.inspectTime));
                float e = Mathf.Sin(Mathf.PI * t);
                euler.y += e * 0.95f;
                euler.z += Mathf.Sin(Mathf.PI * 2f * t) * 0.5f;
                euler.x += e * 0.16f + Mathf.Sin(Mathf.PI * 4f * t) * 0.08f;
                baseLocal.x -= e * 0.05f; baseLocal.y += e * 0.03f; baseLocal.z -= e * 0.05f;
            }
            if (throwT >= 0f)
            {
                float t = 1f - Mathf.Clamp01(throwT / 0.9f);
                float w = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t * 1.2f));
                euler.x += w * 0.9f; euler.z -= w * 0.5f;
                baseLocal.y -= w * 0.12f; baseLocal.z -= w * 0.12f;
            }
            if (healT >= 0f)
            {
                float t = 1f - Mathf.Clamp01(healT / Mathf.Max(0.2f, healDur));
                float w = Mathf.Sin(Mathf.PI * t);
                euler.z += w * 0.5f; euler.x += w * 0.4f;
                baseLocal.y -= w * 0.2f; baseLocal.x -= w * 0.06f;
            }
            // 开火后坐
            baseLocal.z -= kick * 0.035f;
            euler.x -= kick * 0.06f;
            // 移动 / 视角摆动
            float bob = speedNow * 0.004f * (1f - ads * 0.7f);
            float bt = BRGame.time * 7.5f;
            baseLocal.x += Mathf.Sin(bt) * bob;
            baseLocal.y += Mathf.Abs(Mathf.Cos(bt)) * bob * 0.8f;
            euler.z += Mathf.Sin(bt) * bob * 1.2f;
            // 上膛/切枪抬枪
            if (swapT > 0f)
            {
                float k = Mathf.Clamp01(swapT / 0.35f);
                baseLocal.y -= 0.22f * k; euler.x += 0.5f * k;
            }

            if (viewMode == 1)
            {
                Transform camT = BRGame.Cam.transform;
                gunView.root.transform.SetParent(camT, false);
                gunView.root.transform.localPosition = baseLocal;
                gunView.root.transform.localRotation = Quaternion.Euler(euler.x, euler.y, euler.z);
                // 第一人称：隐藏角色（避免看到自己身体穿模）
                rig.go.SetActive(false);
            }
            else
            {
                gunView.root.transform.SetParent(gunRoot, false);
                gunRoot.position = gunPos;
                gunRoot.rotation = aimRot * Quaternion.Euler(euler.x, euler.y, euler.z);
                gunRoot.position += aimRot * new Vector3(-baseLocal.x * 0.6f, baseLocal.y * 0.4f, -baseLocal.z * 0.5f);
                gunView.root.transform.localPosition = Vector3.zero;
                gunView.root.transform.localRotation = Quaternion.identity;
            }
            if (ws != null && gunView.scopeRoot != null)
                gunView.scopeRoot.gameObject.SetActive(true);
            BRGame.Cam.fieldOfView = curFov;
        }

        // ------------------------------------------------------------ 受伤 / 死亡
        public static void Hurt(float dmg, Vector3 from, bool head, bool zone = false)
        {
            if (dead || BRGame.godMode) return;
            if (zone)
            {
                hp -= dmg;
            }
            else
            {
                float reduce = 0f;
                if (head)
                {
                    reduce = helmet >= 3 ? 0.45f : (helmet == 2 ? 0.4f : (helmet == 1 ? 0.3f : 0f));
                    if (helmet > 0)
                    {
                        helmetHp -= dmg * reduce * 1.7f;
                        if (helmetHp <= 0f) { helmet = 0; helmetHp = 0f; }
                    }
                }
                else
                {
                    reduce = armor >= 3 ? 0.45f : (armor == 2 ? 0.4f : (armor == 1 ? 0.3f : 0f));
                    if (armor > 0)
                    {
                        armorHp -= dmg * reduce * 1.7f;
                        if (armorHp <= 0f) { armor = 0; armorHp = 0f; }
                    }
                }
                hp -= dmg * (1f - reduce);
                hurtFlash = 1f;
                // 被打断治疗
                if (healT >= 0f) { healT = -1f; }
                Sfx.Play(Sfx.hurt, pos, 0.5f, Random.Range(0.92f, 1.08f), false);
            }
            if (hp <= 0f)
            {
                hp = 0f;
                Die();
            }
        }

        public static void Die()
        {
            if (dead) return;
            dead = true;
            rig.PoseDead();
            if (gunView != null) gunView.root.SetActive(false);
            Sfx.SetAmbience(0f, 0f);
            BRGame.OnPlayerDied();
        }

        /// <summary>把 CharacterController 物体同步到当前 pos（跳伞落地时用）</summary>
        public static void SyncBodyToPos()
        {
            if (cc != null) cc.enabled = false;
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw * Mathf.Rad2Deg, 0f);
            if (cc != null) cc.enabled = true;
            vel = Vector3.zero;
            grounded = true;
        }

        public static void Teleport(Vector3 p, float yw, float pt)
        {
            cc.enabled = false;
            go.transform.position = p;
            pos = p;
            cc.enabled = true;
            yaw = yw; pitch = pt;
            vel = Vector3.zero; grounded = true;
            go.transform.rotation = Quaternion.Euler(0f, yaw * Mathf.Rad2Deg, 0f);
        }

        public static int TotalBullets
        {
            get { return ammo[0] + ammo[1] + ammo[2]; }
        }
    }
}
