using System.Collections.Generic;
using ImmortalSect.Core.Ecs;
using ImmortalSect.Core.Events;
using ImmortalSect.Core.Time;
using ImmortalSect.Game.Components;
using ImmortalSect.Game.Config;
using ImmortalSect.Game.Events;
using ImmortalSect.Game.Systems;
using ImmortalSect.Game.Combat;
using ImmortalSect.Game.World;

namespace ImmortalSect.Game
{
    /// <summary>
    /// 游戏状态门面（Facade）：封装 World + 时间 + 系统，提供高层查询/命令入口。
    /// 表现层（UI/Scene）只经它或 EventBus 与 Game 交互。运行期配置由 GameConfigData 注入（数据驱动）。
    /// </summary>
    public sealed class GameState
    {
        public EcsWorld World { get; } = new EcsWorld();
        public TimeManager Time { get; } = new TimeManager();
        public EcsSystems Systems { get; }
        public int SectEntity { get; }
        public GameConfigData Config { get; }
        public WorldMap Map { get; }

        /// <summary>地图种子（新游戏设置选定）。</summary>
        public int Seed { get; }

        /// <summary>难度（normal/hard/hell，新游戏设置选定）。</summary>
        public string Difficulty { get; private set; } = NewGameOptions.DifficultyNormal;
#pragma warning disable 0618 // 方形网格已废弃，仅保留兼容属性
        [System.Obsolete("方形网格已废弃，改用 HexMap。")]
        public GridSystem Grid { get; } = new GridSystem();
#pragma warning restore 0618
        public HexMapSystem HexMap { get; } = new HexMapSystem();

        private readonly DiscipleSystem _discipleSystem;
        private readonly BuildingSystem _buildingSystem;
        private readonly GuideSystem _guideSystem;
        private readonly WorkOrderSystem _workOrderSystem;
        private readonly EventSystem _eventSystem;
        private readonly BeastSystem _beastSystem;
        private readonly EcsPool<SectState> _sectPool;
        private readonly EcsPool<DiscipleTag> _disciplePool;
        private readonly EcsPool<AssignedProfession> _profPool;
        private readonly EcsPool<ProductionProgress> _prodPool;

        public GameState(GameConfigData config = null, int seed = GameConfig.GridSeed)
        {
            Config = config ?? GameConfigData.Defaults();
            Seed = seed;
            Map = new WorldMap(Config);

            // 直接生成世界地图：以种子随机生成一张连续的可玩世界（宗门位于中心 (0,0)，地图全平）。
            // 地块表现层按「相机裁剪 + 对象池」流式生成（见 SectView），因此这里只生成地图数据。
            HexMap.Generate(seed, GameConfig.WorldMapRadius);  // 可玩世界地图：半径 24

            SectEntity = World.NewEntity();
            _sectPool = World.GetPool<SectState>();
            _sectPool.Add(SectEntity) = new SectState
            {
                Resources = new Dictionary<string, int> { [GameConfig.ResourceLingShi] = Config.InitialLingShi },
                SectLevel = 0,
            };

            _disciplePool = World.GetPool<DiscipleTag>();
            _profPool = World.GetPool<AssignedProfession>();
            _prodPool = World.GetPool<ProductionProgress>();

            _discipleSystem = new DiscipleSystem(World);
            _buildingSystem = new BuildingSystem(World, SectEntity, Config, HexMap);
            _guideSystem = new GuideSystem();
            _workOrderSystem = new WorkOrderSystem(World);
            _eventSystem = new EventSystem(World, SectEntity, Config);
            _beastSystem = new BeastSystem(World);
            Systems = new EcsSystems(World)
                .Add(_discipleSystem)
                .Add(_buildingSystem)
                .Add(_workOrderSystem)
                .Add(new RealmSystem(World, Config))
                .Add(new ProductionSystem(World, SectEntity, Config))
                .Add(_beastSystem)
                .Add(new QuestSystem(World, SectEntity, Config))
                .Add(_eventSystem)
                .Add(_guideSystem);
        }

        public void Start()
        {
            Systems.Init(); // QuestSystem.Init() 会创建并激活主线链/日常任务
        }

        public void Tick(float delta)
        {
            Time.Tick(delta);
            Systems.Run();
        }

        // ---- 资源 ----
        public int GetResource(string key) => _sectPool.Get(SectEntity).Get(key);

        public void AddResource(string key, int amount)
        {
            ref var s = ref _sectPool.Get(SectEntity);
            s.Add(key, amount);
        }

