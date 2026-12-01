namespace ImmortalSect.Core.Ecs
{
    public interface IEcsSystem { }
    public interface IEcsInitSystem : IEcsSystem { void Init(); }
    public interface IEcsRunSystem : IEcsSystem { void Run(); }
    public interface IEcsDestroySystem : IEcsSystem { void Destroy(); }

    /// <summary>
    /// 系统组（LeoEcsLite 薄封装）：按注册顺序执行 Init / Run / Destroy。
    /// 系统通过构造函数注入依赖（World、单例实体等）；本项目的系统接口保持无参风格（与 Leo 的 IEcsSystems 参数差异由适配器抹平）。
    /// </summary>
    public sealed class EcsSystems
    {
        private readonly Leopotam.EcsLite.EcsSystems _systems;

        public EcsSystems(EcsWorld world)
        {
            _systems = new Leopotam.EcsLite.EcsSystems(world.Raw);
        }

        public EcsSystems Add(IEcsSystem system)
        {
            if (system is IEcsInitSystem init)
                _systems.Add(new InitAdapter(init));
            if (system is IEcsRunSystem run)
                _systems.Add(new RunAdapter(run));
            if (system is IEcsDestroySystem destroy)
                _systems.Add(new DestroyAdapter(destroy));
            return this;
        }

        public void Init() => _systems.Init();

        public void Run() => _systems.Run();

        public void Destroy() => _systems.Destroy();

        // ---------------- 适配器：我们的无参接口 ↔ Leo 的 IEcsSystems 参数接口 ----------------

        private sealed class InitAdapter : Leopotam.EcsLite.IEcsInitSystem
        {
            private readonly IEcsInitSystem _target;
            public InitAdapter(IEcsInitSystem target) => _target = target;
            public void Init(Leopotam.EcsLite.IEcsSystems _) => _target.Init();
        }

        private sealed class RunAdapter : Leopotam.EcsLite.IEcsRunSystem
        {
            private readonly IEcsRunSystem _target;
            public RunAdapter(IEcsRunSystem target) => _target = target;
            public void Run(Leopotam.EcsLite.IEcsSystems _) => _target.Run();
        }

        private sealed class DestroyAdapter : Leopotam.EcsLite.IEcsDestroySystem
        {
            private readonly IEcsDestroySystem _target;
            public DestroyAdapter(IEcsDestroySystem target) => _target = target;
            public void Destroy(Leopotam.EcsLite.IEcsSystems _) => _target.Destroy();
        }
    }
}
