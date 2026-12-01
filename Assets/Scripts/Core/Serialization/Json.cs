using System;
using System.Collections.Generic;
using System.Text;

namespace ImmortalSect.Core.Serialization
{
    /// <summary>
    /// 极简 JSON 解析器（零依赖，纯 C#）：支持 object / array / string / number / bool / null。
    /// 用于解析配置导出产物（Python json.dump 输出），避免 Core/Game 层引入外部 JSON 库。
    /// </summary>
    public static class Json
    {
        public static object Parse(string text)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            int i = 0;
            SkipWs(text, ref i);
            object value = ParseValue(text, ref i);
            SkipWs(text, ref i);
            if (i < text.Length)
                throw new FormatException($"JSON 在位置 {i} 存在多余内容");
            return value;
        }

        private static object ParseValue(string s, ref int i)
        {
            if (i >= s.Length) throw new FormatException("JSON 意外结束");
            switch (s[i])
            {
                case '{': return ParseObject(s, ref i);
                case '[': return ParseArray(s, ref i);
                case '"': return ParseString(s, ref i);
                case 't': Expect(s, ref i, "true"); return true;
                case 'f': Expect(s, ref i, "false"); return false;
                case 'n': Expect(s, ref i, "null"); return null;
                default: return ParseNumber(s, ref i);
            }
        }

        private static Dictionary<string, object> ParseObject(string s, ref int i)
        {
            var obj = new Dictionary<string, object>();
            i++; // '{'
            SkipWs(s, ref i);
            if (s[i] == '}') { i++; return obj; }
            while (true)
            {
                SkipWs(s, ref i);
                string key = ParseString(s, ref i);
                SkipWs(s, ref i);
                if (s[i] != ':') throw new FormatException($"JSON 缺少 ':'（位置 {i}）");
                i++;
                SkipWs(s, ref i);
                obj[key] = ParseValue(s, ref i);
                SkipWs(s, ref i);
                if (s[i] == '}') { i++; return obj; }
                if (s[i] != ',') throw new FormatException($"JSON 缺少 ','（位置 {i}）");
                i++;
            }
        }

        private static List<object> ParseArray(string s, ref int i)
        {
            var arr = new List<object>();
            i++; // '['
            SkipWs(s, ref i);
            if (s[i] == ']') { i++; return arr; }
            while (true)
            {
                SkipWs(s, ref i);
                arr.Add(ParseValue(s, ref i));
                SkipWs(s, ref i);
                if (s[i] == ']') { i++; return arr; }
                if (s[i] != ',') throw new FormatException($"JSON 缺少 ','（位置 {i}）");
                i++;
            }
        }

        private static string ParseString(string s, ref int i)
        {
            i++; // 跳过开引号
            var sb = new StringBuilder();
            while (true)
            {
                if (i >= s.Length) throw new FormatException("JSON 字符串未闭合");
                char c = s[i];
                if (c == '"') { i++; return sb.ToString(); }
                if (c != '\\') { sb.Append(c); i++; continue; }

                i++; // 跳过反斜杠
                char e = s[i];
                switch (e)
                {
                    case '"': sb.Append('"'); i++; break;
                    case '\\': sb.Append('\\'); i++; break;
                    case '/': sb.Append('/'); i++; break;
                    case 'n': sb.Append('\n'); i++; break;
                    case 't': sb.Append('\t'); i++; break;
                    case 'r': sb.Append('\r'); i++; break;
                    case 'b': sb.Append('\b'); i++; break;
                    case 'f': sb.Append('\f'); i++; break;
                    case 'u':
                        {
                            int code = 0;
                            for (int k = 0; k < 4; k++)
                            {
                                i++;
                                int d = HexVal(s[i]);
                                if (d < 0) throw new FormatException("JSON 非法 \\u 转义");
                                code = code * 16 + d;
                            }
                            sb.Append((char)code);
                            i++;
                        }
                        break;
                    default: throw new FormatException($"JSON 非法转义 \\{e}");
                }
            }
        }

        private static object ParseNumber(string s, ref int i)
        {
            int start = i;
            if (s[i] == '-') i++;
            while (i < s.Length && char.IsDigit(s[i])) i++;
            bool isFloat = false;
            if (i < s.Length && s[i] == '.')
            {
                isFloat = true;
                i++;
                while (i < s.Length && char.IsDigit(s[i])) i++;
            }
            string num = s.Substring(start, i - start);
            if (isFloat)
                return double.Parse(num, System.Globalization.CultureInfo.InvariantCulture);
            return long.Parse(num, System.Globalization.CultureInfo.InvariantCulture);
        }

        private static void Expect(string s, ref int i, string word)
        {
            if (i + word.Length > s.Length || s.Substring(i, word.Length) != word)
                throw new FormatException($"JSON 非法字面量（位置 {i}）");
            i += word.Length;
        }

        private static void SkipWs(string s, ref int i)
        {
            while (i < s.Length && (s[i] == ' ' || s[i] == '\t' || s[i] == '\n' || s[i] == '\r')) i++;
        }

        private static int HexVal(char c)
        {
            if (c >= '0' && c <= '9') return c - '0';
            if (c >= 'a' && c <= 'f') return c - 'a' + 10;
            if (c >= 'A' && c <= 'F') return c - 'A' + 10;
            return -1;
        }

        // ---------- 序列化（写） ----------

        public static string Write(object value)
        {
            var sb = new StringBuilder();
            WriteValue(value, sb);
            return sb.ToString();
        }

        private static void WriteValue(object value, StringBuilder sb)
        {
            if (value == null) { sb.Append("null"); return; }
            switch (value)
            {
                case string s: WriteString(s, sb); return;
                case bool b: sb.Append(b ? "true" : "false"); return;
                case int i: sb.Append(i.ToString(System.Globalization.CultureInfo.InvariantCulture)); return;
                case long l: sb.Append(l.ToString(System.Globalization.CultureInfo.InvariantCulture)); return;
                case float f: sb.Append(f.ToString("R", System.Globalization.CultureInfo.InvariantCulture)); return;
                case double d: sb.Append(d.ToString("R", System.Globalization.CultureInfo.InvariantCulture)); return;
                case System.Collections.IDictionary dict: WriteDict(dict, sb); return;
                case System.Collections.IEnumerable list: WriteList(list, sb); return;
                default: throw new ArgumentException($"不支持的序列化类型 {value.GetType().FullName}");
            }
        }

        private static void WriteString(string s, StringBuilder sb)
        {
            sb.Append('"');
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\t': sb.Append("\\t"); break;
                    case '\r': sb.Append("\\r"); break;
                    default: sb.Append(c); break;
                }
            }
            sb.Append('"');
        }

        private static void WriteDict(System.Collections.IDictionary dict, StringBuilder sb)
        {
            sb.Append('{');
            bool first = true;
            foreach (System.Collections.DictionaryEntry entry in dict)
            {
                if (!first) sb.Append(',');
                first = false;
                WriteString(entry.Key.ToString(), sb);
                sb.Append(':');
                WriteValue(entry.Value, sb);
            }
            sb.Append('}');
        }

        private static void WriteList(System.Collections.IEnumerable list, StringBuilder sb)
        {
            sb.Append('[');
            bool first = true;
            foreach (object item in list)
            {
                if (!first) sb.Append(',');
                first = false;
                WriteValue(item, sb);
            }
            sb.Append(']');
        }
    }
}
