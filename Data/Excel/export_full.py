# -*- coding: utf-8 -*-
"""全量导出：导出 Data/Excel/ 下所有配置表到 Data/Config/ 并拷贝到 Assets/Scripts/Gen/Config/。

用法：python export_full.py
"""
import exporter

if __name__ == '__main__':
    exported = exporter.export_full()
    print(f'[全量导出] 完成 {len(exported)} 张表：{", ".join(exported)}')
