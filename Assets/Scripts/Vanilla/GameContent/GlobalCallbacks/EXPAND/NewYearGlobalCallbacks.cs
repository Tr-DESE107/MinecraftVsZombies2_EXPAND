#nullable enable

using MVZ2.GameContent.Effects;
using MVZ2.Vanilla.Entities;
using MVZ2.Vanilla.Enemies;
using MVZ2Logic.Festivals;
using MVZ2Logic.Modding;
using PVZEngine;
using PVZEngine.Callbacks;
using PVZEngine.Entities;
using PVZEngine.Level;
using UnityEngine;

namespace MVZ2.GameContent.GlobalCallbacks
{
    /// <summary>
    /// 春节彩蛋（仅当节日开关开启时生效）：
    /// 1) 所有爆炸效果替换为烟花爆炸；
    /// 2) 没有默认防具的敌人戴上财神帽。
    /// 只在实体初始化时触发一次，无每帧开销。
    /// </summary>
    [ModGlobalCallbacks]
    public class NewYearGlobalCallbacks : VanillaGlobalCallbacks
    {
        private static readonly NamespaceID WEALTH_HAT = new NamespaceID("mvz2", "WealthHat");
        public override void Apply(Mod mod)
        {
            mod.AddTrigger(LevelCallbacks.POST_LEVEL_START, PostLevelStartCallback);
            mod.AddTriggerFiltered(LevelCallbacks.POST_ENTITY_INIT, PostEffectInitCallback, EntityTypes.EFFECT);
            mod.AddTriggerFiltered(LevelCallbacks.POST_ENTITY_INIT, PostEnemyInitCallback, EntityTypes.ENEMY);
        }
        private void PostLevelStartCallback(LevelCallbackParams param, CallbackResultVoid result)
        {
            // 进入关卡时刷新一次节日缓存，游戏中只读缓存，避免每帧查询存档。
            FestivalHelper.Refresh();
        }
        private void PostEffectInitCallback(EntityCallbackParams param, CallbackResultVoid result)
        {
            if (!FestivalHelper.IsNewYear)
                return;
            var entity = param.entity;
            if (!entity.IsEntityOf(VanillaEffectID.explosion))
                return;
            var position = entity.GetCenter();
            var size = entity.GetScaledSize();
            var radius = Mathf.Max(size.x, size.z) / 2f;
            FireworkBlast.SpawnFireworkBlast(entity, position, radius, entity.RNG);
            entity.Remove();
        }
        private void PostEnemyInitCallback(EntityCallbackParams param, CallbackResultVoid result)
        {
            if (!FestivalHelper.IsNewYear)
                return;
            var entity = param.entity;
            // 只在敌人模板本身没有默认防具时补上财神帽，避免覆盖已有的盔甲配置。
            if (NamespaceID.IsValid(entity.GetStartingArmor()))
                return;
            entity.EquipMainArmor(WEALTH_HAT);
        }
    }
}
