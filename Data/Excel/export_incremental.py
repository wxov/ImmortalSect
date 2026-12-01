# -*- coding: utf-8 -*-
"""增量导出：仅导出源文件（md5）有变更的配置表，并更新 _manifest.json。

用法：python export_incremental.py
"""
import exporter

if __name__ == '__main__':
    exported = exporter.export_incremental()
    if exported:
        print(f'[增量导出] 更新 {len(exported)} 张表：{", ".join(exported)}')
    else:
        print('[增量导出] 无变更，跳过')
