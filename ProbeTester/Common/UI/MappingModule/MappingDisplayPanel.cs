using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

using ProbeTester.Base.MappingModule;
using ProbeTester.Logic.MappingModule;

namespace ProbeTester.UI.MappingModule
{
    /// <summary>
    /// 晶圓顯示元件。載入與縮放在 UI 執行緒執行，測試執行緒可逐顆更新顏色。
    /// </summary>
    public class MappingDisplayPanel : Panel
    {
        public MappingDisplayPanel()
        {
            UIThreadId = Thread.CurrentThread.ManagedThreadId;
            InitialDisplayPanel();
        }

        #region parameter
        private readonly int UIThreadId;                    // 建立元件的執行緒
        private readonly object DataLock = new object();    // 保護跨執行緒的顏色資料
        private Dictionary<Point, Color> CellColors = new Dictionary<Point, Color>(MappingPointComparer.Instance);  // 全片晶粒顏色
        private readonly Dictionary<Point, Color> PendingUpdates = new Dictionary<Point, Color>(MappingPointComparer.Instance);  // 等待重繪的晶粒
        private MappingCalculator Calculator = new MappingCalculator(new MappingData());  // 目前畫面座標
        private Bitmap MappingImage;                   // 畫布快取
        private bool FullRedrawPending;                // 等待整張重繪
        private bool RefreshPosted;                    // 已排入 UI 更新
        private bool HasCanvasSize;                    // 畫布有有效尺寸
        private bool DisplayDisposed;                  // 元件已釋放
        private int HandleVersion;                     // 辨識舊視窗的更新要求
        private Point StartPoint, EndPoint;            // 框選起點及終點，單位 Pixel
        private Point StartCoordinate;                 // 框選起點的晶粒索引
        private bool IsSelecting;                      // 正在框選
        private bool SuppressClick;                    // 拖曳結束不觸發點選
        private Point? SelectedCoordinate;             // 目前選取的晶粒
        private const int UpdateBatchSize = 256;       // 一次局部更新的晶粒數

        public event EventHandler<MappingDieEventArgs> DieClicked;
        public event EventHandler<MappingSelectionEventArgs> SelectionCompleted;
        public event EventHandler SelectionCleared;
        public event EventHandler ViewChanged;

        public bool ZoomOnSelection { get; set; } = true;  // 框選結束時自動放大
        public int CellCount { get { lock (DataLock) return CellColors.Count; } }  // 全片晶粒數
        public int PendingUpdateCount { get { lock (DataLock) return PendingUpdates.Count; } }  // 待更新數量
        public Point? SelectedDie { get { return SelectedCoordinate; } }  // 目前點選的晶粒
        #endregion

