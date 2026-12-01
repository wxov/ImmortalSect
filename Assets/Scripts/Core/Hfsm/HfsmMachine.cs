using System;
using System.Collections.Generic;

namespace ImmortalSect.Core.Hfsm
{
    /// <summary>
    /// 层级状态机（HFSM，Hierarchical Finite State Machine）：
    /// - 同一时刻只有一个活动状态（叶子）；父状态承载共享转换，子状态处理细节，避免 N×M 转换爆炸。
    /// - 事件触发（Trigger）：自活动叶子向根冒泡，第一个命中转换生效（子状态优先）。
    /// - 条件转换（Update）：同样自叶子向根逐层检查，命中即切换。
    /// - TransitionTo：显式切换，按「最近公共祖先」退出/进入路径（父状态保持激活）。
    /// 纯 C#（无 UnityEngine），可直接用于角色 AI（战斗→攻击/闪避/格挡）与 UI 状态流。
    /// </summary>
    public sealed class HfsmMachine<TContext>
    {
        private readonly TContext _context;
        private HfsmState<TContext> _active;                              // 活动叶子
        private readonly List<HfsmState<TContext>> _activePath = new List<HfsmState<TContext>>(); // 根 → 叶子

        public HfsmMachine(TContext context)
        {
            _context = context;
        }

        public TContext Context => _context;

        /// <summary>当前活动状态（叶子）。</summary>
        public HfsmState<TContext> Active => _active;

        public bool IsRunning => _active != null;

        /// <summary>活动路径（根 → 叶子），供调试/UI 状态流查询。</summary>
        public IReadOnlyList<HfsmState<TContext>> ActivePath => _activePath;

        /// <summary>从根状态启动：进入其默认子状态链，叶子成为活动状态。</summary>
        public void Start(HfsmState<TContext> root)
        {
            if (root == null)
                throw new ArgumentNullException(nameof(root));
            if (IsRunning)
                Stop();

            var path = new List<HfsmState<TContext>>();
            for (var s = root; s != null; s = s.InitialChild)
                path.Add(s);
            _activePath.AddRange(path);
            _active = path[path.Count - 1];
            for (int i = 0; i < path.Count; i++)
                path[i].Enter(_context);
        }

        /// <summary>停止：从活动叶子一路退出到根。</summary>
        public void Stop()
        {
            if (!IsRunning)
                return;
            for (int i = _activePath.Count - 1; i >= 0; i--)
                _activePath[i].Exit(_context);
            _activePath.Clear();
            _active = null;
        }

        /// <summary>每帧推进：先检查条件转换（叶子 → 根冒泡），再更新活动叶子。</summary>
        public void Update(float deltaTime)
        {
            if (!IsRunning)
                return;

            for (int i = _activePath.Count - 1; i >= 0; i--)
            {
                var transition = _activePath[i].MatchCondition(_context);
                if (transition == null)
                    continue;
                TransitionTo(transition.Target);
                break; // 一次 Update 至多执行一次转换
            }

            _active?.Update(_context, deltaTime);
        }

        /// <summary>事件触发：自活动叶子向根冒泡，命中转换返回 true；无状态处理返回 false。</summary>
        public bool Trigger(int eventId)
        {
            if (!IsRunning)
                return false;

            for (int i = _activePath.Count - 1; i >= 0; i--)
            {
                var transition = _activePath[i].MatchEvent(eventId);
                if (transition == null)
                    continue;
                TransitionTo(transition.Target);
                return true;
            }
            return false;
        }

        /// <summary>
        /// 显式切换：退出「活动叶子 → 公共祖先（不含）」路径，再进入「公共祖先下一层 → 目标叶子」路径。
        /// 目标为复合状态时进入其默认子状态链；目标与当前叶子相同（自转换）时重启该状态。
        /// </summary>
        public void TransitionTo(HfsmState<TContext> target)
        {
            if (target == null)
                throw new ArgumentNullException(nameof(target));

            var targetPath = BuildLeafPath(target);
            int common = 0;
            int max = Math.Min(_activePath.Count, targetPath.Count);
            while (common < max && _activePath[common] == targetPath[common])
                common++;

            // 自转换：退出再进入（重启当前叶子）
            if (common == _activePath.Count && common == targetPath.Count && _active != null)
            {
                _active.Exit(_context);
                _active.Enter(_context);
                return;
            }

            for (int i = _activePath.Count - 1; i >= common; i--)
                _activePath[i].Exit(_context);

            for (int i = common; i < targetPath.Count; i++)
                targetPath[i].Enter(_context);

            _activePath.Clear();
            _activePath.AddRange(targetPath);
            _active = targetPath[targetPath.Count - 1];
        }

        /// <summary>目标状态的完整路径：父链向上到根，再沿默认子状态链向下到叶子。</summary>
        private static List<HfsmState<TContext>> BuildLeafPath(HfsmState<TContext> state)
        {
            var path = new List<HfsmState<TContext>>();
            for (var s = state; s != null; s = s.Parent)
                path.Add(s);
            path.Reverse(); // 根 → state
            for (var s = state.InitialChild; s != null; s = s.InitialChild)
                path.Add(s); // state 的子状态链 → 叶子
            return path;
        }
    }
}
