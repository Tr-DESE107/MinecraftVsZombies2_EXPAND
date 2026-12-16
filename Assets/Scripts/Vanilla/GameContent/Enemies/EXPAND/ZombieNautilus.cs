#nullable enable // 自动生成

using System.Collections.Generic;

using MVZ2.GameContent.Damages;
using MVZ2.GameContent.Detections;
using MVZ2.GameContent.Difficulties;
using MVZ2.GameContent.Entities;
using MVZ2.Vanilla.Detections;
using MVZ2.Vanilla.Enemies;
using MVZ2.Vanilla.Entities;
using MVZ2.Vanilla.Properties;

using PVZEngine.Collisions;
using PVZEngine.Damages;
using PVZEngine.Definitions;
using PVZEngine.Entities;
using PVZEngine.Timing;
using PVZEngine.Tools.Timing;

using UnityEngine;

namespace MVZ2.GameContent.Enemies
{
    // 僵尸鹦鹉螺：水下敌怪，机制类似水中的骷髅马。
    // 剩余跳跃次数内（次数取决于难度），遇到前方器械时跳跃越过；
    // 次数耗尽后，若前方一段距离内存在可攻击目标则原地蓄力后向前冲撞，
    // 前方没有目标时按默认行为（enemy_walk）继续前进。
    [AutoEntityBehaviourDefinition(VanillaEnemyNames.ZombieNautilus)]
    public class ZombieNautilus : AIEntityBehaviour
    {
        public ZombieNautilus(string nsp, string name) : base(nsp, name)
        {
            jumpDetector = new SkeletonHorseJumpDetector();
            chargeDetector = new ZombieNautilusChargeDetector();
            ramDetector = new ZombieNautilusRamDetector();
        }
        public override void Init(Entity entity)
        {
            base.Init(entity);
            SetJumpLeft(entity, entity.Level.GetZombieNautilusJumpTimes());
        }
        protected override void UpdateAI(Entity entity)
        {
            base.UpdateAI(entity);
            if (entity.IsDead)
                return;
            switch (entity.State)
            {
                case STATE_CHARGE:
                    UpdateStateCharge(entity);
                    break;
                case STATE_DASH:
                    UpdateStateDash(entity);
                    break;
                default:
                    UpdateStateWalk(entity);
                    break;
            }
        }
        public override void PostDeath(Entity entity, DeathInfo info)
        {
            base.PostDeath(entity, info);
            CancelCharge(entity);
            EndDash(entity);
        }
        public override void PostContactGround(Entity entity, Vector3 velocity)
        {
            base.PostContactGround(entity, velocity);
            // 跳跃落地，恢复默认行动。
            if (GetJumpState(entity) == JUMP_STATE_JUMP)
            {
                SetJumpState(entity, JUMP_STATE_NONE);
                SetJumpTimer(entity, null);
            }
        }

        #region 前进/跳跃
        private void UpdateStateWalk(Entity entity)
        {
            // 跳跃超时保护：防止空中状态异常（如水面边界未触发落地事件）导致永久卡死。
            var jumpTimer = GetJumpTimer(entity);
            if (jumpTimer != null && jumpTimer.RunToExpiredAndNotNull())
            {
                SetJumpTimer(entity, null);
                SetJumpState(entity, JUMP_STATE_NONE);
            }
            // 空中（正在跳跃）时不做判定，等落地。
            if (GetJumpState(entity) != JUMP_STATE_NONE)
                return;
            // 冲撞命中后的弹回阶段：向后弹回并线性衰减，期间不索敌。
            var bounce = GetBounceTimer(entity);
            if (bounce != null)
            {
                if (bounce.RunToExpiredAndNotNull())
                {
                    SetBounceTimer(entity, null);
                    return;
                }
                var vel = entity.Velocity;
                vel.x = -entity.GetFacingX() * RAM_BOUNCE_SPEED * bounce.GetTimeoutPercentage();
                entity.Velocity = vel;
                return;
            }

            // 还有剩余跳跃次数：前方有器械时跳跃越过。
            if (GetJumpLeft(entity) > 0)
            {
                if (jumpDetector.DetectExists(entity))
                {
                    Jump(entity);
                }
                return;
            }
            // 跳跃次数耗尽：前方有可攻击目标时进入蓄力。
            if (chargeDetector.DetectExists(entity))
            {
                StartCharge(entity);
            }
        }
        private void Jump(Entity entity)
        {
            SetJumpLeft(entity, GetJumpLeft(entity) - 1);
            SetJumpState(entity, JUMP_STATE_JUMP);
            SetJumpTimer(entity, new FrameTimer(JUMP_TIMEOUT));
            // 水中跳跃补偿水的阻力：力度和前向速度都比陆地更大。
            var inWater = entity.IsInWater();
            var vel = entity.Velocity;
            vel.x = entity.GetFacingX() * (inWater ? JUMP_WATER_FORWARD_SPEED : JUMP_FORWARD_SPEED);
            vel.y = inWater ? JUMP_WATER_VELOCITY : JUMP_VELOCITY;
            entity.Velocity = vel;
        }
        #endregion

