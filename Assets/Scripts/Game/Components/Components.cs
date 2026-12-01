using System.Collections.Generic;

namespace ImmortalSect.Game.Components
{
    public struct DiscipleTag { }

    /// <summary>主角（掌门）标记：单例，战力权重高于弟子。</summary>
    public struct HeroTag { }

    /// <summary>七维属性（纯数据）。</summary>
    public struct AttributeSet
    {
        public int LingLi; // 灵力
        public int LingGen; // 灵根
        public int HunLi;  // 魂力
        public int GenGu;  // 根骨
        public int WuXing; // 悟性
        public int TiPo;   // 体魄
        public int JiYuan; // 机缘

        public int Total => LingLi + LingGen + HunLi + GenGu + WuXing + TiPo + JiYuan;
    }

    /// <summary>潜力等级 0绿 1蓝 2紫 3金 4红 5橙。</summary>
    public struct PotentialLevel { public int Tier; }

    /// <summary>已分派职业（空 = 未分派）。</summary>
    public struct AssignedProfession { public string Key; }

    /// <summary>生产进度。</summary>
    public struct ProductionProgress { public string RecipeId; public float Progress; public float Duration; }

    /// <summary>境界：RealmId 对应境界表 order（1=练气 2=筑基…），Layer=层数（练气九层），Cultivation=修为(0~100)。</summary>
    public struct Realm { public int RealmId; public int Layer; public float Cultivation; }

    /// <summary>寿元（天）。</summary>
    public struct Lifespan { public int Days; public int Max; }

    /// <summary>弟子行为状态：0=待命 1=工作 2=休息。</summary>
    public struct BehaviorState { public int State; }

    /// <summary>精力（工作消耗，休息恢复）。</summary>
    public struct Energy { public int Current; public int Max; }

    public struct BeastTag { }

    /// <summary>灵兽等级（1~5）。</summary>
    public struct BeastLevel { public int Level; }

    /// <summary>灵兽成长进度（0~100）。</summary>
    public struct BeastGrowth { public float Progress; }

    /// <summary>宗门状态（单例组件，挂在单例实体上）：资源库存 + 等级 + 声望。</summary>
    public struct SectState
    {
        public Dictionary<string, int> Resources;
        public int SectLevel;
        public int Reputation;

        public int Get(string key) => Resources != null && Resources.TryGetValue(key, out var v) ? v : 0;

        public void Add(string key, int amount)
        {
            if (Resources == null) Resources = new Dictionary<string, int>();
            int current = Resources.TryGetValue(key, out var v) ? v : 0;
            int next = current + amount;
            Resources[key] = next < 0 ? 0 : next; // 资源不设负值
        }

        public bool TrySpend(string key, int amount)
        {
            if (Get(key) < amount) return false;
            Add(key, -amount);
            return true;
        }
    }

    public struct QuestTag { }

    /// <summary>任务目标：Type 0=资源数量 1=招收人数 2=建筑等级（3出征/4御敌 后续）。</summary>
    public struct QuestObjective { public int Type; public string TargetId; public int Required; public int RewardLingShi; public string Desc; }

    public struct QuestProgress { public int Current; public bool Done; }
}
