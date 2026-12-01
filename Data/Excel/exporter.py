# -*- coding: utf-8 -*-
"""Excel 配置表导出核心库（被 export_full.py / export_incremental.py 引用）。

表格式（第 1 个工作表）：
  第1行：字段说明（不导出）
  第2行：字段名
  第3行：字段类型（int / float / string / bool / array / array<int> / array<float>）
  第4行：数据环境（c=客户端 s=服务端 空=双端 #=该列不导出）
  第5行起：数据；首列固定为主键

主键：
  普通表：首列 id(int)，数据 id = 表id(4位) + 序号(4位)
  多语言表（Localization）：首列 key(string)，无 int id —— 唯一例外

导出数据规范：
  - 第 4 行为 # 的列不导出（说明 / 备注等）；
  - 展示文本字段（name / desc / tipText）直接填写多语言 key；
  - 除多语言表外，导出的字符串必须为英文（不得包含中文）。

导出产物：
  Data/Config/<Key>.json / <Key>.bin    （导出数据唯一出处；运行期部署由构建脚本同步到 StreamingAssets）
  Assets/Gen/Config/<Key>Table.g.cs     （自动生成的强类型 C# 代码，统一放 Gen，不进 Assets/Scripts）
清单与校验：
  Data/Config/_manifest.json             （记录每张表源文件的 md5，供增量导出比对）
  Data/Config/_localization_report.json  （多语言 / 英文规范校验报告，运行期加载时跳过 _ 前缀文件）
"""
import os
import json
import hashlib
import re
import shutil
import struct

BASE = os.path.dirname(os.path.abspath(__file__))                       # Data/Excel
EXCEL_DIR = BASE
CONFIG_DIR = os.path.normpath(os.path.join(BASE, '..', 'Config'))       # Data/Config（导出数据唯一出处）
CS_GEN_DIR = os.path.normpath(os.path.join(BASE, '..', '..', 'Assets', 'Gen', 'Config'))  # 自动生成的 C# 代码（不在 Assets/Scripts 内）
MANIFEST = os.path.join(CONFIG_DIR, '_manifest.json')
REPORT = os.path.join(CONFIG_DIR, '_localization_report.json')

LOCALIZATION_TABLE_KEY = 'Localization'
GLOBAL_KEY_PREFIX = 'global_'


def table_key(filename):
    """1001_Global_全局表.xlsx -> Global"""
    stem = os.path.splitext(filename)[0]
    parts = stem.split('_')
    return parts[1] if len(parts) >= 2 else stem


def table_id(filename):
    """1001_Global_全局表.xlsx -> 1001"""
    stem = os.path.splitext(filename)[0]
    parts = stem.split('_')
    try:
        return int(parts[0])
    except (ValueError, IndexError):
        return 0


def convert(value, typ):
    if value is None:
        return None
    t = (typ or '').strip().lower()
    if t == 'int':
        return int(value)
    if t == 'float':
        return float(value)
    if t == 'bool':
        s = str(value).strip().lower()
        return s in ('1', 'true', 'yes', 'y', '是', '真')
    if t in ('array', 'array<string>', 'string[]'):
        s = str(value).strip()
        return [x.strip() for x in s.split(',') if x.strip()] if s else []
    if t == 'array<int>':
        s = str(value).strip()
        return [int(x.strip()) for x in s.split(',') if x.strip()] if s else []
    if t == 'array<float>':
        s = str(value).strip()
        return [float(x.strip()) for x in s.split(',') if x.strip()] if s else []
    return str(value)


