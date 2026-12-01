资源分类导出清单
================
来源：DownloadedAssets/Model（Quaternius / KayKit / Kenney 免费 CC0 资源）
规则：按用途分类；格式去重（保留 fbx(unity)/fbx + png 贴图，跳过 gltf/obj/bin/mtl/svg 等重复件）；
      每个模型一个子文件夹，模型 + 材质贴图放在一起。

目录（每个类别下是一个模型一个文件夹，内含 .fbx 与所属 .png 贴图）：
  Buildings/   KayKit Medieval Hexagon 建筑（18 种 × 5 配色变体 blue/green/red/yellow/neutral，含城墙/栅栏/桥/脚手架）
  Characters/  Quaternius 模块化角色（约 50 个，无贴图）+ KayKit 冒险者角色（Barbarian/Knight/Mage/Ranger/Rogue，含各自贴图）
  Props/       KayKit 冒险者武器/盾牌（无贴图）+ Medieval 道具装饰（木桶/木箱/旗帜/帐篷等，含 hexagons_medieval 贴图）
  Terrain/     Medieval 六边形地块（草地/水/海岸/河流/道路）+ 自然装饰（树/石/山/云/水植，含 hexagons_medieval 贴图）
  Animations/  KayKit Rig_Medium 通用动作 + 基础移动（FBX）
  UI/          Kenney UI Pack Adventure（按钮/面板/横幅等 PNG + 精灵图集，平铺不分文件夹）

导入方式（映射表已指向子文件夹路径，直接可用）：
  1) 菜单 ImmortalSect/美术资源/按映射表导入建筑… 选择 building-mapping.txt（18 座）
  2) 菜单 ImmortalSect/美术资源/按映射表导入角色… 选择 character-mapping.txt（disciple/master/beast）
  3) 菜单 ImmortalSect/美术资源/按映射表导入地形… 选择 terrain-mapping.txt（rock/water/vein/wildPlant/ruin/land）
  导入器会随模型自动提取同文件夹贴图并建 URP 材质。

备注：
  1) 建筑含 blue/green/red/yellow 四套同形异色（+neutral 城墙类），映射表已选 red/neutral，其余配色留作备选。
  2) Terrain 的六边形地块（hex_*）是 KayKit 六边形系统专用，与本项目 1×1 米方网格不直接匹配，仅作参考/装饰。
  3) Animations 需配合 KayKit Rig_Medium 骨骼使用；角色动画建议用 Mixamo 重定向到本项目角色。
  4) 中文字体已另下在 DownloadedAssets/Fonts/（霞鹜文楷 Regular/Medium）。
