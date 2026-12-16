using System;
using System.Collections.Generic;
using Microsoft.Extensions.DependencyInjection;
using System.Drawing;

using ToolFunction;
using DeviceCore;
using ProbeTester.Base;
using ProbeTester.Series;

namespace ProbeTester.Logic
{
    #region Task
    /// <summary>
    /// 根據外部傳入的晶粒辨識結果，規劃下一個掃描位置並執行 XY 移動。
    /// 每次到位後回傳成功；同一個實例保留整片掃描的路徑紀錄。
    /// </summary>
    public class SubTask_ScanGotoNextPos : IBaseTask<SubTask_ScanGotoNextPos.WORK>
    {
        public SubTask_ScanGotoNextPos(IBaseTaskDependence dependencies,
                                         IF_StateControl f_StateControl,
                                         string set_state = "Default")
                                         : base(dependencies)
        {
            TaskName = this.GetType().Name;
            State = WORK.INITIAL;

            switch (set_state)
            {
                default:
                    State = WORK.INITIAL;
                    break;
            }
            Tool.SaveLogToFile($"{TaskName} Start", level: "INF");

            F_StateControl = f_StateControl;
        }

        #region parameter
        private IMachineContext MachineContext;
        private IF_StateControl F_StateControl;
        // 步距單位 mm，需配合相機有效視野保留重疊。
        public double ScanStepX { get; set; } = 1.0;
        public double ScanStepY { get; set; } = 1.0;
        // 有晶粒位置周圍的確認帶；不是以局部空列判定整片結束。
        public int EmptyConfirmCount { get; set; } = 2;
        public int SettleTimeMs { get; set; } = 100;
        public int MoveTimeoutMs { get; set; } = 30000;
        public double PositionTolerance { get; set; } = 0.001;
        public bool IsScanComplete { get; private set; }
        public string LastError { get; private set; }
        public int ScannedCount
        {
            get
            {
                return ScannedPositions.Count;
            }
        }
        public int PendingCount
        {
            get
            {
                return PendingPositions.Count;
            }
        }

        private HashSet<Point> ScannedPositions = new HashSet<Point>();
        private HashSet<Point> PendingPositions = new HashSet<Point>();
        private double PathStepX;
        private double PathStepY;
        private int PathConfirmCount;
        private int ScanDirection = 1;
        private Point CurrentGrid;
        private double StartX;
        private double StartY;
        private double TargetX;
        private double TargetY;
        private Point TargetGrid;
        private int MoveTick;
        private int SettleTick;
        private bool Moving;
        private bool HasScanResult;
        private bool ScanResult;
        public enum WORK
        {
            NONE,
            INITIAL,
            IDLE,

            RECORD_SCAN_RESULT,

            GOTO_NEXT_SCAN_POSITION,
            WAIT_GOTO_NEXT_SCAN_POSITION,
            WAIT_SETTLE,

            END,

            SUCCESS,
            FAIL,

            PAUSE,
            ABORT,
            CONTINUE,
        }
        #endregion

        #region private function
        protected override void Transition(WORK target)
        {
            if (target != State) //狀態有變化時紀錄
            {
                Tool.SaveLogToFile($"[Task]({TaskName})" + target.ToString());
                F_StateControl.UpdateTask($"({TaskName})\n" + target.ToString());
            }

            State = target;
        }
        protected override WORK AbortState(WORK target)
        {
            WORK target_work = WORK.NONE;

            switch (target)
            {
                //case WORK.RUNNING_2: target_work = WORK.RUNNING_ABORT; break;
                default: target_work = WORK.ABORT; break;
            }

            return target_work;
        }
        private void Preset()
        {
            MachineContext = Deps.ServiceProvider.GetRequiredService<IMachineContext>();
        }
        /// <summary>
        /// 以整數網格避免重拍。有晶粒才擴展周圍（包含斜向）的待掃位置。
        /// 同列前方優先，否則選擇實際 XY 距離最近的待掃位置。
        /// 適用於在拍攝網格上連通的晶粒區域，起點必須能辨識到晶粒。
        /// </summary>
        private void InitializeScanPath()
        {
            PathStepX = ScanStepX;
            PathStepY = ScanStepY;
            PathConfirmCount = EmptyConfirmCount;
            ScanDirection = 1;
            CurrentGrid = Point.Empty;
            ScannedPositions.Clear();
            PendingPositions.Clear();
        }
        /// <summary>
        /// 記錄目前位置的辨識結果，有晶粒時加入周圍待掃位置。
        /// </summary>
        private void RecordScanResult(bool has_die)
        {
            if (ScannedPositions.Contains(CurrentGrid))
            {
                throw new InvalidOperationException("此位置已記錄過辨識結果。");
            }
            if (ScannedPositions.Count == 0 && !has_die)
            {
                throw new InvalidOperationException("起掃點沒有辨識到晶粒，請將起掃點設定在晶粒區域內。");
            }

            ScannedPositions.Add(CurrentGrid);
            PendingPositions.Remove(CurrentGrid);
            if (!has_die)
            {
                return;
            }

            // 空白點不會繼續擴展；缺角或分支的其他待掃點仍然保留。
            for (int y = -PathConfirmCount; y <= PathConfirmCount; y++)
            {
                for (int x = -PathConfirmCount; x <= PathConfirmCount; x++)
                {
                    Point point = new Point(CurrentGrid.X + x, CurrentGrid.Y + y);
                    if (!ScannedPositions.Contains(point))
                    {
                        PendingPositions.Add(point);
                    }
                }
            }
        }
        /// <summary>
        /// 同列前方優先，否則選擇實際 XY 距離最近的待掃位置。
        /// </summary>
        private bool TryGetNextScanPosition(out Point next)
        {
            next = Point.Empty;
            bool found = false;
            bool best_ahead = false;
            double best_distance = double.PositiveInfinity;

            foreach (Point point in PendingPositions)
            {
                double dx = (double)point.X - CurrentGrid.X;
                double dy = (double)point.Y - CurrentGrid.Y;
                bool ahead = dy == 0 && dx * ScanDirection > 0;
                double distance = dx * PathStepX * dx * PathStepX + dy * PathStepY * dy * PathStepY;

                if (!found || (ahead && !best_ahead) ||
                    (ahead == best_ahead && (distance < best_distance ||
                     (distance == best_distance && (point.Y < next.Y ||
                      (point.Y == next.Y && point.X < next.X))))))
                {
                    next = point;
                    best_ahead = ahead;
                    best_distance = distance;
                    found = true;
                }
            }

            return found;
        }
        /// <summary>
        /// 更新已到達的網格位置，辨識完成後才從待掃清單移除。
        /// </summary>
        private void SetCurrentScanPosition(Point point)
        {
            if (!PendingPositions.Contains(point))
            {
                throw new InvalidOperationException("目標不在待掃清單內。");
            }

            if (point.Y != CurrentGrid.Y)
            {
                ScanDirection = -ScanDirection;
            }
            else
            {
                ScanDirection = Math.Sign((double)point.X - CurrentGrid.X);
            }

            CurrentGrid = point;
        }

