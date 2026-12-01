# -*- coding: utf-8 -*-
"""生成示例配置表（Data/Excel/*.xlsx）。

表格式（第 1 个工作表）：
  第1行：字段说明
  第2行：字段名
  第3行：字段类型（int / float / string / bool / array / array<int> / array<float>）
  第4行：数据环境（c=客户端 s=服务端 空=双端）
  第5行起：数据；普通表首列 id(int)，多语言表首列 key(string)

id 编码规则：
  表 id（4 位）= 功能 id（3 位）+ 功能内表排序（1 位）
  数据 id（8 位）= 表 id（4 位）+ 数据条数（4 位，从 1 起）

多语言：
  - 展示文本字段（name / desc / tipText）**直接填写** `{表id}_{表名}_{表字段名}_{数据id}` 形式的 key；
  - 同时生成 9901_Localization_多语言表.xlsx（首列 key，无 int id，remark 不导出）。
  - 三语文案定义见 localization_data.py。

导出规则：
  - 第 4 行数据环境为 `#` 的列不导出（说明 / 备注列）；
  - 导出的数据只允许英文 / 数字 / 布尔 / 英文数组，不允许中文（9901 多语言表除外）。

运行：python make_tables.py
测试写到临时目录：IMMORTALSECT_EXCEL_OUT=<dir> python make_tables.py
"""
import os

import openpyxl

from localization_data import (
    LOCALIZABLE_FIELDS,
    LOCALIZATION_FILE,
    LocalizationBuilder,
    row_natural_key,
    table_key_of,
)

OUT_DIR = os.environ.get('IMMORTALSECT_EXCEL_OUT', os.path.dirname(os.path.abspath(__file__)))
BUILDER = LocalizationBuilder()


def build(table_id, filename, fields, rows):
    # fields: [(desc, name, type, env), ...]，首元素必须是 ('编号','id','int','')；env='#' 表示不导出
    table_key = table_key_of(filename)
    header = [
        [f[0] for f in fields],
        [f[1] for f in fields],
        [f[2] for f in fields],
        [f[3] for f in fields],
    ]
    wb = openpyxl.Workbook()
    ws = wb.active
    ws.title = 'data'
    for h in header:
        ws.append(h)
    for seq, r in enumerate(rows, 1):
        rec = {'id': table_id * 10000 + seq}
        rec.update(r)
        natural_key = row_natural_key(rec)
        for field in LOCALIZABLE_FIELDS.get(table_key, ()):
            # 源文本用于 zhCN；写回单元格的是多语言 key（英文）
            rec[field] = BUILDER.add(
                table_id, table_key, field, rec['id'], rec.get(field), natural_key)
        ws.append([rec.get(f[1]) for f in fields])
    path = os.path.join(OUT_DIR, filename)
    wb.save(path)
    print('生成', filename)


def build_localization():
    BUILDER.add_global()
    path = os.path.join(OUT_DIR, LOCALIZATION_FILE)
    count = BUILDER.write(path)
    print('生成 %s（%d 条）' % (LOCALIZATION_FILE, count))


ID = ('编号', 'id', 'int', '')

# ---- 1001 全局表（功能 100）----
build(1001, '1001_Global_全局表.xlsx',
    [ID, ('参数键', 'key', 'string', ''), ('参数值', 'value', 'string', ''),
     ('值类型', 'valueType', 'string', ''), ('说明（不导出）', 'desc', 'string', '#')],
    [
        {'key': 'recruitCycleSeasons', 'value': '1', 'valueType': 'int', 'desc': '招收周期(季)'},
        {'key': 'recruitWaveCount', 'value': '3', 'valueType': 'int', 'desc': '每波招收人数'},
        {'key': 'recruitAttrMin', 'value': '2', 'valueType': 'int', 'desc': '弟子属性数量下限'},
        {'key': 'recruitAttrMax', 'value': '4', 'valueType': 'int', 'desc': '弟子属性数量上限'},
        {'key': 'daysPerSeason', 'value': '90', 'valueType': 'int', 'desc': '每季天数'},
        {'key': 'seasonsPerYear', 'value': '4', 'valueType': 'int', 'desc': '每年季数'},
        {'key': 'magicTideFirstYear', 'value': '2', 'valueType': 'int', 'desc': '首次魔潮年份'},
        {'key': 'magicTideStrengthGrowth', 'value': '0.2', 'valueType': 'float', 'desc': '魔潮强度年增'},
        {'key': 'counterBonusMin', 'value': '1.3', 'valueType': 'float', 'desc': '五行克制伤害下限'},
        {'key': 'counterBonusMax', 'value': '1.5', 'valueType': 'float', 'desc': '五行克制伤害上限'},
        {'key': 'counteredBonus', 'value': '0.7', 'valueType': 'float', 'desc': '被克制伤害倍率'},
        {'key': 'sectMaxDiscipleBase', 'value': '12', 'valueType': 'int', 'desc': '初期宗门弟子上限'},
    ])

