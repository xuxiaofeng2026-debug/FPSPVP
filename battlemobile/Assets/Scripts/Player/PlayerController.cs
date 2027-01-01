using UnityEngine;

namespace BR
{
    public enum PlayerState { Plane, Freefall, Parachute, Ground, Dead }

    /// <summary>
    /// 玩家主控制器：跳伞流程（运输机 -> 自由落体 -> 开伞 -> 落地）、地面移动、
    /// 蹲/趴/跳跃、持枪射击/换弹/切枪/检视、吃药、投掷、拾取、相机同步。
    /// </summary>
    public class PlayerController : MonoBehaviour
    {
        public PlayerState state = PlayerState.Plane;
        public CharacterController cc;
        public HumanoidRig rig;
        public CharacterAnimator anim;
        public Damageable dmg;
        public Inventory inv;
        public CameraRig camRig;

        public WeaponSystem weapon;
        public WeaponAnimator weaponAnim;
        public WeaponRig weaponRig;
        public int currentSlot = -1;

        public bool crouching, prone, aiming;
        public float planarSpeed;
        public bool grounded;
        public float verticalVel;

        // 跳伞
        Vector3 _dropVel;
        Vector3 _planeForward;
        GameObject _canopy;
        public float altitude;
        public bool InPlane { get { return state == PlayerState.Plane; } }

        // 治疗
        public bool healing;
        public float healTimer, healDuration, healAmount;
        public ItemKind healKind;
        public string healName = "";

        float _pickupTimer;
        float _throwCooldown;
        public int kills;

        public bool IsAlive { get { return state != PlayerState.Dead; } }

        public void Init()
        {
            cc = gameObject.GetComponent<CharacterController>();
            if (cc == null)
            {
                cc = gameObject.AddComponent<CharacterController>();
                cc.height = GameConfig.StandHeight;
                cc.radius = 0.34f;
                cc.center = new Vector3(0f, GameConfig.StandHeight * 0.5f, 0f);
                cc.stepOffset = GameConfig.StepHeight;
                cc.slopeLimit = 50f;
                cc.skinWidth = 0.04f;
            }
            cc.enabled = true;

            rig = HumanoidRig.Create(gameObject, GameConfig.ColorShirt, GameConfig.ColorPants, GameConfig.ColorSkin);

            anim = Util.GetOrAdd<CharacterAnimator>(gameObject);
            anim.rig = rig;

            dmg = Util.GetOrAdd<Damageable>(gameObject);
            dmg.isPlayer = true;
            dmg.displayName = "你";
            dmg.ResetAll();
            dmg.OnDamaged += OnDamaged;
            dmg.OnDeath += OnDeath;

            inv = Util.GetOrAdd<Inventory>(gameObject);
            inv.ResetAll();

            weapon = Util.GetOrAdd<WeaponSystem>(gameObject);
            weapon.ownerInventory = inv;
            weapon.def = null;

            // 降落伞
            _canopy = BuildCanopy();
            _canopy.SetActive(false);

            state = PlayerState.Plane;
        }

        GameObject BuildCanopy()
        {
            var root = new GameObject("Canopy");
            root.transform.SetParent(transform, false);
            var mat = MatLib.Transparent(new Color(0.85f, 0.30f, 0.22f, 0.92f), true);
            var dome = Util.Prim(PrimitiveType.Sphere, root.transform, "Dome",
                new Vector3(0f, 4.4f, 0f), new Vector3(3.4f, 1.5f, 3.4f), mat, false, false);
            var cordMat = MatLib.Opaque(new Color(0.2f, 0.2f, 0.2f), 0.1f);
            for (int i = 0; i < 4; i++)
            {
                float sx = (i % 2 == 0) ? -1f : 1f;
                float sz = (i < 2) ? -1f : 1f;
                var cord = Util.Prim(PrimitiveType.Cylinder, root.transform, "Cord" + i,
                    new Vector3(sx * 0.35f, 3.0f, sz * 0.35f), new Vector3(0.015f, 0.75f, 0.015f), cordMat, false, false);
                cord.transform.localRotation = Quaternion.Euler(sz * 8f, 0f, -sx * 8f);
            }
            return root;
        }

