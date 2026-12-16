using System;
using System.Collections.Generic;
using Microsoft.Extensions.DependencyInjection;

using ToolFunction;
using DeviceCore;
using ProbeTester.Base;
using ProbeTester.Series;

namespace ProbeTester.Logic
{
    #region Task
    /// <summary>
    /// 依照指定中心及半徑建立圓形蛇行路徑，每次執行只移動到下一個位置。
    /// </summary>
    public class SubTask_GotoScanPos_FixCircle : IBaseTask<SubTask_GotoScanPos_FixCircle.WORK>
    {
        public SubTask_GotoScanPos_FixCircle(IBaseTaskDependence dependencies,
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

        // 中心、半徑及步距單位皆為 mm，步距需小於或等於相機有效視野。
        private double CenterX { get; set; }                        // 掃描中心 X 座標
        private double CenterY { get; set; }                        // 掃描中心 Y 座標
        private double ScanRadius { get; set; }                     // 掃描半徑
        private double ScanStepX { get; set; } = 1.0;               // X 方向拍攝間距
        private double ScanStepY { get; set; } = 1.0;               // Y 方向換行間距
        private int StableTimeMs { get; set; } = 100;               // 到位後等待穩定時間，單位 ms
        public bool IsScanComplete { get; private set; }            // 是否已走完整個掃描路徑

        private List<double[]> ScanPositions = new List<double[]>();// 掃描座標清單 // 每筆座標依序存放 X、Y，初始化後依索引移動。
        private int ScanIndex = 0;                                  // 下一個移動位置的索引
        private double TargetX;                                     // 本次移動目標 X 座標
        private double TargetY;                                     // 本次移動目標 Y 座標
        private long SettleTick;                                    // 到位後開始等待的時間紀錄

        public enum WORK
        {
            NONE,
            INITIAL,
            IDLE,

            GOTO_NEXT_SCAN_POSITION,
            WAIT_GOTO_NEXT_SCAN_POSITION,
            WAIT_STABLE,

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
        private void InitializeScanPath()
        {
            ScanPositions.Clear();
            ScanIndex = 0;
            IsScanComplete = false;

            int column_count = (int)Math.Ceiling(ScanRadius * 2 / ScanStepX);
            int row_count = (int)Math.Ceiling(ScanRadius * 2 / ScanStepY);
            double center_column = (column_count - 1) / 2.0;
            double center_row = (row_count - 1) / 2.0;

            for (int row = 0; row < row_count; row++)
            {
                double step_x = row % 2 == 0 ? ScanStepX : -ScanStepX;  // x由右到左或左到右
                double offset_y = (row - center_row) * ScanStepY;
                double nearest_y = Math.Max(0, Math.Abs(offset_y) - ScanStepY / 2);

                for (int column = 0; column < column_count; column++)
                {
                    double offset_x = (column - center_column) * step_x;
                    double nearest_x = Math.Max(0, Math.Abs(offset_x) - ScanStepX / 2);

                    // 格子內距離圓心最近的點落在圓內或圓周上就保留。
                    if (nearest_x * nearest_x + nearest_y * nearest_y <= ScanRadius * ScanRadius)
                    {
                        ScanPositions.Add(new double[] { CenterX + offset_x, CenterY + offset_y });
                    }
                }
            }
        }
        private void StopMove()
        {
            Deps.DML.StopAxisMove(MachineContext.Axis_X);
            Deps.DML.StopAxisMove(MachineContext.Axis_Y);
        }
        #endregion

        #region public function
        public void GoToNextPosition()
        {
            if (State != WORK.INITIAL)
            {
                Transition(WORK.GOTO_NEXT_SCAN_POSITION);
            }

            SetStatus(TASK_STATUS.CONTINUE);
        }
        public override TASK_STATUS Run(TASK_STATUS command = TASK_STATUS.NONE)
        {
            if (GetStatus() == TASK_STATUS.CONTINUE || command != TASK_STATUS.NONE)
            {
                RunLoop(command);
            }

            TASK_STATUS res = GetStatus();

            return res;
        }
        public override void GoToPause()
        {
            SetPauseState(State);

            switch (State)
            {
                case WORK.WAIT_GOTO_NEXT_SCAN_POSITION:
                case WORK.WAIT_STABLE:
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
            F_StateControl.SetPauseAbortContinue(TASK_STATUS.ABORT_CONTINUE);
            Transition(WORK.PAUSE);
            SetStatus(TASK_STATUS.PAUSE);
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
                        InitializeScanPath();
                        Transition(WORK.GOTO_NEXT_SCAN_POSITION);
                    }
                    break;

                #region GOTO_NEXT_SCAN_POSITION
                case WORK.GOTO_NEXT_SCAN_POSITION:
                    {
                        if (ScanIndex >= ScanPositions.Count)
                        {
                            IsScanComplete = true;
                            Transition(WORK.END);
                            break;
                        }

                        TargetX = ScanPositions[ScanIndex][0];
                        TargetY = ScanPositions[ScanIndex][1];

                        Deps.DML.PTP_Move(MachineContext.Axis_X, TargetX, MOVE_MODE.ABS);
                        Deps.DML.PTP_Move(MachineContext.Axis_Y, TargetY, MOVE_MODE.ABS);

                        Transition(WORK.WAIT_GOTO_NEXT_SCAN_POSITION);
                    }
                    break;
                case WORK.WAIT_GOTO_NEXT_SCAN_POSITION:
                    {
                        if (Deps.DML.Get_Motion_Complete(MachineContext.Axis_X) &&
                            Deps.DML.Get_Motion_Complete(MachineContext.Axis_Y))
                        {
                            Tool.ResetTimeCount(out SettleTick);
                            Transition(WORK.WAIT_STABLE);
                        }
                    }
                    break;
                #endregion
                #region WAIT_STABLE
                case WORK.WAIT_STABLE:
                    {
                        if (Tool.GetTime(SettleTick) >= StableTimeMs)
                        {
                            ScanIndex++;
                            Transition(WORK.END);
                        }
                    }
                    break;
                #endregion

                case WORK.SUCCESS:
                    {
                        SetStatus(TASK_STATUS.SUCCESS);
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
                        Tool.SaveLogToFile($"{TaskName} End", level:"INF");
                        Transition(WORK.SUCCESS);
                        SetStatus(TASK_STATUS.SUCCESS);
                    }
                    break;
            }
        }
    }
    #endregion
}