# ---- 2001 属性表（功能 200 弟子）----
build(2001, '2001_Attribute_属性表.xlsx',
    [ID, ('属性键', 'key', 'string', ''), ('属性名', 'name', 'string', ''), ('说明（不导出）', 'desc', 'string', '#')],
    [
        {'key': 'lingLi', 'name': '灵力', 'desc': '修炼/施法基础'},
        {'key': 'lingGen', 'name': '灵根', 'desc': '五行/变异'},
        {'key': 'hunLi', 'name': '魂力', 'desc': '神识强度'},
        {'key': 'genGu', 'name': '根骨', 'desc': '身体底子'},
        {'key': 'wuXing', 'name': '悟性', 'desc': '学习领悟'},
        {'key': 'tiPo', 'name': '体魄', 'desc': '攻防体力'},
        {'key': 'jiYuan', 'name': '机缘', 'desc': '气运'},
    ])

# ---- 3001 职业表（功能 300 生产）----
build(3001, '3001_Profession_职业表.xlsx',
    [ID, ('职业键', 'key', 'string', ''), ('职业名', 'name', 'string', ''),
     ('解锁宗门等级', 'unlockLevel', 'int', ''), ('绑定建筑', 'building', 'string', ''),
     ('主需求属性', 'mainAttr', 'array', ''), ('说明（不导出）', 'desc', 'string', '#')],
    [
        {'key': 'zhongZhi', 'name': '种植', 'unlockLevel': 0, 'building': 'lingTian', 'mainAttr': 'lingGen,lingLi', 'desc': '基础原料'},
        {'key': 'lianQi', 'name': '炼器', 'unlockLevel': 3, 'building': 'lianQiFang', 'mainAttr': 'lingLi,lingGen,genGu', 'desc': '装备/法宝'},
        {'key': 'lianDan', 'name': '炼丹', 'unlockLevel': 2, 'building': 'danFang', 'mainAttr': 'lingLi,hunLi,wuXing', 'desc': '丹药'},
        {'key': 'zhenFa', 'name': '阵法', 'unlockLevel': 5, 'building': 'zhenTai', 'mainAttr': 'hunLi,lingGen,wuXing', 'desc': '防御/增益'},
        {'key': 'fuLu', 'name': '符箓', 'unlockLevel': 6, 'building': 'fuShi', 'mainAttr': 'lingLi,hunLi,wuXing', 'desc': '一次性增益'},
        {'key': 'faShu', 'name': '法术', 'unlockLevel': 0, 'building': 'lianGongFang', 'mainAttr': 'lingLi,lingGen,tiPo', 'desc': '战力/功法'},
        {'key': 'yuShou', 'name': '御兽', 'unlockLevel': 4, 'building': 'shouLan', 'mainAttr': 'hunLi,tiPo,lingGen', 'desc': '灵兽'},
    ])

