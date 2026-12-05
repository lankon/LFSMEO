using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;

using ToolFunction;
using ProbeTester.Base;
using ProbeTester.Base.Equipment_Setting;
using ProbeTester.Series;
using ProbeTester.Series.VFP.Logic;

namespace ProbeTester.Logic
{
    #region Task
    public class Task_MachineInitialize : IBaseTask<Task_MachineInitialize.WORK>
    {
        public Task_MachineInitialize(IBaseTaskDependence dependencies, IF_StateControl f_StateControl,
                                     string set_state = "Default")
                                     : base(dependencies)
        {
            TaskName = this.GetType().Name;
            State = WORK.START;

            switch (set_state)
            {
                default:
                    State = WORK.START;
                    break;
            }
            Tool.SaveLogToFile($"{TaskName} Start", level: "INF");

            F_StateControl = f_StateControl;
        }

        #region parameter
        private IMachineContext Context;
        private IF_BaseTask SubTask_Home;                  //子流程
        private IF_StateControl F_StateControl;

        public enum WORK
        {
            NONE,
            START,

            CHECK_POWER,
            CHECK_MOTIONPOWER,
            MOTIONPOWER_WAIT,
            CHECK_LIMIT,
            CHECK_SAFETY,

            AXIS_GO_HOME,
            WAIT_AXIS_GO_HOME,

            INIT_DONE,

            END,
            SUCCESS,
            FAIL,

            PAUSE,
            ABORT,
            CONTINUE,
        }
        #endregion

        #region private function
        private void Preset()
        {
            Context = Deps.ServiceProvider.GetRequiredService<IMachineContext>();
        }

        private void MultiAxisGoHome(int[] axisArray, WORK next_state)
        {
            for (int i = 0; i < axisArray.Length; i++)
            {
                Deps.DML.GoHome(axisArray[i]);
                Thread.Sleep(50);
            }
                
            Transition(next_state);
        }

        private void WaitMultiAxisGoHome(int[] axis, WORK next_state)
        {
            bool finish = true;
            
            for (int i = 0; i < axis.Length; i++)
            {
                if (!Deps.DML.Get_Home_Complete(axis[i]))
                {
                    finish = false;
                }
            }

            if(finish)
                Transition(next_state);
        }

        private bool CheckAxisLimit()
        {
            return true;
        }

        protected override void Transition(WORK target)
        {
            if (target != State)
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
                        SetSubTaskProcessing(false);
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
                        SetSubTaskProcessing(false);
                        Transition(ABORT);
                    }
                    break;
                case TASK_STATUS.CONTINUE:
                    {

                    }
                    break;
                case TASK_STATUS.FAIL:
                    {
                        SetSubTaskProcessing(false);
                        Transition(FAIL);
                    }
                    break;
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
            SetPauseState(State);

            switch (State)
            {
                default:
                    {
                        F_StateControl.SetPauseAbortContinue(TASK_STATUS.ABORT_CONTINUE);
                    }
                    break;
            }
        }
        #endregion

        protected override void RunLoop(TASK_STATUS task_command)
        {
            if (task_command == TASK_STATUS.ABORT)
                GoToCaseAbortState(GetPauseState());
            else if (task_command == TASK_STATUS.CONTINUE)
                GoToCaseConitinueState();

            switch (State)
            {
                #region START
                case WORK.START:
                    {
                        Preset();
                        Transition(WORK.CHECK_LIMIT);
                    }
                    break;
                #endregion

                #region CHECK
                case WORK.CHECK_LIMIT:
                    {
                        bool res = CheckAxisLimit();

                        if (res == true)
                            Transition(WORK.AXIS_GO_HOME);
                    }
                    break;
                #endregion

                #region AXIS_GO_HOME
                case WORK.AXIS_GO_HOME:
                    {
                        eSeries series = Context.GetMachineSeriesType();

                        SetSubTaskProcessing(true);
                        switch (series)
                        {
                            case eSeries.VFP:
                                {
                                    SubTask_Home = new SubTask_GoHome_VFP(Deps, F_StateControl);
                                }
                                break;
                            case eSeries.VPT:
                                {

                                }
                                break;
                        }

                        Transition(WORK.WAIT_AXIS_GO_HOME);
                    }
                    break;
                case WORK.WAIT_AXIS_GO_HOME:
                    {
                        TASK_STATUS check = SubTask_Home.Run(GetStatusCommand());
                        CheckResult(check, SUCCESS: WORK.INIT_DONE);
                    }
                    break;
                #endregion

                #region INIT_DONE
                case WORK.INIT_DONE:
                    {
                        Transition(WORK.SUCCESS);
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
    #endregion
}
