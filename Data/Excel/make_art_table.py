# -*- coding: utf-8 -*-
"""生成美术资产配置表 9501_ArtAsset_美术资产表.xlsx（枚举 Assets/Resources/Art 下所有 prefab）。

表格式与 make_tables.py / 配置说明.md 一致：
  第1行：字段说明（中文，不导出）
  第2行：字段名（英文 camelCase）
  第3行：字段类型
  第4行：数据环境（# = 该列不导出）
  第5行起：数据

id 编码：数据 id（8 位）= 表 id（4 位）+ 分类 id（1 位）+ 条目 id（3 位）
  分类 id：1=建筑 2=角色 3=地形 4=道具
  示例：95011001 = 表9501 · 分类1(建筑) · 条目001

运行：python make_art_table.py
"""
import os

import openpyxl

PROJECT_ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
ART_DIR = os.path.join(PROJECT_ROOT, 'Assets', 'Resources', 'Art')
OUT_DIR = os.path.dirname(os.path.abspath(__file__))

TABLE_ID = 9501
FILENAME = '9501_ArtAsset_美术资产表.xlsx'

# (目录名, 分类id, 英文code)
CATEGORIES = [
    ('Buildings', 1, 'building'),
    ('Characters', 2, 'character'),
    ('Terrain', 3, 'terrain'),
    ('Props', 4, 'prop'),
]

BUILDING_NAMES = {
    'daDian': '大殿', 'lingQuan': '灵泉', 'shanMen': '山门', 'zhangMenDongFu': '掌门洞府',
    'lianGongFang': '练功房', 'cangJingGe': '藏经阁', 'lingTian': '灵田', 'yaoPu': '药圃',
    'lianQiFang': '炼器坊', 'danFang': '丹房', 'zhenTai': '阵台', 'fuShi': '符室',
    'shouLan': '兽栏', 'kuangDong': '矿洞', 'huShanDaZhen': '护山大阵', 'diZiJuSuo': '弟子居所',
    'cangKu': '仓库', 'yiShiTang': '议事堂',
}


def desc(category_dir, key):
    if category_dir == 'Buildings':
        if key in BUILDING_NAMES:
            return '建筑：' + BUILDING_NAMES[key]
        return '建筑（占位）：' + key
    if category_dir == 'Characters':
        return {'disciple': '角色：弟子', 'master': '角色：掌门', 'beast': '角色：灵兽'}.get(key, '角色：' + key)
    if category_dir == 'Terrain':
        if key.startswith('hex_grass'):
            return '地形：草地'
        if key in ('hex_water', 'water'):
            return '地形：水面'
        if key.startswith('hex_river'):
            return '地形：河流'
        if key.startswith('hex_road'):
            return '地形：道路'
        if key.startswith('hex_coast'):
            return '地形：海岸'
        if key.startswith('rock') or key == 'vein':
            return '地形：岩石/矿脉'
        if key.startswith('mountain'):
            return '地形：山'
        if key.startswith('hill') or key.startswith('hills'):
            return '地形：山丘'
        if key.startswith('tree') or key.startswith('trees') or key == 'wildPlant':
            return '地形：树/灵植'
        if key.startswith('cloud'):
            return '地形：云'
        if key.startswith('waterlily') or key.startswith('waterplant'):
            return '地形：水生植物'
        if key == 'land':
            return '地形：土地'
        if key == 'ruin':
            return '地形：废墟'
        return '地形：' + key
    return '道具：' + key


def build():
    fields = [
        ('编号', 'id', 'int', ''),
        ('路径', 'path', 'string', ''),
        ('分类', 'category', 'string', ''),
        ('用处说明（不导出）', 'desc', 'string', '#'),
    ]
    wb = openpyxl.Workbook()
    ws = wb.active
    ws.title = 'data'
    ws.append([f[0] for f in fields])
    ws.append([f[1] for f in fields])
    ws.append([f[2] for f in fields])
    ws.append([f[3] for f in fields])

    count = 0
    for category_dir, category_id, category_code in CATEGORIES:
        base = os.path.join(ART_DIR, category_dir)
        if not os.path.isdir(base):
            continue
        seq = 0
        for key in sorted(os.listdir(base)):
            if not os.path.isfile(os.path.join(base, key, key + '.prefab')):
                continue
            seq += 1
            data_id = TABLE_ID * 10000 + category_id * 1000 + seq
            path = '%s/%s/%s.prefab' % (category_dir, key, key)
            ws.append([data_id, path, category_code, desc(category_dir, key)])
            count += 1

    out = os.path.join(OUT_DIR, FILENAME)
    wb.save(out)
    print('生成 %s（%d 条）' % (FILENAME, count))


if __name__ == '__main__':
    build()
