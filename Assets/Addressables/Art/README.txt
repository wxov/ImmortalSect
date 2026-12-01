占位美术资源目录（免费 CC0 占位阶段）
====================================

约定：把下载好的 prefab 放进下面子目录并按 key 命名，运行时 SectAssets 会自动加载；
找不到对应资源时，SectView 会回退到彩色方块/胶囊，不影响运行。

目录结构（prefab 放这里，.meta 由 Unity 自动生成）：
  Art/
    Buildings/   建筑模型，命名 = 建筑 key（见下表），如 daDian.prefab
    Characters/  角色模型：disciple.prefab / master.prefab / beast.prefab
    Terrain/     地形模型：rock.prefab / water.prefab / vein.prefab / wildPlant.prefab / ruin.prefab / land.prefab
    Props/       道具模型（暂未接入）：sword / pill / spiritStone / herb 等

建筑 key ↔ 模型名（来自 Data/Config/Building.json）：
  daDian(大殿)  lingQuan(灵泉)  shanMen(山门)  zhangMenDongFu(掌门洞府)
  lianGongFang(练功房)  cangJingGe(藏经阁)  lingTian(灵田)  yaoPu(药圃)
  lianQiFang(炼器坊)  danFang(丹房)  zhenTai(阵台)  fuShi(符室)  shouLan(兽栏)
  kuangDong(矿洞)  huShanDaZhen(护山大阵)  diZiJuSuo(弟子居所)  cangKu(仓库)  yiShiTang(议事堂)

免费占位资源建议（全部 CC0/可商用）：
  - 角色人形 + 动画：Quaternius Modular Characters / KayKit Character Pack + Mixamo 动画
  - 建筑形状：KayKit Dungeon/City/Village，或 Poly Pizza 搜 chinese temple / pagoda / house
  - 地形：Kenney Nature Kit / Quaternius Trees、Rocks
  - 道具：Quaternius Furniture/Weapons，或 Poly Pizza 搜 sword / gem / potion
  - UI：Kenney UI Pack + Game Icons
  - 字体：霞鹜文楷 LXGW WenKai（TMP FontAsset）

官方下载入口（官网，进去点包名 → Download）：
  - Kenney      https://kenney.nl/assets
                → UI Pack / Game Icons / Nature Kit / Interface Sounds
  - Quaternius  https://quaternius.com/packs
                → Ultimate Modular Men / Animals / Trees / Rocks / Furniture
  - KayKit      https://kaylousberg.itch.io
                → Character Pack / Dungeon Remastered / City
  - Poly Pizza  https://poly.pizza
                → 搜 chinese temple / pagoda / house / rock / sword / gem
  - Mixamo(动画) https://www.mixamo.com
                → idle / walk / work / rest（需先上传人形模型自动绑定）
  - 霞鹜文楷(字体) https://github.com/lxgw/LxgwWenKai/releases
                → LXGWWenKai-Regular.ttf / LXGWWenKai-Medium.ttf

导入注意：
  1) 模型 Scale Factor = 1，脚底/底座对齐原点（1 米 = 1 Unity 单位）。
  2) 占位阶段用 URP Lit 或 Unlit 即可，不必做 Toon。
  3) 角色 prefab 若带 Animator + idle/walk 动画，直接替换胶囊即可有行走表现。
  4) 也可用菜单 ImmortalSect/美术资源/一键导入（自动归类）批量导入下载好的资源。