        #region private function
        private void InitialDisplayPanel()
        {
            DoubleBuffered = true;
            BackColor = Color.Black;
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);
            UpdateStyles();
            HasCanvasSize = ClientSize.Width > 0 && ClientSize.Height > 0;
        }
        private void CheckUIThread()
        {
            if (Thread.CurrentThread.ManagedThreadId != UIThreadId)
                throw new InvalidOperationException("Initialize and operate the view on the UI thread. UpdateCellColor may be called from a test thread.");
            if (DisplayDisposed)
                throw new ObjectDisposedException(nameof(MappingDisplayPanel));
        }
        private void ScheduleRefresh()
        {
            int version;  // 本次排程對應的視窗版本
            lock (DataLock)
            {
                // Handle 尚未建立或暫時被銷毀時保留資料，OnHandleCreated 會接續更新。
                if (DisplayDisposed || RefreshPosted || !IsHandleCreated || !HasCanvasSize ||
                    (!FullRedrawPending && PendingUpdates.Count == 0))
                    return;
                RefreshPosted = true;
                version = HandleVersion;
            }
            try
            {
                BeginInvoke(new Action(() => ProcessPendingRefresh(version)));
            }
            catch (InvalidOperationException)
            {
                lock (DataLock)
                {
                    if (version == HandleVersion)
                        RefreshPosted = false;
                }
            }
        }
        private void ProcessPendingRefresh(int version)
        {
            lock (DataLock)
            {
                if (DisplayDisposed || version != HandleVersion)
                    return;
            }
            try
            {
                RenderPendingCells(UpdateBatchSize);
            }
            finally
            {
                lock (DataLock)
                {
                    if (version == HandleVersion)
                        RefreshPosted = false;
                }
                ScheduleRefresh();
            }
        }
        private void RequestFullRedraw()
        {
            lock (DataLock)
                FullRedrawPending = true;
            ScheduleRefresh();
            Invalidate();
        }
        private bool TryGetCoordinate(PointF position, out Point coordinate)
        {
            coordinate = Point.Empty;
            return CellCount > 0 && Calculator.TryGetCoordinate(position, out coordinate);
        }
        private KeyValuePair<Point, Color>[] TakePendingUpdates(int batch_size, out bool full_redraw)
        {
            lock (DataLock)
            {
                full_redraw = FullRedrawPending || MappingImage == null || MappingImage.Size != ClientSize;
                if (full_redraw)
                {
                    KeyValuePair<Point, Color>[] cells = CellColors.ToArray();  // 完整畫面快照
                    FullRedrawPending = false;
                    PendingUpdates.Clear();
                    return cells;
                }

                // 取出與移除在同一個 lock 中完成，新進來的結果留給下一批處理。
                KeyValuePair<Point, Color>[] updates = PendingUpdates.Take(batch_size).ToArray();  // 本批更新內容
                foreach (KeyValuePair<Point, Color> update in updates)
                    PendingUpdates.Remove(update.Key);
                return updates;
            }
        }
        private void RebuildCanvas()
        {
            Bitmap image = new Bitmap(ClientSize.Width, ClientSize.Height);  // 新畫布
            Bitmap previous_image = MappingImage;  // 待釋放的舊畫布
            MappingImage = image;
            previous_image?.Dispose();
        }
        private Rectangle DrawCells(KeyValuePair<Point, Color>[] updates, bool clear_canvas)
        {
            Rectangle dirty_bounds = Rectangle.Empty;  // 需重繪的範圍
            using (Graphics graphics = Graphics.FromImage(MappingImage))
            {
                if (clear_canvas)
                    graphics.Clear(BackColor);
                foreach (KeyValuePair<Point, Color> update in updates)
                {
                    RectangleF bounds = Calculator.GetCellBounds(update.Key);  // 晶粒在畫面上的位置
                    if (bounds.IsEmpty)
                        continue;
                    using (SolidBrush brush = new SolidBrush(update.Value))
                        graphics.FillRectangle(brush, bounds);
                    Rectangle dirty = Rectangle.Ceiling(bounds);  // 單顆重繪範圍
                    dirty.Inflate(1, 1);
                    dirty_bounds = dirty_bounds.IsEmpty ? dirty : Rectangle.Union(dirty_bounds, dirty);
                }
            }
            return dirty_bounds;
        }
        private void RenderPendingCells(int batch_size)
        {
            if (DisplayDisposed || ClientSize.Width <= 0 || ClientSize.Height <= 0)
                return;

            bool full_redraw;  // 是否需要整張重繪
            KeyValuePair<Point, Color>[] updates = TakePendingUpdates(batch_size, out full_redraw);  // 待繪製的晶粒
            if (!full_redraw && updates.Length == 0)
                return;
            if (full_redraw)
                RebuildCanvas();

            Rectangle dirty_bounds = DrawCells(updates, full_redraw);  // 本批變更範圍
            if (full_redraw)
                Invalidate();
            else if (!dirty_bounds.IsEmpty)
                Invalidate(dirty_bounds);
        }
        private void CancelDrag()
        {
            IsSelecting = false;
            Capture = false;
            Invalidate();
        }
        private Rectangle GetSelectionRectangle()
        {
            return Rectangle.FromLTRB(Math.Min(StartPoint.X, EndPoint.X), Math.Min(StartPoint.Y, EndPoint.Y),
                                      Math.Max(StartPoint.X, EndPoint.X), Math.Max(StartPoint.Y, EndPoint.Y));
        }
        private void DrawOverlay(Graphics graphics)
        {
            if (SelectedCoordinate.HasValue)
            {
                RectangleF bounds = Calculator.GetCellBounds(SelectedCoordinate.Value);  // 選取框位置
                if (!bounds.IsEmpty)
                {
                    // DrawRectangle 會畫到右、下邊界，縮回一個像素以保留間隙。
                    if (Calculator.DieGap > 0)
                    {
                        bounds.Width--;
                        bounds.Height--;
                    }
                    using (Pen pen = new Pen(Color.Yellow, 1))
                        graphics.DrawRectangle(pen, bounds.X, bounds.Y, bounds.Width, bounds.Height);
                }
            }
            if (IsSelecting)
            {
                using (Pen pen = new Pen(Color.White, 1))
                    graphics.DrawRectangle(pen, GetSelectionRectangle());
            }
        }
        #endregion