        private static bool HasElapsed(int tick, int durationMs)
        {
            return unchecked((uint)(Environment.TickCount - tick)) >= (uint)durationMs;
        }

        private void StopMove()
        {
            if (!Moving || MachineContext == null)
            {
                return;
            }

            bool stopped_x = false;
            bool stopped_y = false;
            try
            {
                stopped_x = Deps.DML.StopAxisMove(MachineContext.Axis_X);
            }
            finally
            {
                stopped_y = Deps.DML.StopAxisMove(MachineContext.Axis_Y);
            }

            if (!stopped_x || !stopped_y)
            {
                throw new InvalidOperationException("掃描 XY 停止命令失敗。");
            }

            Moving = false;
        }

        private void Fail(Exception ex)
        {
            LastError = ex.Message;
            Tool.SaveLogToFile($"{TaskName}: {ex}", level: "ERR");
            try
            {
                StopMove();
            }
            catch (Exception stop_error)
            {
                Tool.SaveLogToFile($"{TaskName}: {stop_error}", level: "ERR");
            }

            Transition(WORK.FAIL);
            SetStatus(TASK_STATUS.FAIL);
        }

        #endregion

        #region public function
        /// <summary>
        /// 傳入目前位置是否有晶粒。每次到位回傳 SUCCESS 後，由呼叫端取像辨識，
        /// 再使用同一個 SubTask 傳入下一筆結果，不要每次移動都重新建立實例。
        /// </summary>
        public void SetScanResult(bool has_die)
        {
            if (IsScanComplete)
            {
                throw new InvalidOperationException("掃描已完成，請重新建立 SubTask 開始下一片掃描。");
            }
            if (HasScanResult || (State != WORK.INITIAL && State != WORK.IDLE && State != WORK.SUCCESS))
            {
                throw new InvalidOperationException("目前尚未完成移動或已收到結果，無法再次設定辨識結果。");
            }

            ScanResult = has_die;
            HasScanResult = true;
            if (State == WORK.SUCCESS)
            {
                Transition(WORK.IDLE);
                SetStatus(TASK_STATUS.CONTINUE);
            }
        }
        public override TASK_STATUS Run(TASK_STATUS command = TASK_STATUS.NONE)
        {
            if (GetStatus() == TASK_STATUS.CONTINUE || command != TASK_STATUS.NONE)
            {
                try
                {
                    RunLoop(command);
                }
                catch (Exception ex)
                {
                    Fail(ex);
                }
            }

            TASK_STATUS res = GetStatus();

            return res;
        }
        public override void GoToPause()
        {
            if (GetStatus() != TASK_STATUS.CONTINUE)
            {
                return;
            }

            try
            {
                switch (State)
                {
                    case WORK.WAIT_GOTO_NEXT_SCAN_POSITION:
                    case WORK.WAIT_SETTLE:
                        {
                            SetNextState(WORK.GOTO_NEXT_SCAN_POSITION);
                        }
                        break;
                    default:
                        {
                            SetNextState(State);
                        }
                        break;
                }

                StopMove();
                SetPauseState(State);
                F_StateControl.SetPauseAbortContinue(TASK_STATUS.ABORT_CONTINUE);
                Transition(WORK.PAUSE);
                SetStatus(TASK_STATUS.PAUSE);
            }
            catch (Exception ex)
            {
                Fail(ex);
            }

        }
        #endregion

