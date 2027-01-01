#nullable enable

using PVZEngine;

namespace MVZ2Logic.Festivals
{
    /// <summary>
    /// 节日类型。新增节日时在此追加，并补充对应的解锁变量与效果。
    /// </summary>
    public enum FestivalType
    {
        None,
        NewYear,
    }
    /// <summary>
    /// 节日模式：开关状态保存在存档的解锁变量里（由商店的“年货盒子”切换）。
    /// 存档查询涉及 NamespaceID 比较与集合遍历，因此结果缓存在静态字段中，
    /// 只在进入关卡、购买/切换后调用 Refresh() 刷新，游戏中每帧只读缓存。
    /// </summary>
    public static class FestivalHelper
    {
        /// <summary>春节模式开关的解锁变量。</summary>
        public static readonly NamespaceID NEWYEAR_UNLOCK = new NamespaceID("mvz2", "newyear");
        /// <summary>当前生效的节日（缓存值，需 Refresh 后更新）。</summary>
        public static FestivalType Current { get; private set; } = FestivalType.None;
        public static bool IsNewYear => Current == FestivalType.NewYear;
        /// <summary>重新从存档读取节日开关，并更新缓存。</summary>
        public static void Refresh()
        {
            var saves = Global.Saves;
            Current = saves != null && saves.IsUnlocked(NEWYEAR_UNLOCK) ? FestivalType.NewYear : FestivalType.None;
        }
    }
}
