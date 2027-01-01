using System.Collections.Generic;
using UnityEngine;

namespace BR
{
    /// <summary>特效系统：对象池化的公告板精灵（枪口焰、曳光、火花、血雾、爆炸、烟幕）</summary>
    public static class FX
    {
        class Spr
        {
            public GameObject go;
            public Transform t;
            public MeshRenderer mr;
            public MaterialPropertyBlock mpb;
            public bool active;
            public float t0, life, s0, s1, rot, rotSpd, alpha, drag;
            public Color col;
            public Vector3 vel, dir;
            public int kind;       // 0 普通公告板 1 曳光（沿方向拉伸） 2 静态贴地
        }

        public struct SmokeCloud { public Vector3 pos; public float r, t, life; }

        static readonly List<Spr> pool = new List<Spr>();
        static readonly List<SmokeCloud> clouds = new List<SmokeCloud>();
        static Transform root;
        static Material matSoft, matAdd, matSmoke, matStreak, matDisc;
        static Mesh quad;

        public static List<SmokeCloud> Clouds { get { return clouds; } }

        public static void Init(Transform parent)
        {
            root = new GameObject("FX").transform;
            root.SetParent(parent, false);
            pool.Clear(); clouds.Clear();
            quad = MeshUtil.QuadXY();
            matSoft = MakeMat(Mats.Unlit, Tex.Soft);
            matAdd = MakeMat(Mats.Add, Tex.Soft);
            matSmoke = MakeMat(Mats.Unlit, Tex.Smoke);
            matStreak = MakeMat(Mats.Add, Tex.Streak);
            matDisc = MakeMat(Mats.Unlit, Tex.Disc);
        }

        static Material MakeMat(Shader sh, Texture2D tex)
        {
            Material m = new Material(sh);
            m.mainTexture = tex;
            return m;
        }

        static Spr Get()
        {
            for (int i = 0; i < pool.Count; i++) if (!pool[i].active) return pool[i];
            if (pool.Count > 190) return null;
            Spr s = new Spr();
            s.go = new GameObject("fx");
            s.t = s.go.transform;
            s.t.SetParent(root, false);
            MeshFilter mf = s.go.AddComponent<MeshFilter>();
            mf.sharedMesh = quad;
            s.mr = s.go.AddComponent<MeshRenderer>();
            s.mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            s.mr.receiveShadows = false;
            s.mpb = new MaterialPropertyBlock();
            s.t.localScale = Vector3.zero;
            pool.Add(s);
            return s;
        }

        static Spr Spawn(Material mat, Vector3 pos, Vector3 vel, float s0, float s1, float life, Color col, float alpha, int kind)
        {
            Spr s = Get();
            if (s == null) return null;
            s.active = true;
            s.t0 = 0f; s.life = life; s.s0 = s0; s.s1 = s1; s.vel = vel; s.col = col; s.alpha = alpha;
            s.kind = kind; s.rot = s.kind == 0 ? Random.Range(0f, 360f) : 0f; s.rotSpd = s.kind == 0 ? Random.Range(-40f, 40f) : 0f;
            s.drag = 0f;
            s.mr.sharedMaterial = mat;
            s.t.position = pos;
            s.t.localScale = Vector3.one * s0;
            s.mpb.SetColor("_Color", new Color(col.r, col.g, col.b, alpha));
            s.mr.SetPropertyBlock(s.mpb);
            s.go.SetActive(true);
            return s;
        }