        #region 蓄力
        private void StartCharge(Entity entity)
        {
            SetChargeTimer(entity, new FrameTimer(CHARGE_TIME));
            entity.SetCasting(true);
        }
        private void UpdateStateCharge(Entity entity)
        {
            // 目标离开检测范围则取消蓄力，恢复前进。
            if (!chargeDetector.DetectExists(entity))
            {
                CancelCharge(entity);
                return;
            }
            // 原地蓄力：冻结自身速度。
            entity.Velocity = Vector3.zero;
            var timer = GetChargeTimer(entity);
            if (timer == null || timer.Expired)
            {
                StartDash(entity);
                return;
            }
            // 防止 attackSpeed 为 0 时永远蓄力。
            timer.Run(Mathf.Max(0.1f, entity.GetAttackSpeed()));
        }
        private void CancelCharge(Entity entity)
        {
            SetChargeTimer(entity, null);
            entity.SetCasting(false);
        }
        #endregion

        #region 冲撞
        private void StartDash(Entity entity)
        {
            CancelCharge(entity);
            SetDashTimer(entity, new FrameTimer(DASH_TIMEOUT));
        }
        private void UpdateStateDash(Entity entity)
        {
            // 保持冲刺速度。
            var vel = entity.Velocity;
            vel.x = entity.GetFacingX() * DASH_SPEED;
            entity.Velocity = vel;

            // 撞到可攻击目标：造成冲撞伤害，然后向后弹回（模拟真实物理）。
            ramBuffer.Clear();
            ramDetector.DetectMultiple(entity, ramBuffer);
            if (ramBuffer.Count > 0)
            {
                var damage = entity.GetDamage() * entity.GetAttackSpeed();
                foreach (var collider in ramBuffer)
                {
                    collider.TakeDamage(damage, new DamageEffectList(VanillaDamageEffects.IMPACT, VanillaDamageEffects.MUTE), entity);
                }
                StartBounce(entity);
                EndDash(entity);
                return;
            }
            // 超时未撞到目标，结束冲刺。
            if (GetDashTimer(entity) is not FrameTimer timer || timer.RunToExpiredAndNotNull())
            {
                EndDash(entity);
            }
        }
        private void StartBounce(Entity entity)
        {
            SetBounceTimer(entity, new FrameTimer(BOUNCE_TIME));
            // 命中帧立刻反向：模拟弹回，同时避免残余冲刺速度穿进目标碰撞盒。
            var vel = entity.Velocity;
            vel.x = -entity.GetFacingX() * RAM_BOUNCE_SPEED;
            entity.Velocity = vel;
        }
        private void EndDash(Entity entity)
        {
            SetDashTimer(entity, null);
        }
        #endregion

