# -*- coding: utf-8 -*-
"""多语言（i18n）数据定义：本地化字段、key 规则、三语示例文本。

被 make_tables.py 引用（重新生成全部示例表）。

约定（与 Doc/技术文档/11-多语言与本地化实现.md 一致）：
  - 表内 key：{表id}_{表名}_{表字段名}_{数据id}，如 4001_Building_name_40010001
  - 通用 key：global_{有意义的英文}_{4位序号}，如 global_ui_confirm_0001
  - 展示文本字段（name / desc / tipText）**直接填写 key**，不再单独新增 key 列。
  - 多语言表首列固定为 key（string），没有 int 类型的 id 字段。
  - 源文本为空（None / 空串）时不生成 key，也不写入多语言表。
  - 第 4 行（数据环境）为 `#` 的列不导出（如说明 / 备注列）。
"""
import os

DEFAULT_LANGUAGE = 'zhCN'
LANGUAGES = ('zhCN', 'zhTW', 'enUS')

# 多语言表（无 id，首列 key 即主键；remark 为备注列，第 4 行标记 # 不导出）
LOCALIZATION_TABLE_ID = 9901
LOCALIZATION_TABLE_KEY = 'Localization'
LOCALIZATION_FILE = '9901_Localization_多语言表.xlsx'

# 表键 -> 直接填写多语言 key 的展示文本字段
# 说明/备注列（第 4 行标记 #）不导出，因此不在下表中。
LOCALIZABLE_FIELDS = {
    'Attribute': ('name',),
    'Profession': ('name',),
    'Recipe': (),
    'Resource': ('name',),
    'Building': ('name',),
    'Realm': ('name',),
    'Task': ('desc',),          # 任务文案（展示文本，非说明）
    'Event': ('name', 'tipText'),
    'WorldMap': (),
    'Combat': (),
}


