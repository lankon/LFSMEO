# MappingModule

## 將畫布加入 WinForms 專案

只需要畫圖、框選及更新晶粒顏色時，加入下列四個檔案。使用 .NET Framework 的 `System.Drawing` 與 `System.Windows.Forms`。

- `Base/MappingData.cs` 保存各座標的顏色及整片晶圓範圍。
- `Base/MappingParameter.cs` 定義顯示模式與固定範圍。
- `Logic/MappingCalculator.cs` 換算晶粒與畫布座標。
- `UI/MappingDisplayPanel.cs` 提供顯示、選取及局部更新。

以下範例使用表單上的 `Pnl_Mapping`。先匯入 `ProbeTester.Base.MappingModule`、`ProbeTester.UI.MappingModule`、`System.Drawing` 和 `System.Windows.Forms`，再於 `InitializeComponent()` 後呼叫 `InitialMapping()`。

```csharp
private readonly MappingDisplayPanel MappingPanel = new MappingDisplayPanel();  // 晶圓畫布

private void InitialMapping()
{
    MappingPanel.Dock = DockStyle.Fill;
    Pnl_Mapping.Controls.Add(MappingPanel);
    MappingPanel.DieClicked += (sender, e) => Text = e.Coordinate.ToString();

    var data = new MappingData();  // 預設 X 往右增加，Y 往上增加
    data.Add(0, 0, Color.Gray);
    data.Add(1, 0, Color.Gray);
    data.Add(0, 1, Color.Gray);
    MappingPanel.SetMappingData(data);
}
```

`SetMappingData` 會複製晶粒資料。在 UI 執行緒建立畫布、載入資料及操作視圖。測試執行緒可呼叫 `MappingPanel.UpdateCellColor(1, 0, Color.Green)`，更新既有晶粒的顯示顏色。座標不存在時回傳 `false`。量測值及測試歷程由呼叫端保存。

左鍵點選晶粒，拖曳框選放大，右鍵取消選取。按滑鼠中鍵或呼叫 `FitWindow()` 可回到初始全圖，保留選取的晶粒及顏色。`Clear()` 清空畫布。`CreateImage()` 會回傳目前畫面的 Bitmap，使用完請呼叫 `Dispose()`。

每格邊長達 4 像素時，晶粒之間留 1 像素間距，達 20 像素時留 2 像素。小於 4 像素時整格填色。點擊間隙不會選取晶粒，仍可從間隙開始框選。

## ProbeTester 掃描顯示

掃描前由外部填入共用的 `ScanParameter`。晶圓中心、半徑、拍攝步距、晶粒間距及指定原點以 mm 為單位，像素尺寸以 mm/pixel 為單位。晶圓中心決定掃描路徑及固定顯示範圍，指定原點只用於掃描完成後重新編號。

`F_StartForm` 將 `IMappingDisplayService` 綁定至 `Pnl_MappingDock`。按 Mapping 下方的「Reset Zoom」可回到初始全圖。`Task_Scan` 在第一張找到晶粒的影像建立固定範圍，之後逐張傳入新增索引。

掃描完成時，`TryResetOrigin` 將晶粒與指定原點的 X、Y 距離分別除以 `PitchX`、`PitchY`，只接受合成距離不超過 0.5 Pitch 的晶粒。範圍內以機械距離最近的晶粒為新原點，同步平移晶粒和視窗索引，保留縮放與選取位置。若找不到符合條件的晶粒，則保留原有索引，記錄錯誤並回報掃描失敗。

## 載入測試檔及顯示色階

額外加入 `Logic/MappingFile.cs`、`Logic/MappingColor.cs` 與 `UI/MappingColorBar.cs`。匯入 `ProbeTester.Logic.MappingModule`，在表單放置名為 `ColorBar` 的 `MappingColorBar`。以下範例假設 CSV 包含 X、Y 及 VF 三欄。

```csharp
private void DrawFile(string path)
{
    var file = new MappingFile();  // 測試資料
    var setting = new MappingSetting { XKeyWord = "X", YKeyWord = "Y" };  // 座標欄名
    var condition = new MappingCondition { Item = "VF", Start = "0", End = "5", Step = "0.5" };  // 色階
    file.Load(path, setting);
    MappingColor scale;  // 各區間顏色及筆數
    var data = file.CreateMapping(condition, setting, out scale);  // 全片晶粒
    MappingPanel.SetMappingData(data);
    ColorBar.SetMappingColor(scale);
}
```

`Customer` 設為 0、1、2 分別讀取一般、AMIDA、Poworld 格式。每個軸可獨立設為 `-1` 來反向顯示。色階統計以載入的每筆資料為準，重複座標在畫布上保留最後顏色。框選與單顆更新不改變統計。

## 匯出

- `Logic/MappingExport.cs` 提供畫布與色階的 PNG 合成，以及整片晶圓的 BIN 文字圖。PNG 取目前視圖，TXT 使用原始資料。
- `Logic/MappingExport.Excel.cs` 另需 ClosedXML 與包含 `Result` 工作表的 Excel 範本。只需 PNG 或 TXT 時可省略此檔。
