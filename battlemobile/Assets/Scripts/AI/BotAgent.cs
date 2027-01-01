using UnityEngine;

namespace BR
{
    /// <summary>
    /// 活跃 AI：寻敌（视线检测）、交战（点射 + 走位）、跑毒、残血自救、巡逻。
    /// 移动用 CharacterController，不依赖 NavMesh，避免烘焙与运行时寻路开销。
    /// </summary>
    public class BotAgent : MonoBehaviour
    {
        public enum BotState { Patrol, Engage, FleeZone, Heal }

        public Damageable dmg;
        public CharacterController cc;
        public HumanoidRig rig;
        public CharacterAnimator anim;
        public WeaponSystem weapon;
        public WeaponAnimator weaponAnim;
        public WeaponRig weaponRig;
        public string botName = "Bot";

        public BotState state = BotState.Patrol;

        SafeZone _zone;
        Vector3 _moveTarget;
        float _thinkTimer;
        float _stateTimer;
        float _burstTimer;
        float _burstPause;
        float _strafeSign = 1f;
        float _verticalVel;
        bool _grounded;
        float _healTimer;
        float _skill;          // 0.4-1 命中精度
        float _speed;
        float _strafeTimer;
        System.Random _rng;
        Damageable _target;

        public void Init(string name, Vector3 pos, System.Random rng, WeaponDef def)
        {
            botName = name;
            _rng = rng;
            _zone = GameManager.Instance.zone;
            _skill = 0.35f + (float)rng.NextDouble() * 0.5f;

            cc = Util.GetOrAdd<CharacterController>(gameObject);
            cc.height = GameConfig.StandHeight;
            cc.radius = 0.34f;
            cc.center = new Vector3(0f, GameConfig.StandHeight * 0.5f, 0f);
            cc.stepOffset = GameConfig.StepHeight;
            cc.slopeLimit = 50f;
            cc.enabled = true;

            transform.position = pos;
            transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);

            rig = HumanoidRig.Create(gameObject, GameConfig.ColorEnemyShirt, GameConfig.ColorPants, GameConfig.ColorSkin);

            anim = Util.GetOrAdd<CharacterAnimator>(gameObject);
            anim.rig = rig;

            dmg = Util.GetOrAdd<Damageable>(gameObject);
            dmg.isPlayer = false;
            dmg.displayName = name;
            dmg.ResetAll();
            dmg.helmetLevel = rng.NextDouble() < 0.5 ? 1 : 0;
            dmg.vestLevel = rng.NextDouble() < 0.5 ? 1 : 0;

            weapon = Util.GetOrAdd<WeaponSystem>(gameObject);
            weapon.ownerInventory = null;     // AI 无限备弹
            weaponRig = WeaponModels.Build(def.type, rig.weaponSocket);
            weaponAnim = weaponRig.root.AddComponent<WeaponAnimator>();
            weaponAnim.rig = weaponRig;
            weapon.Setup(def, def.magSize);
            weaponAnim.PlayEquip(0.2f);

            _moveTarget = pos;
            _thinkTimer = (float)rng.NextDouble() * 0.4f;
            _burstPause = 0.4f;
            _stateTimer = 0f;
            _speed = 0f;
            anim.unarmed = false;
        }

        void Update()
        {
            if (dmg == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (dmg.IsDead)
            {
                cc.enabled = false;
                anim.planarSpeed = 0f;
                return;
            }

            if (_zone == null) _zone = GameManager.Instance != null ? GameManager.Instance.zone : null;

            _thinkTimer -= dt;
            if (_thinkTimer <= 0f)
            {
                _thinkTimer = 0.35f;
                Think();
            }

            _stateTimer += dt;
            Move(dt);
            UpdateWeapon(dt);
            UpdateAnimator();
        }

        void Think()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            _target = null;

            // 1) 被打了：立刻反击 / 逃跑
            if (dmg.LastAttacker != null && !dmg.LastAttacker.IsDead && Time.time - dmg.LastDamageTime < 3f)
            {
                state = BotState.Engage;
                _target = dmg.LastAttacker;
                return;
            }

            // 2) 残血自救
            if (dmg.hp < 32f && state != BotState.Engage && state != BotState.Heal)
            {
                state = BotState.Heal;
                _healTimer = 4f;
                return;
            }

            // 3) 跑毒
            if (_zone != null && !_zone.finished && _zone.IsOutside(transform.position))
            {
                state = BotState.FleeZone;
                Vector3 toCenter = _zone.center - transform.position;
                toCenter.y = 0f;
                float dist = toCenter.magnitude;
                Vector3 dir = dist > 0.01f ? toCenter / dist : Vector3.forward;
                float targetDist = Mathf.Min(dist, _zone.radius * 0.5f);
                Vector3 fleePoint = _zone.center - dir * targetDist;
                _moveTarget = MapLayout.Ground(fleePoint.x, fleePoint.z);
                return;
            }

            // 4) 找目标
            var target = FindTarget();
            _target = target;
            if (target != null)
            {
                state = BotState.Engage;
                return;
            }

            // 5) 巡逻 / 靠拢安全区
            if (state != BotState.Patrol)
            {
                state = BotState.Patrol;
                PickPatrolTarget();
            }
            else if ((transform.position - _moveTarget).sqrMagnitude < 9f)
            {
                PickPatrolTarget();
            }
        }

