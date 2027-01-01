using System;
using UnityEngine;

namespace BR
{
    /// <summary>
    /// 毒圈 / 安全区：8 个阶段，等待 -> 收缩，圈外持续掉血。
    /// 可视化用程序化中空圆柱墙（蓝圈）与白色下一个安全区边界。
    /// </summary>
    public class SafeZone : MonoBehaviour
    {
        public Vector3 center = Vector3.zero;
        public float radius = GameConfig.ZoneInitialRadius;
        public Vector3 nextCenter = Vector3.zero;
        public float nextRadius;
        public int phase;               // 0 开始
        public float timer;             // 当前阶段剩余时间
        public bool shrinking;
        public bool finished;
        public float dps;

        GameObject _ring, _nextRing;
        Material _ringMat, _nextMat;

        public int PhaseCount { get { return GameConfig.ZoneRadius.Length; } }
        public int DisplayPhase { get { return Mathf.Min(phase + 1, PhaseCount); } }

        public void Init()
        {
            center = Vector3.zero;
            radius = GameConfig.ZoneInitialRadius;
            phase = 0;
            shrinking = false;
            finished = false;
            dps = 0f;
            timer = GameConfig.ZoneWait[0];
            PlanNext();

            var unitRing = ProcMesh.RingWall(1f, 1f, 0.006f, 72);

            _ringMat = MatLib.Transparent(GameConfig.ColorZone, true);
            _ring = ProcMesh.Create("ZoneRing", transform, unitRing, _ringMat, false);

            _nextMat = MatLib.Transparent(new Color(1f, 1f, 1f, 0.55f), true);
            _nextRing = ProcMesh.Create("NextZoneRing", transform, unitRing, _nextMat, false);

            UpdateVisual();
        }

        void PlanNext()
        {
            if (phase >= PhaseCount)
            {
                nextRadius = 0f;
                nextCenter = center;
                return;
            }
            nextRadius = GameConfig.ZoneRadius[phase];
            float maxOffset = Mathf.Max(0f, radius - nextRadius) * 0.85f;
            Vector2 rnd = UnityEngine.Random.insideUnitCircle * maxOffset;
            nextCenter = new Vector3(center.x + rnd.x, 0f, center.z + rnd.y);
        }

        public void Tick(float dt)
        {
            if (finished) return;

            if (!shrinking)
            {
                timer -= dt;
                if (timer <= 0f)
                {
                    shrinking = true;
                    timer = GameConfig.ZoneShrink[phase];
                    dps = GameConfig.ZoneDps[phase];
                    _startCenter = center;
                    _startRadius = radius;
                    _shrinkDuration = Mathf.Max(0.01f, timer);
                }
            }
            else
            {
                timer -= dt;
                float t = Mathf.Clamp01(1f - timer / _shrinkDuration);
                float e = Mathf.SmoothStep(0f, 1f, t);
                center = Vector3.Lerp(_startCenter, nextCenter, e);
                radius = Mathf.Lerp(_startRadius, nextRadius, e);
                if (timer <= 0f)
                {
                    center = nextCenter;
                    radius = nextRadius;
                    shrinking = false;
                    phase++;
                    if (phase >= PhaseCount)
                    {
                        finished = true;
                        dps = GameConfig.ZoneDps[GameConfig.ZoneDps.Length - 1];
                    }
                    else
                    {
                        timer = GameConfig.ZoneWait[phase];
                        PlanNext();
                    }
                }
            }

            UpdateVisual();
            ApplyDamage(dt);
        }

        Vector3 _startCenter;
        float _startRadius;
        float _shrinkDuration;

        void UpdateVisual()
        {
            if (_ring != null)
            {
                _ring.transform.position = new Vector3(center.x, MapLayout.Height(center.x, center.z) - 30f, center.z);
                _ring.transform.localScale = new Vector3(radius, 120f, radius);
            }
            if (_nextRing != null)
            {
                bool show = !finished && phase < PhaseCount;
                _nextRing.SetActive(show);
                if (show)
                {
                    float r = shrinking ? nextRadius : nextRadius;
                    _nextRing.transform.position = new Vector3(nextCenter.x, MapLayout.Height(nextCenter.x, nextCenter.z) - 30f, nextCenter.z);
                    _nextRing.transform.localScale = new Vector3(Mathf.Max(0.5f, r), 120f, Mathf.Max(0.5f, r));
                }
            }
        }

        void ApplyDamage(float dt)
        {
            if (dps <= 0f) return;
            var gm = GameManager.Instance;
            if (gm == null) return;
            var list = gm.Characters;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var ch = list[i];
                if (ch == null || ch.IsDead) continue;
                Vector3 p = ch.transform.position;
                float dx = p.x - center.x;
                float dz = p.z - center.z;
                if (dx * dx + dz * dz > radius * radius)
                    ch.TakeEnvDamage(dps * dt, "蓝圈");
            }
        }

        public bool IsOutside(Vector3 p)
        {
            float dx = p.x - center.x;
            float dz = p.z - center.z;
            return dx * dx + dz * dz > radius * radius;
        }

        public bool IsOutsideNext(Vector3 p)
        {
            float dx = p.x - nextCenter.x;
            float dz = p.z - nextCenter.z;
            return dx * dx + dz * dz > nextRadius * nextRadius;
        }

        public string StatusText
        {
            get
            {
                if (finished) return "决赛圈";
                string stateText = shrinking ? "缩圈中" : "等待缩圈";
                int sec = Mathf.Max(0, Mathf.CeilToInt(timer));
                return string.Format("第 {0}/{1} 阶段 · {2} {3:00}:{4:00}", DisplayPhase, PhaseCount, stateText, sec / 60, sec % 60);
            }
        }
    }
}
