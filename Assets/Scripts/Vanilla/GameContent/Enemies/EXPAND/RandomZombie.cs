#nullable enable // 自动生成

using MVZ2.GameContent.Buffs.Enemies;
using MVZ2.GameContent.Effects;
using MVZ2.GameContent.Entities;
using MVZ2.Vanilla;
using MVZ2Logic.Level;
using PVZEngine.Buffs;
using PVZEngine.Damages;
using PVZEngine.Entities;
using PVZEngine.Models;
using PVZEngine.Tools;
using PVZEngine.Tools.Random;
using UnityEngine;
using MVZ2.GameContent.Models;
using PVZEngine.Definitions;
using PVZEngine;

namespace MVZ2.GameContent.Enemies
{
    [AutoEntityBehaviourDefinition(VanillaEnemyNames.RandomZombie)]
    public class RandomZombie : AIEntityBehaviour
    {
        public RandomZombie(string nsp, string name) : base(nsp, name)
        {
        }
        public override void Init(Entity entity)
        {
            base.Init(entity);
            var level = entity.Level;
            var lane = entity.GetLane();
            // 如果是水车道或空车道，添加船只Buff
            if (level.IsWaterLane(lane) || level.IsAirLane(lane))
            {
                entity.AddBuff<BoatBuff>();
                entity.SetModelProperty("HasBoat", true);
            }
        }
        protected override void UpdateLogic(Entity entity)
        {
            base.UpdateLogic(entity);
            entity.SetModelProperty("HasBoat", entity.HasBuff<BoatBuff>());
        }
        public override void PostDeath(Entity entity, DeathInfo info)
        {
            base.PostDeath(entity, info);
            if (entity.HasBuff<BoatBuff>())
            {
                entity.RemoveBuffs<BoatBuff>();
                // 生成破碎船只效果
                entity.Level.Spawn(VanillaEffectID.brokenArmor, entity.GetCenter(), entity)?.Let(effect =>
                {
                    // 设置特效的随机速度
                    effect.Velocity = new Vector3(effect.RNG.NextFloat() * 20 - 10, 5, 0);
                    // 更换为船只物品模型
                    effect.ChangeModel(VanillaModelID.boatItem);
                    // 保持缩放比例
                    effect.SetDisplayScale(entity.GetDisplayScale());
                });
            }

            // 死亡后从僵尸种族（mvz2:Zombie_Exp）中随机召唤，池由 entities.xml 的分类与权重自动生成
            HealthLossSpawnHelper.SpawnOnDeathFromCategory(entity, info, ZombieCategory);
        }

        // 僵尸种族分类，对应 entities.xml 中的 mvz2:Category
        private static readonly NamespaceID ZombieCategory = new NamespaceID(VanillaMod.spaceName, "Zombie_Exp");
    }
}
