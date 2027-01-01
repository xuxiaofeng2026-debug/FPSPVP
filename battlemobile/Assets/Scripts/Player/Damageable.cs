using System;
using UnityEngine;

namespace BR
{
    /// <summary>血量 / 护甲 / 受击结算，玩家与 AI 共用。</summary>
    public class Damageable : MonoBehaviour
    {
        public string displayName = "Player";
        public bool isPlayer;
        public float maxHp = 100f;
        public float hp = 100f;
        public int vestLevel;      // 0-3
        public int helmetLevel;    // 0-3
        public float boost;        // 0-100 能量

        public bool IsDead { get { return hp <= 0f; } }
        public Damageable LastAttacker { get; private set; }
        public float LastDamageTime { get; private set; } = -999f;

        HumanoidRig _rig;
        CharacterAnimator _anim;

        public HumanoidRig Rig
        {
            get
            {
                if (_rig == null) _rig = GetComponentInChildren<HumanoidRig>();
                return _rig;
            }
        }

        public CharacterAnimator Anim
        {
            get
            {
                if (_anim == null) _anim = GetComponentInChildren<CharacterAnimator>();
                return _anim;
            }
        }

        /// <summary>当前体型系数（蹲/趴时缩小命中范围）。</summary>
        public float HeightScale
        {
            get
            {
                var a = Anim;
                if (a == null) return 1f;
                if (a.prone) return 0.34f;
                if (a.crouching) return 0.66f;
                return 1f;
            }
        }

        public event Action<Damageable> OnDeath;
        public event Action<float, Vector3> OnDamaged;   // (实际伤害, 命中点)
        public event Action OnHealthChanged;

        public void ResetAll()
        {
            hp = maxHp;
            boost = 0f;
            vestLevel = 0;
            helmetLevel = 0;
            LastAttacker = null;
            LastDamageTime = -999f;
            OnHealthChanged?.Invoke();
        }

        public void Heal(float amount)
        {
            if (IsDead) return;
            hp = Mathf.Min(maxHp, hp + amount);
            OnHealthChanged?.Invoke();
        }

        public void AddBoost(float amount)
        {
            boost = Mathf.Clamp(boost + amount, 0f, 100f);
            OnHealthChanged?.Invoke();
        }

        static float Reduction(int level)
        {
            switch (level)
            {
                case 1: return 0.30f;
                case 2: return 0.40f;
                case 3: return 0.50f;
                default: return 0f;
            }
        }

        public float TakeDamage(float amount, bool head, Damageable attacker, Vector3 point, string weaponName)
        {
            if (IsDead || amount <= 0f) return 0f;

            float mul = 1f - Reduction(head ? helmetLevel : vestLevel);
            float final = amount * mul;
            hp -= final;
            LastAttacker = attacker;
            LastDamageTime = Time.time;

            OnDamaged?.Invoke(final, point);
            OnHealthChanged?.Invoke();

            if (hp <= 0f)
            {
                hp = 0f;
                var anim = GetComponentInChildren<CharacterAnimator>();
                if (anim != null) anim.TriggerDeath();
                OnDeath?.Invoke(this);
                if (GameManager.Instance != null)
                    GameManager.Instance.ReportDeath(this, attacker, weaponName);
            }
            return final;
        }

        /// <summary>蓝圈 / 爆炸等无方向伤害。</summary>
        public void TakeEnvDamage(float amount, string reason)
        {
            if (IsDead) return;
            hp -= amount;
            LastDamageTime = Time.time;
            OnDamaged?.Invoke(amount, transform.position);
            OnHealthChanged?.Invoke();
            if (hp <= 0f)
            {
                hp = 0f;
                var anim = GetComponentInChildren<CharacterAnimator>();
                if (anim != null) anim.TriggerDeath();
                OnDeath?.Invoke(this);
                if (GameManager.Instance != null)
                    GameManager.Instance.ReportDeath(this, null, reason);
            }
        }
    }
}