        // ================= 跳伞 =================
        public void BeginFreefall(Vector3 forward)
        {
            if (state != PlayerState.Plane) return;
            _planeForward = forward;
            state = PlayerState.Freefall;
            cc.enabled = false;
            _dropVel = forward * GameConfig.PlaneSpeed * 0.55f + Vector3.down * 8f;
            transform.rotation = Quaternion.LookRotation(forward);
        }

        public void DeployParachute()
        {
            if (state != PlayerState.Freefall) return;
            state = PlayerState.Parachute;
            _dropVel.y = -GameConfig.ParachuteFallSpeed;
            _canopy.SetActive(true);
            AudioManager.Play3D("parachute", transform.position, 0.9f);
        }

        void UpdateDrop(PlayerInput input, bool parachute)
        {
            float dt = Time.deltaTime;
            Vector3 groundPos = MapLayout.Ground(transform.position.x, transform.position.z);
            altitude = transform.position.y - groundPos.y;

            // 水平控制（相对相机朝向）
            Quaternion yawRot = Quaternion.Euler(0f, camRig.yaw, 0f);
            Vector3 wish = yawRot * new Vector3(input.move.x, 0f, input.move.y);
            float glide = parachute ? GameConfig.ParachuteGlideSpeed : GameConfig.FreefallGlideSpeed;
            float accel = parachute ? 6f : 9f;

            Vector3 horiz = new Vector3(_dropVel.x, 0f, _dropVel.z);
            Vector3 targetHoriz = wish * glide;
            horiz = Vector3.Lerp(horiz, targetHoriz, 1f - Mathf.Exp(-accel * dt));

            float fallTarget = parachute ? -GameConfig.ParachuteFallSpeed : -GameConfig.FreefallSpeed;
            float vAccel = parachute ? 5f : 6f;
            float vy = Mathf.Lerp(_dropVel.y, fallTarget, 1f - Mathf.Exp(-vAccel * dt));

            _dropVel = new Vector3(horiz.x, vy, horiz.z);

            Vector3 pos = transform.position + _dropVel * dt;
            pos = Util.ClampToMap(pos, 20f);
            transform.position = pos;

            // 朝向
            Vector3 faceDir = horiz.sqrMagnitude > 1f ? horiz : yawRot * Vector3.forward;
            if (faceDir.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(faceDir), 1f - Mathf.Exp(-8f * dt));

            if (!parachute)
            {
                if (altitude <= GameConfig.ParachuteDeployHeight || input.jumpDown)
                    DeployParachute();
            }
            else if (altitude <= 0.4f)
            {
                Land(groundPos);
            }

            planarSpeed = parachute ? horiz.magnitude * 0.5f : horiz.magnitude * 0.8f;
        }

        void Land(Vector3 groundPos)
        {
            transform.position = groundPos;
            state = PlayerState.Ground;
            cc.enabled = true;
            grounded = true;
            verticalVel = 0f;
            planarSpeed = 0f;
            _canopy.SetActive(false);
            _dropVel = Vector3.zero;
            camRig.dropMode = false;
            AudioManager.Play3D("land", transform.position, 0.8f);
            if (GameManager.Instance != null) GameManager.Instance.OnPlayerLanded();
        }