def parse_table(path):
    import openpyxl
    wb = openpyxl.load_workbook(path, data_only=True)
    ws = wb.active
    rows = list(ws.iter_rows(values_only=True))
    if len(rows) < 5:
        raise ValueError(f'{path} 至少需要 5 行（4 表头 + 1 数据）')
    names = list(rows[1])
    types = list(rows[2])
    envs = list(rows[3])

    fields = []  # [(name, type, excelColumnIndex)]；第 4 行环境为 # 的列不导出
    for i, n in enumerate(names):
        if n is None or str(n).strip() == '':
            continue
        name = str(n).strip()
        env = str(envs[i]).strip() if i < len(envs) and envs[i] is not None else ''
        if env == '#':
            continue  # 说明 / 备注等非运行期数据
        typ = str(types[i]).strip() if i < len(types) and types[i] is not None else 'string'
        fields.append((name, typ, i))

    if not fields:
        raise ValueError(f'{path} 没有可导出字段（首列被标记为 #？）')
    if fields[0][0] not in ('id', 'key'):
        raise ValueError(f'{path} 首列必须是 id(int) 或 key(string)，实际 {fields[0][0]}')
    tkey = table_key(os.path.basename(path))
    if fields[0][0] == 'key' and tkey != LOCALIZATION_TABLE_KEY:
        raise ValueError(f'{path} 只有多语言表可以使用 key(string) 主键')

    data = []
    for r in rows[4:]:
        if r is None:
            continue
        if all(c is None or str(c).strip() == '' for c in r):
            continue
        rec = []
        for _, typ, ci in fields:
            v = r[ci] if ci < len(r) else None
            rec.append(convert(v, typ))
        data.append(rec)

    return {
        'id': table_id(os.path.basename(path)),
        'key': table_key(os.path.basename(path)),
        'names': [n for n, _, _ in fields],
        'types': [t for _, t, _ in fields],
        'data': data,
    }


def _write(table):
    key = table['key']
    # 导出数据只落到 Data/Config（唯一出处）；运行期部署由构建脚本拷贝到 StreamingAssets
    os.makedirs(CONFIG_DIR, exist_ok=True)
    cfg_path = os.path.join(CONFIG_DIR, key + '.json')
    with open(cfg_path, 'w', encoding='utf-8') as fp:
        json.dump(table, fp, ensure_ascii=False, indent=2)

    # 二进制产物（与 Core/Config/ConfigBinary.cs 对齐）：体积小、解析快，运行时优先读 .bin
    write_binary(table, os.path.join(CONFIG_DIR, key + '.bin'))

    # 生成强类型 C# 访问器（编译期类型安全）→ Assets/Gen/Config（自动生成代码统一放 Gen）
    generate_cs(table, CS_GEN_DIR)
    return cfg_path


# ---------------- 二进制（与 Core/Config/ConfigBinary.cs 对齐） ----------------

BIN_MAGIC = b'ISCFG01'
BIN_VERSION = 1

# 表头类型串 -> 类型字节（ConfigType：Int=1 Float=2 String=3 Bool=4 IntArray=5 FloatArray=6 StringArray=7）
TYPE_BYTE = {
    'int': 1, 'float': 2, 'string': 3, 'bool': 4,
    'array<int>': 5, 'int[]': 5,
    'array<float>': 6, 'float[]': 6,
    'array': 7, 'array<string>': 7, 'string[]': 7,
}


def _bin_wstr(fp, s):
    b = ('' if s is None else str(s)).encode('utf-8')
    fp.write(struct.pack('<i', len(b)))
    fp.write(b)


def _bin_wval(fp, typ, v):
    t = (typ or 'string').strip().lower()
    if t == 'int':
        fp.write(struct.pack('<i', int(v or 0)))
    elif t == 'float':
        fp.write(struct.pack('<f', float(v or 0.0)))
    elif t == 'bool':
        fp.write(struct.pack('<B', 1 if v else 0))
    elif t in ('array<int>', 'int[]'):
        arr = [int(x) for x in (v or [])]
        fp.write(struct.pack('<i', len(arr)))
        for x in arr:
            fp.write(struct.pack('<i', x))
    elif t in ('array<float>', 'float[]'):
        arr = [float(x) for x in (v or [])]
        fp.write(struct.pack('<i', len(arr)))
        for x in arr:
            fp.write(struct.pack('<f', x))
    elif t in ('array', 'array<string>', 'string[]'):
        arr = [str(x) for x in (v or [])]
        fp.write(struct.pack('<i', len(arr)))
        for x in arr:
            _bin_wstr(fp, x)
    else:
        _bin_wstr(fp, v)


