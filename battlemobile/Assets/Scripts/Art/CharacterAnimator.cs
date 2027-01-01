using UnityEngine;

namespace BR
{
    /// <summary>
    /// 纯代码驱动的角色动画：待机 / 行走 / 奔跑 / 蹲 / 趴 / 瞄准 / 换弹 / 检视 /
    /// 受击抖动 / 跳伞 / 开伞滑翔 / 阵亡。不依赖任何动画剪辑，替换成外部骨骼动画时
    /// 只需禁用本组件并挂 Animator。
    /// </summary>
    public class CharacterAnimator : MonoBehaviour
    {
        public HumanoidRig rig;

        // 由控制方每帧写入的状态
        public float planarSpeed;
        public bool grounded = true;
        public bool crouching, prone, aiming, unarmed;
        public bool freefall, parachuting;
        public float aimPitch;
        public float reloadBlend;   // 0..1
        public float inspectBlend;  // 0..1

        bool _dead;
        float _deathT;
        float _phase;
        float _hitT;
        float _moveBlend;

        void Awake()
        {
            if (rig == null) rig = GetComponent<HumanoidRig>();
        }

        public void TriggerHit()
        {
            _hitT = 1f;
        }

        public void TriggerDeath()
        {
            _dead = true;
            _deathT = 0f;
        }

        public bool IsDead { get { return _dead; } }

