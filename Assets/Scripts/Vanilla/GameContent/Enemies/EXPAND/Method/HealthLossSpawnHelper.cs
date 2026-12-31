#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using MVZ2.GameContent.Buffs.Contraptions;
using MVZ2.GameContent.Contraptions;
using MVZ2.Vanilla.Entities;
using MVZ2.Vanilla.Enemies;
using MVZ2.Vanilla.Properties;
using MVZ2Logic;
using MVZ2Logic.Entities;
using MVZ2Logic.Grids;
using MVZ2Logic.Level;
using PVZEngine;
using PVZEngine.Buffs;
using PVZEngine.Damages;
using PVZEngine.Entities;
using PVZEngine.Level;
using PVZEngine.Tools;
using PVZEngine.Tools.Random;
using UnityEngine;

namespace MVZ2.GameContent.Enemies
{
    /// <summary>  
    /// 玩家模型/宿主突变通用的“掉血达到阈值后生成敌方器械/单位”逻辑。  
    /// 由于这些实体分别继承自 BoatedEnemyBehaviour、Imp、MutantZombieBase 等不同基类，  
    /// 无法用单一基类统一，故抽成静态工具类，各实体只需传入自己的数据即可复用。  
    /// </summary>  
    public static class HealthLossSpawnHelper
    {
        // 所有实体共用同一个属性元数据（名字与旧版本一致，存档兼容）  
        private static readonly VanillaEntityPropertyMeta<float> PROP_LAST_TRIGGER_HEALTH =
            new VanillaEntityPropertyMeta<float>("LastTriggerHealth");

        public static float GetLastTriggerHealth(Entity entity, NamespaceID id) =>
            entity.GetBehaviourField<float>(id, PROP_LAST_TRIGGER_HEALTH);

        public static void SetLastTriggerHealth(Entity entity, NamespaceID id, float hp) =>
            entity.SetBehaviourField(id, PROP_LAST_TRIGGER_HEALTH, hp);

        /// <summary>在 Init 中调用，记录初始血量。</summary>  
        public static void Init(Entity entity, NamespaceID id) =>
            SetLastTriggerHealth(entity, id, entity.Health);

        /// <summary>  
        /// 在 UpdateLogic 中调用。每损失 threshold 点血量触发一次 spawnAction，最多 maxCount 次。  
        /// </summary>  
        public static void CheckHealthLossTrigger(Entity entity, NamespaceID id,
            float threshold, int maxCount, Action<Entity> spawnAction)
        {
            float lastHP = GetLastTriggerHealth(entity, id);
            float currHP = entity.Health;

            int triggerCount = (int)((lastHP - currHP) / threshold);
            triggerCount = Mathf.Min(triggerCount, maxCount);
            if (triggerCount > 0)
            {
                for (int i = 0; i < triggerCount; i++)
                    spawnAction(entity);
                SetLastTriggerHealth(entity, id, currHP);
            }
        }

        // ===== 生成策略 1：内置加权随机池 =====
        public static void SpawnWeightedRandom(Entity entity, NamespaceID[] pool, int[] weights)
        {
            var index = entity.RNG.WeightedRandom(weights);
            var randomID = pool[index];
            var spawnParam = entity.GetSpawnParams();
            spawnParam.SetProperty(EngineEntityProps.FACTION, entity.GetFaction());
            entity.Spawn(randomID, entity.Position, spawnParam);
        }

        // ===== 生成策略 2：跟随图鉴进度 =====  
        public static void SpawnFromAlmanac(Entity entity)
        {
            var grid = entity.GetGrid();
            if (grid == null)
                return;

            var game = Global.Game;
            var rng = entity.RNG;
            entity.ClearTakenGrids();

            var unlockedContraptions = Global.Saves.GetUnlockedContraptions();
            var validContraptions = unlockedContraptions.Where(id =>
            {
                if (!Global.Almanac.IsContraptionInAlmanac(id))
                    return false;
                var def = game.GetEntityDefinition(id);
                if (def == null || def.IsUpgradeBlueprint())
                    return false;
                return grid.CanSpawnEntity(id);
            });
            if (validContraptions.Count() <= 0)
                return;

            var contraptionID = validContraptions.Random(rng);
            if (contraptionID == VanillaContraptionID.devourer || contraptionID == VanillaContraptionID.jeweledPagoda || contraptionID == VanillaContraptionID.loanSign)
                contraptionID = VanillaContraptionID.dispenser;

            var spawned = entity.SpawnWithParams(contraptionID, entity.Position);
            if (spawned != null && spawned.HasBuff<NocturnalBuff>())
                spawned?.RemoveBuffs<NocturnalBuff>();
        }
        
        // ===== 生成策略 3：死亡时按加权随机池生成敌人 =====
        /// <summary>
        /// 在 PostDeath 中调用：按自定义加权随机池在原位生成敌人（继承阵营与生成参数），并移除尸体。
        /// 死亡原因为消除类（REMOVE_ON_DEATH）或实体标记为死亡即移除时不生成。
        /// </summary>
        public static void SpawnOnDeath(Entity entity, DeathInfo info, NamespaceID[] pool, int[] weights)
        {
            if (entity.WillRemoveOnDeath(info))
                return;
            SpawnWeightedRandom(entity, pool, weights);
            entity.Remove();
        }