# tableKey -> 记录自然键 -> 字段 -> (繁體中文, English)
# 自然键优先取 key 字段，其次 element（五行表），否则用数据 id。
TEXT = {
    'Attribute': {
        'lingLi': {'name': ('靈力', 'Spiritual Power'), 'desc': ('修煉/施法基礎', 'Base for cultivation and spellcasting')},
        'lingGen': {'name': ('靈根', 'Spirit Root'), 'desc': ('五行/變異', 'Five elements / mutation')},
        'hunLi': {'name': ('魂力', 'Soul Power'), 'desc': ('神識強度', 'Strength of spiritual sense')},
        'genGu': {'name': ('根骨', 'Bone Constitution'), 'desc': ('身體底子', 'Physical foundation')},
        'wuXing': {'name': ('悟性', 'Comprehension'), 'desc': ('學習領悟', 'Learning and insight')},
        'tiPo': {'name': ('體魄', 'Physique'), 'desc': ('攻防體力', 'Attack, defense and stamina')},
        'jiYuan': {'name': ('機緣', 'Fortune'), 'desc': ('氣運', 'Luck')},
    },
    'Profession': {
        'zhongZhi': {'name': ('種植', 'Planting'), 'desc': ('基礎原料', 'Basic materials')},
        'lianQi': {'name': ('煉器', 'Artifact Refining'), 'desc': ('裝備/法寶', 'Equipment and artifacts')},
        'lianDan': {'name': ('煉丹', 'Alchemy'), 'desc': ('丹藥', 'Pills')},
        'zhenFa': {'name': ('陣法', 'Formations'), 'desc': ('防禦/增益', 'Defense and buffs')},
        'fuLu': {'name': ('符籙', 'Talismans'), 'desc': ('一次性增益', 'One-time buffs')},
        'faShu': {'name': ('法術', 'Spells'), 'desc': ('戰力/功法', 'Combat power and techniques')},
        'yuShou': {'name': ('御獸', 'Beast Taming'), 'desc': ('靈獸', 'Spirit beasts')},
    },
    'Recipe': {
        'zhongZhi_lingZhi': {'desc': ('種植靈植', 'Plant spirit herbs')},
        'zhongZhi_caoYao': {'desc': ('種植草藥', 'Grow medicinal herbs')},
        'lianDan_xiuLianDan': {'desc': ('煉製修煉丹', 'Refine cultivation pills')},
        'lianDan_tuPoDan': {'desc': ('煉製突破丹', 'Refine breakthrough pills')},
        'lianQi_faJian': {'desc': ('煉製法寶劍', 'Forge a spirit sword')},
        'fuLu_gongFu': {'desc': ('製作攻符', 'Craft an attack talisman')},
        'yuShou_lingShou': {'desc': ('馴養靈獸', 'Tame a spirit beast')},
    },
    'Resource': {
        'lingShi': {'name': ('靈石', 'Spirit Stone'), 'desc': ('通用貨幣', 'Universal currency')},
        'lingZhi': {'name': ('靈植', 'Spirit Herb'), 'desc': ('種植產物', 'Planting product')},
        'caoYao': {'name': ('草藥', 'Medicinal Herb'), 'desc': ('煉丹原料', 'Alchemy ingredient')},
        'danYao': {'name': ('丹藥', 'Pill'), 'desc': ('修煉/突破/療傷', 'Cultivation, breakthrough and healing')},
        'faBao': {'name': ('法寶', 'Artifact'), 'desc': ('裝備', 'Equipment')},
        'fuLu': {'name': ('符籙', 'Talisman'), 'desc': ('一次性增益', 'One-time buff')},
        'lingShou': {'name': ('靈獸', 'Spirit Beast'), 'desc': ('戰力/材料/坐騎', 'Combat power, materials and mounts')},
    },
    'Building': {
        'daDian': {'name': ('大殿', 'Great Hall'), 'desc': ('宗門等級/招收/議事', 'Sect level, recruitment and council')},
        'lingQuan': {'name': ('靈泉', 'Spirit Spring'), 'desc': ('全域修煉/產量加成', 'Global cultivation and output bonus')},
        'shanMen': {'name': ('山門', 'Sect Gate'), 'desc': ('招收解鎖前置', 'Prerequisite for recruitment')},
        'zhangMenDongFu': {'name': ('掌門洞府', "Leader's Cave Dwelling"), 'desc': ('主角修煉/突破', 'Hero cultivation and breakthrough')},
        'lianGongFang': {'name': ('練功房', 'Training Room'), 'desc': ('弟子修煉加速', 'Accelerates disciple cultivation')},
        'cangJingGe': {'name': ('藏經閣', 'Scripture Pavilion'), 'desc': ('功法學習/傳承', 'Technique learning and inheritance')},
        'lingTian': {'name': ('靈田', 'Spirit Field'), 'desc': ('種植靈植', 'Grow spirit herbs')},
        'yaoPu': {'name': ('藥圃', 'Herb Garden'), 'desc': ('高價值草藥', 'High-value herbs')},
        'lianQiFang': {'name': ('煉器坊', 'Artifact Workshop'), 'desc': ('鍛造法寶', 'Forge artifacts')},
        'danFang': {'name': ('丹房', 'Alchemy Room'), 'desc': ('煉丹', 'Alchemy')},
        'zhenTai': {'name': ('陣台', 'Formation Platform'), 'desc': ('佈置陣法', 'Set up formations')},
        'fuShi': {'name': ('符室', 'Talisman Chamber'), 'desc': ('製符', 'Craft talismans')},
        'shouLan': {'name': ('獸欄', 'Beast Pen'), 'desc': ('馴養靈獸', 'Tame spirit beasts')},
        'kuangDong': {'name': ('礦洞', 'Mine'), 'desc': ('採集礦石', 'Gather ore')},
        'huShanDaZhen': {'name': ('護山大陣', 'Mountain Guarding Formation'), 'desc': ('宗門防禦', 'Sect defense')},
        'diZiJuSuo': {'name': ('弟子居所', 'Disciple Quarters'), 'desc': ('弟子容量/恢復', 'Disciple capacity and recovery')},
        'cangKu': {'name': ('倉庫', 'Warehouse'), 'desc': ('資源存儲', 'Resource storage')},
        'yiShiTang': {'name': ('議事堂', 'Council Hall'), 'desc': ('接任務/外交', 'Quests and diplomacy')},
    },
    'Realm': {
        'lianQi': {'name': ('練氣', 'Qi Refining'), 'desc': ('入門', 'Entry')},
        'zhuJi': {'name': ('築基', 'Foundation Building'), 'desc': ('渡劫', 'Tribulation')},
        'jinDan': {'name': ('金丹', 'Golden Core')},
        'yuanYing': {'name': ('元嬰', 'Nascent Soul')},
        'huaShen': {'name': ('化神', 'Spirit Transformation')},
        'lianXu': {'name': ('煉虛', 'Void Refining')},
        'heTi': {'name': ('合體', 'Body Integration')},
        'daCheng': {'name': ('大乘', 'Great Vehicle')},
        'duJie': {'name': ('渡劫', 'Tribulation Crossing'), 'desc': ('飛升', 'Ascension')},
    },
    'Task': {
        'main_01': {'desc': ('修復大殿', 'Repair the Great Hall')},
        'main_02': {'desc': ('收穫10株靈植', 'Harvest 10 spirit herbs')},
        'main_03': {'desc': ('建成丹房', 'Build the Alchemy Room')},
        'daily_harvest': {'desc': ('收穫靈植', 'Harvest spirit herbs')},
        'daily_refine': {'desc': ('煉製丹藥', 'Refine pills')},
        'event_herb': {'desc': ('丹方殘頁(限時)', 'Pill recipe fragment (timed)')},
    },
    'Event': {
        'qiyu_danfang': {'name': ('丹方殘頁', 'Pill Recipe Fragment'), 'tipText': ('機緣得丹方殘頁', 'You found a pill recipe fragment by chance')},
        'zaijie_yaoshou': {'name': ('妖獸襲擾', 'Beast Raid'), 'tipText': ('妖獸襲擾靈田', 'Beasts raid the spirit field')},
        'fangke_qiudan': {'name': ('訪客求丹', 'Visitor Seeking Pills'), 'tipText': ('訪客求丹', 'A visitor asks for pills')},
        'qiyu_jieyuan': {'name': ('天降機緣', 'Heaven-sent Fortune'), 'tipText': ('天降機緣', 'Fortune descends from heaven')},
    },
    'WorldMap': {
        'sect': {'desc': ('原點', 'Origin')},
        'secret_01': {'desc': ('黃階秘境', 'Yellow-tier Secret Realm')},
        'blessed_01': {'desc': ('靈脈福地', 'Spirit Vein Blessed Land')},
        'magic_frontier': {'desc': ('魔族來源', 'Origin of the Demon Race')},
    },
    'Combat': {
        'metal': {'desc': ('金剋木', 'Metal counters Wood')},
        'wood': {'desc': ('木剋土', 'Wood counters Earth')},
        'earth': {'desc': ('土剋水', 'Earth counters Water')},
        'water': {'desc': ('水剋火', 'Water counters Fire')},
        'fire': {'desc': ('火剋金', 'Fire counters Metal')},
    },
}