def write_binary(table, path):
    """写出配置表二进制（小端；格式见 Core/Config/ConfigBinary.cs 头注释）。"""
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, 'wb') as fp:
        fp.write(BIN_MAGIC)
        fp.write(struct.pack('<B', BIN_VERSION))
        fp.write(struct.pack('<i', table['id']))
        _bin_wstr(fp, table['key'])
        fp.write(struct.pack('<i', len(table['names'])))
        for name, typ in zip(table['names'], table['types']):
            _bin_wstr(fp, name)
            fp.write(struct.pack('<B', TYPE_BYTE.get((typ or 'string').strip().lower(), 3)))
        fp.write(struct.pack('<i', len(table['data'])))
        for row in table['data']:
            for typ, v in zip(table['types'], row):
                _bin_wval(fp, typ, v)


# ---------------- C# 强类型代码生成 ----------------

CS_TYPE = {
    'int': 'int', 'float': 'float', 'bool': 'bool',
    'array<int>': 'int[]', 'int[]': 'int[]',
    'array<float>': 'float[]', 'float[]': 'float[]',
    'array': 'string[]', 'array<string>': 'string[]', 'string[]': 'string[]',
}
CS_GETTER = {
    'int': 'GetInt', 'float': 'GetFloat', 'bool': 'GetBool',
    'array<int>': 'GetIntArray', 'int[]': 'GetIntArray',
    'array<float>': 'GetFloatArray', 'float[]': 'GetFloatArray',
    'array': 'GetStringArray', 'array<string>': 'GetStringArray', 'string[]': 'GetStringArray',
}


def _pascal(name):
    if not name:
        return name
    return name[0].upper() + name[1:]


def generate_cs(table, out_dir):
    """按表头类型生成强类型记录类 + 访问器（编译期检查字段名/类型）。"""
    key = table['key']
    names = table['names']
    types = [str(t).strip().lower() for t in table['types']]
    fields = []
    for name, typ in zip(names, types):
        csharp_type = CS_TYPE.get(typ, 'string')
        getter = CS_GETTER.get(typ, 'GetString')
        fields.append((name, _pascal(name), csharp_type, getter))

    pk_name = names[0]
    pk_prop = _pascal(pk_name)          # Id / Key
    pk_type = CS_TYPE.get(types[0], 'string')
    pk_getter = CS_GETTER.get(types[0], 'GetString')

    lines = []
    lines.append('// <auto-generated by Data/Excel/exporter.py —— 请勿手改，改 Excel 后重新导出。>')
    lines.append('using System.Collections.Generic;')
    lines.append('using ImmortalSect.Core.Config;')
    lines.append('')
    lines.append('namespace ImmortalSect.Gen.Config')
    lines.append('{')
    lines.append('    /// <summary>%s 表强类型记录（表 %d，导出工具生成，编译期类型安全）。</summary>' % (key, table['id']))
    lines.append('    public sealed class %sRecord' % key)
    lines.append('    {')
    for name, prop, csharp_type, _ in fields:
        lines.append('        public %s %s;' % (csharp_type, prop))
    lines.append('')
    lines.append('        public static %sRecord From(ConfigRow row)' % key)
    lines.append('        {')
    lines.append('            return new %sRecord' % key)
    lines.append('            {')
    for name, prop, _, getter in fields:
        lines.append('                %s = row.%s("%s"),' % (prop, getter, name))
    lines.append('            };')
    lines.append('        }')
    lines.append('    }')
    lines.append('')
    lines.append('    /// <summary>%s 表强类型访问器（按需加载 + 按主键索引）。</summary>' % key)
    lines.append('    public static class %sTable' % key)
    lines.append('    {')
    lines.append('        public static List<%sRecord> Load(ConfigTable table)' % key)
    lines.append('        {')
    lines.append('            var list = new List<%sRecord>(table.Rows.Count);' % key)
    lines.append('            foreach (var row in table.Rows)')
    lines.append('                list.Add(%sRecord.From(row));' % key)
    lines.append('            return list;')
    lines.append('        }')
    lines.append('')
    lines.append('        public static Dictionary<%s, %sRecord> ByKey(ConfigTable table)' % (pk_type, key))
    lines.append('        {')
    lines.append('            var map = new Dictionary<%s, %sRecord>(table.Rows.Count);' % (pk_type, key))
    lines.append('            foreach (var row in table.Rows)')
    lines.append('            {')
    lines.append('                var record = %sRecord.From(row);' % key)
    lines.append('                map[record.%s] = record;' % pk_prop)
    lines.append('            }')
    lines.append('            return map;')
    lines.append('        }')
    lines.append('    }')
    lines.append('}')

    os.makedirs(out_dir, exist_ok=True)
    path = os.path.join(out_dir, key + 'Table.g.cs')
    with open(path, 'w', encoding='utf-8') as fp:
        fp.write('\n'.join(lines) + '\n')
    return path