        public bool TrySpend(string key, int amount)
        {
            ref var s = ref _sectPool.Get(SectEntity);
            return s.TrySpend(key, amount);
        }

        public int LingShi => GetResource(GameConfig.ResourceLingShi);
        public int LingZhi => GetResource(GameConfig.ResourceLingZhi);
        public int Reputation => _sectPool.Get(SectEntity).Reputation;

        /// <summary>宗门等级 = 已建成建筑数量（建筑越多等级越高，招收人数随等级增加）。</summary>
        public int SectLevel
        {
            get
            {
                int count = 0;
                var bTagPool = World.GetPool<BuildingTag>();
                var bLevelPool = World.GetPool<BuildingLevel>();
                for (int i = 0; i < bTagPool.Count; i++)
                    if (bLevelPool.Get(bTagPool.GetEntity(i)).Level >= 1)
                        count++;
                return count;
            }
        }

        public void TameBeast() => _beastSystem.TameBeast();
        public int BeastCount => World.GetPool<BeastTag>().Count;

        /// <summary>
        /// 应用新游戏开局参数：难度（初始灵石 + 事件间隔缩放）+ 主角（灵根/资质属性）。
        /// 在 Start() 前调用（GameBoot.StartNewGame）。
        /// </summary>
        public void ApplyNewGameOptions(NewGameOptions options)
        {
            if (options == null)
                return;
            Difficulty = options.Difficulty;

            // 难度 → 初始灵石
            ref var sect = ref _sectPool.Get(SectEntity);
            sect.Resources[GameConfig.ResourceLingShi] = NewGameOptions.DifficultyInitialLingShi(options.Difficulty);

            // 难度 → 事件间隔
            _eventSystem.IntervalScale = NewGameOptions.DifficultyEventScale(options.Difficulty);

            SpawnHero(options);
        }

        /// <summary>创建主角（掌门，单例，战力权重高于弟子）。开局由 Boot/Start 调用（默认固定属性）。</summary>
        public void SpawnHero()
        {
            if (World.GetPool<HeroTag>().Count > 0)
                return;
            int e = World.NewEntity();
            World.GetPool<HeroTag>().Add(e);
            World.GetPool<AttributeSet>().Add(e) = new AttributeSet { LingLi = 80, LingGen = 80, HunLi = 60, GenGu = 70, WuXing = 60, TiPo = 70, JiYuan = 50 };
            World.GetPool<Realm>().Add(e) = new Realm { RealmId = 1, Layer = 1, Cultivation = 0f };
            World.GetPool<Lifespan>().Add(e) = new Lifespan { Days = GameConfig.InitialLifespanDays, Max = GameConfig.InitialLifespanDays };
        }

        /// <summary>创建主角并按新游戏选项分配属性（资质区间 + 种子随机）与出身。</summary>
        public void SpawnHero(NewGameOptions options)
        {
            if (World.GetPool<HeroTag>().Count > 0)
                return;
            options = options ?? new NewGameOptions { Seed = Seed };

            var rng = new System.Random(options.Seed);
            (int min, int max) = NewGameOptions.QualityRange(options.Quality);
            int Next() => rng.Next(min, max);

            int e = World.NewEntity();
            World.GetPool<HeroTag>().Add(e);
            World.GetPool<HeroOrigin>().Add(e) = new HeroOrigin
            {
                Element = options.Element,
                Quality = options.Quality,
                Identity = options.Identity,
            };
            World.GetPool<AttributeSet>().Add(e) = new AttributeSet
            {
                LingLi = Next(), LingGen = Next(), HunLi = Next(),
                GenGu = Next(), WuXing = Next(), TiPo = Next(), JiYuan = Next(),
            };
            World.GetPool<Realm>().Add(e) = new Realm { RealmId = 1, Layer = 1, Cultivation = 0f };
            World.GetPool<Lifespan>().Add(e) = new Lifespan { Days = GameConfig.InitialLifespanDays, Max = GameConfig.InitialLifespanDays };
        }

        public int HeroCount => World.GetPool<HeroTag>().Count;