# ---- 3002 配方表（功能 300 生产）----
build(3002, '3002_Recipe_配方表.xlsx',
    [ID, ('配方键', 'key', 'string', ''), ('所属职业', 'profession', 'string', ''),
     ('原料', 'input', 'string', ''), ('产物', 'output', 'string', ''),
     ('耗时(天)', 'time', 'int', ''), ('说明（不导出）', 'desc', 'string', '#')],
    [
        {'key': 'zhongZhi_lingZhi', 'profession': 'zhongZhi', 'input': 'lingShi:5', 'output': 'lingZhi:1', 'time': 3, 'desc': '种植灵植'},
        {'key': 'zhongZhi_caoYao', 'profession': 'zhongZhi', 'input': 'lingShi:3', 'output': 'caoYao:1', 'time': 3, 'desc': '种植草药'},
        {'key': 'lianDan_xiuLianDan', 'profession': 'lianDan', 'input': 'caoYao:2', 'output': 'danYao:1', 'time': 5, 'desc': '炼制修炼丹'},
        {'key': 'lianDan_tuPoDan', 'profession': 'lianDan', 'input': 'caoYao:5,lingShi:50', 'output': 'danYao:1', 'time': 10, 'desc': '炼制突破丹'},
        {'key': 'lianQi_faJian', 'profession': 'lianQi', 'input': 'kuangShi:3,lingShi:100', 'output': 'faBao:1', 'time': 8, 'desc': '炼制法宝剑'},
        {'key': 'fuLu_gongFu', 'profession': 'fuLu', 'input': 'caoYao:1,lingShi:10', 'output': 'fuLu:1', 'time': 2, 'desc': '制作攻符'},
        {'key': 'yuShou_lingShou', 'profession': 'yuShou', 'input': 'caoYao:3', 'output': 'lingShou:1', 'time': 6, 'desc': '驯养灵兽'},
    ])

# ---- 3003 资源表（功能 300 生产）----
build(3003, '3003_Resource_资源表.xlsx',
    [ID, ('资源键', 'key', 'string', ''), ('资源名', 'name', 'string', ''),
     ('分类', 'type', 'string', ''), ('说明（不导出）', 'desc', 'string', '#')],
    [
        {'key': 'lingShi', 'name': '灵石', 'type': 'currency', 'desc': '通用货币'},
        {'key': 'lingZhi', 'name': '灵植', 'type': 'material', 'desc': '种植产物'},
        {'key': 'caoYao', 'name': '草药', 'type': 'material', 'desc': '炼丹原料'},
        {'key': 'danYao', 'name': '丹药', 'type': 'consumable', 'desc': '修炼/突破/疗伤'},
        {'key': 'faBao', 'name': '法宝', 'type': 'product', 'desc': '装备'},
        {'key': 'fuLu', 'name': '符箓', 'type': 'consumable', 'desc': '一次性增益'},
        {'key': 'lingShou', 'name': '灵兽', 'type': 'product', 'desc': '战力/材料/坐骑'},
    ])

