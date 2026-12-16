#nullable enable // 自动生成

using System.Collections.Generic;

using MVZ2.GameContent.Damages;
using MVZ2.GameContent.Detections;
using MVZ2.GameContent.Difficulties;
using MVZ2.GameContent.Entities;
using MVZ2.Vanilla.Audios;
using MVZ2.Vanilla.Detections;
using MVZ2.Vanilla.Enemies;
using MVZ2.Vanilla.Entities;
using MVZ2.Vanilla.Properties;

using PVZEngine.Collisions;
using PVZEngine.Damages;
using PVZEngine.Definitions;
using PVZEngine.Entities;
using PVZEngine.Modifiers;
using PVZEngine.Timing;
using PVZEngine.Tools.Timing;

using MVZ2Logic.Entities;

using UnityEngine;

namespace MVZ2.GameContent.Enemies
{
    // 僵尸鹦鹉螺：水下敌怪，机制类似水中的骷髅马。
    // 剩余跳跃次数内（次数取决于难度），遇到前方器械时跳跃越过；
    // 次数耗尽后，若前方一段距离内存在可攻击目标则原地蓄力后向前冲撞，
    // 前方没有目标时按默认行为（enemy_walk）继续前进。
    // 古代变体（AncientZombieNautilus）继承本类：无视高器械阻挡、可二连跳、跳跃次数 +1。
    [AutoEntityBehaviourDefinition(VanillaEnemyNames.ZombieNautilus)]
    public class ZombieNautilus : AIEntityBehaviour
    {
        public ZombieNautilus(string nsp, string name) : base(nsp, name)
        {
            jumpDetector = new SkeletonHorseJumpDetector();
            blocksJumpDetector = new SkeletonHorseBlocksJumpDetector();
            chargeDetector = new ZombieNautilusChargeDetector();
            ramDetector = new ZombieNautilusRamDetector();
            // 冲撞期间降低物理摩擦（水中冲撞阻力更小），非冲撞时乘数为 1（不生效）。
            AddModifier(new FloatModifier(EngineEntityProps.FRICTION, NumberOperator.Multiply, PROP_DASH_FRICTION_MULTIPLIER));
        }
        public override void Init(Entity entity)
        {
            base.Init(entity);
            SetJumpLeft(entity, entity.Level.GetZombieNautilusJumpTimes() + JumpBonus);
        }
        protected override void UpdateLogic(Entity entity)
        {
            base.UpdateLogic(entity);
            // 陆地移速乘数：水中保持原速，陆地速度乘以 LAND_SPEED_MULTIPLIER（<1），水中更快。
            var baseSpeed = entity.Definition.GetProperty<float>(VanillaEnemyProps.SPEED);
            var mult = entity.IsInWater() ? 1f : LAND_SPEED_MULTIPLIER;
            entity.SetProperty(VanillaEnemyProps.SPEED, baseSpeed * mult);

            // 冲撞期间降低物理摩擦：水中乘以 DASH_FRICTION_MULTIPLIER_WATER（阻力更小冲得更远），其余情况不生效。
            var dashing = IsDashing(entity);
            entity.SetProperty(PROP_DASH_FRICTION_MULTIPLIER,
                dashing && entity.IsInWater() ? DASH_FRICTION_MULTIPLIER_WATER : 1f);

            // 起跳保护期：起跳后前几帧不做撞停判定，让实体先做出向上的起跳位移（弥补没有起跳动画），
            // 保护期一过撞上高器械才会眩晕停下。
            var bumpGrace = GetBumpGraceTimer(entity);
            if (bumpGrace != null && bumpGrace.RunToExpiredAndNotNull())
            {
                SetBumpGraceTimer(entity, null);
            }

            // 跳跃中撞上高器械：眩晕并停下（参考骷髅马；古代变体不受阻挡）。
            if (CanBumpOnTallContraption &&
                GetJumpState(entity) == JUMP_STATE_JUMP &&
                bumpGrace == null &&
                blocksJumpDetector.DetectExists(entity))
            {
                var vel = entity.Velocity;
                vel.x = 0;
                vel.y = 0;
                entity.Velocity = vel;
                SetJumpState(entity, JUMP_STATE_NONE);
                SetJumpTimer(entity, null);
                entity.PlaySound(VanillaSoundID.bonk);
                entity.Stun(JUMP_BUMP_STUN_TIME);
            }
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

        #region 虚拟钩子（供古代变体覆写）
        // 跳跃撞上高器械时是否眩晕停下（被阻挡）；古代变体保留“不被高器械阻挡”的特性。
        protected virtual bool CanBumpOnTallContraption => true;
        // 是否启用跳跃冷却（落地后隔一段时间才能再跳，禁止二连跳）。
        protected virtual bool UseJumpCooldown => true;
        // 跳跃次数加成。
        protected virtual int JumpBonus => 0;
        #endregion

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
            // 冲撞命中后的弹回阶段：速度已交给物理摩擦自然衰减（眩晕期间也在减速），期间不索敌。
            var bounce = GetBounceTimer(entity);
            if (bounce != null)
            {
                if (bounce.RunToExpiredAndNotNull())
                {
                    SetBounceTimer(entity, null);
                }
                return;
            }

            // 还有剩余跳跃次数：前方有器械时跳跃越过。
            if (GetJumpLeft(entity) > 0)
            {
                // 跳跃冷却：落地后隔一段时间才能再跳（古代变体无冷却，保留二连跳）。
                var cooldown = GetJumpCooldown(entity);
                if (cooldown != null && cooldown.RunToExpiredAndNotNull())
                {
                    SetJumpCooldown(entity, null);
                    return;
                }
                var canJump = !UseJumpCooldown || cooldown == null;
                if (canJump && jumpDetector.DetectExists(entity))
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
            SetBumpGraceTimer(entity, new FrameTimer(JUMP_BUMP_GRACE));
            if (UseJumpCooldown)
            {
                SetJumpCooldown(entity, new FrameTimer(JUMP_COOLDOWN));
            }
            // 水中跳跃补偿水的阻力：力度和前向速度都比陆地更大。
            var inWater = entity.IsInWater();
            // 准备跳跃：播放预备音效。
            entity.PlaySound(inWater ? VanillaSoundID.ZombieNautilus_Dash_Ready : VanillaSoundID.ZombieNautilus_Dash_Ready_Land);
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
            // 瞄准目标准备冲撞：水中/陆地播放对应的预备音效。
            entity.PlaySound(entity.IsInWater() ? VanillaSoundID.ZombieNautilus_Dash_Ready : VanillaSoundID.ZombieNautilus_Dash_Ready_Land);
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
            // 起撞初速：之后不再强制恒速，冲撞速度受阻力自然衰减（水中额外叠加 InWaterBuff 的摩擦）。
            var inWater = entity.IsInWater();
            // 冲撞启动：播放水中/陆地对应的冲撞音效。
            entity.PlaySound(inWater ? VanillaSoundID.ZombieNautilus_Dash : VanillaSoundID.ZombieNautilus_Dash_Land);
            var vel = entity.Velocity;
            vel.x = entity.GetFacingX() * DASH_SPEED;
            entity.Velocity = vel;
        }
        private void UpdateStateDash(Entity entity)
        {
            // 冲撞减速：每帧按比例保留速度，模拟地面/水中阻力（水中物理摩擦会额外衰减）。
            var vel = entity.Velocity;
            //vel.x *= DASH_DECELERATION_KEEP;
            entity.Velocity = vel;

            // 撞到可攻击目标：伤害与当前冲撞速度正相关（有上下限），播放撞击音效并眩晕，然后向后弹回。
            ramBuffer.Clear();
            ramDetector.DetectMultiple(entity, ramBuffer);
            if (ramBuffer.Count > 0)
            {
                var speedRatio = Mathf.Clamp(Mathf.Abs(entity.Velocity.x) / DASH_SPEED, DASH_DAMAGE_MIN_RATIO, DASH_DAMAGE_MAX_RATIO);
                var damage = entity.GetDamage() * entity.GetAttackSpeed() * speedRatio;
                foreach (var collider in ramBuffer)
                {
                    collider.TakeDamage(damage, new DamageEffectList(VanillaDamageEffects.IMPACT, VanillaDamageEffects.MUTE), entity);
                }
                entity.PlaySound(VanillaSoundID.bonk);
                entity.Stun(RAM_STUN_TIME);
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
            // 只设置一次反向初速，之后的减速完全交给物理引擎的摩擦
            //（陆地 friction≈0.15/帧，水中叠加 InWaterBuff 摩擦更快停下），眩晕期间也在滑行减速。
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
        public static FrameTimer? GetJumpCooldown(Entity entity) => entity.GetBehaviourField<FrameTimer>(FIELD_JUMP_COOLDOWN);
        public static void SetJumpCooldown(Entity entity, FrameTimer? value) => entity.SetBehaviourField(FIELD_JUMP_COOLDOWN, value);
        public static FrameTimer? GetBumpGraceTimer(Entity entity) => entity.GetBehaviourField<FrameTimer>(FIELD_BUMP_GRACE_TIMER);
        public static void SetBumpGraceTimer(Entity entity, FrameTimer? value) => entity.SetBehaviourField(FIELD_BUMP_GRACE_TIMER, value);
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
        public static readonly VanillaEntityPropertyMeta<FrameTimer> FIELD_JUMP_COOLDOWN = new VanillaEntityPropertyMeta<FrameTimer>("NautilusJumpCooldown");
        public static readonly VanillaEntityPropertyMeta<FrameTimer> FIELD_BUMP_GRACE_TIMER = new VanillaEntityPropertyMeta<FrameTimer>("NautilusBumpGraceTimer");
        public static readonly VanillaEntityPropertyMeta<FrameTimer> FIELD_CHARGE_TIMER = new VanillaEntityPropertyMeta<FrameTimer>("NautilusChargeTimer");
        public static readonly VanillaEntityPropertyMeta<FrameTimer> FIELD_DASH_TIMER = new VanillaEntityPropertyMeta<FrameTimer>("NautilusDashTimer");
        public static readonly VanillaEntityPropertyMeta<FrameTimer> FIELD_BOUNCE_TIMER = new VanillaEntityPropertyMeta<FrameTimer>("NautilusBounceTimer");
        public static readonly VanillaEntityPropertyMeta<float> PROP_DASH_FRICTION_MULTIPLIER = new VanillaEntityPropertyMeta<float>("NautilusDashFrictionMultiplier");

        public const int JUMP_STATE_NONE = 0;
        public const int JUMP_STATE_JUMP = 1;
        public const int CHARGE_TIME = 90;              // 蓄力时间
        public const int DASH_TIMEOUT = 120;             // 冲刺最长时间，未命中则结束
        public const int JUMP_TIMEOUT = 150;             // 跳跃超时（帧），超时强制视为落地，防止卡死
        public const int JUMP_COOLDOWN = 30;             // 跳跃冷却：落地后隔一段时间才能再跳
        public const int BOUNCE_TIME = 30;              // 冲撞命中后的弹回时长（帧），期间不再索敌
        public const int RAM_STUN_TIME = 30;            // 冲撞命中后的眩晕时长
        public const int JUMP_BUMP_STUN_TIME = 30;      // 跳跃撞上高器械的眩晕时长（帧，约 1 秒，与骷髅马一致）
        public const int JUMP_BUMP_GRACE = 3;          // 起跳保护期（帧）：起跳后前几帧不会被高器械撞停，先做出起跳位移
        public const float DASH_SPEED = 8f;             // 冲撞初速（伤害基准速度），冲撞中受阻力衰减
        //public const float DASH_DECELERATION_KEEP = 1f; // 冲撞每帧速度保留比例（30fps；水中额外叠加 InWaterBuff 摩擦）
        public const float DASH_DAMAGE_MIN_RATIO = 0.4f;   // 冲撞伤害的速度比例下限
        public const float DASH_DAMAGE_MAX_RATIO = 1f;     // 冲撞伤害的速度比例上限
        public const float DASH_FRICTION_MULTIPLIER_WATER = 0.01f; // 水中冲撞期间的物理摩擦乘数（0.01 = 只受普通水阻的 1%，冲得更远）
        public const float RAM_BOUNCE_SPEED = 8f;       // 冲撞命中后的弹回初速度（一次性设置，之后由物理摩擦自然减速；物理摩擦较强，初速需给足）
        public const float JUMP_VELOCITY = 6f;         // 陆地跳跃初速度
        public const float JUMP_WATER_VELOCITY = 15f;   // 水中跳跃初速度（补偿水的垂直阻尼，配合 WaterDragMultiplier 调节）
        public const float JUMP_FORWARD_SPEED = 4f;     // 陆地跳跃向前带的速度
        public const float JUMP_WATER_FORWARD_SPEED = 6f; // 水中跳跃向前带的速度
        public const float LAND_SPEED_MULTIPLIER = 0.5f;  // 陆地移速乘数（<1，水中保持原速所以更快）

        public const int STATE_JUMP = VanillaEnemyStates.ZOMBIE_NAUTILUS_JUMP;
        public const int STATE_CHARGE = VanillaEnemyStates.ZOMBIE_NAUTILUS_CHARGE;
        public const int STATE_DASH = VanillaEnemyStates.ZOMBIE_NAUTILUS_DASH;

        private readonly Detector jumpDetector;
        private readonly Detector blocksJumpDetector;
        private readonly Detector chargeDetector;
        private readonly Detector ramDetector;
        private static readonly List<IEntityCollider> ramBuffer = new List<IEntityCollider>();
    }
}
