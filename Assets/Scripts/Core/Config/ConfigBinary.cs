using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ImmortalSect.Core.Config
{
    /// <summary>
    /// 配置表二进制格式（与 Data/Excel/exporter.py 的 write_binary 对齐，小端）：
    ///   magic "ISCFG01" + version(byte=1)
    ///   int32 id
    ///   string key（int32 字节长 + UTF8）
    ///   int32 列数；每列：string 名 + byte 类型（见 ConfigType）
    ///   int32 行数；每行按列序写各字段值（int/float/bool/string/数组 = count + 元素）
    /// 相比 JSON：体积更小、解析更快，供运行时按需加载（.bin 优先于 .json）。
    /// </summary>
    public static class ConfigBinary
    {
        public const string Magic = "ISCFG01";
        public const byte Version = 1;

        // ---------------- 写入 ----------------

        public static void Write(ConfigTable table, string path)
        {
            using (var stream = File.Create(path))
                Write(table, stream);
        }

        public static void Write(ConfigTable table, Stream stream)
        {
            using (var writer = new BinaryWriter(stream, Encoding.UTF8, true))
            {
                writer.Write(Encoding.ASCII.GetBytes(Magic));
                writer.Write(Version);
                writer.Write(table.Id);
                WriteString(writer, table.Key);
                writer.Write(table.Columns.Length);
                for (int i = 0; i < table.Columns.Length; i++)
                {
                    WriteString(writer, table.Columns[i].Name);
                    writer.Write((byte)table.Columns[i].Type);
                }
                writer.Write(table.Rows.Count);
                foreach (var row in table.Rows)
                {
                    for (int c = 0; c < table.Columns.Length; c++)
                        WriteValue(writer, table.Columns[c].Type, row.Values[c]);
                }
            }
        }

        private static void WriteValue(BinaryWriter writer, ConfigType type, object value)
        {
            switch (type)
            {
                case ConfigType.Int: writer.Write(Convert.ToInt32(value)); break;
                case ConfigType.Float: writer.Write(Convert.ToSingle(value)); break;
                case ConfigType.Bool: writer.Write(Convert.ToBoolean(value) ? (byte)1 : (byte)0); break;
                case ConfigType.String: WriteString(writer, value as string ?? string.Empty); break;
                case ConfigType.IntArray:
                {
                    var arr = ToArray(value, Convert.ToInt32);
                    writer.Write(arr.Length);
                    for (int i = 0; i < arr.Length; i++) writer.Write(arr[i]);
                    break;
                }
                case ConfigType.FloatArray:
                {
                    var arr = ToArray(value, Convert.ToSingle);
                    writer.Write(arr.Length);
                    for (int i = 0; i < arr.Length; i++) writer.Write(arr[i]);
                    break;
                }
                case ConfigType.StringArray:
                {
                    var arr = ToArray(value, s => s as string ?? s?.ToString() ?? string.Empty);
                    writer.Write(arr.Length);
                    for (int i = 0; i < arr.Length; i++) WriteString(writer, arr[i]);
                    break;
                }
            }
        }

        private static T[] ToArray<T>(object value, Func<object, T> convert)
        {
            if (value is List<object> list)
            {
                var result = new T[list.Count];
                for (int i = 0; i < list.Count; i++)
                    result[i] = convert(list[i]);
                return result;
            }
            if (value is T[] array)
                return array;
            return Array.Empty<T>();
        }

        private static void WriteString(BinaryWriter writer, string value)
        {
            var bytes = Encoding.UTF8.GetBytes(value ?? string.Empty);
            writer.Write(bytes.Length);
            writer.Write(bytes);
        }

        // ---------------- 读取 ----------------

        public static ConfigTable Read(string path)
        {
            using (var stream = File.OpenRead(path))
                return Read(stream);
        }

        public static ConfigTable Read(Stream stream)
        {
            using (var reader = new BinaryReader(stream, Encoding.UTF8, true))
            {
                var magic = reader.ReadBytes(Magic.Length);
                if (Encoding.ASCII.GetString(magic) != Magic)
                    throw new InvalidDataException("[ConfigBinary] 非配置二进制文件（magic 不匹配）");
                byte version = reader.ReadByte();
                if (version != Version)
                    throw new InvalidDataException($"[ConfigBinary] 版本不兼容：{version}（当前 {Version}）");

                var table = new ConfigTable
                {
                    Id = reader.ReadInt32(),
                    Key = ReadString(reader),
                };

                int columnCount = reader.ReadInt32();
                table.Names = new string[columnCount];
                table.Columns = new ConfigColumn[columnCount];
                for (int i = 0; i < columnCount; i++)
                {
                    string name = ReadString(reader);
                    var type = (ConfigType)reader.ReadByte();
                    table.Names[i] = name;
                    table.Columns[i] = new ConfigColumn(name, type);
                }

                int rowCount = reader.ReadInt32();
                for (int r = 0; r < rowCount; r++)
                {
                    var values = new object[columnCount];
                    for (int c = 0; c < columnCount; c++)
                        values[c] = ReadValue(reader, table.Columns[c].Type);
                    table.Rows.Add(new ConfigRow(table.Columns, values));
                }
                return table;
            }
        }

        private static object ReadValue(BinaryReader reader, ConfigType type)
        {
            switch (type)
            {
                case ConfigType.Int: return reader.ReadInt32();
                case ConfigType.Float: return reader.ReadSingle();
                case ConfigType.Bool: return reader.ReadByte() != 0;
                case ConfigType.String: return ReadString(reader);
                case ConfigType.IntArray:
                {
                    int n = reader.ReadInt32();
                    var arr = new List<object>(n);
                    for (int i = 0; i < n; i++) arr.Add(reader.ReadInt32());
                    return arr;
                }
                case ConfigType.FloatArray:
                {
                    int n = reader.ReadInt32();
                    var arr = new List<object>(n);
                    for (int i = 0; i < n; i++) arr.Add(reader.ReadSingle());
                    return arr;
                }
                case ConfigType.StringArray:
                {
                    int n = reader.ReadInt32();
                    var arr = new List<object>(n);
                    for (int i = 0; i < n; i++) arr.Add(ReadString(reader));
                    return arr;
                }
                default: return null;
            }
        }

        private static string ReadString(BinaryReader reader)
        {
            int length = reader.ReadInt32();
            return Encoding.UTF8.GetString(reader.ReadBytes(length));
        }
    }
}