        // ===== 生成策略 4：死亡时从图鉴已解锁敌人中随机生成 =====
        /// <summary>
        /// 在 PostDeath 中调用：从玩家已解锁且收录图鉴的敌人中随机选一个，在原位生成（继承阵营）并移除尸体。
        /// 死亡原因为消除类（REMOVE_ON_DEATH）或实体标记为死亡即移除时不生成。
        /// </summary>
        public static void SpawnOnDeathFromAlmanac(Entity entity, DeathInfo info)
        {
            if (entity.WillRemoveOnDeath(info))
                return;

            var rng = entity.RNG;
            var unlockedEnemies = Global.Saves.GetUnlockedEnemies();
            var validEnemies = unlockedEnemies.Where(id => Global.Almanac.IsEnemyInAlmanac(id));
            if (validEnemies.Count() <= 0)
                return;

            var enemyID = validEnemies.Random(rng);
            var spawnParam = entity.GetSpawnParams();
            spawnParam.SetProperty(EngineEntityProps.FACTION, entity.GetFaction());
            entity.Spawn(enemyID, entity.Position, spawnParam);
            entity.Remove();
        }

        // ===== 生成策略 5：死亡时按种族（mvz2:Category）自动构建加权随机池 =====
        /// <summary>
        /// 在 PostDeath 中调用：自动收集指定种族内的敌人，按 mvz2:randomSpawnWeight 加权随机生成一个敌人
        /// （继承阵营与生成参数），并移除尸体。池为空时不生成任何敌人。
        /// 死亡原因为消除类（REMOVE_ON_DEATH）或实体标记为死亡即移除时不生成。
        /// </summary>
        public static void SpawnOnDeathFromCategory(Entity entity, DeathInfo info, NamespaceID category)
        {
            if (entity.WillRemoveOnDeath(info))
                return;

            // 分类、权重、图鉴收录都是运行期不变的静态数据，只在首次使用时构建并缓存。
            // 已解锁状态会随存档变化，因此每次生成时重新判断。
            var pool = GetCategoryPool(entity.Level.Content, category);
            var saves = Global.Saves;

            int totalWeight = 0;
            for (int i = 0; i < pool.ids.Length; i++)
            {
                if (saves.IsEnemyUnlocked(pool.ids[i]))
                    totalWeight += pool.weights[i];
            }

            if (totalWeight > 0)
            {
                int value = entity.RNG.Next(0, totalWeight);
                for (int i = 0; i < pool.ids.Length; i++)
                {
                    if (!saves.IsEnemyUnlocked(pool.ids[i]))
                        continue;
                    value -= pool.weights[i];
                    if (value < 0)
                    {
                        var spawnParam = entity.GetSpawnParams();
                        spawnParam.SetProperty(EngineEntityProps.FACTION, entity.GetFaction());
                        entity.Spawn(pool.ids[i], entity.Position, spawnParam);
                        break;
                    }
                }
            }
            entity.Remove();
        }
        private static CategoryPool GetCategoryPool(IGameContent content, NamespaceID category)
        {
            if (categoryPools.TryGetValue(category, out var cached) && ReferenceEquals(cached.content, content))
                return cached;

            var candidates = new List<EntityDefinition>();
            foreach (var def in content.GetAllEntityDefinitions())
            {
                if (def == null || def.Type != EntityTypes.ENEMY)
                    continue;
                if (def.GetCategory() != category)
                    continue;
                if (def.GetRandomSpawnWeight() <= 0)
                    continue;
                // 图鉴收录查询内部是线性扫描，折进缓存避免每次生成重复遍历图鉴条目。
                if (!Global.Almanac.IsEnemyInAlmanac(def.GetID()))
                    continue;
                candidates.Add(def);
            }
            // 排序保证同一随机种子下的抽取结果稳定，不依赖定义列表的内部顺序。
            candidates.Sort(CompareDefinitionID);

            var pool = new CategoryPool()
            {
                content = content,
                ids = new NamespaceID[candidates.Count],
                weights = new int[candidates.Count],
            };
            for (int i = 0; i < candidates.Count; i++)
            {
                pool.ids[i] = candidates[i].GetID();
                pool.weights[i] = candidates[i].GetRandomSpawnWeight();
            }
            categoryPools[category] = pool;
            return pool;
        }
        private static int CompareDefinitionID(EntityDefinition a, EntityDefinition b)
        {
            return string.CompareOrdinal(a.GetID().ToString(), b.GetID().ToString());
        }
        private class CategoryPool
        {
            public IGameContent content;
            public NamespaceID[] ids;
            public int[] weights;
        }
        private static readonly Dictionary<NamespaceID, CategoryPool> categoryPools = new Dictionary<NamespaceID, CategoryPool>();
    }
}
