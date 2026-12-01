namespace ImmortalSect.Presentation.Scene
{
    /// <summary>可建造建筑清单（顺序与 Data/Config/Building.json 一致，运行时/编辑器共用）。</summary>
    public static class BuildCatalog
    {
        public struct Entry
        {
            public readonly string Key;
            public readonly string Name;
            public Entry(string key, string name) { Key = key; Name = name; }
        }

        public static readonly Entry[] Buildings =
        {
            new Entry("daDian", "大殿"),
            new Entry("lingQuan", "灵泉"),
            new Entry("shanMen", "山门"),
            new Entry("zhangMenDongFu", "掌门洞府"),
            new Entry("lianGongFang", "练功房"),
            new Entry("cangJingGe", "藏经阁"),
            new Entry("lingTian", "灵田"),
            new Entry("yaoPu", "药圃"),
            new Entry("lianQiFang", "炼器坊"),
            new Entry("danFang", "丹房"),
            new Entry("zhenTai", "阵台"),
            new Entry("fuShi", "符室"),
            new Entry("shouLan", "兽栏"),
            new Entry("kuangDong", "矿洞"),
            new Entry("huShanDaZhen", "护山大阵"),
            new Entry("diZiJuSuo", "弟子居所"),
            new Entry("cangKu", "仓库"),
            new Entry("yiShiTang", "议事堂"),
        };

        public static int Count => Buildings.Length;
        public static string Key(int i) => Buildings[i].Key;
        public static string Name(int i) => Buildings[i].Name;
    }
}
