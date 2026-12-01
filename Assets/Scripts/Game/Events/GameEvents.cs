namespace ImmortalSect.Game.Events
{
    public readonly struct DiscipleRecruitedEvent
    {
        public readonly int DiscipleId;
        public DiscipleRecruitedEvent(int discipleId) { DiscipleId = discipleId; }
    }

    public readonly struct ProductionCompletedEvent
    {
        public readonly string ResourceKey;
        public readonly int Amount;
        public ProductionCompletedEvent(string resourceKey, int amount) { ResourceKey = resourceKey; Amount = amount; }
    }

    public readonly struct QuestCompletedEvent
    {
        public readonly int QuestId;
        public readonly int RewardLingShi;
        public QuestCompletedEvent(int questId, int rewardLingShi) { QuestId = questId; RewardLingShi = rewardLingShi; }
    }

    public readonly struct BuildingBuiltEvent
    {
        public readonly int BuildingId;
        public readonly string BuildingKey;
        public BuildingBuiltEvent(int buildingId, string buildingKey) { BuildingId = buildingId; BuildingKey = buildingKey; }
    }

    public readonly struct BreakthroughEvent
    {
        public readonly int DiscipleId;
        public readonly int RealmId;
        public readonly int Layer;
        public BreakthroughEvent(int discipleId, int realmId, int layer) { DiscipleId = discipleId; RealmId = realmId; Layer = layer; }
    }

    public readonly struct DiscipleDeathEvent
    {
        public readonly int DiscipleId;
        public DiscipleDeathEvent(int discipleId) { DiscipleId = discipleId; }
    }

    public readonly struct DiscipleAssignedEvent
    {
        public readonly int DiscipleId;
        public readonly string Profession;
        public DiscipleAssignedEvent(int discipleId, string profession) { DiscipleId = discipleId; Profession = profession; }
    }

    public readonly struct GuideStepEvent
    {
        public readonly int Step;
        public GuideStepEvent(int step) { Step = step; }
    }

    public readonly struct WorkOrderCompletedEvent
    {
        public readonly int OrderId;
        public readonly string Type;
        public readonly string TargetId;
        public WorkOrderCompletedEvent(int orderId, string type, string targetId) { OrderId = orderId; Type = type; TargetId = targetId; }
    }

    public readonly struct EventTriggeredEvent
    {
        public readonly string Key;
        public readonly string Name;
        public EventTriggeredEvent(string key, string name) { Key = key; Name = name; }
    }

    public readonly struct TileChangedEvent
    {
        public readonly int X;
        public readonly int Z;
        public TileChangedEvent(int x, int z) { X = x; Z = z; }
    }
}
