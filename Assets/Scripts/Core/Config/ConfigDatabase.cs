using System.Collections.Generic;
using System.IO;

namespace ImmortalSect.Core.Config
{
    /// <summary>
    /// 目录优先级的配置库：运行时**按需加载**单表（带缓存），支持热更 patch 目录覆盖。
    /// 查找顺序：目录按优先级从高到低（patch 目录在前、随包目录在后）；
    /// 每个目录内优先读 `<Key>.bin`（二进制），其次 `<Key>.json`。
    /// 热更：AssetBundle 由 Framework 下载并解压到 patch 目录 → 调 Invalidate(key) 或重建后即生效。
    /// </summary>
    public sealed class ConfigDatabase
    {
        private readonly List<string> _directories = new List<string>();
        private readonly Dictionary<string, ConfigTable> _cache = new Dictionary<string, ConfigTable>();

        /// <param name="directories">配置目录，按优先级从高到低（存在才生效）。</param>
        public ConfigDatabase(params string[] directories)
        {
            if (directories != null)
                foreach (var dir in directories)
                    AddDirectory(dir);
        }

        public void AddDirectory(string directory)
        {
            if (!string.IsNullOrEmpty(directory) && Directory.Exists(directory))
                _directories.Add(directory);
        }

        public int DirectoryCount => _directories.Count;
        public int CachedCount => _cache.Count;

        /// <summary>按需加载单表（缓存；patch 优先）；未找到返回 null。</summary>
        public ConfigTable Load(string key)
        {
            if (_cache.TryGetValue(key, out var cached))
                return cached;

            var path = FindFile(key);
            if (path == null)
                return null;

            var table = path.EndsWith(".bin")
                ? ConfigBinary.Read(path)
                : ConfigRepository.LoadFile(path);
            _cache[key] = table;
            return table;
        }

        public bool TryLoad(string key, out ConfigTable table)
        {
            table = Load(key);
            return table != null;
        }

        /// <summary>热更某张表后失效缓存（下次访问重读，patch 优先）。</summary>
        public void Invalidate(string key) => _cache.Remove(key);

        public void Clear() => _cache.Clear();

        /// <summary>加载全部可用表（跨目录叠加，高优先级目录覆盖低优先级）。</summary>
        public Dictionary<string, ConfigTable> LoadAll()
        {
            var result = new Dictionary<string, ConfigTable>();
            foreach (var key in ListKeys())
                if (Load(key) is ConfigTable table)
                    result[key] = table;
            return result;
        }

        private List<string> ListKeys()
        {
            var keys = new List<string>();
            foreach (var dir in _directories)
            {
                foreach (var file in Directory.GetFiles(dir))
                {
                    var name = Path.GetFileName(file);
                    if (name.StartsWith("_"))
                        continue;
                    string ext = Path.GetExtension(name);
                    if (ext != ".bin" && ext != ".json")
                        continue;
                    string key = name.Substring(0, name.Length - ext.Length);
                    if (!keys.Contains(key))
                        keys.Add(key);
                }
            }
            return keys;
        }

        private string FindFile(string key)
        {
            foreach (var dir in _directories)
            {
                var bin = Path.Combine(dir, key + ".bin");
                if (File.Exists(bin))
                    return bin;
                var json = Path.Combine(dir, key + ".json");
                if (File.Exists(json))
                    return json;
            }
            return null;
        }
    }
}
