#nullable enable // 自动生成

using MVZ2.Vanilla.Enemies;
using MVZ2.Vanilla.Entities;

using PVZEngine.Definitions;
using PVZEngine.Entities;

namespace MVZ2.GameContent.Enemies
{
    // 鹦鹉螺溺尸骑士状态机：骑乘期间（有坐骑）待机，位移交给坐骑；坐骑死亡后恢复正常行动。
    [AutoEntityBehaviourDefinition(VanillaEntityBehaviourNames.zombieNautilusJockey_State)]
    public class ZombieNautilusJockey_StateBehaviour : EnemyStateBehaviour
    {
        public ZombieNautilusJockey_StateBehaviour(string nsp, string name) : base(nsp, name)
        {
        }
        protected override int GetActiveState(Entity enemy)
        {
            var baseState = base.GetActiveState(enemy);
            if (baseState == STATE_WALK)
            {
                var mount = enemy.GetRidingEntity();
                var hasMount = mount.ExistsAndAlive();
                if (hasMount)
                {
                    return STATE_IDLE;
                }
            }
            return baseState;
        }
    }
}
