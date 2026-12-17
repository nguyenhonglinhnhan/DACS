using System;
using UnityEngine;
namespace SharedBossHUD
{
    [Serializable]
    public sealed class BossHealthSkin
    {
        public BossKind kind;
        // Tất cả ảnh gốc đều 2172 x 724. Tọa độ mask gốc trên-trái.
        public Rect barRect;
        public Sprite frame, background, fill, damageDelay, energy, icon, nameplate;
        public bool Valid => frame && background && fill && damageDelay && energy && icon && nameplate
            && barRect.x >= 0 && barRect.y >= 0 && barRect.width > 0 && barRect.height > 0
            && barRect.xMax <= 2172 && barRect.yMax <= 724;
    }
}
