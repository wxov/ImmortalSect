using System;
using System.Collections.Generic;

namespace ImmortalSect.Core.Events
{
    /// <summary>
    /// 事件总线：解耦「系统之间的跨域通知」与「系统 → 表现层刷新」。
    /// 逻辑层（Core/Game）纯 C# 使用；Unity 侧订阅方在 OnEnable/OnDisable 中管理。
    /// </summary>
    public static class EventBus
    {
        private static readonly Dictionary<Type, Delegate> _handlers = new Dictionary<Type, Delegate>();

        public static void Subscribe<T>(Action<T> handler)
        {
            var type = typeof(T);
            _handlers[type] = _handlers.TryGetValue(type, out var d)
                ? Delegate.Combine(d, handler)
                : handler;
        }

        public static void Unsubscribe<T>(Action<T> handler)
        {
            var type = typeof(T);
            if (!_handlers.TryGetValue(type, out var d))
                return;
            d = Delegate.Remove(d, handler);
            if (d == null)
                _handlers.Remove(type);
            else
                _handlers[type] = d;
        }

        public static void Publish<T>(T evt)
        {
            if (_handlers.TryGetValue(typeof(T), out var d) && d is Action<T> action)
                action(evt);
        }

        public static void Clear()
        {
            _handlers.Clear();
        }
    }
}