        public static void Update(float dt)
        {
            Camera cam = BRGame.Cam;
            Quaternion camRot = cam != null ? cam.transform.rotation : Quaternion.identity;
            Vector3 camFwd = camRot * Vector3.forward;
            for (int i = 0; i < pool.Count; i++)
            {
                Spr s = pool[i];
                if (!s.active) continue;
                s.t0 += dt;
                float k = s.t0 / s.life;
                if (k >= 1f) { s.active = false; s.go.SetActive(false); continue; }
                // 位移（带阻尼）
                if (s.vel.sqrMagnitude > 0.0001f)
                {
                    s.t.position += s.vel * dt;
                    s.vel *= Mathf.Exp(-3.5f * dt);
                }
                float size = Mathf.LerpUnclamped(s.s0, s.s1, s.kind == 2 ? 1f : Mathf.Sqrt(k));
                float fade = s.kind == 2 ? (1f - k) : (k < 0.15f ? k / 0.15f : 1f - (k - 0.15f) / 0.85f);
                float a = s.alpha * Mathf.Clamp01(fade);
                if (s.kind == 1)
                {
                    // 曳光：本地 Y 轴沿弹道方向，面片法线尽量朝向镜头
                    Vector3 d = s.dir;
                    if (d.sqrMagnitude < 0.001f) d = camFwd;
                    Vector3 n = -camFwd;
                    n -= d * Vector3.Dot(n, d);
                    if (n.sqrMagnitude < 0.0001f) n = Vector3.Cross(d, Vector3.up);
                    if (n.sqrMagnitude < 0.0001f) n = Vector3.Cross(d, Vector3.right);
                    s.t.rotation = Quaternion.LookRotation(normalized(n), d);
                    s.t.localScale = new Vector3(0.05f, s.s0, 1f);
                }
                else
                {
                    s.t.rotation = camRot * Quaternion.Euler(0f, 0f, s.rot);
                    s.rot += s.rotSpd * dt;
                    s.t.localScale = new Vector3(size, size, 1f);
                }
                s.mpb.SetColor("_Color", new Color(s.col.r, s.col.g, s.col.b, a));
                s.mr.SetPropertyBlock(s.mpb);
            }
            for (int i = clouds.Count - 1; i >= 0; i--)
            {
                SmokeCloud c = clouds[i];
                c.t += dt;
                if (c.t >= c.life) clouds.RemoveAt(i);
                else { clouds[i] = c; }
            }
        }

        static Vector3 normalized(Vector3 v)
        {
            float m = v.magnitude;
            return m > 0.000001f ? v / m : Vector3.forward;
        }

        public static void ResetAll()
        {
            for (int i = 0; i < pool.Count; i++) { pool[i].active = false; if (pool[i].go != null) pool[i].go.SetActive(false); }
            clouds.Clear();
        }

        // ------------------------------------------------------------ 具体特效
        public static void Muzzle(Vector3 pos, Vector3 dir, Color col)
        {
            Spawn(matAdd, pos + dir * 0.15f, Vector3.zero, 0.22f, 0.55f, 0.06f, col, 1f, 0);
            Spawn(matAdd, pos + dir * 0.1f, Vector3.zero, 0.12f, 0.3f, 0.05f, Color.white, 1f, 0);
            // 微量硝烟
            Spawn(matSmoke, pos + dir * 0.2f, dir * 1.6f + Vector3.up * 0.6f, 0.15f, 0.6f, 0.5f, C.Smoke, 0.28f, 0);
        }

        public static void Tracer(Vector3 a, Vector3 b, float width = 1f)
        {
            Vector3 d = b - a;
            float len = d.magnitude;
            if (len < 1.5f) return;
            Spr s = Spawn(matStreak, (a + b) * 0.5f, Vector3.zero, len, len, 0.055f, C.Hex(0xFFE2A0), 0.95f, 1);
            if (s != null) { s.dir = d / len; s.t.localScale = new Vector3(0.06f * width, len, 1f); }
        }

        public static void Impact(Vector3 pos, Vector3 normal, bool flesh)
        {
            if (flesh)
            {
                for (int i = 0; i < 5; i++)
                {
                    Vector3 v = (normal * 0.8f + Random.insideUnitSphere) * Random.Range(1f, 3.5f);
                    Spawn(matDisc, pos, v, 0.10f, 0.34f, Random.Range(0.22f, 0.42f), C.Hex(0xB3211E), 0.85f, 0);
                }
            }
            else
            {
                Spawn(matSmoke, pos + normal * 0.05f, normal * 0.8f + Vector3.up * 0.4f, 0.12f, 0.5f, 0.5f, C.Hex(0xC9C2B4), 0.42f, 0);
                for (int i = 0; i < 4; i++)
                {
                    Vector3 v = (normal + Random.insideUnitSphere * 0.8f).normalized * Random.Range(2f, 6f);
                    Spawn(matAdd, pos, v, 0.05f, 0.02f, Random.Range(0.12f, 0.25f), C.Hex(0xFFC46B), 1f, 0);
                }
            }
        }