        #region public function
        public void SetMappingData(MappingData data, MappingViewParameter view = null)
        {
            CheckUIThread();
            if (data == null)
                throw new ArgumentNullException(nameof(data));

            // 換圖後，呼叫端重複使用原始資料也不會影響畫面。
            var colors = data.CopyDies();  // 畫布專用的晶粒顏色
            lock (DataLock)
            {
                CellColors = colors;
                PendingUpdates.Clear();
            }
            CancelDrag();
            Calculator = new MappingCalculator(data, ClientSize, view);
            SelectedCoordinate = null;
            RequestFullRedraw();
            ViewChanged?.Invoke(this, EventArgs.Empty);
        }
        public void SetMappingData(IEnumerable<MappingCell> cells, int x_direction = 1, int y_direction = 1)
        {
            if (cells == null)
                throw new ArgumentNullException(nameof(cells));

            var data = new MappingData(x_direction, y_direction);  // 外部提供的晶粒清單
            foreach (var cell in cells)
                data.Add(cell.X, cell.Y, cell.Color);
            SetMappingData(data);
        }
        // 每張影像只排入新增的晶粒，保留目前的縮放範圍。
        public void AddCells(IEnumerable<Point> coordinates, Color color)
        {
            CheckUIThread();
            lock (DataLock)
            {
                foreach (var coordinate in coordinates)
                {
                    CellColors[coordinate] = color;
                    PendingUpdates[coordinate] = color;
                }
            }
            ScheduleRefresh();
        }
        public void ResetOrigin(Point origin)
        {
            CheckUIThread();
            
            if (origin.IsEmpty)
                return;

            // 晶粒、選取位置及顯示範圍使用相同的索引位移。
            Point Shift(Point point) => new Point(point.X - origin.X, point.Y - origin.Y);
            lock (DataLock)
            {
                CellColors = CellColors.ToDictionary(cell => Shift(cell.Key), cell => cell.Value, CellColors.Comparer);
                PendingUpdates.Clear();
            }
            Calculator.ResetOrigin(origin);
            if (SelectedCoordinate.HasValue)
                SelectedCoordinate = Shift(SelectedCoordinate.Value);
            if (IsSelecting)
                StartCoordinate = Shift(StartCoordinate);
            RequestFullRedraw();
            ViewChanged?.Invoke(this, EventArgs.Empty);
        }

        // 測試執行緒可直接呼叫。不等待 UI，不略過其他晶粒；同一顆只合併為最新顏色。
        // 此方法只更新顯示，量測值與測試歷程由測試流程保存。
        public bool UpdateCellColor(int x, int y, Color color)
        {
            Point coordinate = new Point(x, y);  // 待更新的晶粒座標
            lock (DataLock)
            {
                if (DisplayDisposed || !CellColors.ContainsKey(coordinate))
                    return false;
                CellColors[coordinate] = color;
                PendingUpdates[coordinate] = color;
            }
            ScheduleRefresh();
            return true;
        }
        public bool TryGetCellColor(int x, int y, out Color color)
        {
            lock (DataLock)
                return CellColors.TryGetValue(new Point(x, y), out color);
        }
        public bool TryGetDie(PointF position, out Point coordinate)
        {
            CheckUIThread();
            if (!TryGetCoordinate(position, out coordinate) ||
                (Calculator.DieGap > 0 && !Calculator.GetCellBounds(coordinate).Contains(position)))
                return false;
            lock (DataLock)
                return CellColors.ContainsKey(coordinate);
        }
        public RectangleF GetDieBounds(int x, int y)
        {
            CheckUIThread();
            return Calculator.GetCellBounds(new Point(x, y));
        }
        public void FitWindow()
        {
            CheckUIThread();
            CancelDrag();
            Calculator.FitWindow();
            RequestFullRedraw();
            ViewChanged?.Invoke(this, EventArgs.Empty);
        }
        public bool ZoomToArea(Point start, Point end)
        {
            CheckUIThread();
            lock (DataLock)
            {
                if (!Calculator.ZoomToArea(start, end, CellColors.Keys))
                    return false;
            }
            CancelDrag();
            RequestFullRedraw();
            ViewChanged?.Invoke(this, EventArgs.Empty);
            return true;
        }
        public void CancelSelection()
        {
            CheckUIThread();
            SelectedCoordinate = null;
            CancelDrag();
            SelectionCleared?.Invoke(this, EventArgs.Empty);
        }
        public void Clear()
        {
            SetMappingData(new MappingData());
        }

