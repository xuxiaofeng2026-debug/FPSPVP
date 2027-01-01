using System.Collections.Generic;
using UnityEngine;

namespace BR
{
    /// <summary>对局总控：阶段流转、信号区、运输机、投掷物、结算</summary>
    public static class BRGame
    {
        public enum Phase { Menu, Plane, Freefall, Chute, Ground, Result }

        public class FeedItem { public string text; public bool mine; public float t; }
        public class Proj { public Vector3 pos, vel; public float t; public int kind; public GameObject vis; public float spin; }

        public static Phase phase = Phase.Menu;
        public static Camera Cam;
        public static Transform root, worldRoot;
        public static float time, matchT;
        public static int matchSeed = 1234;
        public static int kills;
        public static float hitMarkT;
        public static bool hitMarkKill, hitMarkHead;
        public static bool godMode, hudActive, paused, won, resultShown;
        public static int shotsFired, shotsHitCount;
        public static float toastT;
        public static string toastMsg = "";
        public static string lastAttacker = "";
        public static Transform chuteRoot;
        public static readonly List<FeedItem> feeds = new List<FeedItem>();
        public static readonly List<Proj> projs = new List<Proj>();
        static float deathT, menuT, matchSeedT;
        static int placement;
        static Material projMat;

        // ------------------------------------------------------------ 启动
        public static void Boot(Transform host)
        {
            if (root != null) return;
            root = new GameObject("BRRoot").transform;
            root.SetParent(host, false);
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            // 相机
            GameObject camGo = new GameObject("BRCamera");
            camGo.transform.SetParent(root, false);
            Cam = camGo.AddComponent<Camera>();
            Cam.clearFlags = CameraClearFlags.Skybox;
            Cam.nearClipPlane = 0.12f;
            Cam.farClipPlane = 1600f;
            Cam.fieldOfView = 72f;
            Cam.allowHDR = false;
            Cam.allowMSAA = false;
            camGo.AddComponent<AudioListener>();

            FX.Init(root);
            Sfx.Init(root);
            BRPlayer.Init(root);
            BRBots.Init(root);
            BRHud.Build(root);
            projMat = new Material(Mats.Lit);
            projMat.mainTexture = Tex.White;
            projMat.SetColor("_Color", C.Hex(0x3C4A38));

            BuildWorld();
            phase = Phase.Menu;
            Inp.Reset();
        }

        static void BuildWorld()
        {
            worldRoot = new GameObject("WorldRoot").transform;
            worldRoot.SetParent(root, false);
            Rng.Seed((uint)matchSeed);
            World.Build(worldRoot);
            Air.Build(worldRoot);
            Air.PlanRoute();
            Zone.BuildWall(worldRoot);
            BRLoot.Init(World.lootT);
            chuteRoot = BuildChute(worldRoot);
            chuteRoot.gameObject.SetActive(false);
            Zone.Reset();
        }

        // ------------------------------------------------------------ 降落伞模型
        static Transform BuildChute(Transform parent)
        {
            Transform t = new GameObject("Chute").transform;
            t.SetParent(parent, false);

            int nx = 12, nz = 7;
            float w = 8.4f, d = 5.6f;
            Vector3[] v = new Vector3[(nx + 1) * (nz + 1)];
            Color[] c = new Color[v.Length];
            Vector2[] uv = new Vector2[v.Length];
            int[] tris = new int[nx * nz * 6];
            for (int j = 0; j <= nz; j++)
                for (int i = 0; i <= nx; i++)
                {
                    float u = i / (float)nx, vv = j / (float)nz;
                    float x = (u - 0.5f) * w, z = (vv - 0.5f) * d;
                    float y = 1.15f * (1f - Mathf.Pow(2f * u - 1f, 2f)) - 0.55f * Mathf.Pow(2f * vv - 1f, 2f) - 0.55f - 0.55f;
                    int idx = j * (nx + 1) + i;
                    v[idx] = new Vector3(x, y, z);
                    uv[idx] = new Vector2(u, vv);
                    bool stripe = i % 2 == 0;
                    c[idx] = stripe ? C.Hex(0xE9EDF0) : C.Hex(0xC9524A);
                    if (Mathf.Abs(2f * u - 1f) > 0.86f || Mathf.Abs(2f * vv - 1f) > 0.86f) c[idx] = C.Hex(0x2B2F36);
                }
            int tt = 0;
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    int a = j * (nx + 1) + i, b = a + 1, cc = a + nx + 1, dd = cc + 1;
                    tris[tt++] = a; tris[tt++] = cc; tris[tt++] = b;
                    tris[tt++] = b; tris[tt++] = cc; tris[tt++] = dd;
                }
            Mesh m = new Mesh();
            m.vertices = v; m.colors = c; m.uv = uv; m.triangles = tris;
            m.RecalculateNormals(); m.RecalculateBounds();

