#nullable enable // 自动生成

using MVZ2.Vanilla.Contraptions;
using MVZ2.Vanilla.Detections;
using MVZ2.Vanilla.Entities;

using PVZEngine.Collisions;
using PVZEngine.Entities;

using UnityEngine;

namespace MVZ2.GameContent.Detections
{
    // 僵尸鹦鹉螺蓄力检测：检测自身前方一段距离内（同泳道）的可攻击目标，排除地板类实体。
    public class ZombieNautilusChargeDetector : Detector
    {
        protected override Bounds GetDetectionBounds(Entity self)
        {
            var sizeX = CHARGE_RANGE;
            var sizeY = 160;
            var sizeZ = 48;
            var centerX = self.Position.x + self.GetFacingX() * (self.GetScaledSize().x * 0.5f + sizeX * 0.5f);
            var centerY = self.Position.y + sizeY * 0.5f - 30;
            var centerZ = self.Position.z;
            return new Bounds(new Vector3(centerX, centerY, centerZ), new Vector3(sizeX, sizeY, sizeZ));
        }
        protected override bool ValidateCollider(DetectionParams param, IEntityCollider collider)
        {
            if (!base.ValidateCollider(param, collider))
                return false;
            if (collider.Entity.IsFloor())
                return false;
            return true;
        }
        public const float CHARGE_RANGE = 250;
    }
}
