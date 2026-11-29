using AGVDispatchingSystemEFModel;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

namespace AGVDispatchingSystemPrism.Common
{
    public class ExportCsv
    {
        LogClass logClass { get; set; }
        public ExportCsv()
        {
            logClass = new LogClass("导出文件成Excel的日志记录");
        }

        /// <summary>
        /// 导出泛型集合为 CSV（基于反射，无需 CsvHelper 依赖）
        /// </summary>
        public void Export_Tests<T>(string filePath, List<T> value) where T : class, new()
        {
            try
            {
                if (value == null || value.Count == 0) return;
                PropertyInfo[] props = typeof(T).GetProperties();
                var sb = new StringBuilder();
                // 表头
                sb.AppendLine(string.Join(",", props.Select(p => CsvEscape(p.Name))));
                // 数据行
                foreach (var item in value)
                {
                    var cells = props.Select(p =>
                    {
                        object v = p.GetValue(item, null);
                        return CsvEscape(v == null ? "" : v.ToString());
                    });
                    sb.AppendLine(string.Join(",", cells));
                }
                File.WriteAllText(filePath, sb.ToString(), Encoding.UTF8);
            }
            catch (Exception ex)
            {
                logClass.Push($"{filePath}:导出数据-{ex.Message}");
            }
        }

        /// <summary>
        /// 从 CSV 导入为泛型集合（基于反射，无需 CsvHelper 依赖）
        /// </summary>
        public List<T> Import_Tests<T>(string filePath) where T : class, new()
        {
            List<T> lists = new List<T>();
            try
            {
                if (!File.Exists(filePath)) return lists;
                string[] lines = File.ReadAllLines(filePath, Encoding.UTF8);
                if (lines.Length < 2) return lists;

                PropertyInfo[] props = typeof(T).GetProperties();
                string[] headers = ParseCsvLine(lines[0]);
                for (int i = 1; i < lines.Length; i++)
                {
                    string[] cells = ParseCsvLine(lines[i]);
                    T obj = new T();
                    for (int c = 0; c < props.Length && c < headers.Length && c < cells.Length; c++)
                    {
                        try
                        {
                            object v = Convert.ChangeType(cells[c], props[c].PropertyType);
                            props[c].SetValue(obj, v, null);
                        }
                        catch
                        {
                            // 转换失败则跳过该字段
                        }
                    }
                    lists.Add(obj);
                }
            }
            catch (Exception ex)
            {
                logClass.Push($"{filePath}:导入数据-{ex.Message}");
            }
            return lists;
        }

        private static string CsvEscape(string s)
        {
            if (s == null) return "";
            if (s.Contains(",") || s.Contains("\"") || s.Contains("\n") || s.Contains("\r"))
            {
                return "\"" + s.Replace("\"", "\"\"") + "\"";
            }
            return s;
        }

        private static string[] ParseCsvLine(string line)
        {
            var result = new List<string>();
            bool inQuotes = false;
            var sb = new StringBuilder();
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (inQuotes)
                {
                    if (c == '"')
                    {
                        if (i + 1 < line.Length && line[i + 1] == '"')
                        {
                            sb.Append('"');
                            i++;
                        }
                        else
                        {
                            inQuotes = false;
                        }
                    }
                    else
                    {
                        sb.Append(c);
                    }
                }
                else
                {
                    if (c == '"') inQuotes = true;
                    else if (c == ',') { result.Add(sb.ToString()); sb.Clear(); }
                    else sb.Append(c);
                }
            }
            result.Add(sb.ToString());
            return result.ToArray();
        }
    }
}