        public static void Explosion(Vector3 pos)
        {
            Spawn(matAdd, pos + Vector3.up * 0.6f, Vector3.zero, 1.2f, 9.5f, 0.34f, C.Hex(0xFF8A2A), 1f, 0);
            Spawn(matAdd, pos + Vector3.up * 0.4f, Vector3.zero, 0.8f, 5.2f, 0.26f, C.Hex(0xFFE6A8), 1f, 0);
            for (int i = 0; i < 14; i++)
            {
                Vector3 v = Random.onUnitSphere * Random.Range(2f, 9f) + Vector3.up * 2f;
                Spawn(matSmoke, pos + Vector3.up * 0.4f + Random.insideUnitSphere * 0.6f, v, 0.9f, Random.Range(2.6f, 4.4f), Random.Range(1.1f, 2.0f), C.Hex(0x6D6A64), 0.55f, 0);
            }
            for (int i = 0; i < 20; i++)
            {
                Vector3 v = Random.onUnitSphere * Random.Range(6f, 16f) + Vector3.up * 4f;
                Spawn(matAdd, pos + Vector3.up * 0.3f, v, 0.06f, 0.02f, Random.Range(0.25f, 0.6f), C.Hex(0xFFB055), 1f, 0);
            }
            Spawn(matDisc, pos + Vector3.up * 0.06f, Vector3.zero, 1f, 7f, 0.8f, C.Hex(0x22201C), 0.5f, 0);
        }

        public static void Blood(Vector3 pos)
        {
            Spawn(matDisc, pos, Vector3.up * 0.4f, 0.16f, 0.4f, 0.25f, C.Hex(0xA81D1A), 0.75f, 0);
        }

        public static void Shell(Vector3 pos, Vector3 dir)
        {
            Vector3 v = dir * 2.2f + Vector3.up * 2.4f + Random.insideUnitSphere * 0.8f;
            Spawn(matDisc, pos, v, 0.035f, 0.03f, 0.7f, C.Hex(0xD8B45A), 1f, 0);
        }

        /// <summary>烟雾弹：抛出的罐体落地后由 BRGame 调用，逐帧冒烟并登记遮挡</summary>
        public static void SpawnSmoke(Vector3 pos, float life = 16f)
        {
            clouds.Add(new SmokeCloud { pos = pos, r = 5.2f, t = 0f, life = life });
            for (int i = 0; i < 16; i++)
            {
                Vector3 off = new Vector3(Random.Range(-2.6f, 2.6f), Random.Range(0.1f, 2.2f), Random.Range(-2.6f, 2.6f));
                Vector3 v = new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(0.2f, 0.7f), Random.Range(-0.5f, 0.5f));
                Spawn(matSmoke, pos + off, v, 2.2f, Random.Range(4.2f, 6.2f), life * Random.Range(0.85f, 1f), C.Hex(0xC2C8CB), 0.62f, 2);
            }
        }

        /// <summary>子弹是否被烟雾遮挡（供 AI 判断视线）</summary>
        public static bool BlockedBySmoke(Vector3 a, Vector3 b)
        {
            for (int i = 0; i < clouds.Count; i++)
            {
                SmokeCloud c = clouds[i];
                if (c.t > c.life * 0.85f) continue;
                float d = DistPointSeg(c.pos + Vector3.up * 1.2f, a, b);
                if (d < c.r) return true;
            }
            return false;
        }