        /// <summary>探索世界地图节点（以主角境界 + 宗门声望为门槛）；秘境/魔域触发战斗，胜利给灵石奖励。</summary>
        public bool ExploreNode(string key)
        {
            int heroRealm = 1;
            var heroPool = World.GetPool<HeroTag>();
            var realmPool = World.GetPool<Realm>();
            for (int i = 0; i < heroPool.Count; i++)
            {
                int e = heroPool.GetEntity(i);
                if (realmPool.Has(e))
                    heroRealm = realmPool.Get(e).RealmId;
            }
            if (!Map.Explore(key, heroRealm, Reputation))
                return false;

            if (Config.WorldNodes.TryGetValue(key, out var node) && (node.Type == "secretRealm" || node.Type == "demonRealm"))
            {
                var result = CombatResolver.Resolve(BuildAllyUnits(), BuildEnemyUnits(node), Config.Combat);
                if (result.AllyWin)
                    AddResource(GameConfig.ResourceLingShi, 50 + node.Tier * 30);
            }
            return true;
        }

        /// <summary>组建我方战斗单位（主角 + 前 5 名弟子）。</summary>
        public List<CombatUnit> BuildAllyUnits()
        {
            var units = new List<CombatUnit>();
            var realmPool = World.GetPool<Realm>();
            var heroPool = World.GetPool<HeroTag>();
            var originPool = World.GetPool<HeroOrigin>();
            for (int i = 0; i < heroPool.Count; i++)
            {
                int e = heroPool.GetEntity(i);
                var realm = realmPool.Get(e);
                string element = originPool.Has(e) ? originPool.Get(e).Element : "metal";
                units.Add(new CombatUnit { Name = "掌门", Attack = 20 + realm.RealmId * 5, Defense = 5 + realm.Layer, Hp = 100 + realm.RealmId * 20, MaxHp = 100 + realm.RealmId * 20, Speed = 10, Element = element, Formation = 0 });
            }
            for (int i = 0; i < DiscipleCount && i < 5; i++)
            {
                int e = GetDisciple(i);
                var realm = realmPool.Get(e);
                units.Add(new CombatUnit { Name = "弟子#" + e, Attack = 10 + realm.RealmId * 3, Defense = 2 + realm.Layer, Hp = 60 + realm.RealmId * 10, MaxHp = 60 + realm.RealmId * 10, Speed = 8, Element = "wood", Formation = 1 });
            }
            return units;
        }

        private static List<CombatUnit> BuildEnemyUnits(WorldNodeInfo node)
        {
            int tier = node.Tier < 1 ? 1 : node.Tier;
            return new List<CombatUnit>
            {
                new CombatUnit { Name = node.Type + "守卫", Attack = 8 + tier * 5, Defense = tier * 2, Hp = 40 + tier * 25, MaxHp = 40 + tier * 25, Speed = 6, Element = "fire", Formation = 0 },
            };
        }

        /// <summary>宗门战力 = 弟子(境界×10+层×2) + 主角(境界×20+层×2) + 灵兽(等级×10) + 护山大阵(×50/级)。</summary>
        public int SectCombatPower
        {
            get
            {
                int power = 0;
                var heroPool = World.GetPool<HeroTag>();
                var realmPool = World.GetPool<Realm>();
                for (int i = 0; i < realmPool.Count; i++)
                {
                    int e = realmPool.GetEntity(i);
                    var realm = realmPool.Get(e);
                    int perRealm = heroPool.Has(e) ? GameConfig.PowerPerHeroRealm : GameConfig.PowerPerRealm;
                    power += realm.RealmId * perRealm + realm.Layer * GameConfig.PowerPerLayer;
                }
                var beastPool = World.GetPool<BeastLevel>();
                for (int i = 0; i < beastPool.Count; i++)
                    power += beastPool.GetRaw(i).Level * GameConfig.PowerPerBeastLevel;
                power += GetBuildingLevel(GameConfig.BuildingHuShanDaZhen) * GameConfig.PowerPerArray;
                return power;
            }
        }

        // ---- 建筑 / 开荒 ----
        public bool Build(string buildingKey) => _buildingSystem.StartBuild(buildingKey) != 0;

        public bool Upgrade(string buildingKey) => _buildingSystem.StartUpgrade(buildingKey) != 0;

        public int GetBuildingLevel(string buildingKey)
        {
            int e = _buildingSystem.FindBuilding(buildingKey);
            if (e == 0) return 0;
            return World.GetPool<BuildingLevel>().Get(e).Level;
        }

        public bool HasBuildingBuilt(string buildingKey) => GetBuildingLevel(buildingKey) >= 1;

        /// <summary>建筑实体 id（0 = 不存在）。</summary>
        public int GetBuildingEntity(string buildingKey) => _buildingSystem.FindBuilding(buildingKey);