            GameObject canopy = new GameObject("Canopy");
            canopy.transform.SetParent(t, false);
            canopy.transform.localPosition = new Vector3(0f, 0.95f, 0f);
            MeshFilter mf = canopy.AddComponent<MeshFilter>();
            mf.sharedMesh = m;
            MeshRenderer mr = canopy.AddComponent<MeshRenderer>();
            Material mat = new Material(Mats.Lit);
            mat.mainTexture = Tex.White;
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // 伞绳
            Material lineMat = new Material(Mats.Lit);
            lineMat.mainTexture = Tex.White;
            lineMat.SetColor("_Color", C.Hex(0x3A3F45));
            Vector3[] anchors =
            {
                new Vector3(-3.9f, 0.1f, -2.5f), new Vector3(3.9f, 0.1f, -2.5f),
                new Vector3(3.9f, 0.1f, 2.5f), new Vector3(-3.9f, 0.1f, 2.5f)
            };
            for (int i = 0; i < 4; i++)
            {
                GameObject line = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.Destroy(line.GetComponent<Collider>());
                line.transform.SetParent(t, false);
                Vector3 a = anchors[i], b = new Vector3(anchors[i].x * 0.1f, -1.7f, anchors[i].z * 0.1f);
                Vector3 mid = (a + b) * 0.5f;
                Vector3 dir = a - b;
                line.transform.localPosition = mid;
                line.transform.localRotation = Quaternion.FromToRotation(Vector3.up, dir.normalized);
                line.transform.localScale = new Vector3(0.025f, dir.magnitude, 0.025f);
                line.GetComponent<Renderer>().sharedMaterial = lineMat;
                line.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            return t;
        }

        // ------------------------------------------------------------ 开局 / 重开
        public static void StartMatch()
        {
            matchSeed = 1000 + Mathf.FloorToInt(Time.realtimeSinceStartup * 37f) % 9000;
            if (matchSeed <= 0) matchSeed = 1234;
            kills = 0; hitMarkT = 0f; shotsFired = 0; shotsHitCount = 0; matchT = 0f; deathT = 0f;
            resultShown = false; won = false; paused = false; lastAttacker = "";
            feeds.Clear(); projs.Clear(); toastT = 0f; toastMsg = "";
            FX.ResetAll();

            Rng.Seed((uint)matchSeed);
            Air.PlanRoute();
            Air.Show(true);
            Zone.Reset();
            BRPlayer.ResetMatch();
            BRPlayer.pos = Air.pos; BRPlayer.vel = Vector3.zero;
            BRPlayer.go.transform.position = Air.pos;
            BRBots.SpawnAll(K.Bots);
            BRLoot.SpawnAll();
            phase = Phase.Plane;
            hudActive = true;
            Inp.Reset();
            Toast("运输机已起飞，点击「跳」跳伞");
        }

        public static void RestartAll()
        {
            if (worldRoot != null) Object.Destroy(worldRoot.gameObject);
            worldRoot = null;
            for (int i = 0; i < projs.Count; i++) if (projs[i].vis != null) Object.Destroy(projs[i].vis);
            projs.Clear();
            BRBots.Reset();
            FX.ResetAll();
            Sfx.SetAmbience(0f, 0f);
            BuildWorld();
            StartMatch();
        }

        // ------------------------------------------------------------ 阶段切换
        public static void JumpFromPlane()
        {
            if (phase != Phase.Plane) return;
            phase = Phase.Freefall;
            BRPlayer.pos = Air.pos + Vector3.down * 3f;
            BRPlayer.vel = M.Dir(Air.yaw, 0f) * Air.speed * 0.45f + Vector3.down * 6f;
            BRPlayer.yaw = Air.yaw;
            BRPlayer.pitch = -0.35f;
            BRPlayer.go.transform.position = BRPlayer.pos;
            Sfx.Play(Sfx.whoosh, BRPlayer.pos, 0.6f, 0.8f, false);
        }

        public static void OpenChute()
        {
            if (phase != Phase.Freefall) return;
            phase = Phase.Chute;
            if (chuteRoot != null)
            {
                chuteRoot.gameObject.SetActive(true);
                chuteRoot.position = BRPlayer.pos + Vector3.up * 1.75f;
            }
            Sfx.Play(Sfx.chuteOpen, BRPlayer.pos, 0.7f, 1f, false);
        }