        // 呼叫端負責 Dispose 回傳的圖片；只在匯出時才複製完整畫布。
        public Bitmap CreateImage(bool include_overlay = true)
        {
            CheckUIThread();
            if (ClientSize.Width <= 0 || ClientSize.Height <= 0)
                throw new InvalidOperationException("Canvas width and height must be positive.");
            RenderPendingCells(int.MaxValue);
            Bitmap image = (Bitmap)MappingImage.Clone();  // 匯出用畫面副本
            if (include_overlay)
            {
                using (Graphics graphics = Graphics.FromImage(image))
                    DrawOverlay(graphics);
            }
            return image;
        }
        #endregion

        #region control event
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ScheduleRefresh();
        }
        protected override void OnHandleDestroyed(EventArgs e)
        {
            lock (DataLock)
            {
                HandleVersion++;
                RefreshPosted = false;
            }
            base.OnHandleDestroyed(e);
        }
        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (CellColors == null || DisplayDisposed)
                return;
            lock (DataLock)
                HasCanvasSize = ClientSize.Width > 0 && ClientSize.Height > 0;
            CancelDrag();
            Calculator.Resize(ClientSize);
            RequestFullRedraw();
        }
        protected override void OnBackColorChanged(EventArgs e)
        {
            base.OnBackColorChanged(e);
            if (CellColors != null && !DisplayDisposed)
                RequestFullRedraw();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            if (DisplayDisposed)
                return;
            bool full_redraw;  // 是否需要整張重繪
            lock (DataLock)
                full_redraw = FullRedrawPending;
            if (full_redraw || MappingImage == null || MappingImage.Size != ClientSize)
                RenderPendingCells(UpdateBatchSize);
            if (MappingImage != null && !e.ClipRectangle.IsEmpty)
                e.Graphics.DrawImage(MappingImage, e.ClipRectangle, e.ClipRectangle, GraphicsUnit.Pixel);
            DrawOverlay(e.Graphics);
            base.OnPaint(e);
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            SuppressClick = false;
            if (e.Button != MouseButtons.Left || !TryGetCoordinate(e.Location, out StartCoordinate))
                return;
            StartPoint = EndPoint = e.Location;
            IsSelecting = true;
            Capture = true;
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!IsSelecting)
                return;
            Rectangle old_bounds = GetSelectionRectangle();  // 上一個選取框
            EndPoint = e.Location;
            Rectangle dirty = Rectangle.Union(old_bounds, GetSelectionRectangle());  // 新舊選取框的聯集
            dirty.Inflate(2, 2);
            Invalidate(dirty);
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (!IsSelecting || e.Button != MouseButtons.Left)
                return;
            EndPoint = e.Location;
            Point end_coordinate = Calculator.GetCoordinate(e.Location);  // 選取終點
            CancelDrag();
            if (EndPoint == StartPoint)
                return;
            SuppressClick = true;
            if (ZoomOnSelection)
                ZoomToArea(StartCoordinate, end_coordinate);
            SelectionCompleted?.Invoke(this, new MappingSelectionEventArgs(StartCoordinate, end_coordinate));
        }
        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button == MouseButtons.Middle)
            {
                FitWindow();
                return;
            }
            if (e.Button == MouseButtons.Right)
            {
                CancelSelection();
                return;
            }
            Point coordinate;  // 點選的晶粒座標
            if (SuppressClick || (IsSelecting && StartPoint != e.Location) ||
                e.Button != MouseButtons.Left || !TryGetDie(e.Location, out coordinate))
                return;
            SelectedCoordinate = coordinate;
            Invalidate();
            DieClicked?.Invoke(this, new MappingDieEventArgs(coordinate));
        }
        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (!Capture)
            {
                IsSelecting = false;
                Invalidate();
            }
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                lock (DataLock)
                {
                    DisplayDisposed = true;
                    CellColors.Clear();
                    PendingUpdates.Clear();
                }
                MappingImage?.Dispose();
                MappingImage = null;
            }
            base.Dispose(disposing);
        }
        #endregion
    }

    public sealed class MappingDieEventArgs : EventArgs
    {
        public MappingDieEventArgs(Point coordinate)
        {
            Coordinate = coordinate;
        }
        public Point Coordinate { get; private set; }
    }

    public sealed class MappingSelectionEventArgs : EventArgs
    {
        public MappingSelectionEventArgs(Point start, Point end)
        {
            Start = start;
            End = end;
        }
        public Point Start { get; private set; }
        public Point End { get; private set; }
    }
}