        void LateUpdate()
        {
            if (rig == null || rig.body == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            float k = 1f - Mathf.Exp(-12f * dt);
            _hitT = Mathf.Max(0f, _hitT - dt * 4f);

            if (_dead)
            {
                _deathT = Mathf.Min(1f, _deathT + dt * 2.2f);
                float e = Mathf.SmoothStep(0f, 1f, _deathT);
                rig.body.localPosition = Vector3.Lerp(rig.body.localPosition, new Vector3(0f, 0.32f, 0f), e);
                rig.body.localRotation = Quaternion.Slerp(rig.body.localRotation, Quaternion.Euler(86f, 0f, 0f), e);
                rig.torso.localRotation = Quaternion.Slerp(rig.torso.localRotation, Quaternion.Euler(0f, 0f, 0f), e);
                rig.shoulderL.localRotation = Quaternion.Slerp(rig.shoulderL.localRotation, Quaternion.Euler(-20f, 0f, 40f), e);
                rig.shoulderR.localRotation = Quaternion.Slerp(rig.shoulderR.localRotation, Quaternion.Euler(-30f, 0f, -45f), e);
                rig.elbowL.localRotation = Quaternion.Slerp(rig.elbowL.localRotation, Quaternion.Euler(-25f, 0f, 0f), e);
                rig.elbowR.localRotation = Quaternion.Slerp(rig.elbowR.localRotation, Quaternion.Euler(-35f, 0f, 0f), e);
                rig.legL.localRotation = Quaternion.Slerp(rig.legL.localRotation, Quaternion.Euler(-8f, 0f, 6f), e);
                rig.legR.localRotation = Quaternion.Slerp(rig.legR.localRotation, Quaternion.Euler(-4f, 0f, -8f), e);
                rig.kneeL.localRotation = Quaternion.Slerp(rig.kneeL.localRotation, Quaternion.Euler(18f, 0f, 0f), e);
                rig.kneeR.localRotation = Quaternion.Slerp(rig.kneeR.localRotation, Quaternion.Euler(12f, 0f, 0f), e);
                return;
            }

            _moveBlend = Mathf.Clamp01(planarSpeed / GameConfig.RunSpeed);
            _phase += planarSpeed * 1.75f * dt;

            // ---------- 身体高度与俯仰 ----------
            float bodyY = 0.95f;
            float bodyPitch = 0f;
            if (prone) { bodyY = 0.34f; bodyPitch = 74f; }
            else if (crouching) { bodyY = 0.62f; bodyPitch = 8f; }
            else if (freefall) { bodyY = 0.95f; bodyPitch = 68f; }
            else if (parachuting) { bodyY = 0.95f; bodyPitch = -4f; }

            if (grounded && !prone && !crouching && !freefall && !parachuting)
                bodyY += Mathf.Sin(_phase * 2f) * 0.02f * _moveBlend;

            // 受击抖动
            Vector3 hitOffset = new Vector3(Mathf.Sin(Time.time * 70f) * 0.03f * _hitT, 0f, 0f);

            rig.body.localPosition = Vector3.Lerp(rig.body.localPosition, new Vector3(hitOffset.x, bodyY, 0f), k);
            Quaternion bodyRot = Quaternion.Euler(bodyPitch + _moveBlend * 5f * (grounded ? 1f : 0f) + _hitT * 6f, 0f, 0f);
            rig.body.localRotation = Quaternion.Slerp(rig.body.localRotation, bodyRot, k);

            // ---------- 躯干与头部 ----------
            float torsoPitch = 0f;
            if (aiming && grounded) torsoPitch = Mathf.Clamp(aimPitch, -60f, 60f) * 0.55f;
            rig.torso.localRotation = Quaternion.Slerp(rig.torso.localRotation,
                Quaternion.Euler(torsoPitch, 0f, 0f), k);

            float headPitch = aiming && grounded ? Mathf.Clamp(aimPitch, -50f, 50f) * 0.45f : 0f;
            rig.headPivot.localRotation = Quaternion.Slerp(rig.headPivot.localRotation,
                Quaternion.Euler(-headPitch, 0f, 0f), k);

            // ---------- 手臂 ----------
            float swing = Mathf.Sin(_phase) * _moveBlend;

            if (freefall)
            {
                // 俯冲：双臂后掠
                rig.shoulderL.localRotation = Quaternion.Slerp(rig.shoulderL.localRotation, Quaternion.Euler(24f, 0f, 38f), k);
                rig.shoulderR.localRotation = Quaternion.Slerp(rig.shoulderR.localRotation, Quaternion.Euler(24f, 0f, -38f), k);
                rig.elbowL.localRotation = Quaternion.Slerp(rig.elbowL.localRotation, Quaternion.Euler(-18f, 0f, 0f), k);
                rig.elbowR.localRotation = Quaternion.Slerp(rig.elbowR.localRotation, Quaternion.Euler(-18f, 0f, 0f), k);
            }
            else if (parachuting)
            {
                // 开伞：双手上举抓伞带
                rig.shoulderL.localRotation = Quaternion.Slerp(rig.shoulderL.localRotation, Quaternion.Euler(-168f, 0f, 22f), k);
                rig.shoulderR.localRotation = Quaternion.Slerp(rig.shoulderR.localRotation, Quaternion.Euler(-168f, 0f, -22f), k);
                rig.elbowL.localRotation = Quaternion.Slerp(rig.elbowL.localRotation, Quaternion.Euler(-16f, 0f, 0f), k);
                rig.elbowR.localRotation = Quaternion.Slerp(rig.elbowR.localRotation, Quaternion.Euler(-16f, 0f, 0f), k);
            }
            else if (unarmed)
            {
                rig.shoulderL.localRotation = Quaternion.Slerp(rig.shoulderL.localRotation, Quaternion.Euler(swing * 40f, 0f, 7f), k);
                rig.shoulderR.localRotation = Quaternion.Slerp(rig.shoulderR.localRotation, Quaternion.Euler(-swing * 40f, 0f, -7f), k);
                rig.elbowL.localRotation = Quaternion.Slerp(rig.elbowL.localRotation, Quaternion.Euler(-12f - Mathf.Abs(swing) * 18f, 0f, 0f), k);
                rig.elbowR.localRotation = Quaternion.Slerp(rig.elbowR.localRotation, Quaternion.Euler(-12f - Mathf.Abs(swing) * 18f, 0f, 0f), k);
            }
            else
            {
                // 持枪姿态（可叠加瞄准、换弹、检视）
                float aimBlend = aiming ? 1f : 0f;
                float reloadDip = Mathf.Sin(Mathf.Clamp01(reloadBlend) * Mathf.PI);
                float inspectDip = Mathf.Sin(Mathf.Clamp01(inspectBlend) * Mathf.PI);

                float rShX = Mathf.Lerp(-62f, -80f, aimBlend) - reloadDip * 26f - inspectDip * 30f + swing * 4f;
                float rShY = Mathf.Lerp(-12f, -6f, aimBlend);
                float rShZ = Mathf.Lerp(10f, 6f, aimBlend);
                float rElX = Mathf.Lerp(-46f, -28f, aimBlend) - reloadDip * 20f;

                float lShX = Mathf.Lerp(-58f, -74f, aimBlend) - reloadDip * 34f - inspectDip * 40f;
                float lShY = Mathf.Lerp(24f, 16f, aimBlend);
                float lShZ = Mathf.Lerp(-16f, -10f, aimBlend);
                float lElX = Mathf.Lerp(-52f, -34f, aimBlend) - reloadDip * 26f - inspectDip * 34f;

                rig.shoulderR.localRotation = Quaternion.Slerp(rig.shoulderR.localRotation, Quaternion.Euler(rShX, rShY, rShZ), k);
                rig.elbowR.localRotation = Quaternion.Slerp(rig.elbowR.localRotation, Quaternion.Euler(rElX, 0f, 0f), k);
                rig.shoulderL.localRotation = Quaternion.Slerp(rig.shoulderL.localRotation, Quaternion.Euler(lShX, lShY, lShZ), k);
                rig.elbowL.localRotation = Quaternion.Slerp(rig.elbowL.localRotation, Quaternion.Euler(lElX, 0f, 0f), k);
            }

            // ---------- 腿部 ----------
            if (prone)
            {
                rig.legL.localRotation = Quaternion.Slerp(rig.legL.localRotation, Quaternion.Euler(-70f, 0f, 5f), k);
                rig.legR.localRotation = Quaternion.Slerp(rig.legR.localRotation, Quaternion.Euler(-70f, 0f, -5f), k);
                rig.kneeL.localRotation = Quaternion.Slerp(rig.kneeL.localRotation, Quaternion.Euler(12f, 0f, 0f), k);
                rig.kneeR.localRotation = Quaternion.Slerp(rig.kneeR.localRotation, Quaternion.Euler(12f, 0f, 0f), k);
            }
            else if (crouching)
            {
                rig.legL.localRotation = Quaternion.Slerp(rig.legL.localRotation, Quaternion.Euler(-62f, 0f, 4f), k);
                rig.legR.localRotation = Quaternion.Slerp(rig.legR.localRotation, Quaternion.Euler(-62f, 0f, -4f), k);
                rig.kneeL.localRotation = Quaternion.Slerp(rig.kneeL.localRotation, Quaternion.Euler(96f, 0f, 0f), k);
                rig.kneeR.localRotation = Quaternion.Slerp(rig.kneeR.localRotation, Quaternion.Euler(96f, 0f, 0f), k);
            }
            else if (parachuting)
            {
                float sway = Mathf.Sin(Time.time * 1.6f) * 6f;
                rig.legL.localRotation = Quaternion.Slerp(rig.legL.localRotation, Quaternion.Euler(-18f + sway, 0f, 8f), k);
                rig.legR.localRotation = Quaternion.Slerp(rig.legR.localRotation, Quaternion.Euler(-14f - sway, 0f, -8f), k);
                rig.kneeL.localRotation = Quaternion.Slerp(rig.kneeL.localRotation, Quaternion.Euler(28f, 0f, 0f), k);
                rig.kneeR.localRotation = Quaternion.Slerp(rig.kneeR.localRotation, Quaternion.Euler(24f, 0f, 0f), k);
            }
            else if (freefall)
            {
                float flutter = Mathf.Sin(Time.time * 9f) * 3f;
                rig.legL.localRotation = Quaternion.Slerp(rig.legL.localRotation, Quaternion.Euler(-16f + flutter, 0f, 12f), k);
                rig.legR.localRotation = Quaternion.Slerp(rig.legR.localRotation, Quaternion.Euler(-16f - flutter, 0f, -12f), k);
                rig.kneeL.localRotation = Quaternion.Slerp(rig.kneeL.localRotation, Quaternion.Euler(42f, 0f, 0f), k);
                rig.kneeR.localRotation = Quaternion.Slerp(rig.kneeR.localRotation, Quaternion.Euler(42f, 0f, 0f), k);
            }
            else
            {
                float amp = Mathf.Lerp(18f, 52f, _moveBlend);
                float legL = -Mathf.Sin(_phase) * amp;
                float legR = -Mathf.Sin(_phase + Mathf.PI) * amp;
                float kneeL = Mathf.Max(0f, Mathf.Sin(_phase + 0.7f)) * 62f * _moveBlend;
                float kneeR = Mathf.Max(0f, Mathf.Sin(_phase + Mathf.PI + 0.7f)) * 62f * _moveBlend;
                if (!grounded)
                {
                    legL = -22f; legR = 12f; kneeL = 46f; kneeR = 26f;
                }
                rig.legL.localRotation = Quaternion.Slerp(rig.legL.localRotation, Quaternion.Euler(legL, 0f, 3f), k);
                rig.legR.localRotation = Quaternion.Slerp(rig.legR.localRotation, Quaternion.Euler(legR, 0f, -3f), k);
                rig.kneeL.localRotation = Quaternion.Slerp(rig.kneeL.localRotation, Quaternion.Euler(kneeL, 0f, 0f), k);
                rig.kneeR.localRotation = Quaternion.Slerp(rig.kneeR.localRotation, Quaternion.Euler(kneeR, 0f, 0f), k);
            }
        }
    }
}
