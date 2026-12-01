using ImmortalSect.Core.Ecs;
using ImmortalSect.Core.Events;
using ImmortalSect.Game.Events;

namespace ImmortalSect.Game.Systems
{
    /// <summary>
    /// 新手引导：事件驱动的分步推进。步骤：1 建大殿 → 2 招收 → 3 分派 → 4 生产 → 5 完成任务 → 6 完成。
    /// 表现层订阅 GuideStepEvent 做高亮/箭头；数据驱动引导在后续细化。
    /// </summary>
    public sealed class GuideSystem : IEcsInitSystem, IEcsDestroySystem
    {
        public const int StepBuildDaDian = 1;
        public const int StepRecruit = 2;
        public const int StepAssign = 3;
        public const int StepProduce = 4;
        public const int StepCompleteQuest = 5;
        public const int StepDone = 6;

        public int CurrentStep { get; private set; } = StepBuildDaDian;

        public void Init()
        {
            EventBus.Subscribe<BuildingBuiltEvent>(OnBuildingBuilt);
            EventBus.Subscribe<DiscipleRecruitedEvent>(OnDiscipleRecruited);
            EventBus.Subscribe<DiscipleAssignedEvent>(OnDiscipleAssigned);
            EventBus.Subscribe<ProductionCompletedEvent>(OnProductionCompleted);
            EventBus.Subscribe<QuestCompletedEvent>(OnQuestCompleted);
        }

        public void Destroy()
        {
            EventBus.Unsubscribe<BuildingBuiltEvent>(OnBuildingBuilt);
            EventBus.Unsubscribe<DiscipleRecruitedEvent>(OnDiscipleRecruited);
            EventBus.Unsubscribe<DiscipleAssignedEvent>(OnDiscipleAssigned);
            EventBus.Unsubscribe<ProductionCompletedEvent>(OnProductionCompleted);
            EventBus.Unsubscribe<QuestCompletedEvent>(OnQuestCompleted);
        }

        private void Advance(int step)
        {
            if (CurrentStep >= step) return;
            CurrentStep = step;
            EventBus.Publish(new GuideStepEvent(step));
        }

        private void OnBuildingBuilt(BuildingBuiltEvent evt)
        {
            if (CurrentStep == StepBuildDaDian && evt.BuildingKey == GameConfig.BuildingDaDian)
                Advance(StepRecruit);
        }

        private void OnDiscipleRecruited(DiscipleRecruitedEvent evt)
        {
            if (CurrentStep == StepRecruit)
                Advance(StepAssign);
        }

        private void OnDiscipleAssigned(DiscipleAssignedEvent evt)
        {
            if (CurrentStep == StepAssign)
                Advance(StepProduce);
        }

        private void OnProductionCompleted(ProductionCompletedEvent evt)
        {
            if (CurrentStep == StepProduce && evt.ResourceKey == GameConfig.ResourceLingZhi)
                Advance(StepCompleteQuest);
        }

        private void OnQuestCompleted(QuestCompletedEvent evt)
        {
            if (CurrentStep == StepCompleteQuest)
                Advance(StepDone);
        }
    }
}