def _md5(path):
    h = hashlib.md5()
    with open(path, 'rb') as fp:
        for chunk in iter(lambda: fp.read(65536), b''):
            h.update(chunk)
    return h.hexdigest()


def _load_manifest():
    if os.path.exists(MANIFEST):
        with open(MANIFEST, encoding='utf-8') as fp:
            return json.load(fp)
    return {}


def _save_manifest(m):
    os.makedirs(CONFIG_DIR, exist_ok=True)
    with open(MANIFEST, 'w', encoding='utf-8') as fp:
        json.dump(m, fp, ensure_ascii=False, indent=2)


def _list_excel():
    return sorted(f for f in os.listdir(EXCEL_DIR) if f.endswith('.xlsx') and not f.startswith('~$'))


def is_string_keyed(table):
    """多语言表：首列为 key(string)，没有 int id。"""
    return (bool(table['names']) and table['names'][0] == 'key'
            and str(table['types'][0]).strip().lower() == 'string')


KEY_PATTERN = re.compile(r'^\d{4}_[A-Za-z][A-Za-z0-9]*_[A-Za-z][A-Za-z0-9]*_\d+$')
GLOBAL_KEY_PATTERN = re.compile(r'^global_[a-z][a-z0-9]*(?:_[a-z0-9]+)*_\d{4}$')
HAN_PATTERN = re.compile(r'[\u3000-\u303f\u3400-\u4dbf\u4e00-\u9fff\uf900-\ufaff]')
TEXT_FIELDS = ('name', 'desc', 'tipText')


def _iter_strings(value):
    if isinstance(value, str):
        yield value
    elif isinstance(value, list):
        for item in value:
            if isinstance(item, str):
                yield item


def _expected_text_key(table, field, data_id):
    return '%s_%s_%s_%s' % (table['id'], table['key'], field, data_id)


def localization_report(tables):
    """校验多语言与导出数据规范，返回可直接落盘的报告。

    检查项：
      - 多语言 key 重复 / 缺译 / 未被引用
      - 展示文本字段（name / desc / tipText）必须直接填写 {表id}_{表名}_{字段}_{数据id}
      - 被引用的多语言 key 必须存在于 9901 多语言表
      - 非多语言表导出的字符串不得包含中文（数据应全英文）
      - 各表数据 id 重复
    """
    localization = next((t for t in tables if t['key'] == LOCALIZATION_TABLE_KEY), None)
    report = {
        'languages': [],
        'entries': 0,
        'missingKeys': [],
        'unusedKeys': [],
        'formatErrors': [],
        'duplicateKeys': [],
        'duplicateIds': [],
        'missingTranslations': [],
        'nonEnglishValues': [],
    }

    entries = {}
    if localization is not None:
        if not is_string_keyed(localization):
            report['formatErrors'].append({
                'table': LOCALIZATION_TABLE_KEY, 'field': 'key',
                'reason': 'primary-key-not-string', 'actual': localization['names'][0]})
        else:
            languages = [n for n in localization['names'][1:] if n != 'remark']
            report['languages'] = languages
            for row in localization['data']:
                key = row[0]
                if key is None or str(key).strip() == '':
                    report['formatErrors'].append({
                        'table': LOCALIZATION_TABLE_KEY, 'row': None, 'field': 'key', 'reason': 'empty-key'})
                    continue
                key = str(key)
                if key in entries:
                    report['duplicateKeys'].append(key)
                else:
                    entries[key] = row
                for i, language in enumerate(languages, start=1):
                    value = row[i] if i < len(row) else None
                    if value is None or str(value).strip() == '':
                        report['missingTranslations'].append({'key': key, 'language': language})
    report['entries'] = len(entries)

    used = set()
    for table in tables:
        if table['key'] == LOCALIZATION_TABLE_KEY or is_string_keyed(table):
            continue
        names = table['names']
        seen_ids = []
        for row in table['data']:
            data_id = row[0] if row else None
            if data_id is not None:
                if data_id in seen_ids:
                    report['duplicateIds'].append({'table': table['key'], 'id': data_id})
                seen_ids.append(data_id)

            for index, name in enumerate(names):
                value = row[index] if index < len(row) else None

                if name in TEXT_FIELDS:
                    if value is None or str(value).strip() == '':
                        continue  # 源文本为空：不生成 key
                    value = str(value)
                    expected = _expected_text_key(table, name, data_id)
                    if value != expected:
                        report['formatErrors'].append({
                            'table': table['key'], 'row': data_id, 'field': name,
                            'reason': 'text-not-key', 'expected': expected, 'actual': value})
                        continue
                    used.add(value)

                for text in _iter_strings(value):
                    if KEY_PATTERN.match(text) or GLOBAL_KEY_PATTERN.match(text):
                        if text not in entries:
                            report['missingKeys'].append({
                                'table': table['key'], 'row': data_id, 'field': name, 'key': text})
                    elif HAN_PATTERN.search(text):
                        report['nonEnglishValues'].append({
                            'table': table['key'], 'row': data_id, 'field': name, 'value': text})

    report['unusedKeys'] = sorted(
        key for key in entries
        if key not in used and not key.startswith(GLOBAL_KEY_PREFIX))
    return report


