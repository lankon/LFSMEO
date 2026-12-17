using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

using ProbeTester.Base.MappingModule;

namespace ProbeTester.Logic.MappingModule
{
    /// <summary>
    /// 讀取晶圓測試檔及各測試項目的繪圖條件。
    /// </summary>
    public class MappingFile
    {
        #region parameter
        private readonly Dictionary<string, MappingCondition> Conditions = new Dictionary<string, MappingCondition>();  // 各項目的繪圖條件
        internal List<Dictionary<string, string>> CellInfo { get; private set; } = new List<Dictionary<string, string>>();  // 首列為欄名
        public IEnumerable<string> TestItems  // 解析後的測試欄名
        {
            get { return CellInfo.Count == 0 ? Enumerable.Empty<string>() : CellInfo[0].Keys; }
        }
        #endregion

        #region private function
        private void ValidateCellInfo(List<Dictionary<string, string>> rows, MappingSetting setting)
        {
            CheckLoadFileCondition(setting);
            if (rows.Count <= 1)
                throw new InvalidOperationException("Please Load Wafer Data");

            foreach (var row in rows.Skip(1))
            {
                string x, y;   // 原始座標文字
                int position;  // 整數座標
                if (!row.TryGetValue(setting.XKeyWord, out x) || !int.TryParse(x, out position) ||
                    !row.TryGetValue(setting.YKeyWord, out y) || !int.TryParse(y, out position))
                    throw new InvalidOperationException("Invalid X/Y coordinate in wafer data.");
            }
        }
        #endregion

        #region public function
        public void CheckLoadFileCondition(MappingSetting setting)
        {
            if (string.IsNullOrWhiteSpace(setting.XKeyWord))
                throw new InvalidOperationException("Please Enter X Coordinate Key Word");
            if (string.IsNullOrWhiteSpace(setting.YKeyWord))
                throw new InvalidOperationException("Please Enter Y Coordinate Key Word");
        }
        public List<Dictionary<string, string>> ReadCellInfo(string path, MappingSetting setting)
        {
            CheckLoadFileCondition(setting);
            var rows = new List<Dictionary<string, string>>();  // 欄名及晶粒資料
            string[] headers = null;                           // 座標所在的標題列
            string[] items = null;                             // Poworld 測試項目
            char separator = setting.Customer == 1 ? '\t' : ',';  // AMIDA 使用 Tab 分隔
            int skip_rows = 0;                                 // 標題後略過的列數

            foreach (string line in File.ReadLines(path))
            {
                string[] fields = line.Split(separator);  // 當列欄位
                if (headers == null)
                {
                    string[] names = fields.Select(field => field.Trim()).ToArray();  // 去除欄名前後空白
                    if (setting.Customer == 2 && line.Contains("Std. Item"))
                        items = names;
                    if (!names.Contains(setting.XKeyWord))
                        continue;

                    headers = names;
                    if (items != null)
                    {
                        // Poworld 從第六欄起使用 Std. Item 的項目名稱。
                        Array.Resize(ref headers, Math.Max(headers.Length, items.Length + 5));
                        Array.Copy(items, 0, headers, 5, items.Length);
                    }
                    skip_rows = setting.Customer == 1 ? 3 : 0;
                }
                else if (skip_rows > 0)
                {
                    skip_rows--;
                    continue;
                }

                var row = new Dictionary<string, string>();  // 當列欄名及數值
                for (int i = 0; i < fields.Length; i++)
                    row[headers[i]] = fields[i];
                rows.Add(row);
            }
            return rows;
        }
        public void Load(string path, MappingSetting setting)
        {
            var rows = ReadCellInfo(path, setting);  // 驗證成功後才替換前次資料
            ValidateCellInfo(rows, setting);
            CellInfo = rows;
        }
        public MappingData CreateMapping(MappingCondition condition, MappingSetting setting, out MappingColor scale)
        {
            ValidateCellInfo(CellInfo, setting);
            if (string.IsNullOrWhiteSpace(condition.Item))
                throw new InvalidOperationException("Please Select Test Item");

            var data = new MappingData(setting.XDirection, setting.YDirection);  // 全片晶粒
            var colors = new MappingColor(condition);                           // 本次繪圖色階
            foreach (var row in CellInfo.Skip(1))
            {
                string value;  // 指定項目的量測值
                row.TryGetValue(condition.Item, out value);
                data.Add(int.Parse(row[setting.XKeyWord]), int.Parse(row[setting.YKeyWord]),
                         colors.AddValue(value, condition.Item));
            }
            scale = colors;
            return data;
        }
        public void LoadTestItemCondition(string path)
        {
            Conditions.Clear();
            if (!File.Exists(path))
                return;

            foreach (string line in File.ReadLines(path).Skip(1))
            {
                string[] fields = line.Split(',');  // 項目、起點、終點、間距
                Conditions[fields[0]] = new MappingCondition
                {
                    Item = fields[0], Start = fields[1], End = fields[2], Step = fields[3]
                };
            }
        }
        public bool TryGetTestItemCondition(string item, out MappingCondition condition)
        {
            return Conditions.TryGetValue(item, out condition);
        }
        public void SaveTestItemCondition(string path, MappingCondition condition)
        {
            Conditions[condition.Item] = condition;
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            using (var writer = new StreamWriter(path))
            {
                writer.WriteLine("Item,Start,End,Step");
                foreach (var item in Conditions.Values)
                    writer.WriteLine($"{item.Item},{item.Start},{item.End},{item.Step}");
            }
        }
        #endregion
    }
}