        #region 字段
        public static int GetJumpLeft(Entity entity) => entity.GetBehaviourField<int>(FIELD_JUMP_LEFT);
        public static void SetJumpLeft(Entity entity, int value) => entity.SetBehaviourField(FIELD_JUMP_LEFT, value);
        public static int GetJumpState(Entity entity) => entity.GetBehaviourField<int>(FIELD_JUMP_STATE);
        public static void SetJumpState(Entity entity, int value) => entity.SetBehaviourField(FIELD_JUMP_STATE, value);
        public static FrameTimer? GetJumpTimer(Entity entity) => entity.GetBehaviourField<FrameTimer>(FIELD_JUMP_TIMER);
        public static void SetJumpTimer(Entity entity, FrameTimer? value) => entity.SetBehaviourField(FIELD_JUMP_TIMER, value);
        public static FrameTimer? GetChargeTimer(Entity entity) => entity.GetBehaviourField<FrameTimer>(FIELD_CHARGE_TIMER);
        public static void SetChargeTimer(Entity entity, FrameTimer? value) => entity.SetBehaviourField(FIELD_CHARGE_TIMER, value);
        public static FrameTimer? GetDashTimer(Entity entity) => entity.GetBehaviourField<FrameTimer>(FIELD_DASH_TIMER);
        public static void SetDashTimer(Entity entity, FrameTimer? value) => entity.SetBehaviourField(FIELD_DASH_TIMER, value);
        public static FrameTimer? GetBounceTimer(Entity entity) => entity.GetBehaviourField<FrameTimer>(FIELD_BOUNCE_TIMER);
        public static void SetBounceTimer(Entity entity, FrameTimer? value) => entity.SetBehaviourField(FIELD_BOUNCE_TIMER, value);

        public static bool IsCharging(Entity entity) => GetChargeTimer(entity) != null;
        public static bool IsDashing(Entity entity) => GetDashTimer(entity) != null;
        #endregion

        public static readonly VanillaEntityPropertyMeta<int> FIELD_JUMP_LEFT = new VanillaEntityPropertyMeta<int>("JumpLeft");
        public static readonly VanillaEntityPropertyMeta<int> FIELD_JUMP_STATE = new VanillaEntityPropertyMeta<int>("NautilusJumpState");
        public static readonly VanillaEntityPropertyMeta<FrameTimer> FIELD_JUMP_TIMER = new VanillaEntityPropertyMeta<FrameTimer>("NautilusJumpTimer");
        public static readonly VanillaEntityPropertyMeta<FrameTimer> FIELD_CHARGE_TIMER = new VanillaEntityPropertyMeta<FrameTimer>("NautilusChargeTimer");
        public static readonly VanillaEntityPropertyMeta<FrameTimer> FIELD_DASH_TIMER = new VanillaEntityPropertyMeta<FrameTimer>("NautilusDashTimer");
        public static readonly VanillaEntityPropertyMeta<FrameTimer> FIELD_BOUNCE_TIMER = new VanillaEntityPropertyMeta<FrameTimer>("NautilusBounceTimer");

        public const int JUMP_STATE_NONE = 0;
        public const int JUMP_STATE_JUMP = 1;
        public const int CHARGE_TIME = 60;              // 蓄力 1 秒
        public const int DASH_TIMEOUT = 90;             // 冲刺最长 1.5 秒，未命中则结束
        public const int JUMP_TIMEOUT = 90;             // 跳跃超时（帧），超时强制视为落地，防止卡死
        public const int BOUNCE_TIME = 45;              // 冲撞命中后的弹回时长（帧），期间不再索敌
        public const float DASH_SPEED = 8f;             // 冲刺速度
        public const float RAM_BOUNCE_SPEED = 4f;       // 冲撞命中后的弹回初速度（随时间线性衰减到 0）
        public const float JUMP_VELOCITY = 12f;         // 陆地跳跃初速度
        public const float JUMP_WATER_VELOCITY = 20f;   // 水中跳跃初速度（补偿水的垂直阻尼，配合 WaterDragMultiplier 调节）
        public const float JUMP_FORWARD_SPEED = 4f;     // 陆地跳跃向前带的速度
        public const float JUMP_WATER_FORWARD_SPEED = 6f; // 水中跳跃向前带的速度

        public const int STATE_JUMP = VanillaEnemyStates.ZOMBIE_NAUTILUS_JUMP;
        public const int STATE_CHARGE = VanillaEnemyStates.ZOMBIE_NAUTILUS_CHARGE;
        public const int STATE_DASH = VanillaEnemyStates.ZOMBIE_NAUTILUS_DASH;

        private readonly Detector jumpDetector;
        private readonly Detector chargeDetector;
        private readonly Detector ramDetector;
        private static readonly List<IEntityCollider> ramBuffer = new List<IEntityCollider>();
    }
}
