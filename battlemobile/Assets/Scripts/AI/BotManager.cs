using System.Collections.Generic;
using UnityEngine;

namespace BR
{
    /// <summary>
    /// 100 人局管理：
    /// - 活跃 AI（14 个）：真实模拟，在地图上走动、交火、跑毒；
    /// - 虚拟玩家（其余）：按节奏模拟被淘汰，只参与存活人数与击杀播报，
    ///   保证 100 人局的节奏与 PUBG 一致，同时不消耗移动端性能。
    /// </summary>
    public class BotManager : MonoBehaviour
    {
        public readonly List<BotAgent> active = new List<BotAgent>();
        public readonly List<string> virtualNames = new List<string>();
        public int virtualAlive;
        public int activeAlive;
        public int initialVirtual;

        float _virtualTimer;
        System.Random _rng;
        Transform _root;
        SafeZone _zone;

        public int AliveTotal { get { return virtualAlive + activeAlive; } }

        public void Init(int totalPlayers, int activeCount, System.Random rng, Transform root, SafeZone zone)
        {
            _rng = rng;
            _root = root;
            _zone = zone;

            active.Clear();
            virtualNames.Clear();
            foreach (Transform t in root) Destroy(t.gameObject);

            activeAlive = 0;
            virtualAlive = Mathf.Max(0, totalPlayers - 1 - activeCount);
            initialVirtual = virtualAlive;

            for (int i = 0; i < virtualAlive; i++)
                virtualNames.Add(Util.RandomPlayerName(rng));

            _virtualTimer = 4f;

            // 活跃 AI 分布在各个建筑群
            var compounds = MapLayout.Compounds;
            for (int i = 0; i < activeCount; i++)
            {
                var c = compounds[rng.Next(compounds.Count)];
                Vector3 p = Util.RandomPointInCircle(rng, new Vector3(c.center.x, c.height, c.center.y), c.radius * 0.85f);
                p.y = MapLayout.Height(p.x, p.z);
                SpawnBot(p);
            }
        }

        public BotAgent SpawnBot(Vector3 pos)
        {
            var go = new GameObject("Bot");
            go.transform.SetParent(_root, false);
            var bot = go.AddComponent<BotAgent>();

            var def = WeaponDB.All[_rng.Next(WeaponDB.All.Count)];
            bot.Init(Util.RandomPlayerName(_rng), pos, _rng, def);

            active.Add(bot);
            activeAlive++;
            if (GameManager.Instance != null)
                GameManager.Instance.Characters.Add(bot.dmg);
            return bot;
        }

        public void NotifyBotDied(BotAgent bot)
        {
            if (bot == null) return;
            if (active.Remove(bot)) activeAlive = Mathf.Max(0, activeAlive - 1);
            Destroy(bot.gameObject, 4f);
        }

        public void Tick(float dt)
        {
            if (virtualAlive <= 0) return;
            _virtualTimer -= dt;
            if (_virtualTimer > 0f) return;

            float progress = initialVirtual > 0 ? 1f - virtualAlive / (float)initialVirtual : 1f;
            float interval = Mathf.Lerp(7.5f, 2.0f, progress);
            // 后期缩圈加速淘汰
            if (_zone != null && _zone.shrinking) interval *= 0.55f;
            _virtualTimer = interval * (0.6f + (float)_rng.NextDouble() * 0.8f);

            KillOneVirtual();
        }

        void KillOneVirtual()
        {
            if (virtualAlive <= 0 || virtualNames.Count == 0) return;

            int vi = _rng.Next(virtualNames.Count);
            string victim = virtualNames[vi];
            virtualNames.RemoveAt(vi);
            virtualAlive--;

            string killer;
            double r = _rng.NextDouble();
            if (r < 0.18 && activeAlive > 0)
            {
                var candidates = new List<BotAgent>();
                for (int i = 0; i < active.Count; i++)
                    if (active[i] != null && !active[i].dmg.IsDead) candidates.Add(active[i]);
                killer = candidates.Count > 0
                    ? candidates[_rng.Next(candidates.Count)].botName
                    : Util.RandomPlayerName(_rng);
            }
            else if (virtualNames.Count > 0)
            {
                killer = virtualNames[_rng.Next(virtualNames.Count)];
            }
            else
            {
                killer = Util.RandomPlayerName(_rng);
            }

            string weaponName;
            double w = _rng.NextDouble();
            if (w < 0.12) weaponName = "蓝圈";
            else weaponName = WeaponDB.All[_rng.Next(WeaponDB.All.Count)].name;

            if (GameManager.Instance != null)
                GameManager.Instance.ReportVirtualKill(killer, victim, weaponName);
        }
    }
}
