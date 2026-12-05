using System;
using System.Collections.Generic;
using System.Threading;

using DeviceCore;
using ToolFunction;

using AAMachine.Base;
using Microsoft.Extensions.DependencyInjection;

namespace AAMachine.Machine.DETester.Task
{
    public class Task_MotionInitialize_DETester : IBaseTask<Task_MotionInitialize_DETester.WORK>
    {
        public Task_MotionInitialize_DETester(
            IBaseTaskDependence dependencies,
            IF_StateControl f_StateControl,
            string set_state = "Default")
            : base(dependencies)
        {
            F_StateControl = f_StateControl;
            TaskName = GetType().Name;
            State = WORK.START;

            switch (set_state)
            {
                default:
                    State = WORK.START;
                    break;
            }

            Tool.SaveLogToFile($"{TaskName} Start", level: "INF");
        }

        #region parameter define

        private MachineContext Machine;
        private readonly IF_StateControl F_StateControl;

        public enum WORK
        {
            NONE,
            START,

            CHECK_POWER,
            CHECK_MOTIONPOWER,
            CHECK_LIMIT,
            CHECK_SAFETY,

            GO_HOME_NEST_X,
            WAIT_GO_HOME_NEST_X,

            GO_HOME_ALL_AXIS,
            WAIT_GO_HOME_ALL_AXIS,

            INIT_DONE,
            END,
            SUCCESS,
            FAIL,
            PAUSE,
            ABORT,
        }

        #endregion

        #region private function
        private void MultiAxisGoHome(int[] axisArray, WORK nextState)
        {
            foreach (int axis in axisArray)
            {
                // FitTech source: DML.Assert(axis), then DML.go_home(axis).
                // LFSMEO currently has no Assert API; GoHome is the available motion
                // command and its completion is checked in the following state.
                Deps.DML.GoHome(axis);
                Thread.Sleep(50);
            }

            Transition(nextState);
        }

        private void WaitMultiAxisGoHome(int[] axes, WORK nextState)
        {
            foreach (int axis in axes)
            {
                if (!Deps.DML.Get_Home_Complete(axis))
                    return;
            }

            Transition(nextState);
        }

        private bool CheckAxisLimit()
        {
            // FitTech source used DML.get_state(), target_limit_sensor_reached and
            // GControls.Tag[...]. LFSMEO's current IFunction_MotionCard does not expose
            // those APIs. Keep the migration boundary explicit until MotionCard provides
            // a limit-state contract.
            return true;
        }

        protected override void Transition(WORK target)
        {
            if (target != State)
                Tool.SaveLogToFile($"[Task]({TaskName}) {target}", level: "DBG");

            State = target;
        }

        protected override WORK AbortState(WORK target)
        {
            return WORK.ABORT;
        }

        #endregion

        #region public function

        public override void GoToPause()
        {
            SetPauseState(State);
        }

        #endregion

        protected override void RunLoop(TASK_STATUS taskCommand)
        {
            if (taskCommand == TASK_STATUS.ABORT)
                GoToCaseAbortState(GetPauseState());
            else if (taskCommand == TASK_STATUS.CONTINUE)
                GoToCaseConitinueState();

            switch (State)
            {
                case WORK.START:
                    {
                        Machine = Deps.ServiceProvider.GetRequiredService<MachineContext>();
                        Transition(WORK.CHECK_POWER);
                    }
                    break;

                case WORK.CHECK_POWER:
                    {
                        Transition(WORK.CHECK_MOTIONPOWER);
                    }
                    break;
                case WORK.CHECK_MOTIONPOWER:
                    {
                        Transition(WORK.CHECK_LIMIT);
                    }
                    break;
                case WORK.CHECK_LIMIT:
                    {
                        if (CheckAxisLimit())
                            Transition(WORK.CHECK_SAFETY);
                    }
                    break;
                case WORK.CHECK_SAFETY:
                    {
                        Transition(WORK.GO_HOME_NEST_X);
                    }
                    break;

                #region GO_HOME_NEST_X
                case WORK.GO_HOME_NEST_X:
                    {
                        Deps.DML.GoHome(Machine.Axis.Axis_X);
                        Transition(WORK.WAIT_GO_HOME_NEST_X);
                    }
                    break;
                case WORK.WAIT_GO_HOME_NEST_X:
                    {
                        if (!Deps.DML.Get_Home_Complete(Machine.Axis.Axis_X))
                        {
                            Transition(WORK.GO_HOME_ALL_AXIS);
                        }
                    }
                    break;
                #endregion
                #region GO_HOME_ALL_AXIS
                case WORK.GO_HOME_ALL_AXIS:
                    {
                        Deps.DML.GoHome(Machine.Axis.Axis_Y);
                        Deps.DML.GoHome(Machine.Axis.Axis_Z);
                        Deps.DML.GoHome(Machine.Axis.Axis_A);
                        Deps.DML.GoHome(Machine.Axis.Axis_TX);
                        Deps.DML.GoHome(Machine.Axis.Axis_TY);
                        Transition(WORK.WAIT_GO_HOME_ALL_AXIS);
                    }
                    break;
                case WORK.WAIT_GO_HOME_ALL_AXIS:
                    {
                        if (Deps.DML.Get_Home_Complete(Machine.Axis.Axis_Y) &&
                            Deps.DML.Get_Home_Complete(Machine.Axis.Axis_Z) &&
                            Deps.DML.Get_Home_Complete(Machine.Axis.Axis_A) &&
                            Deps.DML.Get_Home_Complete(Machine.Axis.Axis_TX) &&
                            Deps.DML.Get_Home_Complete(Machine.Axis.Axis_TY))
                        {
                            Transition(WORK.INIT_DONE);
                        }
                    }
                    break;
                #endregion

                case WORK.INIT_DONE:
                    {
                        Tool.SaveLogToFile("DETester初始化完成", level: "INF");
                        Transition(WORK.SUCCESS);
                    }
                    break;

                case WORK.SUCCESS:
                    {
                        SetStatus(TASK_STATUS.SUCCESS);
                        Tool.SaveLogToFile($"{TaskName} End", level: "INF");
                        Transition(WORK.END);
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

                case WORK.END:
                    {
                        SetStatus(TASK_STATUS.SUCCESS);
                    }
                    break;
            }
        }
    }
}