        void PickPatrolTarget()
        {
            Vector3 basePos = _zone != null ? _zone.center : Vector3.zero;
            float radius = _zone != null ? Mathf.Max(25f, _zone.radius * 0.75f) : 200f;
            Vector3 p = Util.RandomPointInCircle(_rng, basePos, radius);
            _moveTarget = MapLayout.Ground(p.x, p.z);
        }

        Damageable FindTarget()
        {
            var gm = GameManager.Instance;
            if (gm == null) return null;
            var list = gm.Characters;
            Damageable best = null;
            float bestD = 85f * 85f;
            Vector3 eye = transform.position + Vector3.up * 1.55f;

            for (int i = 0; i < list.Count; i++)
            {
                var ch = list[i];
                if (ch == null || ch == dmg || ch.IsDead) continue;
                Vector3 to = ch.transform.position - transform.position;
                float d2 = to.x * to.x + to.z * to.z;
                if (d2 > bestD) continue;

                Vector3 aim = ch.transform.position + Vector3.up * 1.2f;
                Vector3 dir = aim - eye;
                float dist = dir.magnitude;
                if (dist < 0.5f) continue;
                RaycastHit hit;
                if (CombatMath.RaycastWorld(eye, dir / dist, dist, dmg, out hit) && hit.distance < dist - 0.4f)
                    continue;

                bestD = d2;
                best = ch;
            }
            return best;
        }

        bool IsTargetValid(Damageable t)
        {
            if (t == null || t.IsDead) return false;
            Vector3 d = t.transform.position - transform.position;
            d.y = 0f;
            return d.sqrMagnitude < 110f * 110f;
        }