        public static float DistPointSeg(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a;
            float l2 = ab.sqrMagnitude;
            if (l2 < 0.0001f) return Vector3.Distance(p, a);
            float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / l2);
            return Vector3.Distance(p, a + ab * t);
        }
    }

    /// <summary>音效：全部实时合成（无外部音频文件），带 3D 声源池</summary>
    public static class Sfx
    {
        public static AudioClip shotRifle, shotSmg, shotSniper, shotShotgun, shotPistol;
        public static AudioClip reloadOut, reloadIn, bolt, hitTick, hitHead, killTick, explode, whoosh, heal, uiClick, pickup, hurt, zoneWarn, planeLoop, windLoop, chuteOpen;
        static AudioSource[] pool;
        static int cursor;
        static AudioSource ambPlane, ambWind;
        static bool inited;

        public static void Init(Transform parent)
        {
            if (inited) return;
            inited = true;
            shotRifle = MakeShot("shotRifle", 0.34f, 520f, 900f, 0.55f, 0.9f);
            shotSmg = MakeShot("shotSmg", 0.22f, 700f, 1300f, 0.4f, 0.65f);
            shotSniper = MakeShot("shotSniper", 0.7f, 260f, 620f, 0.7f, 1f);
            shotShotgun = MakeShot("shotShotgun", 0.5f, 180f, 480f, 0.85f, 1f);
            shotPistol = MakeShot("shotPistol", 0.2f, 800f, 1500f, 0.35f, 0.6f);
            reloadOut = MakeClick("reloadOut", 0.12f, 900f, 0.6f);
            reloadIn = MakeClick("reloadIn", 0.14f, 620f, 0.75f);
            bolt = MakeClick("bolt", 0.16f, 1300f, 0.6f);
            hitTick = MakeClick("hitTick", 0.06f, 1800f, 0.5f);
            hitHead = MakeClick("hitHead", 0.09f, 2600f, 0.6f);
            killTick = MakeTones("killTick", new float[] { 880f, 1320f }, 0.09f);
            heal = MakeTones("heal", new float[] { 520f, 660f, 780f }, 0.11f);
            pickup = MakeClick("pickup", 0.08f, 1100f, 0.45f);
            uiClick = MakeClick("uiClick", 0.05f, 1500f, 0.4f);
            hurt = MakeShot("hurt", 0.2f, 160f, 320f, 0.5f, 0.5f);
            zoneWarn = MakeTones("zoneWarn", new float[] { 440f, 660f, 440f }, 0.14f);
            explode = MakeShot("explode", 1.1f, 60f, 180f, 0.9f, 1f);
            whoosh = MakeWhoosh("whoosh", 0.35f);
            chuteOpen = MakeWhoosh("chuteOpen", 0.5f);
            planeLoop = MakeLoop("planeLoop", 0.9f, 62f, 0.12f);
            windLoop = MakeLoop("windLoop", 0.6f, 240f, 0.5f);

            pool = new AudioSource[10];
            GameObject holder = new GameObject("Sfx");
            holder.transform.SetParent(parent, false);
            for (int i = 0; i < pool.Length; i++)
            {
                GameObject srcGo = new GameObject("s" + i);
                srcGo.transform.SetParent(holder.transform, false);
                AudioSource a = srcGo.AddComponent<AudioSource>();
                a.playOnAwake = false;
                a.spatialBlend = 1f;
                a.rolloffMode = AudioRolloffMode.Linear;
                a.minDistance = 4f;
                a.maxDistance = 110f;
                a.dopplerLevel = 0f;
                pool[i] = a;
            }
            ambPlane = holder.AddComponent<AudioSource>();
            ambPlane.clip = planeLoop; ambPlane.loop = true; ambPlane.spatialBlend = 0f; ambPlane.volume = 0f; ambPlane.playOnAwake = false;
            ambWind = holder.AddComponent<AudioSource>();
            ambWind.clip = windLoop; ambWind.loop = true; ambWind.spatialBlend = 0f; ambWind.volume = 0f; ambWind.playOnAwake = false;
        }

        public static void Play(AudioClip clip, Vector3 pos, float vol = 1f, float pitch = 1f, bool spatial = true)
        {
            if (clip == null || pool == null) return;
            AudioSource a = pool[cursor];
            cursor = (cursor + 1) % pool.Length;
            a.transform.position = pos;
            a.spatialBlend = spatial ? 1f : 0f;
            a.pitch = pitch;
            a.volume = vol;
            a.clip = clip;
            a.Play();
        }

        public static void SetAmbience(float plane, float wind)
        {
            if (ambPlane == null) return;
            if (plane > 0.01f) { if (!ambPlane.isPlaying) ambPlane.Play(); ambPlane.volume = plane; }
            else if (ambPlane.isPlaying) ambPlane.Stop();
            if (wind > 0.01f) { if (!ambWind.isPlaying) ambWind.Play(); ambWind.volume = wind; }
            else if (ambWind.isPlaying) ambWind.Stop();
        }

        // ---------------------------------------------------------- 合成
        const int SR = 22050;

        static AudioClip Finish(string name, float[] d)
        {
            AudioClip c = AudioClip.Create(name, d.Length, 1, SR, false);
            c.SetData(d, 0);
            return c;
        }

        static float[] Buf(float sec) { return new float[Mathf.CeilToInt(sec * SR)]; }

        static AudioClip MakeShot(string name, float sec, float f0, float f1, float noiseAmt, float gain)
        {
            float[] d = Buf(sec);
            float lp = 0f;
            float ph = 0f;
            int n = d.Length;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float env = Mathf.Exp(-t * (sec < 0.3f ? 9f : 5.5f)) * (1f - t * 0.2f);
                float nz = Random.Range(-1f, 1f);
                lp = Mathf.Lerp(lp, nz, 0.45f - 0.35f * t);
                float f = Mathf.Lerp(f0, f1, Mathf.Clamp01(t * 6f));
                ph += f / SR;
                float body = Mathf.Sin(ph * Mathf.PI * 2f) * Mathf.Exp(-t * 14f);
                d[i] = Mathf.Clamp01((lp * noiseAmt + body * (1f - noiseAmt * 0.5f)) * env * gain * 0.9f);
            }
            return Finish(name, d);
        }

        static AudioClip MakeClick(string name, float sec, float freq, float gain)
        {
            float[] d = Buf(sec);
            int n = d.Length;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float env = Mathf.Exp(-t * 18f);
                float ph = i / (float)SR * freq * (1f + 0.5f * (1f - t));
                d[i] = Mathf.Clamp01((Mathf.Sin(ph * Mathf.PI * 2f) * 0.6f + Random.Range(-0.4f, 0.4f) * Mathf.Exp(-t * 40f)) * env * gain);
            }
            return Finish(name, d);
        }

        static AudioClip MakeTones(string name, float[] freqs, float each)
        {
            float[] d = Buf(each * freqs.Length);
            int seg = Mathf.Max(1, d.Length / freqs.Length);
            for (int k = 0; k < freqs.Length; k++)
            {
                for (int i = 0; i < seg && k * seg + i < d.Length; i++)
                {
                    float t = i / (float)seg;
                    float env = Mathf.Min(1f, t * 20f) * Mathf.Exp(-t * 3.2f);
                    d[k * seg + i] = Mathf.Sin(i / (float)SR * freqs[k] * Mathf.PI * 2f) * env * 0.5f;
                }
            }
            return Finish(name, d);
        }

        static AudioClip MakeWhoosh(string name, float sec)
        {
            float[] d = Buf(sec);
            float lp = 0f;
            int n = d.Length;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float env = Mathf.Sin(t * Mathf.PI);
                lp = Mathf.Lerp(lp, Random.Range(-1f, 1f), 0.08f + 0.35f * env);
                d[i] = lp * env * 0.75f;
            }
            return Finish(name, d);
        }

        static AudioClip MakeLoop(string name, float sec, float tone, float noiseAmt)
        {
            float[] d = Buf(sec);
            float lp = 0f;
            int n = d.Length;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float nz = Random.Range(-1f, 1f);
                lp = Mathf.Lerp(lp, nz, 0.05f);
                float w = Mathf.Sin(t * Mathf.PI * 2f);        // 首尾衔接
                float hum = Mathf.Sin(t * Mathf.PI * 2f * tone * sec) * 0.25f;
                d[i] = (lp * noiseAmt + hum * (1f - noiseAmt)) * (0.6f + 0.4f * w) * 0.8f;
            }
            return Finish(name, d);
        }
    }
}
