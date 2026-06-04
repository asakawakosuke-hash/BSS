using System;

namespace VisionSystem
{
    /// <summary>
    /// 視界が向く方向をビットで組み合わせる
    /// 例: Up | Right → 上と右に視界を持つ
    /// </summary>
    [Flags]
    public enum DirectionFlags
    {
        None = 0,
        Up = 1 << 0,
        Down = 1 << 1,
        Left = 1 << 2,
        Right = 1 << 3,
        All = Up | Down | Left | Right
    }
}