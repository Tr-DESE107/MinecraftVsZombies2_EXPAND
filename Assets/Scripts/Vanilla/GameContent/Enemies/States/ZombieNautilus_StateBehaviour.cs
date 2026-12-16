#nullable enable // 自动生成

using MVZ2.Vanilla.Enemies;
using MVZ2.Vanilla.Entities;

using PVZEngine.Definitions;
using PVZEngine.Entities;

namespace MVZ2.GameContent.Enemies
{
    // 僵尸鹦鹉螺状态机：跳跃/蓄力/冲撞优先，其余交给默认敌人状态逻辑。
    [AutoEntityBehaviourDefinition(VanillaEntityBehaviourNames.zombieNautilus_State)]
    public class ZombieNautilus_StateBehaviour : EnemyStateBehaviour
    {
        public ZombieNautilus_StateBehaviour(string nsp, string name) : base(nsp, name)
        {
        }
        protected override int GetActiveState(Entity enemy)
        {
            if (ZombieNautilus.GetJumpState(enemy) == ZombieNautilus.JUMP_STATE_JUMP)
            {
                return STATE_JUMP;
            }
            else if (ZombieNautilus.IsDashing(enemy))
            {
                return STATE_DASH;
            }
            else if (ZombieNautilus.IsCharging(enemy))
            {
                return STATE_CHARGE;
            }
            return base.GetActiveState(enemy);
        }
        public const int STATE_JUMP = VanillaEnemyStates.ZOMBIE_NAUTILUS_JUMP;
        public const int STATE_CHARGE = VanillaEnemyStates.ZOMBIE_NAUTILUS_CHARGE;
        public const int STATE_DASH = VanillaEnemyStates.ZOMBIE_NAUTILUS_DASH;
    }
}
