#nullable enable // 自动生成

using MVZ2.GameContent.Damages;
using MVZ2.GameContent.Effects;
using MVZ2.Vanilla.Audios;
using MVZ2.Vanilla.Entities;
using MVZ2.Vanilla.Level;
using MVZ2.Vanilla.Properties;
using MVZ2Logic.Entities;
using PVZEngine;
using PVZEngine.Damages;
using PVZEngine.Definitions;
using PVZEngine.Entities;
using PVZEngine.Tools;
using PVZEngine.Tools.Random;
using UnityEngine;

namespace MVZ2.GameContent.Enemies
{
    /// <summary>
    /// 下界运兵车：地狱战车(HellChariot)的子类。
    /// 穿刺/破碎/碾压走父类逻辑(碾压由 XML 的 vehicle_crush 通用行为驱动)。
    /// 运兵车特性：每损失 1000 血生成骷髅、死亡时爆炸并生成阿努比斯头骨/地狱先锋/愤怒逆转者。
    /// 与地狱战车一致移除了近战行为(enemy_melee)，只保留碾压——不会触发金苹果的近战魅惑回调。
    /// </summary>
    [AutoEntityBehaviourDefinition(VanillaEnemyNames.NetherTroopCarrier)]
    public class NetherTroopCarrier : HellChariot, IDeathEffectsBehaviour
    {
        public NetherTroopCarrier(string nsp, string name) : base(nsp, name)
        {
        }

        #region 回调
        public override void Init(Entity entity)
        {
            base.Init(entity);
            SetLastTriggerHealth(entity, entity.Health);
        }

        protected override void UpdateLogic(Entity entity)
        {
            base.UpdateLogic(entity);

            // 检查是否触发血量损失事件
            CheckHealthLossTrigger(entity);
        }

        public override void PostDeath(Entity entity, DeathInfo info)
        {
            base.PostDeath(entity, info);
            if (!entity.WillRemoveOnDeath(info))
            {
                Explode(entity, 120, 1200);
            }
            entity.Remove();
        }

        /// <summary>
        /// 每失去一定血量达到阈值时，触发一次事件
        /// </summary>
        private void CheckHealthLossTrigger(Entity entity)
        {
            float lastHP = GetLastTriggerHealth(entity);
            float currHP = entity.Health;

            // 每失去 1000 点血量，触发一次事件
            int triggerCount = (int)((lastHP - currHP) / 1000f);
            // 取最小值，最多触发3次
            triggerCount = Mathf.Min(triggerCount, 3);
            if (triggerCount > 0)
            {
                for (int i = 0; i < triggerCount; i++)
                {
                    var randomID = GetRandomSkeletonID(entity.RNG);
                    var spawnParam = entity.GetSpawnParams();
                    spawnParam.SetProperty(EngineEntityProps.FACTION, entity.GetFaction());
                    entity.Spawn(randomID, entity.Position, spawnParam);
                }

                // 重新记录当前血量
                SetLastTriggerHealth(entity, currHP);
            }
        }

        public NamespaceID GetRandomSkeletonID(PVZEngine.Tools.Random.RandomGenerator rng)
        {
            var index = rng.WeightedRandom(RandomSkeletonWeights);
            return RandomSkeleton[index];
        }

        // 骷髅列表
        private static NamespaceID[] RandomSkeleton = new NamespaceID[]
        {
            VanillaEnemyID.RaiderSkull,
            VanillaEnemyID.NetherArcher,
            VanillaEnemyID.berserker,
            VanillaEnemyID.mesmerizer,
            VanillaEnemyID.NetherWarrior,
            VanillaEnemyID.dullahan,
        };

        // 骷髅权重列表
        private static int[] RandomSkeletonWeights = new int[]
        {
            4,
            8,
            8,
            6,
            10,
            4,
        };

        public static DamageOutput[] Explode(Entity entity, float range, float damage)
        {
            var damageEffects = new DamageEffectList(VanillaDamageEffects.MUTE, VanillaDamageEffects.DAMAGE_BODY_AFTER_ARMOR_BROKEN, VanillaDamageEffects.EXPLOSION);
            var damageOutputs = entity.Level.Explode(entity.Position, range, entity.GetFaction(), damage, damageEffects, entity);
            foreach (var output in damageOutputs)
            {
                var result = output.BodyResult;
                if (result != null && result.Fatal)
                {
                    var target = output.Entity;
                    var distance = (target.Position - entity.Position).magnitude;
                    var speed = 25 * Mathf.Lerp(1f, 0.5f, distance / range);
                    target.Velocity = target.Velocity + Vector3.up * speed;
                }
            }
            Explosion.Spawn(entity, entity.GetCenter(), range);
            entity.PlaySound(VanillaSoundID.explosion);


            return damageOutputs;
        }

        public void DeathEffects(Entity entity, DeathInfo info)
        {
            // 阿努比斯偏移量
            var anubisandOffset = ANUBISAND_OFFSET;
            anubisandOffset.x *= entity.GetFacingX();
            // 生成阿努比斯头骨
            var Anubiskull = entity.SpawnWithParams(VanillaEnemyID.Anubiskull, entity.Position + anubisandOffset);
            // 生成地狱先锋
            var NetherVanguard = entity.SpawnWithParams(VanillaEnemyID.NetherVanguard, entity.Position + anubisandOffset);
            // 生成愤怒逆转者
            var AngryReverser = entity.SpawnWithParams(VanillaEnemyID.AngryReverser, entity.Position + anubisandOffset);
            entity.Remove();
        }
        #endregion

        #region 字段
        // 存储上次触发时的血量值字段
        private static readonly VanillaEntityPropertyMeta<float> PROP_LAST_TRIGGER_HEALTH = new VanillaEntityPropertyMeta<float>("LastTriggerHealth");

        private static float GetLastTriggerHealth(Entity entity) =>
            entity.GetBehaviourField<float>(ID, PROP_LAST_TRIGGER_HEALTH);

        private static void SetLastTriggerHealth(Entity entity, float hp) =>
            entity.SetBehaviourField(ID, PROP_LAST_TRIGGER_HEALTH, hp);

        public static readonly Vector3 ANUBISAND_OFFSET = new Vector3(-48, 32, 0);
        private static readonly NamespaceID ID = VanillaEnemyID.NetherTroopCarrier;
        #endregion
    }
}