        public static void Land()
        {
            if (phase != Phase.Chute && phase != Phase.Freefall) return;
            phase = Phase.Ground;
            if (chuteRoot != null) chuteRoot.gameObject.SetActive(false);
            BRPlayer.SyncBodyToPos();
            BRPlayer.landT = 0.25f;
            Sfx.Play(Sfx.whoosh, BRPlayer.pos, 0.5f, 0.7f, false);
            Toast("已着陆 · 搜集物资并前往安全区");
        }

        // ------------------------------------------------------------ 每帧
        public static void Update(float dt)
        {
            if (root == null) return;
            time += dt;
            Inp.Update();

            if (paused)
            {
                if (Inp.Pressed(Inp.Pause)) paused = false;
                else if (Inp.Pressed(Inp.Restart)) { paused = false; RestartAll(); Inp.LateSync(); Inp.EndFrame(); return; }
                BRHud.Tick(dt);
                Inp.LateSync(); Inp.EndFrame();
                return;
            }

            if (phase == Phase.Result)
            {
                BRHud.Tick(dt);
                Inp.LateSync(); Inp.EndFrame();
                return;
            }

            if (phase == Phase.Menu)
            {
                menuT += dt;
                // 菜单镜头：绕岛环视
                float a = menuT * 0.06f;
                Vector3 p = new Vector3(Mathf.Sin(a) * 330f, 165f + Mathf.Sin(menuT * 0.23f) * 16f, Mathf.Cos(a) * 330f);
                Cam.transform.position = p;
                Cam.transform.rotation = Quaternion.LookRotation((new Vector3(0f, 30f, 0f) - p).normalized);
                Cam.fieldOfView = 58f;
                BRHud.Tick(dt);
                Inp.LateSync(); Inp.EndFrame();
                return;
            }

            matchT += dt;
            if (Air.progress < 1.06f) Air.UpdatePlane(dt);
            if (phase == Phase.Plane && Air.progress >= 0.74f) JumpFromPlane();
            if (Air.progress > 1.04f && Air.planeGo != null && Air.planeGo.activeSelf) Air.Show(false);

            if (phase == Phase.Plane || phase == Phase.Freefall || phase == Phase.Chute || phase == Phase.Ground) Zone.Update(dt);

            BRPlayer.Update(dt);
            BRBots.Update(dt);
            BRLoot.Update(dt);
            UpdateProjectiles(dt);
            FX.Update(dt);

            for (int i = feeds.Count - 1; i >= 0; i--)
            {
                feeds[i].t += dt;
                if (feeds[i].t > 7f) feeds.RemoveAt(i);
            }

            if (Inp.Pressed(Inp.Pause)) paused = true;

            if (BRPlayer.dead && !resultShown)
            {
                deathT -= dt;
                if (deathT <= 0f) EndMatch(false);
            }
            else if (!resultShown && phase == Phase.Ground && !BRPlayer.dead && BRBots.AliveCount() == 0)
            {
                EndMatch(true);
            }

            BRHud.Tick(dt);
            Inp.LateSync(); Inp.EndFrame();
        }

        // ------------------------------------------------------------ 投掷物
        public static void ThrowProjectile(int kind, Vector3 from, Vector3 vel)
        {
            Proj p = new Proj { pos = from, vel = vel, t = 0f, kind = kind };
            p.vis = new GameObject("Proj");
            p.vis.transform.SetParent(worldRoot, false);
            p.vis.transform.position = from;
            GameObject raw = Models.Spawn("blaster", kind == 0 ? "grenade-a" : "smoke");
            if (raw != null)
            {
                Bounds b = Models.BoundsOf(raw);
                float s = (kind == 0 ? 0.16f : 0.22f) / Mathf.Max(Mathf.Max(b.size.x, b.size.y), 0.001f);
                raw.transform.SetParent(p.vis.transform, false);
                raw.transform.localScale = Vector3.one * s;
                raw.transform.localPosition = -b.center * s;
            }
            else
            {
                GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.Destroy(cube.GetComponent<Collider>());
                cube.transform.SetParent(p.vis.transform, false);
                cube.transform.localScale = Vector3.one * 0.16f;
                cube.GetComponent<Renderer>().sharedMaterial = projMat;
            }
            projs.Add(p);
        }