# 通用（UI / 系统）文案：global_{meaning}_{seq:04d}
# 序号一经分配不可复用/变更；新增文案取当前最大序号 + 1。
GLOBAL_TEXT = [
    # (meaning, seq, zhCN, zhTW, enUS)
    ('ui_confirm', 1, '确定', '確定', 'Confirm'),
    ('ui_cancel', 2, '取消', '取消', 'Cancel'),
    ('ui_close', 3, '关闭', '關閉', 'Close'),
    ('ui_back', 4, '返回', '返回', 'Back'),
    ('ui_save', 5, '保存', '保存', 'Save'),
    ('ui_load', 6, '读取', '讀取', 'Load'),
    ('ui_settings', 7, '设置', '設定', 'Settings'),
    ('ui_resume', 8, '继续游戏', '繼續遊戲', 'Resume'),
    ('ui_new_game', 9, '开始游戏', '開始遊戲', 'New Game'),
    ('ui_select_save', 10, '选择存档', '選擇存檔', 'Select Save'),
    ('ui_quit', 11, '退出游戏', '退出遊戲', 'Quit'),
    ('ui_pause', 12, '暂停', '暫停', 'Pause'),
    ('ui_language', 13, '语言', '語言', 'Language'),
    ('ui_audio', 14, '音频', '音頻', 'Audio'),
    ('ui_graphics', 15, '画面', '畫面', 'Graphics'),
    ('ui_restore_default', 16, '恢复默认', '恢復預設', 'Restore Defaults'),
    ('ui_save_success', 17, '存档成功', '存檔成功', 'Saved'),
    ('ui_load_failed', 18, '读档失败', '讀檔失敗', 'Failed to load save'),
    ('ui_autosaving', 19, '自动保存中', '自動儲存中', 'Autosaving'),
    ('ui_coming_soon', 20, '敬请期待', '敬請期待', 'Coming Soon'),
    ('ui_yes', 21, '是', '是', 'Yes'),
    ('ui_no', 22, '否', '否', 'No'),
    # 展示用枚举文案（配置值为英文 code，UI 通过 global_enum_{domain}_{value}_{seq} 取显示文本）
    ('enum_taskType_main', 23, '主线', '主線', 'Main'),
    ('enum_taskType_daily', 24, '日常', '日常', 'Daily'),
    ('enum_taskType_periodic', 25, '周期', '週期', 'Periodic'),
    ('enum_taskType_event', 26, '事件', '事件', 'Event'),
    ('enum_taskType_world', 27, '世界', '世界', 'World'),
    ('enum_worldMapType_sect', 28, '宗门驻地', '宗門駐地', 'Sect Seat'),
    ('enum_worldMapType_city', 29, '凡人国度', '凡人國度', 'Mortal Kingdom'),
    ('enum_worldMapType_market', 30, '坊市', '坊市', 'Market'),
    ('enum_worldMapType_secretRealm', 31, '秘境', '秘境', 'Secret Realm'),
    ('enum_worldMapType_blessedLand', 32, '福地', '福地', 'Blessed Land'),
    ('enum_worldMapType_demonRealm', 33, '魔域', '魔域', 'Demon Realm'),
    ('enum_worldMapType_dangerousLand', 34, '险地', '險地', 'Dangerous Land'),
    ('enum_worldMapType_faction', 35, '势力', '勢力', 'Faction'),
]


