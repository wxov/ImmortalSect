using System;

namespace ImmortalSect.Core.Hfsm
{
    /// <summary>
    /// HFSM 转换：事件驱动（EventId ≥ 0）或条件驱动（Condition）。
    /// 一个转换只有一个去向；事件/条件命中后由状态机执行状态切换。
    /// </summary>
    public sealed class HfsmTransition<TContext>
    {
        /// <summary>条件转换的事件 id 哨兵（表示本转换不是事件驱动）。</summary>
        public const int EventNone = -1;

        internal HfsmTransition(int eventId, Func<TContext, bool> condition, HfsmState<TContext> target)
        {
            EventId = eventId;
            Condition = condition;
            Target = target ?? throw new ArgumentNullException(nameof(target));
        }

        public int EventId { get; }
        public Func<TContext, bool> Condition { get; }
        public HfsmState<TContext> Target { get; }

        public bool IsEvent => EventId != EventNone;
        public bool IsCondition => Condition != null;
    }
}
