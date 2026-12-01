地形块清单（Assets/Resources/Art/Terrain）
========================================
来源：KayKit Medieval Hexagon（免费 CC0），每个模型一个文件夹（<key>/<key>.prefab + 材质 + 贴图）。
地形生成映射见 Presentation/Scene/SectView.cs（BaseTileKey / DecorationKey）。

一、六边形地块（铺满网格的底块）
--------------------------------
| 模型 | 用途 |
| --- | --- |
| hex_grass | 草地（土地/沃土底块） |
| hex_grass_bottom | 草地底部变体 |
| hex_grass_sloped_high / _low | 草地斜坡（高低差衔接） |
| hex_water | 水面（河流/湖泊底块） |
| hex_coast_A ~ E | 海岸（水岸衔接，A~E 不同形状） |
| hex_coast_*_waterless | 无水海岸变体 |
| hex_river_A ~ L | 河流（A~L 不同走向/弯道） |
| hex_river_crossing_A / B | 河流渡口 |
| hex_river_*_waterless | 无水河流变体 |
| hex_road_A ~ M | 道路（A~M 不同走向） |
| hex_road_A_sloped_high / _low | 道路斜坡 |

二、装饰（放在底块上的小模型）
------------------------------
| 模型 | 用途 |
| --- | --- |
| cloud_big / cloud_small | 云朵 |
| hill_single_A ~ C | 单个山丘 |
| hills_A ~ C | 山丘群 |
| hills_*_trees | 带树山丘 |
| mountain_A ~ C | 山（高海拔） |
| mountain_*_grass / *_grass_trees | 带草/树的山 |
| rock_single_A ~ E | 单块岩石 |
| tree_single_A / B / _cut | 单棵树 |
| trees_A / B（cut/large/medium/small） | 树丛 |
| waterlily_A / B | 睡莲（水面装饰） |
| waterplant_A ~ C | 水草（水面装饰） |

三、映射键（terrain-mapping.txt 导入的 6 个，指向上述模型）
-------------------------------------------------------
| 键 | 指向模型 | 用途 |
| --- | --- | --- |
| land | hex_grass | 土地底块 |
| rock | rock_single_A | 岩石装饰 |
| water | hex_water | 水面底块 |
| vein | rock_single_B | 矿脉岩石装饰 |
| wildPlant | tree_single_A | 灵植（树）装饰 |
| ruin | building_destroyed（Buildings 下） | 废墟装饰 |

当前地形生成用法（HexTerrain → 模型）：
  河流 River  → hex_water
  道路 Road   → hex_road_A
  土地 Land/沃土 Fertile → hex_grass
  岩石 Rock   → hex_grass 底 + rock 装饰（高海拔用 mountain_A）
  矿脉 Vein   → hex_grass 底 + vein 装饰
  森林 Forest → hex_grass 底 + trees_A_small 装饰
  野生灵植 WildPlant → hex_grass 底 + wildPlant 装饰
  废墟 Ruin   → hex_grass 底 + ruin 装饰
