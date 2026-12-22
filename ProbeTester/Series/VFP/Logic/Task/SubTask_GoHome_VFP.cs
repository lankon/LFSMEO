using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Threading;
using Microsoft.Extensions.DependencyInjection;

using ToolFunction;
using DeviceCore;
using ProbeTester.Base;

namespace ProbeTester.Series.VFP.Logic
{
    public class SubTask_GoHome_VFP : IBaseTask<SubTask_GoHome_VFP.WORK>
    {
        public SubTask_GoHome_VFP(IBaseTaskDependence dependencies, 
                                  IF_StateControl f_StateControl,  
                                  string set_state = "Default") : base(dependencies)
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
        private int TimeOut = 0;
        private int Delay = 0;
        private IMachineContext Context;
        private IF_BaseTask SubTask;                  //子流程
        private IF_StateControl F_StateControl;
        private IF_StatusBox StatusBox;

        public enum WORK
        {
            NONE,
            INITIAL,
            IDLE,

            CHECK_SPHERE,
            DOWN_SPHERE,
            CHECK_SPHERE_DOWN,

            GO_HOME_Z,
            WAIT_GO_HOME_Z,

            GO_HOME_XYA,
            WAIT_GO_HOME_XYA,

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
            StatusBox = Deps.ServiceProvider.GetRequiredService<IF_StatusBox>();
            Context = Deps.ServiceProvider.GetRequiredService<IMachineContext>();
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
                        Transition(WORK.CHECK_SPHERE);
                    }
                    break;

                #region SPHERE
                case WORK.CHECK_SPHERE:
                    {
                        if (Deps.DIOL.GetInputStatus(EIOName.SphereDownSensor))
                        {
                            Deps.DIOL.SetOutputStatus(EIOName.DustCoverWork, true);
                            Deps.DIOL.SetOutputStatus(EIOName.DustCoverIdle, false);
                            Transition(WORK.GO_HOME_Z);
                        }
                        else
                        {
                            Deps.DIOL.SetOutputStatus(EIOName.DustCoverWork, false);
                            Deps.DIOL.SetOutputStatus(EIOName.DustCoverIdle, true);
                            Transition(WORK.DOWN_SPHERE);
                        }

                        TimeOut = Tool.GetCurrentTickCount();
                    }
                    break;
                case WORK.DOWN_SPHERE:
                    {
                        if(Deps.DIOL.GetInputStatus(EIOName.DustcoverIdleSensor) == true)
                        {
                            Deps.DIOL.SetOutputStatus(EIOName.Sphere, false);
                            TimeOut = Tool.GetCurrentTickCount();
                            Delay = Tool.GetCurrentTickCount();
                            Transition(WORK.CHECK_SPHERE_DOWN);
                        }
                        else if(Tool.CheckTimeOverSec(TimeOut, 3))
                        {
                            StatusBox.ShowMessage("Dust Cover Action Fail");
                            Transition(WORK.ABORT);
                        }
                    }
                    break;
                case WORK.CHECK_SPHERE_DOWN:
                    {
                        if (!Tool.CheckTimeOverSec(TimeOut, 1))
                            break;
                        
                        if(Deps.DIOL.GetInputStatus(EIOName.SphereDownSensor))
                        {
                            Deps.DIOL.SetOutputStatus(EIOName.DustCoverWork, true);
                            Deps.DIOL.SetOutputStatus(EIOName.DustCoverIdle, false);
                            Transition(WORK.GO_HOME_Z);
                        }
                        else if (Tool.CheckTimeOverSec(TimeOut, 3))
                        {
                            StatusBox.ShowMessage("Sphere Down Action Fail");
                            Transition(WORK.ABORT);
                        }
                    }
                    break;
                #endregion
                #region GO_HOME_Z
                case WORK.GO_HOME_Z:
                    {
                        Deps.DML.GoHome(Context.Axis_Z1);
                        Deps.DML.GoHome(Context.Axis_Z2);
                        Transition(WORK.WAIT_GO_HOME_Z);
                    }
                    break;
                case WORK.WAIT_GO_HOME_Z:
                    {
                        if(Deps.DML.Get_Home_Complete(Context.Axis_Z1) &&
                           Deps.DML.Get_Home_Complete(Context.Axis_Z2))
                        {
                            Transition(WORK.GO_HOME_XYA);
                        }
                    }
                    break;
                #endregion
                #region GO_HOME_XYA
                case WORK.GO_HOME_XYA:
                    {
                        Deps.DML.GoHome(Context.Axis_X);
                        Deps.DML.GoHome(Context.Axis_Y);
                        Deps.DML.GoHome(Context.Axis_A);
                        Transition(WORK.WAIT_GO_HOME_XYA);
                    }
                    break;
                case WORK.WAIT_GO_HOME_XYA:
                    {
                        if (Deps.DML.Get_Home_Complete(Context.Axis_X) && Deps.DML.Get_Home_Complete(Context.Axis_Y) &&
                            Deps.DML.Get_Home_Complete(Context.Axis_A))
                        {
                            Transition(WORK.SUCCESS);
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
}