        // ================= 地面 =================
        void UpdateGround(PlayerInput input, float dt)
        {
            // ---- 姿态切换 ----
            if (input.proneDown)
            {
                prone = !prone;
                if (prone) crouching = false;
                AudioManager.Play2D("cloth", 0.4f);
            }
            if (input.crouchDown)
            {
                if (prone) prone = false;
                else crouching = !crouching;
                AudioManager.Play2D("cloth", 0.4f);
            }
            if (input.jumpDown && grounded)
            {
                if (prone || crouching) { prone = false; crouching = false; }
                else { verticalVel = GameConfig.JumpSpeed; grounded = false; }
            }

            float h = prone ? GameConfig.ProneHeight : (crouching ? GameConfig.CrouchHeight : GameConfig.StandHeight);
            cc.height = Mathf.Lerp(cc.height, h, 1f - Mathf.Exp(-16f * dt));
            cc.center = new Vector3(0f, cc.height * 0.5f, 0f);

            // ---- 移动 ----
            Quaternion yawRot = Quaternion.Euler(0f, camRig.yaw, 0f);
            Vector3 wish = yawRot * new Vector3(input.move.x, 0f, input.move.y);
            float mag = Mathf.Clamp01(wish.magnitude);
            Vector3 dir = mag > 0.001f ? wish / wish.magnitude : Vector3.zero;

            aiming = input.adsHeld && weapon.def != null && !healing;
            bool wantRun = (mag > 0.88f && input.move.y > 0.55f) || input.sprintHeld;
            float speed;
            if (prone) speed = GameConfig.ProneSpeed;
            else if (crouching) speed = GameConfig.CrouchSpeed;
            else speed = (wantRun && !aiming) ? GameConfig.RunSpeed : GameConfig.WalkSpeed;
            if (aiming) speed *= GameConfig.AdsSpeedMul;
            if (healing) speed *= 0.35f;

            // 重力
            if (grounded && verticalVel < 0f) verticalVel = -2.5f;
            verticalVel -= GameConfig.Gravity * dt;
            if (verticalVel < -55f) verticalVel = -55f;

            Vector3 motion = dir * (speed * mag) * dt + Vector3.up * verticalVel * dt;
            cc.Move(motion);
            grounded = cc.isGrounded;
            if (grounded && verticalVel < -8f) AudioManager.Play3D("land", transform.position, 0.5f);

            planarSpeed = Mathf.Lerp(planarSpeed, dir.magnitude * speed * mag, 1f - Mathf.Exp(-12f * dt));

            // 朝向跟随相机
            transform.rotation = Quaternion.Slerp(transform.rotation,
                Quaternion.Euler(0f, camRig.yaw, 0f), 1f - Mathf.Exp(-15f * dt));

            // 边界限制
            Vector3 p = transform.position;
            float lim = GameConfig.HalfMap - 12f;
            if (Mathf.Abs(p.x) > lim || Mathf.Abs(p.z) > lim)
            {
                p.x = Mathf.Clamp(p.x, -lim, lim);
                p.z = Mathf.Clamp(p.z, -lim, lim);
                transform.position = p;
            }

            // ---- 武器 ----
            if (weapon.def != null)
            {
                weapon.Tick(dt, aiming, crouching || prone, planarSpeed);

                if (input.switchDown) NextWeapon();
                if (input.reloadDown) weapon.StartReload(weaponAnim);
                if (input.inspectDown && !weapon.reloading && weaponAnim != null) weaponAnim.PlayInspect();

                if (healing && input.fireDown)
                {
                    healing = false;
                    healTimer = 0f;
                }

                if (!healing && input.fireDown)
                {
                    weapon.TryFire(input.fireHeld, input.fireDown, aiming, crouching || prone, planarSpeed,
                        camRig.AimOrigin, camRig.AimDir, dmg, weaponAnim, camRig, weaponRig.muzzle, true);
                }
                else if (!healing && input.fireHeld && weapon.def.mode == FireMode.Auto)
                {
                    weapon.TryFire(true, false, aiming, crouching || prone, planarSpeed,
                        camRig.AimOrigin, camRig.AimDir, dmg, weaponAnim, camRig, weaponRig.muzzle, true);
                }

                if (weaponAnim != null)
                    weaponAnim.Tick(dt, aiming, planarSpeed, camRig.pitch);
            }
            else
            {
                aiming = false;
                if (input.switchDown) NextWeapon();
            }

            camRig.SetAim(aiming, weapon.def);

            // ---- 治疗 ----
            if (input.healDown && !healing) TryUseHeal();
            UpdateHeal(dt);

            // ---- 投掷 ----
            _throwCooldown -= dt;
            if (input.throwDown && _throwCooldown <= 0f) ThrowFrag();
            if (input.smokeDown && _throwCooldown <= 0f) ThrowSmoke();

            // ---- 拾取 ----
            _pickupTimer -= dt;
            if (_pickupTimer <= 0f)
            {
                _pickupTimer = 0.18f;
                TryPickupNearby();
            }
        }

