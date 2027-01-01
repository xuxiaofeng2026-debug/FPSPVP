using System.Collections.Generic;
using UnityEngine;

namespace BR
{
    /// <summary>弹道 / 命中 / 枪口 / 爆炸 / 烟雾的轻量特效系统（全部对象池化）。</summary>
    public class FxRunner : MonoBehaviour
    {
        static FxRunner _inst;

        ParticleSystem _dust, _blood, _explosion, _muzzleSmoke;

        const int TracerCount = 20;
        LineRenderer[] _tracers;
        float[] _tracerLife;
        int _tracerIdx;

        class FlashItem
        {
            public GameObject go;
            public Material mat;
            public float life, maxLife, size;
        }
        readonly List<FlashItem> _flashes = new List<FlashItem>();

        class LightItem
        {
            public Light light;
            public float life, maxLife, intensity;
        }
        readonly List<LightItem> _lights = new List<LightItem>();

        readonly List<SmokeItem> _smokes = new List<SmokeItem>();
        class SmokeItem
        {
            public GameObject go;
            public ParticleSystem ps;
            public float timer, duration;
            public bool emitting;
        }

        public static FxRunner Instance
        {
            get
            {
                if (_inst == null)
                {
                    var go = new GameObject("FxRunner");
                    _inst = go.AddComponent<FxRunner>();
                    _inst.Build();
                }
                return _inst;
            }
        }