# ---- 4001 建筑表（功能 400 建筑）----
build(4001, '4001_Building_建筑表.xlsx',
    [ID, ('建筑键', 'key', 'string', ''), ('建筑名', 'name', 'string', ''), ('分类', 'type', 'string', ''),
     ('建造动词', 'verb', 'string', ''), ('绑定职业', 'profession', 'string', ''),
     ('灵石成本', 'costLingShi', 'int', ''), ('建造时间(天)', 'buildTime', 'int', ''),
     ('每级工位', 'capacityPerLevel', 'int', ''), ('解锁条件', 'unlock', 'string', ''), ('说明（不导出）', 'desc', 'string', '#')],
    [
        {'key': 'daDian', 'name': '大殿', 'type': 'core', 'verb': 'repair', 'profession': '', 'costLingShi': 100, 'buildTime': 3, 'capacityPerLevel': 0, 'unlock': 'initial', 'desc': '宗门等级/招收/议事'},
        {'key': 'lingQuan', 'name': '灵泉', 'type': 'core', 'verb': 'clear', 'profession': '', 'costLingShi': 0, 'buildTime': 1, 'capacityPerLevel': 0, 'unlock': 'initial', 'desc': '全局修炼/产量加成'},
        {'key': 'shanMen', 'name': '山门', 'type': 'core', 'verb': 'repair', 'profession': '', 'costLingShi': 50, 'buildTime': 2, 'capacityPerLevel': 0, 'unlock': 'initial', 'desc': '招收解锁前置'},
        {'key': 'zhangMenDongFu', 'name': '掌门洞府', 'type': 'cultivation', 'verb': 'repair', 'profession': '', 'costLingShi': 80, 'buildTime': 2, 'capacityPerLevel': 1, 'unlock': 'initial', 'desc': '主角修炼/突破'},
        {'key': 'lianGongFang', 'name': '练功房', 'type': 'cultivation', 'verb': 'build', 'profession': '', 'costLingShi': 150, 'buildTime': 3, 'capacityPerLevel': 3, 'unlock': 'sectLevel', 'desc': '弟子修炼加速'},
        {'key': 'cangJingGe', 'name': '藏经阁', 'type': 'cultivation', 'verb': 'build', 'profession': '', 'costLingShi': 200, 'buildTime': 4, 'capacityPerLevel': 0, 'unlock': 'sectLevel', 'desc': '功法学习/传承'},
        {'key': 'lingTian', 'name': '灵田', 'type': 'production', 'verb': 'reclaim', 'profession': 'zhongZhi', 'costLingShi': 20, 'buildTime': 1, 'capacityPerLevel': 1, 'unlock': 'initial', 'desc': '种植灵植'},
        {'key': 'yaoPu', 'name': '药圃', 'type': 'production', 'verb': 'build', 'profession': 'zhongZhi', 'costLingShi': 60, 'buildTime': 2, 'capacityPerLevel': 1, 'unlock': 'plantingLevel', 'desc': '高价值草药'},
        {'key': 'lianQiFang', 'name': '炼器坊', 'type': 'production', 'verb': 'build', 'profession': 'lianQi', 'costLingShi': 120, 'buildTime': 3, 'capacityPerLevel': 1, 'unlock': 'unlockArtifactRefining', 'desc': '锻造法宝'},
        {'key': 'danFang', 'name': '丹房', 'type': 'production', 'verb': 'build', 'profession': 'lianDan', 'costLingShi': 120, 'buildTime': 3, 'capacityPerLevel': 1, 'unlock': 'unlockAlchemy', 'desc': '炼丹'},
        {'key': 'zhenTai', 'name': '阵台', 'type': 'production', 'verb': 'build', 'profession': 'zhenFa', 'costLingShi': 150, 'buildTime': 4, 'capacityPerLevel': 1, 'unlock': 'unlockFormations', 'desc': '布置阵法'},
        {'key': 'fuShi', 'name': '符室', 'type': 'production', 'verb': 'build', 'profession': 'fuLu', 'costLingShi': 100, 'buildTime': 2, 'capacityPerLevel': 1, 'unlock': 'unlockTalismans', 'desc': '制符'},
        {'key': 'shouLan', 'name': '兽栏', 'type': 'production', 'verb': 'build', 'profession': 'yuShou', 'costLingShi': 150, 'buildTime': 3, 'capacityPerLevel': 1, 'unlock': 'unlockBeastTaming', 'desc': '驯养灵兽'},
        {'key': 'kuangDong', 'name': '矿洞', 'type': 'gathering', 'verb': 'reclaim', 'profession': '', 'costLingShi': 80, 'buildTime': 2, 'capacityPerLevel': 1, 'unlock': 'discoverVein', 'desc': '采集矿石'},
        {'key': 'huShanDaZhen', 'name': '护山大阵', 'type': 'defense', 'verb': 'build', 'profession': 'zhenFa', 'costLingShi': 300, 'buildTime': 5, 'capacityPerLevel': 0, 'unlock': 'unlockFormations', 'desc': '宗门防御'},
        {'key': 'diZiJuSuo', 'name': '弟子居所', 'type': 'living', 'verb': 'build', 'profession': '', 'costLingShi': 60, 'buildTime': 2, 'capacityPerLevel': 10, 'unlock': 'initial', 'desc': '弟子容量/恢复'},
        {'key': 'cangKu', 'name': '仓库', 'type': 'logistics', 'verb': 'build', 'profession': '', 'costLingShi': 40, 'buildTime': 2, 'capacityPerLevel': 0, 'unlock': 'initial', 'desc': '资源存储'},
        {'key': 'yiShiTang', 'name': '议事堂', 'type': 'foreign', 'verb': 'build', 'profession': '', 'costLingShi': 80, 'buildTime': 2, 'capacityPerLevel': 0, 'unlock': 'initial', 'desc': '接任务/外交'},
    ])