        void Move(float dt)
        {
            Vector3 desiredDir = Vector3.zero;
            float targetSpeed = 0f;
            Damageable target = (state == BotState.Engage && IsTargetValid(_target)) ? _target : null;

            if (state == BotState.Heal)
            {
                _healTimer -= dt;
                dmg.Heal(11f * dt);
                if (_healTimer <= 0f || dmg.hp >= 70f) state = BotState.Patrol;
            }
            else if (state == BotState.Engage && target != null)
            {
                Vector3 to = target.transform.position - transform.position;
                to.y = 0f;
                float dist = to.magnitude;
                Vector3 dir = dist > 0.01f ? to / dist : transform.forward;

                _strafeTimer -= dt;
                if (_strafeTimer <= 0f)
                {
                    _strafeTimer = 0.8f + (float)_rng.NextDouble() * 1.2f;
                    _strafeSign = _rng.NextDouble() < 0.5 ? -1f : 1f;
                }
                Vector3 side = Vector3.Cross(Vector3.up, dir) * _strafeSign;
                if (dist > 26f)
                    desiredDir = dir + side * 0.25f;
                else if (dist < 9f)
                    desiredDir = -dir + side * 0.5f;
                else
                    desiredDir = side + dir * 0.1f;
                targetSpeed = 4.6f;

                // 面向目标
                Quaternion face = Quaternion.LookRotation(dir);
                transform.rotation = Quaternion.Slerp(transform.rotation, face, 1f - Mathf.Exp(-9f * dt));
            }
            else
            {
                Vector3 to = _moveTarget - transform.position;
                to.y = 0f;
                float dist = to.magnitude;
                if (dist > 2.5f)
                {
                    desiredDir = to / dist;
                    targetSpeed = state == BotState.FleeZone ? 5.9f : 4.3f;
                    Quaternion face = Quaternion.LookRotation(desiredDir);
                    transform.rotation = Quaternion.Slerp(transform.rotation, face, 1f - Mathf.Exp(-7f * dt));
                }
            }

            if (desiredDir.sqrMagnitude > 0.01f)
            {
                desiredDir.y = 0f;
                desiredDir.Normalize();

                // 简单避障：前方有墙就绕
                Vector3 probe = transform.position + Vector3.up * 0.9f;
                RaycastHit hit;
                if (CombatMath.RaycastWorld(probe, desiredDir, 1.8f, dmg, out hit))
                {
                    Vector3 sideDir = Vector3.Cross(Vector3.up, desiredDir) * (_strafeSign >= 0f ? 1f : -1f);
                    desiredDir = (sideDir + desiredDir * 0.35f).normalized;
                }
            }

            _speed = Mathf.Lerp(_speed, desiredDir.sqrMagnitude > 0.01f ? targetSpeed : 0f, 1f - Mathf.Exp(-9f * dt));

            if (_grounded && _verticalVel < 0f) _verticalVel = -2.5f;
            _verticalVel -= GameConfig.Gravity * dt;

            Vector3 motion = desiredDir * (_speed * dt) + Vector3.up * (_verticalVel * dt);
            cc.Move(motion);
            _grounded = cc.isGrounded;

            // 地图边界
            Vector3 p = transform.position;
            float lim = GameConfig.HalfMap - 15f;
            if (Mathf.Abs(p.x) > lim || Mathf.Abs(p.z) > lim)
            {
                p.x = Mathf.Clamp(p.x, -lim, lim);
                p.z = Mathf.Clamp(p.z, -lim, lim);
                transform.position = p;
            }
        }

        void UpdateWeapon(float dt)
        {
            if (weapon.def == null) return;

            bool firing = false;
            if (state == BotState.Engage)
            {
                var target = IsTargetValid(_target) ? _target : null;
                if (target != null)
                {
                    Vector3 eye = transform.position + Vector3.up * 1.5f;
                    Vector3 aimPoint = target.transform.position + Vector3.up * 1.15f;
                    Vector3 dir = (aimPoint - eye).normalized;

                    // 精度：按技能加随机偏差
                    float errDeg = Mathf.Lerp(5.5f, 1.2f, _skill) + target.HeightScale * 0f;
                    dir = WeaponSystem.SpreadDirection(dir, errDeg);

                    // 面向目标
                    Quaternion face = Quaternion.LookRotation(new Vector3(dir.x, 0f, dir.z));
                    transform.rotation = Quaternion.Slerp(transform.rotation, face, 1f - Mathf.Exp(-10f * dt));

                    _burstTimer -= dt;
                    _burstPause -= dt;
                    if (_burstTimer > 0f)
                    {
                        firing = true;
                    }
                    else if (_burstPause <= 0f)
                    {
                        _burstTimer = 0.35f + (float)_rng.NextDouble() * 0.45f;
                        _burstPause = 0.35f + (float)_rng.NextDouble() * 0.9f;
                    }

                    if (firing)
                    {
                        weapon.TryFire(true, true, false, false, _speed, eye, dir, dmg, weaponAnim, null, weaponRig.muzzle, false);
                    }
                }
            }

            if (weapon.ammoInMag <= 0 && !weapon.reloading)
                weapon.StartReload(weaponAnim);

            weapon.Tick(dt, false, false, _speed);
            if (weaponAnim != null) weaponAnim.Tick(dt, state == BotState.Engage, _speed, 0f);
        }

        void UpdateAnimator()
        {
            anim.planarSpeed = _speed;
            anim.grounded = _grounded;
            anim.crouching = false;
            anim.prone = false;
            anim.aiming = state == BotState.Engage;
            anim.aimPitch = 0f;
            anim.unarmed = false;
            anim.freefall = false;
            anim.parachuting = false;
            anim.reloadBlend = weapon.reloading && weapon.def != null
                ? 1f - Mathf.Clamp01(weapon.reloadTimer / Mathf.Max(0.01f, weapon.def.reloadTime))
                : 0f;
            if (rig != null) rig.SetGear(dmg.vestLevel, dmg.helmetLevel, 0);
        }
    }
}
