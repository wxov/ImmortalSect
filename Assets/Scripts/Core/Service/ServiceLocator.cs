using System;
using System.Collections.Generic;

namespace ImmortalSect.Core.Service
{
    /// <summary>
    /// 服务定位器：访问 GameState / ConfigManager / ResourceManager / UIManager 等跨层服务。
    /// </summary>
    public static class ServiceLocator
    {
        private static readonly Dictionary<Type, object> _services = new Dictionary<Type, object>();

        public static void Register<T>(T service)
        {
            _services[typeof(T)] = service;
        }

        public static T Get<T>()
        {
            return (T)_services[typeof(T)];
        }

        public static bool TryGet<T>(out T service)
        {
            if (_services.TryGetValue(typeof(T), out var obj))
            {
                service = (T)obj;
                return true;
            }
            service = default;
            return false;
        }

        public static void Clear()
        {
            _services.Clear();
        }
    }
}
