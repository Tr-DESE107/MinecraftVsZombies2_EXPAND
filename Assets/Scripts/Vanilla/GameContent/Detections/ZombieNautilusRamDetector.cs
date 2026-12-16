#nullable enable // 自动生成

using MVZ2.Vanilla.Contraptions;
using MVZ2.Vanilla.Detections;
using MVZ2.Vanilla.Entities;

using PVZEngine.Collisions;
using PVZEngine.Entities;

using UnityEngine;

namespace MVZ2.GameContent.Detections
{
    // 僵尸鹦鹉螺冲撞检测：检测自身周围（略宽于自身碰撞盒）的可攻击目标，排除地板类实体。
    public class ZombieNautilusRamDetector : Detector
    {
        protected override Bounds GetDetectionBounds(Entity self)
        {
            var size = self.GetScaledSize();
            var sizeX = size.x + 24;
            var sizeY = Mathf.Max(size.y, 60);
            var sizeZ = size.z + 16;
            var centerX = self.Position.x + self.GetFacingX() * 12;
            var centerY = self.Position.y + sizeY * 0.5f;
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
    }
}