        public void NextWeapon()
        {
            if (inv == null) return;
            if (inv.slots[0].IsEmpty && inv.slots[1].IsEmpty) return;
            int next = currentSlot == 0 ? 1 : 0;
            if (inv.slots[next].IsEmpty) next = currentSlot;
            if (next != currentSlot) EquipSlot(next);
        }

        public void EquipSlot(int slot)
        {
            if (slot < 0 || slot > 1) return;
            if (inv.slots[slot].IsEmpty) return;

            // 保存当前弹匣
            if (weapon.def != null && currentSlot >= 0)
                inv.slots[currentSlot].ammoInMag = weapon.ammoInMag;

            if (weaponRig != null)
            {
                Destroy(weaponRig.root);
                weaponRig = null;
                weaponAnim = null;
            }

            var def = inv.slots[slot].def;
            weaponRig = WeaponModels.Build(def.type, rig.weaponSocket);
            weaponAnim = weaponRig.root.AddComponent<WeaponAnimator>();
            weaponAnim.rig = weaponRig;

            weapon.ownerInventory = inv;
            weapon.Setup(def, inv.slots[slot].ammoInMag);
            weaponAnim.PlayEquip(def.equipTime);
            currentSlot = slot;
            inv.current = slot;
            anim.unarmed = false;
            healing = false;
            healTimer = 0f;
            AudioManager.Play2D("equip", 0.5f);
        }

        void TryPickupNearby()
        {
            Collider[] cols = Physics.OverlapSphere(transform.position + Vector3.up * 0.8f, 1.9f, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < cols.Length; i++)
            {
                var item = cols[i].GetComponentInParent<PickupItem>();
                if (item == null || item.def == null) continue;
                int taken = inv.TryPickup(item.def, item.count);
                if (taken <= 0) continue;

                item.count -= taken;
                if (item.def.kind == ItemKind.Weapon)
                {
                    int slot = inv.current;
                    if (slot < 0 || inv.slots[slot].def != item.def.weapon) slot = inv.FirstEmptySlot();
                    // 找到刚拾取的那一格
                    for (int s = 0; s < 2; s++)
                        if (inv.slots[s].def == item.def.weapon) { slot = s; break; }
                    EquipSlot(slot);
                }
                if (item.count <= 0) Destroy(item.gameObject);
                AudioManager.Play2D("pickup", 0.6f);
                if (HudController.Instance != null) HudController.Instance.Toast("拾取 " + item.def.name);
                break;
            }
        }

        // ================= 治疗 =================
        void TryUseHeal()
        {
            if (dmg.hp >= dmg.maxHp && dmg.boost >= 99f)
            {
                if (HudController.Instance != null) HudController.Instance.Toast("状态已满");
                return;
            }
            if (dmg.hp < dmg.maxHp)
            {
                if (inv.bandage > 0 && dmg.hp <= dmg.maxHp - GameConfig.BandageHeal)
                {
                    inv.bandage--;
                    BeginHeal(ItemKind.Bandage, "绷带", GameConfig.BandageTime, GameConfig.BandageHeal);
                    return;
                }
                if (inv.medkit > 0 && dmg.hp < dmg.maxHp - 15f)
                {
                    inv.medkit--;
                    BeginHeal(ItemKind.Medkit, "急救包", GameConfig.MedkitTime, GameConfig.MedkitHeal);
                    return;
                }
                if (inv.bandage > 0)
                {
                    inv.bandage--;
                    BeginHeal(ItemKind.Bandage, "绷带", GameConfig.BandageTime, GameConfig.BandageHeal);
                    return;
                }
            }
            if (inv.drink > 0 && dmg.boost < 99f)
            {
                inv.drink--;
                BeginHeal(ItemKind.Drink, "能量饮料", GameConfig.DrinkTime, GameConfig.DrinkBoost);
                return;
            }
            if (HudController.Instance != null) HudController.Instance.Toast("没有可用的药品");
        }

        void BeginHeal(ItemKind kind, string name, float duration, float amount)
        {
            healing = true;
            healKind = kind;
            healName = name;
            healDuration = duration;
            healTimer = duration;
            healAmount = amount;
            weapon.CancelReload();
            AudioManager.Play2D("heal", 0.6f);
        }

