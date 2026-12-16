#nullable enable // 自动生成

using MVZ2.GameContent.Buffs;
using MVZ2.GameContent.Buffs.Entities;
using MVZ2.GameContent.Entities;
using MVZ2.Vanilla.Callbacks;
using MVZ2.Vanilla.Enemies;
using MVZ2.Vanilla.Entities;

using MVZ2Logic;
using MVZ2Logic.Entities;

using PVZEngine.Callbacks;
using PVZEngine.Definitions;
using PVZEngine.Entities;
using MVZ2.GameContent.Buffs;
using MVZ2.GameContent.Buffs.Entities;
using MVZ2.GameContent.Damages;
using MVZ2.GameContent.Entities;
using MVZ2.GameContent.Models;
using MVZ2.Vanilla.Callbacks;
using MVZ2.Vanilla.Enemies;
using MVZ2.Vanilla.Entities;
using MVZ2.Vanilla.Properties;
using MVZ2.Vanilla.Unlocks;
using MVZ2Logic;
using MVZ2Logic.Entities;
using PVZEngine;
using PVZEngine.Callbacks;
using PVZEngine.Damages;
using PVZEngine.Definitions;
using PVZEngine.Entities;
using PVZEngine.Grids;
using PVZEngine.Models;
using PVZEngine.Tools;

namespace MVZ2.GameContent.Enemies
{
    // 鹦鹉螺溺尸骑士：溺尸骑着僵尸鹦鹉螺，出生时生成坐骑并立刻骑上去（参考无头骑士）。
    // 骑乘位移、位置同步、自动解绑全部由 ridingPassenger / beingRiden 通用 buff 处理。
    [AutoEntityBehaviourDefinition(VanillaEnemyNames.ZombieNautilusJockey)]
    public class ZombieNautilusJockey : AIEntityBehaviour
    {
        public ZombieNautilusJockey(string nsp, string name) : base(nsp, name)
        {
        }
        public override void Init(Entity entity)
        {
            base.Init(entity);
            entity.ChangeModel(VanillaModelID.DrownedJockey);
            var param = entity.GetSpawnParams();
            if (entity.IsPreviewEnemy())
            {
                param.SetProperty(LogicEnemyProps.PREVIEW_ENEMY, true);
            }
            entity.Spawn(VanillaEnemyID.ZombieNautilus, entity.Position, param)?.Let(e =>
            {
                entity.RideOn(e);
            });
        }
    }
}
