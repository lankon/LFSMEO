using ProbeTester.Base;
using Microsoft.Extensions.DependencyInjection;
using System;
using DeviceCore;
using RecipeManage.Base;
using System.IO;
using System.Windows.Forms;
using ToolFunction;

namespace ProbeTester.Logic
{
    #region Task
    public class Task_Teach : IBaseTask<Task_Teach.WORK>
    {
        public Task_Teach(IBaseTaskDependence dependencies,
                          IF_StateControl f_StateControl,
                          string set_state = "Default")
                          : base(dependencies)
        {
            TaskName = this.GetType().Name;
            State = WORK.INITIAL;

            Tool.SaveLogToFile($"{TaskName} Start", level: "INF");

            F_StateControl = f_StateControl;
            OperationTips = Deps.ServiceProvider.GetRequiredService<IF_OperationTips>();
            CameraDisplayService = Deps.ServiceProvider.GetRequiredService<ICameraDisplayService>();
            ScanTeach = Deps.ServiceProvider.GetRequiredService<IF_ScanTeach>();
            TeachCCD = Deps.ServiceProvider.GetRequiredService<IF_CameraButton>().GetCurrentBtnNum();
            string recipe_name = ApplicationSetting.Get_String_Recipe<eF_Recipe>((int)eF_Recipe.TxtBx_RecipeName);
            ImageFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Setting", "Package", recipe_name);
        }

        #region parameter
        private IF_BaseTask SubTask;                    //子流程
        private IF_BaseTask SubTask_GoSafePos;          //子流程
        private readonly IF_OperationTips OperationTips;              // 操作提示視窗
        private readonly ICameraDisplayService CameraDisplayService;  // CCD 影像顯示與儲存
        private readonly IF_ScanTeach ScanTeach;                      // 教學圖形預覽
        private readonly int TeachCCD;                  // 教學開始時的 CCD
        private readonly string ImageFolder;            // 教學圖形儲存目錄
        private IF_StateControl F_StateControl;
        public enum WORK
        {
            NONE,
            INITIAL,
            IDLE,

            SELECT_FEATURE_REGION,
            WAIT_SELECT_FEATURE_REGION,
            SAVE_FEATURE_IMAGE,

            SELECT_STANDARD_REGION,
            WAIT_SELECT_STANDARD_REGION,
            SAVE_STANDARD_IMAGE,

            GOTO_SAFE_POSITION,
            WAIT_GOTO_SAFE_POSITION,

            GOTO_LOAD_POSITION,
            WAIT_GOTO_LOAD_POSITION,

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
        private void CheckOperationResult(WORK confirm)
        {
            switch (OperationTips.GetResult())
            {
                case DialogResult.OK:
                    Transition(confirm);
                    break;
                case DialogResult.Cancel:
                    Transition(WORK.ABORT);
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
                        CameraDisplayService.SwitchToCameraDisplay(TeachCCD);
                        Transition(WORK.SELECT_FEATURE_REGION);
                    }
                    break;

                #region SELECT_FEATURE_REGION
                case WORK.SELECT_FEATURE_REGION:
                    {
                        OperationTips.ShowForm("Teach Alignment Pattern (1/2)",
                                               "Select alignment pattern region");
                        Transition(WORK.WAIT_SELECT_FEATURE_REGION);
                    }
                    break;
                case WORK.WAIT_SELECT_FEATURE_REGION:
                    {
                        CheckOperationResult(WORK.SAVE_FEATURE_IMAGE);
                    }
                    break;
                case WORK.SAVE_FEATURE_IMAGE:
                    {
                        CameraDisplayService.SaveSelectedROI(TeachCCD, Path.Combine(ImageFolder, "AlignmentTemplate.bmp"));
                        ScanTeach.UpdateAlignmentImage();
                        Transition(WORK.SELECT_STANDARD_REGION);
                    }
                    break;
                #endregion

                #region SELECT_STANDARD_REGION
                case WORK.SELECT_STANDARD_REGION:
                    {
                        OperationTips.ShowForm("Teach Standard Pattern (2/2)",
                                               "Select standard pattern region");
                        Transition(WORK.WAIT_SELECT_STANDARD_REGION);
                    }
                    break;
                case WORK.WAIT_SELECT_STANDARD_REGION:
                    {
                        CheckOperationResult(WORK.SAVE_STANDARD_IMAGE);
                    }
                    break;
                case WORK.SAVE_STANDARD_IMAGE:
                    {
                        CameraDisplayService.SaveSelectedROI(TeachCCD, Path.Combine(ImageFolder, "TeachTemplate.bmp"));
                        ScanTeach.UpdateStandardImage();
                        Transition(WORK.SUCCESS);
                    }
                    break;
                #endregion

                case WORK.SUCCESS:
                    {
                        OperationTips.CloseForm();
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
                        OperationTips.CloseForm();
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