        void UpdateHeal(float dt)
        {
            if (!healing) return;
            healTimer -= dt;
            if (healTimer > 0f) return;

            healing = false;
            if (healKind == ItemKind.Drink) dmg.AddBoost(healAmount);
            else dmg.Heal(healAmount);
            AudioManager.Play2D("heal_done", 0.6f);
        }

        // ================= 投掷 =================
        void ThrowFrag()
        {
            if (inv.frag <= 0)
            {
                if (HudController.Instance != null) HudController.Instance.Toast("没有手雷");
                return;
            }
            inv.frag--;
            _throwCooldown = 1.1f;
            ThrowableSystem.Throw(this, true, camRig.AimDir);
        }

        void ThrowSmoke()
        {
            if (inv.smoke <= 0)
            {
                if (HudController.Instance != null) HudController.Instance.Toast("没有烟雾弹");
                return;
            }
            inv.smoke--;
            _throwCooldown = 1.1f;
            ThrowableSystem.Throw(this, false, camRig.AimDir);
        }

        // ================= 受击 / 死亡 =================
        void OnDamaged(float amount, Vector3 point)
        {
            if (anim != null) anim.TriggerHit();
            if (camRig != null) camRig.AddShake(Mathf.Clamp01(amount / 60f) * 0.8f);
            if (HudController.Instance != null) HudController.Instance.FlashDamage(Mathf.Clamp01(amount / 50f));
        }

        void OnDeath(Damageable victim)
        {
            state = PlayerState.Dead;
            cc.enabled = false;
            camRig.followDead = true;
            healing = false;
            if (PlayerInput.Instance != null) PlayerInput.Instance.ClearHeld();
            if (GameManager.Instance != null) GameManager.Instance.OnPlayerDied(dmg.LastAttacker);
        }

        // ================= 帧更新 =================
        void Update()
        {
            var input = PlayerInput.Instance;
            if (input == null) return;

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (state == PlayerState.Dead)
            {
                planarSpeed = 0f;
                anim.planarSpeed = 0f;
                anim.grounded = true;
                camRig.dropMode = false;
                return;
            }

            switch (state)
            {
                case PlayerState.Plane:
                {
                    var plane = GameManager.Instance != null ? GameManager.Instance.plane : null;
                    if (plane != null)
                    {
                        transform.position = plane.transform.position + Vector3.up * 1.2f;
                        transform.rotation = plane.transform.rotation;
                    }
                    camRig.dropMode = true;
                    if (input.ejectDown || input.jumpDown)
                    {
                        Vector3 fwd = plane != null ? plane.Forward : transform.forward;
                        BeginFreefall(fwd);
                        camRig.dropMode = true;
                    }
                    break;
                }
                case PlayerState.Freefall:
                case PlayerState.Parachute:
                    camRig.dropMode = true;
                    UpdateDrop(input, state == PlayerState.Parachute);
                    break;
                case PlayerState.Ground:
                    camRig.dropMode = false;
                    UpdateGround(input, dt);
                    break;
            }

            UpdateAnimator();
        }

        void UpdateAnimator()
        {
            if (anim == null) return;
            anim.planarSpeed = planarSpeed;
            anim.grounded = grounded && state == PlayerState.Ground;
            anim.crouching = crouching && state == PlayerState.Ground;
            anim.prone = prone && state == PlayerState.Ground;
            anim.aiming = aiming && state == PlayerState.Ground;
            anim.aimPitch = camRig != null ? camRig.pitch : 0f;
            anim.unarmed = weapon == null || weapon.def == null;
            anim.freefall = state == PlayerState.Freefall;
            anim.parachuting = state == PlayerState.Parachute;
            if (weapon != null && weapon.reloading && weapon.def != null)
                anim.reloadBlend = 1f - Mathf.Clamp01(weapon.reloadTimer / Mathf.Max(0.01f, weapon.def.reloadTime));
            else
                anim.reloadBlend = 0f;
            if (weaponAnim != null)
                anim.inspectBlend = weaponAnim.IsInspecting ? 1f : 0f;

            if (rig != null)
                rig.SetGear(dmg.vestLevel, dmg.helmetLevel, inv.bagLevel);
        }
    }
}
