#nullable enable // 自动生成

using PVZEngine.Definitions;

namespace MVZ2.GameContent.Enemies
{
    // 古代僵尸鹦鹉螺：僵尸鹦鹉螺的精英变体，继承其全部行为。
    // 刻意保留普通版已移除的特性：无视高器械阻挡、无跳跃冷却（可二连跳）；
    // 跳跃次数比普通鹦鹉螺高 1。
    [AutoEntityBehaviourDefinition(VanillaEnemyNames.AncientZombieNautilus)]
    public class AncientZombieNautilus : ZombieNautilus
    {
        public AncientZombieNautilus(string nsp, string name) : base(nsp, name)
        {
        }
        // 特性保留一：跳跃撞上高器械不眩晕停下（不被高器械阻挡）。
        protected override bool CanBumpOnTallContraption => false;
        // 特性保留二：无跳跃冷却，可二连跳。
        protected override bool UseJumpCooldown => false;
        // 跳跃次数比普通鹦鹉螺高 1。
        protected override int JumpBonus => 1;
    }
}