# ---- 5001 境界表（功能 500 成长）----
build(5001, '5001_Realm_境界表.xlsx',
    [ID, ('境界键', 'key', 'string', ''), ('境界名', 'name', 'string', ''), ('顺序', 'order', 'int', ''),
     ('层数', 'layers', 'int', ''), ('突破基础成功率', 'breakthroughBase', 'float', ''),
     ('是否渡劫', 'hasTribulation', 'bool', ''), ('寿元加成', 'lifespanBonus', 'int', ''), ('说明（不导出）', 'desc', 'string', '#')],
    [
        {'key': 'lianQi', 'name': '练气', 'order': 1, 'layers': 9, 'breakthroughBase': 0.95, 'hasTribulation': False, 'lifespanBonus': 0, 'desc': '入门'},
        {'key': 'zhuJi', 'name': '筑基', 'order': 2, 'layers': 1, 'breakthroughBase': 0.85, 'hasTribulation': True, 'lifespanBonus': 50, 'desc': '渡劫'},
        {'key': 'jinDan', 'name': '金丹', 'order': 3, 'layers': 1, 'breakthroughBase': 0.70, 'hasTribulation': True, 'lifespanBonus': 100, 'desc': ''},
        {'key': 'yuanYing', 'name': '元婴', 'order': 4, 'layers': 1, 'breakthroughBase': 0.55, 'hasTribulation': True, 'lifespanBonus': 200, 'desc': ''},
        {'key': 'huaShen', 'name': '化神', 'order': 5, 'layers': 1, 'breakthroughBase': 0.40, 'hasTribulation': True, 'lifespanBonus': 300, 'desc': ''},
        {'key': 'lianXu', 'name': '炼虚', 'order': 6, 'layers': 1, 'breakthroughBase': 0.30, 'hasTribulation': True, 'lifespanBonus': 500, 'desc': ''},
        {'key': 'heTi', 'name': '合体', 'order': 7, 'layers': 1, 'breakthroughBase': 0.20, 'hasTribulation': True, 'lifespanBonus': 800, 'desc': ''},
        {'key': 'daCheng', 'name': '大乘', 'order': 8, 'layers': 1, 'breakthroughBase': 0.12, 'hasTribulation': True, 'lifespanBonus': 1200, 'desc': ''},
        {'key': 'duJie', 'name': '渡劫', 'order': 9, 'layers': 1, 'breakthroughBase': 0.06, 'hasTribulation': True, 'lifespanBonus': 2000, 'desc': '飞升'},
    ])

# ---- 6001 任务表（功能 600 任务）----
build(6001, '6001_Task_任务表.xlsx',
    [ID, ('任务键', 'key', 'string', ''), ('类型', 'type', 'string', ''),
     ('目标类型', 'objectiveType', 'int', ''), ('目标对象', 'targetId', 'string', ''),
     ('目标数量', 'targetCount', 'int', ''), ('灵石奖励', 'rewardLingShi', 'int', ''),
     ('物品奖励', 'rewardItems', 'string', ''), ('时限(季)', 'timeLimit', 'int', ''),
     ('引导标记', 'guideMark', 'bool', 'c'), ('任务文案（多语言key）', 'desc', 'string', '')],
    [
        {'key': 'main_01', 'type': 'main', 'objectiveType': 2, 'targetId': 'daDian', 'targetCount': 1, 'rewardLingShi': 100, 'rewardItems': '', 'timeLimit': 0, 'guideMark': True, 'desc': '修复大殿'},
        {'key': 'main_02', 'type': 'main', 'objectiveType': 0, 'targetId': 'lingZhi', 'targetCount': 10, 'rewardLingShi': 50, 'rewardItems': '', 'timeLimit': 0, 'guideMark': True, 'desc': '收获10株灵植'},
        {'key': 'main_03', 'type': 'main', 'objectiveType': 2, 'targetId': 'danFang', 'targetCount': 1, 'rewardLingShi': 100, 'rewardItems': '', 'timeLimit': 0, 'guideMark': False, 'desc': '建成丹房'},
        {'key': 'daily_harvest', 'type': 'daily', 'objectiveType': 0, 'targetId': 'lingZhi', 'targetCount': 10, 'rewardLingShi': 30, 'rewardItems': '', 'timeLimit': 3, 'guideMark': False, 'desc': '收获灵植'},
        {'key': 'daily_refine', 'type': 'daily', 'objectiveType': 0, 'targetId': 'danYao', 'targetCount': 3, 'rewardLingShi': 40, 'rewardItems': '', 'timeLimit': 3, 'guideMark': False, 'desc': '炼制丹药'},
        {'key': 'event_herb', 'type': 'event', 'objectiveType': 0, 'targetId': 'danYao', 'targetCount': 1, 'rewardLingShi': 200, 'rewardItems': 'danFang:1', 'timeLimit': 1, 'guideMark': False, 'desc': '丹方残页(限时)'},
    ])

