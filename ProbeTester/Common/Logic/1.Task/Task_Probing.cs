using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using ToolFunction;

using ProbeTester.Base;
using ProbeTester.Series;
using ProbeTester.Series.VFP.Logic;
using Microsoft.Extensions.DependencyInjection;
using ProbeTester.Base.Equipment_Setting;

namespace ProbeTester.Logic
{
    #region Task
    public class Task_Probing : IBaseTask<Task_Probing.WORK>
    {
        public Task_Probing(IBaseTaskDependence dependencies,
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
        private IF_BaseTask SubTask;                    
        private IF_BaseTask SubTask_GotoFirstPos;       
        private IF_BaseTask SubTask_TouchProbePos;      
        private IF_BaseTask SubTask_CheckContact;
        private IMachineContext MachineContext;
        private IF_StateControl F_StateControl;
        public enum WORK
        {
            NONE,
            INITIAL,
            IDLE,

            GOTO_FIRST_PROBE_POSITION,
            WAIT_GOTO_FIRST_PROBE_POSITION,

            PROBE_TOUCH_POSITION,
            WAIT_PROBE_TOUCH_POSITION,

            CHECK_CONTACT,
            CONTACT_COMPENSATE,

            TESTING,

            GOTO_NEXT_PROBE_POSITION,
            WAIT_GOTO_NEXT_PROBE_POSITION,

            INITIAL_SUBTASK,
            SUBTASK_PROCESS,
            SUBTASK_PROCESS_PAUSE,
            WAIT_SUBTASK_PROCESS,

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
        /// <summary>
        /// 確認Task狀態
        /// </summary>
        /// <param name="check"></param>
        private void CheckResult(TASK_STATUS check, WORK SUCCESS = WORK.SUCCESS, 
                                                    WORK PAUSE = WORK.PAUSE,
                                                    WORK ABORT = WORK.ABORT,
                                                    WORK FAIL = WORK.FAIL)
        {
            switch (check)
            {
                case TASK_STATUS.SUCCESS:
                    {
                        Transition(SUCCESS);
                    }
                    break;
                case TASK_STATUS.PAUSE:
                    {
                        SetStatus(TASK_STATUS.PAUSE);   //設定目前Task狀態,讓MainTask知道Task狀態
                        SetPauseState(State);           //記錄目前暫停的case
                        SetNextState(State);            //設定使用者按繼續後要回到的case
                        Transition(PAUSE);
                    }
                    break;
                case TASK_STATUS.ABORT:
                    {
                        Transition(ABORT);
                    }
                    break;
                case TASK_STATUS.CONTINUE:
                    {

                    }
                    break;
                case TASK_STATUS.FAIL:
                    {
                        Transition(FAIL);
                    }
                    break;
            }
        }
        
        private void ResetTimeCount(out int tick)
        {
            tick = Environment.TickCount;
        }
        private bool CheckTimeOverSec(int tick, int time)
        {
            var time_count = Environment.TickCount - tick;
            bool res = time_count > time * 1000;

            return res;
        }
        private void Preset()
        {
            MachineContext = Deps.ServiceProvider.GetRequiredService<IMachineContext>();
        }
        private void SetSubTask()
        {
            if(MachineContext.GetMachineSeriesType() == eSeries.VFP)
            {
                SubTask_GotoFirstPos = new SubTask_GotoFirstPos_VFP(Deps, F_StateControl);
            }
            
            
        }
        #endregion

        #region public function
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
            //執行暫停後可根據State選擇操作者使用狀態
            //ABORT_CONTINUE
            //ABORT
            //CONTINUE
            //讓使用者選擇
            SetPauseState(State);

            switch (State)
            {
                default:
                    {
                        F_StateControl.SetPauseAbortContinue(TASK_STATUS.ABORT_CONTINUE);
                    }
                    break;
            }

            if (GetSubTaskProcessing()) //判斷是否有SubTask執行
                SubTask.GoToPause();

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
                        SetSubTask();
                        Transition(WORK.GOTO_FIRST_PROBE_POSITION);
                    }
                    break;

                #region GOTO_FIRST_PROBE_POSITION
                case WORK.GOTO_FIRST_PROBE_POSITION:
                    {
                        SetSubTaskProcessing(true);
                        Transition(WORK.WAIT_GOTO_FIRST_PROBE_POSITION);
                    }
                    break;
                case WORK.WAIT_GOTO_FIRST_PROBE_POSITION:
                    {
                        TASK_STATUS check = SubTask_GotoFirstPos.Run(GetStatusCommand());
                        CheckResult(check, SUCCESS: WORK.PROBE_TOUCH_POSITION);
                    }
                    break;
                #endregion

                #region PROBE_TOUCH_POSITION
                case WORK.PROBE_TOUCH_POSITION:
                    {

                    }
                    break;
                case WORK.WAIT_PROBE_TOUCH_POSITION:
                    {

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
                        
                        SetStatus(TASK_STATUS.SUCCESS);
                    }
                    break;
            }
        }
    }
    #endregion
}
