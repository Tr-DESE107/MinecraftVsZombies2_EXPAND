#nullable enable // 自动生成

using MVZ2.GameContent.Entities;
using MVZ2.Vanilla.Entities;
using MVZ2Logic.Entities;
using PVZEngine.Entities;
using MVZ2.GameContent.Buffs.Enemies;
using MVZ2.GameContent.Damages;
using MVZ2.GameContent.Entities;
using MVZ2.Vanilla.Entities;
using MVZ2.Vanilla.Level;
using MVZ2Logic.Entities;
using PVZEngine.Buffs;
using PVZEngine.Damages;
using PVZEngine.Definitions;
using PVZEngine.Entities;
using PVZEngine.Models;

namespace MVZ2.GameContent.Enemies
{
    // 潜水僵尸：平时深潜（漂浮阈值取实体定义里的 WaterFloatThreshold，即XML中的0.9），近战攻击时上浮至0.5。
    [AutoEntityBehaviourDefinition(VanillaEnemyNames.DivingDrownedCoach)]
    public class DivingDrownedCoach : SnorkelZombie
    {
        public DivingDrownedCoach(string nsp, string name) : base(nsp, name)
        {
        }
        public override void Init(Entity entity)
        {
            base.Init(entity);
            entity.SetAnimationBool("HasFlag", true);
        }
        // protected override void UpdateLogic(Entity entity)
        // {
        //     base.UpdateLogic(entity);
        //     if (entity.State == STATE_MELEE_ATTACK)
        //     {
        //         // 攻击时上浮：覆盖实体属性，漂浮阈值改为上浮值。
        //         entity.SetProperty(VanillaEntityProps.WATER_FLOAT_THRESHOLD, SURFACE_THRESHOLD);
        //     }
        //     else
        //     {
        //         // 非攻击状态恢复为实体定义里配置的漂浮阈值（XML中的0.9）。
        //         entity.SetProperty(VanillaEntityProps.WATER_FLOAT_THRESHOLD, entity.Definition.GetWaterFloatThreshold());
        //     }
        // }
        // public const float SURFACE_THRESHOLD = 0.5f;
        // public const int STATE_MELEE_ATTACK = LogicEnemyStates.MELEE_ATTACK;
    }
}