        static void UpdateProjectiles(float dt)
        {
            for (int i = projs.Count - 1; i >= 0; i--)
            {
                Proj p = projs[i];
                p.t += dt;
                p.vel.y -= 14f * dt;
                Vector3 prev = p.pos;
                p.pos += p.vel * dt;
                bool hit = false;
                Vector3 hp = p.pos;
                RaycastHit rh;
                Vector3 d = p.pos - prev;
                float len = d.magnitude;
                if (len > 0.001f && Physics.Raycast(prev, d / len, out rh, len + 0.05f, 1 << 0, QueryTriggerInteraction.Ignore))
                {
                    hit = true; hp = rh.point;
                }
                float gy = Terrain.Ground(p.pos.x, p.pos.z);
                if (!hit && p.pos.y <= gy + 0.06f) { hit = true; hp = new Vector3(p.pos.x, gy, p.pos.z); }
                if (p.vis != null)
                {
                    p.vis.transform.position = p.pos;
                    p.spin += dt * 540f;
                    p.vis.transform.rotation = Quaternion.Euler(p.spin, p.spin * 0.5f, 0f);
                }
                if (hit || p.t > 5f)
                {
                    if (p.kind == 0) Explode(hp);
                    else { FX.SpawnSmoke(hp, 16f); Sfx.Play(Sfx.whoosh, hp, 0.6f, 0.7f, true); }
                    if (p.vis != null) Object.Destroy(p.vis);
                    projs.RemoveAt(i);
                }
            }
        }

        static void Explode(Vector3 pos)
        {
            FX.Explosion(pos);
            Sfx.Play(Sfx.explode, pos, 0.95f, 1f, true);
            float R = 12f;
            // 玩家
            if (!BRPlayer.dead && !godMode)
            {
                float d = Vector3.Distance(BRPlayer.pos + Vector3.up * 0.9f, pos + Vector3.up * 0.5f);
                if (d < R)
                {
                    float dmg = Mathf.Lerp(120f, 12f, Mathf.Clamp01(d / R));
                    BRPlayer.Hurt(dmg, pos, false);
                }
            }
            // AI
            for (int i = 0; i < BRBots.bots.Count; i++)
            {
                Bot b = BRBots.bots[i];
                if (!b.alive || b.state < 2) continue;
                float d = Vector3.Distance(b.pos + Vector3.up * 0.9f, pos + Vector3.up * 0.5f);
                if (d < R)
                {
                    float dmg = Mathf.Lerp(120f, 12f, Mathf.Clamp01(d / R));
                    BRBots.Hurt(b, dmg, pos, false, "破片手雷", true);
                }
            }
        }

        // ------------------------------------------------------------ 结算
        public static void OnPlayerDied()
        {
            deathT = 2.0f;
            placement = BRBots.AliveCount() + 1;
            if (placement < 2) placement = 2;
            AddFeed(lastAttacker.Length > 0 ? ("你 被 " + lastAttacker + " 淘汰") : "你 被 淘汰", true);
        }

        static void EndMatch(bool win)
        {
            if (resultShown) return;
            resultShown = true;
            won = win;
            phase = Phase.Result;
            hudActive = false;
            if (win) placement = 1;
            Sfx.SetAmbience(0f, 0f);
            Sfx.Play(win ? Sfx.killTick : Sfx.hurt, BRPlayer.pos, 0.6f, win ? 1f : 0.7f, false);
            BRHud.ShowResult(win, placement, BRPlayer.kills, BRPlayer.damageDealt, matchT);
            Inp.Reset();
            Time.timeScale = 1f;
        }

        // ------------------------------------------------------------ 杂项
        public static void Toast(string msg)
        {
            toastMsg = msg;
            toastT = 2.2f;
        }

        public static void AddFeed(string text, bool mine)
        {
            feeds.Add(new FeedItem { text = text, mine = mine, t = 0f });
            if (feeds.Count > 6) feeds.RemoveAt(0);
        }

        public static string FeedText()
        {
            if (feeds.Count == 0) return "";
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            for (int i = feeds.Count - 1; i >= 0; i--)
            {
                FeedItem f = feeds[i];
                float a = Mathf.Clamp01((7f - f.t) / 1.5f);
                string col = f.mine ? "#FFC94A" : "#DCE4EA";
                sb.Append("<color=").Append(col).Append(">").Append(f.text).Append("</color>\n");
            }
            return sb.ToString();
        }

        /// <summary>供编辑器自动化测试调用</summary>
        public static void DebugSkipToGround(Vector3 p, float yw)
        {
            phase = Phase.Ground;
            BRPlayer.Teleport(new Vector3(p.x, Terrain.Ground(p.x, p.z), p.z), yw, 0f);
            if (chuteRoot != null) chuteRoot.gameObject.SetActive(false);
            if (Air.planeGo != null) Air.Show(false);
            BRPlayer.Give("m416");
            BRPlayer.ammo[0] = 120;
        }
    }
}