def table_key_of(filename):
    """1001_Global_全局表.xlsx -> Global"""
    stem = os.path.splitext(os.path.basename(filename))[0]
    parts = stem.split('_')
    return parts[1] if len(parts) >= 2 else stem


def table_id_of(filename):
    """1001_Global_全局表.xlsx -> 1001"""
    stem = os.path.splitext(os.path.basename(filename))[0]
    parts = stem.split('_')
    try:
        return int(parts[0])
    except (ValueError, IndexError):
        return 0


def localization_key(table_id, table_key, field, data_id):
    """表内多语言 key：{表id}_{表名}_{表字段名}_{数据id}"""
    return '%s_%s_%s_%s' % (table_id, table_key, field, data_id)


def global_key(meaning, seq):
    """通用多语言 key：global_{有意义的英文}_{4位序号}"""
    return 'global_%s_%04d' % (meaning, seq)


def row_natural_key(row):
    """记录自然键：优先 key，其次 element，否则数据 id。用于查翻译。"""
    for name in ('key', 'element'):
        value = row.get(name)
        if value is not None and str(value).strip() != '':
            return str(value)
    return str(row.get('id', ''))


def translation_of(table_key, natural_key, field):
    """返回 (zhTW, enUS)；未登记返回 None。"""
    return TEXT.get(table_key, {}).get(natural_key, {}).get(field)


class LocalizationBuilder:
    """收集多语言条目并写出 9901 多语言表。"""

    def __init__(self):
        self.rows = []
        self._keys = set()

    def add(self, table_id, table_key, field, data_id, source, natural_key):
        """登记一条表内文本并返回 key；源文本为空时返回 None（不写 key）。"""
        if source is None or str(source).strip() == '':
            return None
        key = localization_key(table_id, table_key, field, data_id)
        if key in self._keys:
            raise ValueError('多语言 key 重复：%s' % key)
        tr = translation_of(table_key, natural_key, field)
        if tr is None:
            raise ValueError(
                '缺少翻译登记：key=%s（请在 localization_data.TEXT[%r][%r][%r] 补充）'
                % (key, table_key, natural_key, field))
        self._keys.add(key)
        self.rows.append([key, str(source), tr[0], tr[1], '%s.%s' % (table_key, field)])
        return key

    def add_global(self):
        for meaning, seq, zh_cn, zh_tw, en_us in GLOBAL_TEXT:
            key = global_key(meaning, seq)
            if key in self._keys:
                raise ValueError('通用多语言 key 重复：%s' % key)
            self._keys.add(key)
            self.rows.append([key, zh_cn, zh_tw, en_us, 'UI 通用'])

    def write(self, path):
        import openpyxl

        wb = openpyxl.Workbook()
        ws = wb.active
        ws.title = 'data'
        ws.append(['多语言key', '简体中文', '繁体中文', 'English', '备注（不导出）'])
        ws.append(['key', 'zhCN', 'zhTW', 'enUS', 'remark'])
        ws.append(['string'] * 5)
        ws.append(['', 'c', 'c', 'c', '#'])
        for row in self.rows:
            ws.append(row)

        ws.column_dimensions['A'].width = 52
        ws.column_dimensions['B'].width = 36
        ws.column_dimensions['C'].width = 36
        ws.column_dimensions['D'].width = 44
        ws.column_dimensions['E'].width = 18
        wb.save(path)
        return len(self.rows)
