using System.Collections.Generic;
using ImmortalSect.Core.Ecs;
using ImmortalSect.Core.Events;
using ImmortalSect.Game.Components;
using ImmortalSect.Game.Config;
using ImmortalSect.Game.Events;

namespace ImmortalSect.Game.Systems
{
    /// <summary>
    /// 任务系统：主线任务按序（链式）、日常等任务并行。
    /// 监听生产/建造/招收事件，推进匹配目标的进度；完成时发奖并推进主线链。
    /// </summary>
    public sealed class QuestSystem : IEcsInitSystem, IEcsDestroySystem
    {
        private readonly EcsWorld _world;
        private readonly int _sectEntity;
        private readonly GameConfigData _config;
        private readonly List<QuestInfo> _mainChain = new List<QuestInfo>();
        private readonly List<QuestInfo> _parallel = new List<QuestInfo>();
        private int _chainIndex;
        private int _currentMainQuest;

        public QuestSystem(EcsWorld world, int sectEntity, GameConfigData config)
        {
            _world = world;
            _sectEntity = sectEntity;
            _config = config;
        }

        public void Init()
        {
            foreach (var q in _config.Quests)
            {
                if (q.Type == "main") _mainChain.Add(q);
                else _parallel.Add(q);
            }
            _mainChain.Sort((a, b) => string.CompareOrdinal(a.Key, b.Key));

            foreach (var q in _parallel) CreateQuest(q);
            ActivateNextMain();

            EventBus.Subscribe<ProductionCompletedEvent>(OnProductionCompleted);
            EventBus.Subscribe<BuildingBuiltEvent>(OnBuildingBuilt);
            EventBus.Subscribe<DiscipleRecruitedEvent>(OnDiscipleRecruited);
        }

        public void Destroy()
        {
            EventBus.Unsubscribe<ProductionCompletedEvent>(OnProductionCompleted);
            EventBus.Unsubscribe<BuildingBuiltEvent>(OnBuildingBuilt);
            EventBus.Unsubscribe<DiscipleRecruitedEvent>(OnDiscipleRecruited);
        }

        private int CreateQuest(QuestInfo q)
        {
            int e = _world.NewEntity();
            _world.GetPool<QuestTag>().Add(e);
            _world.GetPool<QuestObjective>().Add(e) = new QuestObjective
            {
                Type = q.ObjectiveType,
                TargetId = q.TargetId,
                Required = q.TargetCount,
                RewardLingShi = q.RewardLingShi,
                Desc = q.Desc,
            };
            _world.GetPool<QuestProgress>().Add(e) = new QuestProgress { Current = 0, Done = false };
            return e;
        }

        private void ActivateNextMain()
        {
            _currentMainQuest = 0;
            if (_chainIndex < _mainChain.Count)
                _currentMainQuest = CreateQuest(_mainChain[_chainIndex]);
        }

        private void Advance(int type, string targetId, int amount)
        {
            var questPool = _world.GetPool<QuestTag>();
            var objPool = _world.GetPool<QuestObjective>();
            var progPool = _world.GetPool<QuestProgress>();

            for (int i = 0; i < questPool.Count; i++)
            {
                int q = questPool.GetEntity(i);
                if (!objPool.Has(q) || !progPool.Has(q))
                    continue;

                var obj = objPool.Get(q);
                if (obj.Type != type)
                    continue;
                if (type != 1 && obj.TargetId != targetId)
                    continue;

                ref var prog = ref progPool.Get(q);
                if (prog.Done)
                    continue;

                prog.Current += amount;
                if (prog.Current < obj.Required)
                    continue;

                prog.Done = true;
                ref var sect = ref _world.GetPool<SectState>().Get(_sectEntity);
                sect.Add(GameConfig.ResourceLingShi, obj.RewardLingShi);
                sect.Reputation += GameConfig.QuestReputationReward;
                EventBus.Publish(new QuestCompletedEvent(q, obj.RewardLingShi));

                if (q == _currentMainQuest)
                {
                    _chainIndex++;
                    ActivateNextMain();
                }
            }
        }

        private void OnProductionCompleted(ProductionCompletedEvent evt) => Advance(0, evt.ResourceKey, evt.Amount);
        private void OnBuildingBuilt(BuildingBuiltEvent evt) => Advance(2, evt.BuildingKey, 1);
        private void OnDiscipleRecruited(DiscipleRecruitedEvent evt) => Advance(1, null, 1);
    }
}
