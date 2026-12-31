#nullable enable

using System.Collections.Generic;
using MVZ2.GameContent.Armors;
using MVZ2.GameContent.Buffs;
using MVZ2.Vanilla.Entities;
using PVZEngine;
using PVZEngine.Auras;
using PVZEngine.Buffs;
using PVZEngine.Definitions;
using PVZEngine.Entities;
using PVZEngine.Models;

namespace MVZ2.GameContent.Enemies
{
    [AutoEntityBehaviourDefinition(VanillaEnemyNames.FlagSkeleton)]
    public class FlagSkeleton : MeleeSkeleton
    {
        public FlagSkeleton(string nsp, string name) : base(nsp, name)
        {
            // 添加Aura光环  
            AddAura(new SkeletonSpeedAura());
        }

        public override void Init(Entity entity)
        {
            base.Init(entity);
            entity.SetAnimationBool("HasFlag", true);
            entity.EquipMainArmor(VanillaArmorID.ironHelmet);
        }
        
        // Aura光环定义  
        public class SkeletonSpeedAura : AuraEffectDefinition
        {
            public SkeletonSpeedAura() : base(VanillaBuffID.Enemy.FlagSkeletonSpeed, 60)
            {
            }

            public override void GetAuraTargets(AuraEffect auraEffect, List<IBuffTarget> results)
            {
                var source = auraEffect.Source.GetEntity();
                if (source == null)
                    return;

                var level = source.Level;

                // 复用缓冲列表，避免光环每次刷新都分配临时数组。
                enemyBuffer.Clear();
                level.FindEntitiesNonAlloc(e => e.Type == EntityTypes.ENEMY, enemyBuffer);
                foreach (var enemy in enemyBuffer)
                {
                    if (!enemy.ExistsAndAlive())
                        continue;

                    var category = enemy.Definition.GetCategory();
                    if (IsSkeletonCategory(category))
                    {
                        results.Add(enemy);
                    }
                }
            }

            private bool IsSkeletonCategory(NamespaceID category)
            {
                return category == SKELETON_CATEGORY
                    || category == WITHER_SKELETON_CATEGORY
                    || category == WINTER_SKELETON_CATEGORY;
            }
            // 静态缓存，避免每次判断都新建 NamespaceID。
            private static readonly NamespaceID SKELETON_CATEGORY = new NamespaceID("mvz2", "Skeleton_Exp");
            private static readonly NamespaceID WITHER_SKELETON_CATEGORY = new NamespaceID("mvz2", "WitherSkeleton_Exp");
            private static readonly NamespaceID WINTER_SKELETON_CATEGORY = new NamespaceID("mvz2", "WINtherSkeleton_Exp");
            private readonly List<Entity> enemyBuffer = new List<Entity>();
            public override void UpdateTargetBuff(AuraEffect effect, IBuffTarget target, Buff buff)
            {
                base.UpdateTargetBuff(effect, target, buff);
            }
        }
    }
}