        ParticleSystem MakeParticles(string name, Color color, Texture2D tex, float lifeMin, float lifeMax,
            float sizeMin, float sizeMax, float speedMin, float speedMax, float gravity, bool stretch = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            main.startColor = color;
            main.gravityModifier = gravity;
            main.maxParticles = 400;
            var em = ps.emission;
            em.enabled = false;
            var sh = ps.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = 0.04f;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.6f, 0.5f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(grad);

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.3f));

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.material = TexLib.ParticleMaterial(Color.white, tex);
            r.renderMode = stretch ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
            if (stretch)
            {
                r.lengthScale = 2.2f;
                r.velocityScale = 0.08f;
            }
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return ps;
        }

        void Build()
        {
            _dust = MakeParticles("Dust", new Color(0.72f, 0.68f, 0.58f, 0.85f), TexLib.SoftCircle(),
                0.25f, 0.5f, 0.06f, 0.16f, 1.2f, 3.2f, 0.8f);
            _blood = MakeParticles("Blood", new Color(0.55f, 0.08f, 0.07f, 0.9f), TexLib.SoftCircle(),
                0.2f, 0.45f, 0.07f, 0.18f, 1.5f, 3.5f, 1.2f);
            _explosion = MakeParticles("Explosion", new Color(1f, 0.72f, 0.32f, 0.95f), TexLib.SmokeTex(),
                0.35f, 0.8f, 0.35f, 0.9f, 3f, 9f, 0.5f);
            _muzzleSmoke = MakeParticles("MuzzleSmoke", new Color(0.75f, 0.75f, 0.72f, 0.55f), TexLib.SmokeTex(),
                0.25f, 0.5f, 0.08f, 0.18f, 0.6f, 1.6f, -0.1f);

            _tracers = new LineRenderer[TracerCount];
            _tracerLife = new float[TracerCount];
            for (int i = 0; i < TracerCount; i++)
            {
                var go = new GameObject("Tracer" + i);
                go.transform.SetParent(transform, false);
                var lr = go.AddComponent<LineRenderer>();
                lr.positionCount = 2;
                lr.useWorldSpace = true;
                lr.startWidth = 0.035f;
                lr.endWidth = 0.02f;
                lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                lr.receiveShadows = false;
                lr.material = MatLib.Unlit(new Color(1f, 0.88f, 0.45f, 1f));
                lr.startColor = new Color(1f, 0.9f, 0.5f, 0.95f);
                lr.endColor = new Color(1f, 0.75f, 0.35f, 0.15f);
                lr.enabled = false;
                _tracers[i] = lr;
            }
        }

        // ---------------- 对外接口 ----------------
        public void Tracer(Vector3 from, Vector3 to)
        {
            int i = _tracerIdx;
            _tracerIdx = (_tracerIdx + 1) % TracerCount;
            var lr = _tracers[i];
            lr.SetPosition(0, from);
            lr.SetPosition(1, to);
            lr.enabled = true;
            _tracerLife[i] = 0.055f;
        }

        public void MuzzleFlash(Vector3 pos, Vector3 dir)
        {
            var ep = new ParticleSystem.EmitParams
            {
                position = pos,
                velocity = dir * 1.5f + Random.insideUnitSphere * 0.4f,
                startColor = new Color(1f, 0.85f, 0.55f, 0.75f),
                startSize = Random.Range(0.18f, 0.3f),
                startLifetime = Random.Range(0.12f, 0.2f)
            };
            _muzzleSmoke.Emit(ep, 1);

            var light = GetLight();
            light.transform.position = pos + dir * 0.2f;
            light.color = new Color(1f, 0.8f, 0.5f);
            light.intensity = 3.2f;
            light.range = 7f;
            light.enabled = true;
            _lights.Add(new LightItem { light = light, life = 0.06f, maxLife = 0.06f, intensity = 3.2f });

            var flash = GetFlash(new Color(1f, 0.85f, 0.5f, 0.9f), 0.16f);
            flash.go.transform.position = pos + dir * 0.06f;
            flash.go.transform.rotation = Quaternion.LookRotation(dir);
            flash.size = 0.34f;
            flash.maxLife = 0.05f;
            flash.life = 0.05f;
            _flashes.Add(flash);
        }

        public void Impact(Vector3 pos, Vector3 normal, bool flesh)
        {
            var ps = flesh ? _blood : _dust;
            int count = flesh ? 5 : 6;
            for (int i = 0; i < count; i++)
            {
                Vector3 v = (normal * 0.6f + Random.insideUnitSphere).normalized * Random.Range(1.2f, 3.4f);
                var ep = new ParticleSystem.EmitParams
                {
                    position = pos + normal * 0.03f,
                    velocity = v,
                    startSize = Random.Range(0.06f, 0.18f),
                    startLifetime = Random.Range(0.2f, 0.5f)
                };
                ps.Emit(ep, 1);
            }
        }

        public void Explosion(Vector3 pos, float radius)
        {
            var ep = new ParticleSystem.EmitParams
            {
                position = pos + Vector3.up * 0.4f,
                velocity = Vector3.up * 3f
            };
            _explosion.Emit(ep, 26);

            var flash = GetFlash(new Color(1f, 0.75f, 0.35f, 0.95f), 0.3f);
            flash.go.transform.position = pos + Vector3.up * 0.5f;
            flash.size = radius * 0.9f;
            flash.maxLife = 0.32f;
            flash.life = 0.32f;
            _flashes.Add(flash);

            var light = GetLight();
            light.transform.position = pos + Vector3.up * 1.2f;
            light.color = new Color(1f, 0.72f, 0.4f);
            light.intensity = 9f;
            light.range = radius * 3.2f;
            light.enabled = true;
            _lights.Add(new LightItem { light = light, life = 0.35f, maxLife = 0.35f, intensity = 9f });
        }

        public void SmokeCloud(Vector3 pos, float radius, float duration)
        {
            var go = new GameObject("SmokeCloud");
            go.transform.SetParent(transform, false);
            go.transform.position = pos + Vector3.up * radius * 0.4f;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(duration * 0.75f, duration);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(radius * 1.1f, radius * 1.9f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new Color(0.80f, 0.82f, 0.80f, 0.92f);
            main.gravityModifier = -0.02f;
            main.maxParticles = 160;
            main.prewarm = false;

            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = 26f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 22) });

            var sh = ps.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = radius * 0.45f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.95f, 0.08f), new GradientAlphaKey(0.9f, 0.75f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(grad);

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.5f, 1f, 1.35f));

            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.material = TexLib.ParticleMaterial(Color.white, TexLib.SmokeTex());
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.sortingFudge = 2f;

            ps.Play();
            _smokes.Add(new SmokeItem { go = go, ps = ps, timer = duration, duration = duration, emitting = true });
        }

        // ---------------- 池 ----------------
        readonly Stack<Light> _lightPool = new Stack<Light>();
        readonly Stack<FlashItem> _flashPool = new Stack<FlashItem>();

        Light GetLight()
        {
            if (_lightPool.Count > 0)
            {
                var l = _lightPool.Pop();
                l.enabled = true;
                return l;
            }
            var go = new GameObject("FxLight");
            go.transform.SetParent(transform, false);
            var nl = go.AddComponent<Light>();
            nl.type = LightType.Point;
            nl.shadows = LightShadows.None;
            return nl;
        }

        FlashItem GetFlash(Color c, float life)
        {
            FlashItem f = null;
            if (_flashPool.Count > 0) f = _flashPool.Pop();
            if (f == null || f.go == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                var col = go.GetComponent<Collider>();
                if (col != null) Destroy(col);
                go.name = "Flash";
                go.transform.SetParent(transform, false);
                var mr = go.GetComponent<MeshRenderer>();
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var mat = new Material(MatLib.Transparent(Color.white));
                mr.material = mat;
                f = new FlashItem { go = go, mat = mat };
            }
            f.mat.color = c;
            f.go.SetActive(true);
            return f;
        }

        void Update()
        {
            float dt = Time.deltaTime;

            for (int i = 0; i < TracerCount; i++)
            {
                if (!_tracers[i].enabled) continue;
                _tracerLife[i] -= dt;
                if (_tracerLife[i] <= 0f) _tracers[i].enabled = false;
            }

            for (int i = _flashes.Count - 1; i >= 0; i--)
            {
                var f = _flashes[i];
                f.life -= dt;
                if (f.life <= 0f)
                {
                    f.go.SetActive(false);
                    _flashPool.Push(f);
                    _flashes.RemoveAt(i);
                    continue;
                }
                float t = 1f - f.life / f.maxLife;
                float s = f.size * (0.4f + t * 1.3f);
                f.go.transform.localScale = new Vector3(s, s, s);
                var c = f.mat.color;
                c.a = Mathf.Clamp01(1f - t);
                f.mat.color = c;
            }

            for (int i = _lights.Count - 1; i >= 0; i--)
            {
                var l = _lights[i];
                l.life -= dt;
                if (l.life <= 0f)
                {
                    l.light.enabled = false;
                    _lightPool.Push(l.light);
                    _lights.RemoveAt(i);
                    continue;
                }
                l.light.intensity = l.intensity * (l.life / l.maxLife);
            }

            for (int i = _smokes.Count - 1; i >= 0; i--)
            {
                var s = _smokes[i];
                s.timer -= dt;
                if (s.emitting && s.timer <= s.duration * 0.35f)
                {
                    var em = s.ps.emission;
                    em.enabled = false;
                    s.emitting = false;
                }
                if (s.timer <= -s.duration)
                {
                    if (s.go != null) Destroy(s.go);
                    _smokes.RemoveAt(i);
                }
            }
        }
    }

    /// <summary>静态入口，调用方不用关心 FxRunner 是否已创建。</summary>
    public static class BulletFx
    {
        public static void Tracer(Vector3 from, Vector3 to) { FxRunner.Instance.Tracer(from, to); }
        public static void MuzzleFlash(Vector3 pos, Vector3 dir) { FxRunner.Instance.MuzzleFlash(pos, dir); }
        public static void Impact(Vector3 pos, Vector3 normal, bool flesh) { FxRunner.Instance.Impact(pos, normal, flesh); }
        public static void Explosion(Vector3 pos, float radius) { FxRunner.Instance.Explosion(pos, radius); }
        public static void SmokeCloud(Vector3 pos, float radius, float duration) { FxRunner.Instance.SmokeCloud(pos, radius, duration); }
    }
}