        protected override void RunLoop(TASK_STATUS task_command)
        {
            if (task_command == TASK_STATUS.ABORT)   //人員傳入ABORT命令
                GoToCaseAbortState(GetPauseState());
            else if(task_command == TASK_STATUS.CONTINUE)    //人員傳入CONTINUE命令
                GoToCaseConitinueState();

            switch (State)
            {
                case WORK.INITIAL:
                    {
                        Preset();

                        StartX = Deps.DML.GetPosition(MachineContext.Axis_X);
                        StartY = Deps.DML.GetPosition(MachineContext.Axis_Y);

                        InitializeScanPath();
                        Transition(WORK.IDLE);
                    }
                    break;

                #region RECORD_SCAN_RESULT
                case WORK.IDLE:
                    {
                        // 沒有新的辨識結果時保持等待，不自行取像或移動。
                        if (HasScanResult)
                        {
                            Transition(WORK.RECORD_SCAN_RESULT);
                        }
                    }
                    break;
                case WORK.RECORD_SCAN_RESULT:
                    {
                        RecordScanResult(ScanResult);
                        HasScanResult = false;
                        Tool.SaveLogToFile($"Scan Grid:{CurrentGrid}, HasDie:{ScanResult}, Pending:{PendingCount}");
                        Transition(WORK.GOTO_NEXT_SCAN_POSITION);
                    }
                    break;
                #endregion
                #region GOTO_NEXT_SCAN_POSITION
                case WORK.GOTO_NEXT_SCAN_POSITION:
                    {
                        if (!TryGetNextScanPosition(out TargetGrid))
                        {
                            IsScanComplete = true;
                            Transition(WORK.END);
                            break;
                        }
                        TargetX = StartX + TargetGrid.X * PathStepX;
                        TargetY = StartY + TargetGrid.Y * PathStepY;

                        Moving = true;

                        if (!Deps.DML.PTP_Move(MachineContext.Axis_X, TargetX, MOVE_MODE.ABS) ||
                            !Deps.DML.PTP_Move(MachineContext.Axis_Y, TargetY, MOVE_MODE.ABS))
                        {
                            throw new InvalidOperationException("掃描 XY 移動命令失敗。");
                        }

                        MoveTick = Environment.TickCount;
                        Transition(WORK.WAIT_GOTO_NEXT_SCAN_POSITION);
                    }
                    break;
                case WORK.WAIT_GOTO_NEXT_SCAN_POSITION:
                    {
                        if (Deps.DML.Get_Motion_Complete(MachineContext.Axis_X) &&
                            Deps.DML.Get_Motion_Complete(MachineContext.Axis_Y) &&
                            Math.Abs(Deps.DML.GetPosition(MachineContext.Axis_X) - TargetX) <= PositionTolerance &&
                            Math.Abs(Deps.DML.GetPosition(MachineContext.Axis_Y) - TargetY) <= PositionTolerance)
                        {
                            Moving = false;
                            SettleTick = Environment.TickCount;
                            Transition(WORK.WAIT_SETTLE);
                        }
                        else if (HasElapsed(MoveTick, MoveTimeoutMs))
                        {
                            throw new TimeoutException("掃描 XY 移動逾時，尚未到達目標位置。");
                        }
                    }
                    break;
                #endregion
                #region WAIT_SETTLE
                case WORK.WAIT_SETTLE:
                    {
                        if (HasElapsed(SettleTick, SettleTimeMs))
                        {
                            SetCurrentScanPosition(TargetGrid);
                            Transition(WORK.END);
                        }
                    }
                    break;
                #endregion

                case WORK.SUCCESS:
                    {
                        SetStatus(TASK_STATUS.SUCCESS);
                        Tool.SaveLogToFile($"{TaskName} End", level: "INF");
                    }
                    break;
                case WORK.FAIL:
                    {
                        StopMove();
                        SetStatus(TASK_STATUS.FAIL);
                    }
                    break;
                case WORK.PAUSE:
                    {
                        SetStatus(TASK_STATUS.PAUSE);
                    }
                    break;
                case WORK.ABORT:
                    {
                        StopMove();
                        SetStatus(TASK_STATUS.ABORT);
                        //SaveHistoryCurrentState(WORK.ABORT);
                    }
                    break;
                case WORK.CONTINUE:
                    {
                        if (GetNextState() != WORK.NONE)
                            GoToNextState();

                        SetStatus(TASK_STATUS.CONTINUE);
                        SetStatusCommand(TASK_STATUS.CONTINUE);
                    }
                    break;
                case WORK.END:
                    {
                        Tool.SaveLogToFile($"{TaskName} Move End, Scanned:{ScannedCount}, Complete:{IsScanComplete}", level: "INF");
                        Transition(WORK.SUCCESS);
                        SetStatus(TASK_STATUS.SUCCESS);
                    }
                    break;
            }
        }
    }
    #endregion
}