        /// <summary>建筑工位上限（容量 = 每级容量 × 等级）。</summary>
        public int GetBuildingCapacity(string buildingKey)
        {
            int e = _buildingSystem.FindBuilding(buildingKey);
            if (e == 0) return 0;
            return World.GetPool<Capacity>().Get(e).Max;
        }

        /// <summary>已分派到某职业的弟子数。</summary>
        public int GetAssignedProfessionCount(string professionKey)
        {
            int count = 0;
            for (int i = 0; i < _profPool.Count; i++)
                if (_profPool.GetRaw(i).Key == professionKey)
                    count++;
            return count;
        }

        /// <summary>能否再分派弟子到某职业（受对应建筑工位上限约束）。</summary>
        public bool CanAssignProfession(string professionKey)
        {
            if (!Config.Professions.TryGetValue(professionKey, out var profession))
                return true;
            int e = _buildingSystem.FindBuilding(profession.Building);
            if (e == 0) return false; // 未建对应建筑
            int capacity = World.GetPool<Capacity>().Get(e).Max;
            if (capacity <= 0) return false;
            return GetAssignedProfessionCount(professionKey) < capacity;
        }

#pragma warning disable 0618 // 以下方形网格 API 已废弃，仅保留兼容桩

        [System.Obsolete("方形建造已废弃，改用 BuildHexAt(buildingKey, HexPos)。")]
        public bool BuildAt(string buildingKey, int x, int z) => false;

        [System.Obsolete("方形坐标已废弃，改用 TryGetHexBuildingPos。")]
        public GridPos GetBuildingPos(string buildingKey)
        {
            if (TryGetHexBuildingPos(buildingKey, out var p))
                return new GridPos(p.Q, p.R);
            return new GridPos(-1, -1);
        }

        [System.Obsolete("方形地块判断已废弃，改用 CanBuildHex。")]
        public bool CanBuildAt(string buildingKey, int x, int z) => false;

        [System.Obsolete("方形地块查询已废弃，改用 GetHexTile。")]
        public GridTile GetTile(int x, int z) => default;

        [System.Obsolete("方形开垦已废弃，改用 ReclaimHex。")]
        public bool ReclaimTile(int x, int z) => false;

        [System.Obsolete("方形清理已废弃，改用 ClearHex。")]
        public bool ClearTile(int x, int z) => false;

        [System.Obsolete("方形挖掘已废弃，改用 DigHex。")]
        public bool DigTile(int x, int z) => false;

#pragma warning restore 0618

        // ---- 六边形地图（宗门小世界）----

        public bool CanBuildHex(string buildingKey, HexPos pos)
        {
            return Config.Buildings.TryGetValue(buildingKey, out var info) && HexMap.CanBuildAt(pos, info.Verb, buildingKey);
        }

        public HexTile GetHexTile(HexPos pos) => HexMap.GetTile(pos);

        public bool ReclaimHex(HexPos pos) => HexMap.Reclaim(pos);

        /// <summary>清理六边形地块（废墟/灵植/森林 → 土地）。</summary>
        public bool ClearHex(HexPos pos)
        {
            if (!HexMap.Clear(pos, out var key, out var amount)) return false;
            if (amount > 0 && key != null) AddResource(key, amount);
            return true;
        }

        /// <summary>挖掘六边形地块（岩石/矿脉 → 土地）。</summary>
        public bool DigHex(HexPos pos)
        {
            if (!HexMap.Dig(pos, out var key, out var amount)) return false;
            if (amount > 0 && key != null) AddResource(key, amount);
            return true;
        }

        /// <summary>在六边形地块建造（灵田/药圃需沃土）。</summary>
        public bool BuildHexAt(string buildingKey, HexPos pos)
            => _buildingSystem.StartBuildAt(buildingKey, pos) != 0;

        /// <summary>建筑六边形坐标（未找到返回 false，pos 为无效哨兵）。</summary>
        public bool TryGetHexBuildingPos(string buildingKey, out HexPos pos)
        {
            var tagPool = World.GetPool<BuildingTag>();
            var typePool = World.GetPool<BuildingType>();
            var posPool = World.GetPool<HexPos>();
            for (int i = 0; i < tagPool.Count; i++)
            {
                int e = tagPool.GetEntity(i);
                if (typePool.Get(e).Key == buildingKey && posPool.Has(e))
                {
                    pos = posPool.Get(e);
                    return true;
                }
            }
            pos = new HexPos(int.MinValue, int.MinValue);
            return false;
        }