def _write_report(report):
    os.makedirs(CONFIG_DIR, exist_ok=True)
    with open(REPORT, 'w', encoding='utf-8') as fp:
        json.dump(report, fp, ensure_ascii=False, indent=2)
    print('[i18n] 语言 %s · 条目 %d · 缺 key %d · 格式错误 %d · 重复 key %d · 重复 id %d · 缺译 %d · 未使用 %d · 非英文 %d'
          % ('/'.join(report['languages']) or '-', report['entries'],
             len(report['missingKeys']), len(report['formatErrors']),
             len(report['duplicateKeys']), len(report['duplicateIds']),
             len(report['missingTranslations']), len(report['unusedKeys']),
             len(report['nonEnglishValues'])))
    for item in report['missingKeys'][:10]:
        print('  [缺 key] %s.%s id=%s → %s'
              % (item['table'], item['field'], item['row'], item['key']))
    for item in report['formatErrors'][:10]:
        print('  [格式] %s' % json.dumps(item, ensure_ascii=False))
    for item in report['missingTranslations'][:10]:
        print('  [缺译] %s → %s' % (item['key'], item['language']))
    for item in report['nonEnglishValues'][:10]:
        print('  [非英文] %s.%s id=%s = %s'
              % (item['table'], item['field'], item['row'], item['value']))


def export_full():
    """全量导出：导出所有表并重建清单。"""
    manifest = {}
    exported = []
    tables = []
    for f in _list_excel():
        table = parse_table(os.path.join(EXCEL_DIR, f))
        _write(table)
        tables.append(table)
        manifest[f] = _md5(os.path.join(EXCEL_DIR, f))
        exported.append(table['key'])
    _save_manifest(manifest)
    _write_report(localization_report(tables))
    return exported


def export_incremental():
    """增量导出：仅导出源文件 md5 变化的表，并清理已删除表。

    多语言校验需要全部表参与，因此会读取（但不重写）所有表。
    """
    files = _list_excel()
    manifest = _load_manifest()
    exported = []
    tables = []
    for f in files:
        src = os.path.join(EXCEL_DIR, f)
        table = parse_table(src)
        tables.append(table)
        md5 = _md5(src)
        if manifest.get(f) == md5:
            continue
        _write(table)
        manifest[f] = md5
        exported.append(table['key'])

    # 清理源文件已删除的表的产物
    valid = set(files)
    for f in list(manifest.keys()):
        if f not in valid:
            key = table_key(f)
            for ext in ('.json', '.bin'):
                p = os.path.join(CONFIG_DIR, key + ext)
                if os.path.exists(p):
                    os.remove(p)
            cs = os.path.join(CS_GEN_DIR, key + 'Table.g.cs')
            if os.path.exists(cs):
                os.remove(cs)
            del manifest[f]

    _save_manifest(manifest)
    _write_report(localization_report(tables))
    return exported
