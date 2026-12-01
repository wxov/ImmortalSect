using System;
using System.Collections.Generic;

namespace ImmortalSect.Core.Hfsm
{
    /// <summary>
    /// HFSM 状态（可嵌套）：Enter / Exit / Update 生命周期 + 子状态 + 事件/条件转换。
    /// 父状态承载「共享转换」（所有子状态都适用的规则），子状态处理细节；
    /// 事件与条件均「自活动叶子向根冒泡」，子状态优先命中。
    /// </summary>
    public abstract class HfsmState<TContext>
    {
        private readonly List<HfsmState<TContext>> _children = new List<HfsmState<TContext>>();
        private readonly List<HfsmTransition<TContext>> _transitions = new List<HfsmTransition<TContext>>();

        protected HfsmState(string name)
        {
            Name = string.IsNullOrEmpty(name) ? GetType().Name : name;
        }

        public string Name { get; }

        public HfsmState<TContext> Parent { get; internal set; }

        public IReadOnlyList<HfsmState<TContext>> Children => _children;

        public IReadOnlyList<HfsmTransition<TContext>> Transitions => _transitions;

        /// <summary>默认进入的子状态（第一个注册的子状态）；叶子状态为 null。</summary>
        public HfsmState<TContext> InitialChild { get; private set; }

        public bool IsLeaf => _children.Count == 0;

        /// <summary>注册子状态；第一个子状态自动成为默认子状态。</summary>
        public HfsmState<TContext> AddChild(HfsmState<TContext> child)
        {
            if (child == null)
                throw new ArgumentNullException(nameof(child));
            if (child.Parent != null)
                throw new InvalidOperationException($"状态 {child.Name} 已属于 {child.Parent.Name}，不能重复挂载");
            child.Parent = this;
            _children.Add(child);
            if (InitialChild == null)
                InitialChild = child;
            return child;
        }

        /// <summary>事件转换：收到该事件时切到目标状态（未命中则向父状态冒泡）。</summary>
        public HfsmTransition<TContext> AddTransition(int eventId, HfsmState<TContext> target)
            => AddTransition(new HfsmTransition<TContext>(eventId, null, target));

        /// <summary>条件转换：每帧 Update 检查，条件满足即切到目标状态（同样自叶子向根冒泡）。</summary>
        public HfsmTransition<TContext> AddTransition(Func<TContext, bool> condition, HfsmState<TContext> target)
            => AddTransition(new HfsmTransition<TContext>(HfsmTransition<TContext>.EventNone, condition, target));

        private HfsmTransition<TContext> AddTransition(HfsmTransition<TContext> transition)
        {
            if (transition == null)
                throw new ArgumentNullException(nameof(transition));
            _transitions.Add(transition);
            return transition;
        }

        // ---- 生命周期（状态机驱动，业务重写下面的虚方法） ----

        protected virtual void OnEnter(TContext context) { }
        protected virtual void OnExit(TContext context) { }
        protected virtual void OnUpdate(TContext context, float deltaTime) { }

        internal void Enter(TContext context) => OnEnter(context);
        internal void Exit(TContext context) => OnExit(context);
        internal void Update(TContext context, float deltaTime) => OnUpdate(context, deltaTime);

        /// <summary>本状态（不含子状态）是否注册了某事件。</summary>
        internal HfsmTransition<TContext> MatchEvent(int eventId)
        {
            for (int i = 0; i < _transitions.Count; i++)
                if (_transitions[i].EventId == eventId)
                    return _transitions[i];
            return null;
        }

        /// <summary>本状态（不含子状态）是否有满足的条件转换。</summary>
        internal HfsmTransition<TContext> MatchCondition(TContext context)
        {
            for (int i = 0; i < _transitions.Count; i++)
            {
                var transition = _transitions[i];
                if (transition.IsCondition && transition.Condition(context))
                    return transition;
            }
            return null;
        }
    }
}