        /// <summary>建筑六边形坐标；未找到返回无效哨兵值（建议改用 TryGet 版本）。</summary>
        public HexPos GetHexBuildingPos(string buildingKey)
        {
            TryGetHexBuildingPos(buildingKey, out var pos);
            return pos;
        }

        /// <summary>已建成建筑键列表（表现层轮询用）。</summary>
        public List<string> BuiltBuildingKeys
        {
            get
            {
                var keys = new List<string>();
                var bTagPool = World.GetPool<BuildingTag>();
                var bTypePool = World.GetPool<BuildingType>();
                var bLevelPool = World.GetPool<BuildingLevel>();
                for (int i = 0; i < bTagPool.Count; i++)
                {
                    int e = bTagPool.GetEntity(i);
                    if (bLevelPool.Get(e).Level >= 1)
                        keys.Add(bTypePool.Get(e).Key);
                }
                return keys;
            }
        }

        /// <summary>招收解锁：修复大殿 + 重建山门。</summary>
        public bool CanRecruit =>
            HasBuildingBuilt(GameConfig.BuildingDaDian) && HasBuildingBuilt(GameConfig.BuildingShanMen);

        // ---- 招收 ----
        public bool RecruitWave()
        {
            if (!CanRecruit) return false;
            _discipleSystem.RecruitWave(Config.RecruitWaveCount + SectLevel);
            return true;
        }

        public void RecruitWave(int count) => _discipleSystem.RecruitWave(count);

        public int DiscipleCount => _disciplePool.Count;
        public int GetDisciple(int index) => _disciplePool.GetEntity(index);

        /// <summary>弟子信息（表现层轮询用，多行文本）。</summary>
        public string GetDisciplesInfo()
        {
            var sb = new System.Text.StringBuilder();
            var attrPool = World.GetPool<AttributeSet>();
            var potPool = World.GetPool<PotentialLevel>();
            var realmPool = World.GetPool<Realm>();
            var lifePool = World.GetPool<Lifespan>();
            for (int i = 0; i < _disciplePool.Count; i++)
            {
                int e = _disciplePool.GetEntity(i);
                var a = attrPool.Get(e);
                var realm = realmPool.Get(e);
                var life = lifePool.Get(e);
                sb.AppendLine($"#{i + 1} 潜力{potPool.Get(e).Tier} 职业{_profPool.Get(e).Key} 境界{realm.RealmId}-{realm.Layer} 寿元{life.Days}");
                sb.AppendLine($"   灵{a.LingLi} 根{a.LingGen} 魂{a.HunLi} 骨{a.GenGu} 悟{a.WuXing} 体{a.TiPo} 缘{a.JiYuan}");
            }
            return sb.ToString();
        }

        public void AssignProfession(int discipleId, string professionKey)
        {
            ref var p = ref _profPool.Get(discipleId);
            p.Key = professionKey;
            EventBus.Publish(new DiscipleAssignedEvent(discipleId, professionKey));
        }

        public int GuideStep => _guideSystem.CurrentStep;
        public int EventsTriggered => _eventSystem.TriggeredCount;

        // ---- 工作订单 ----
        public int AddOrder(string type, string targetId, int priority, float work)
            => _workOrderSystem.AddOrder(type, targetId, priority, work);

        public int AddOrder(string type, string targetId, int priority, float work, HexPos pos)
            => _workOrderSystem.AddOrder(type, targetId, priority, work, pos);

        /// <summary>查询某弟子当前被分配的工地坐标（表现层驱动寻路用）。</summary>
        public bool TryGetDiscipleWorkTarget(int discipleId, out HexPos pos)
            => _workOrderSystem.TryGetAssignedTarget(discipleId, out pos);

        public int PendingOrders => _workOrderSystem.PendingCount;
        public int CompletedOrders => _workOrderSystem.CompletedCount;
        public System.Collections.Generic.IReadOnlyList<string> CompletedOrderTargets => _workOrderSystem.CompletedTargets;

        /// <summary>开始生产（按配方）。需已建成该职业对应建筑。成功返回 true。</summary>
        public bool StartProduction(int discipleId, string recipeKey)
        {
            if (!Config.Recipes.TryGetValue(recipeKey, out var recipe))
                return false;
            if (Config.Professions.TryGetValue(recipe.Profession, out var profession)
                && !HasBuildingBuilt(profession.Building))
                return false; // 需要对应建筑
            _prodPool.Add(discipleId) = new ProductionProgress { RecipeId = recipeKey, Progress = 0f, Duration = recipe.Time };
            return true;
        }
    }
}