# ---- 7001 事件表（功能 700 事件）----
build(7001, '7001_Event_事件表.xlsx',
    [ID, ('事件键', 'key', 'string', ''), ('事件名', 'name', 'string', ''), ('类型', 'type', 'string', ''),
     ('权重', 'weight', 'int', ''), ('触发条件', 'condition', 'string', ''), ('效果', 'effect', 'string', ''),
     ('提示文案', 'tipText', 'string', 'c'), ('说明（不导出）', 'desc', 'string', '#')],
    [
        {'key': 'qiyu_danfang', 'name': '丹方残页', 'type': 'encounter', 'weight': 10, 'condition': 'realm>=2', 'effect': 'lingShi:50', 'tipText': '机缘得丹方残页', 'desc': ''},
        {'key': 'zaijie_yaoshou', 'name': '妖兽袭扰', 'type': 'beastRaid', 'weight': 30, 'condition': 'lingTian>0', 'effect': 'lingZhi:-3', 'tipText': '妖兽袭扰灵田', 'desc': ''},
        {'key': 'fangke_qiudan', 'name': '访客求丹', 'type': 'visitor', 'weight': 20, 'condition': 'danFang>0', 'effect': 'lingShi:30', 'tipText': '访客求丹', 'desc': ''},
        {'key': 'qiyu_jieyuan', 'name': '天降机缘', 'type': 'encounter', 'weight': 5, 'condition': 'jiYuan>=80', 'effect': 'lingShi:100', 'tipText': '天降机缘', 'desc': ''},
    ])

# ---- 8001 世界地图表（功能 800 世界地图）----
build(8001, '8001_WorldMap_世界地图表.xlsx',
    [ID, ('节点键', 'key', 'string', ''), ('类型', 'type', 'string', ''), ('阶位', 'tier', 'int', ''),
     ('连通节点', 'links', 'array', ''), ('需要境界', 'requireRealm', 'int', ''),
     ('需要声望', 'requireReputation', 'int', ''), ('说明（不导出）', 'desc', 'string', '#')],
    [
        {'key': 'sect', 'type': 'sect', 'tier': 0, 'links': 'city,market', 'requireRealm': 0, 'requireReputation': 0, 'desc': '原点'},
        {'key': 'city', 'type': 'city', 'tier': 0, 'links': 'sect,market', 'requireRealm': 0, 'requireReputation': 0, 'desc': ''},
        {'key': 'market', 'type': 'market', 'tier': 0, 'links': 'sect,city,secret_01', 'requireRealm': 0, 'requireReputation': 0, 'desc': ''},
        {'key': 'secret_01', 'type': 'secretRealm', 'tier': 1, 'links': 'market,blessed_01', 'requireRealm': 1, 'requireReputation': 0, 'desc': '黄阶秘境'},
        {'key': 'blessed_01', 'type': 'blessedLand', 'tier': 2, 'links': 'secret_01,magic_frontier', 'requireRealm': 2, 'requireReputation': 50, 'desc': '灵脉福地'},
        {'key': 'magic_frontier', 'type': 'demonRealm', 'tier': 0, 'links': 'blessed_01', 'requireRealm': 3, 'requireReputation': 0, 'desc': '魔族来源'},
    ])

# ---- 9001 战斗表（功能 900 战斗）----
build(9001, '9001_Combat_战斗表.xlsx',
    [ID, ('五行', 'element', 'string', ''), ('克制目标', 'counter', 'string', ''), ('克制倍率', 'bonus', 'float', ''), ('说明（不导出）', 'desc', 'string', '#')],
    [
        {'element': 'metal', 'counter': 'wood', 'bonus': 1.4, 'desc': '金克木'},
        {'element': 'wood', 'counter': 'earth', 'bonus': 1.4, 'desc': '木克土'},
        {'element': 'earth', 'counter': 'water', 'bonus': 1.4, 'desc': '土克水'},
        {'element': 'water', 'counter': 'fire', 'bonus': 1.4, 'desc': '水克火'},
        {'element': 'fire', 'counter': 'metal', 'bonus': 1.4, 'desc': '火克金'},
    ])

print('完成')
build_localization()
