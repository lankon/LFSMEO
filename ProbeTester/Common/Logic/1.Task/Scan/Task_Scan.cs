using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using Microsoft.Extensions.DependencyInjection;

using ToolFunction;
using RecipeManage.Base;
using DeviceCore;
using ProbeTester.Base;
using ProbeTester.Base.MappingModule;

namespace ProbeTester.Logic
{
    #region Task
    public class Task_Scan : IBaseTask<Task_Scan.WORK>
    {
        public Task_Scan(IBaseTaskDependence dependencies,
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
        private string RecipeName = ApplicationSetting.Get_String_Recipe<eF_Recipe>((int)eF_Recipe.TxtBx_RecipeName);
        private MILServer Matcher = new MILServer();
        private ScanMapBuilder ScanMapBuilder = new ScanMapBuilder();   // 晶粒座標換算及補正
        private ScanParameter ScanParam = new ScanParameter();          // 外部設定的掃描參數
        private ScanMapData ScanMapData;                                // 晶圓資料
        private double CaptureX;                                        // 拍攝當下機械 X 座標，單位 mm
        private double CaptureY;                                        // 拍攝當下機械 Y 座標，單位 mm
        private IMappingDisplayService MappingDisplayService;           // 晶圓顯示服務
        private IF_BaseTask SubTask_GotoScanIdlePos;
        private IF_BaseTask SubTask_GotoScanPos;
        private IImageFrame Image;
        private ICameraDisplayService CameraDisplayService;
        private IMachineContext MachineContext;
        private IF_StateControl F_StateControl;
        
        public enum WORK
        {
            NONE,
            INITIAL,
            IDLE,

            PREPARE_CAMERA,
            GET_IMAGE,

            GOTO_IDLE_POSITION,
            WAIT_GOTO_IDLE_POSITION,

            CAPTURE_IMAGE,
            SCAN,

            GOTO_SCAN_POSITION,
            WAIT_GOTO_SCAN_POSITION,
            RESET_MAPPING_ORIGIN,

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
                case WORK.SCAN: target_work = WORK.RESET_MAPPING_ORIGIN; break;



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
        private void Preset()
        {
            MachineContext = Deps.ServiceProvider.GetRequiredService<IMachineContext>();
            CameraDisplayService = Deps.ServiceProvider.GetRequiredService<ICameraDisplayService>();
            MappingDisplayService = Deps.ServiceProvider.GetRequiredService<IMappingDisplayService>();
            ScanMapData = Deps.ServiceProvider.GetRequiredService<ScanMapData>();
        }
        private void SetSubTask()
        {
            ISeriesTaskFactory task_factory = Deps.ServiceProvider.GetRequiredService<ISeriesTaskFactory>();
            SubTask_GotoScanIdlePos = task_factory.CreateGotoScanIdlePos(Deps, F_StateControl);

            // 依據方法分類
            SubTask_GotoScanPos = new SubTask_GotoScanPos_FixCircle(Deps, F_StateControl);
        }
        private void SetScanParam(IImageFrame image)
        {
            ScanParam.CenterX = ApplicationSetting.Get_Double_Recipe<eF_ScanParam>((int)eF_ScanParam.TxtBx_CenterX);
            ScanParam.CenterY = ApplicationSetting.Get_Double_Recipe<eF_ScanParam>((int)eF_ScanParam.TxtBx_CenterY);
            double diameter = ApplicationSetting.Get_Double_Recipe<eF_ScanParam>((int)eF_ScanParam.TxtBx_SampleDiameter);
            ScanParam.ScanRadius = diameter / 2;
            ScanParam.OriginX = ApplicationSetting.Get_Double_Recipe<eF_ScanParam>((int)eF_ScanParam.TxtBx_OriginMatch_X);
            ScanParam.OriginY = ApplicationSetting.Get_Double_Recipe<eF_ScanParam>((int)eF_ScanParam.TxtBx_OriginMatch_Y);
            ScanParam.PitchX = ApplicationSetting.Get_Double_Recipe<eF_ScanParam>((int)eF_ScanParam.TxtBx_DiePitch_X);
            ScanParam.PitchY = ApplicationSetting.Get_Double_Recipe<eF_ScanParam>((int)eF_ScanParam.TxtBx_DiePitch_Y);
            ScanParam.PixelSizeX = 0.001;   // 要修改,從CCD取得PixelSize
            ScanParam.PixelSizeY = 0.001;   // 要修改,從CCD取得PixelSize
            ScanParam.DirectionX = -1;      // 晶粒在十字中心右側,X軸往負方向移動
            ScanParam.DirectionY = 1;       // 晶粒在十字中心下方,Y軸往正方向移動
            ScanParam.ImageWidth = image.Width;
            ScanParam.ImageHeight = image.Height;

            if(SubTask_GotoScanPos is SubTask_GotoScanPos_FixCircle task)
                task.SetScanParam(ScanParam);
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

            //if (GetSubTaskProcessing()) //判斷是否有SubTask執行
            //    SubTask.GoToPause();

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
                        
                        MappingDisplayService.Clear();
                        SetSubTask();
                        Transition(WORK.GOTO_IDLE_POSITION);
                    }
                    break;

                #region GOTO_IDLE_POSITION
                case WORK.GOTO_IDLE_POSITION:
                    {
                        SetSubTaskProcessing(true);
                        Transition(WORK.WAIT_GOTO_IDLE_POSITION);
                    }
                    break;
                case WORK.WAIT_GOTO_IDLE_POSITION:
                    {
                        TASK_STATUS check = SubTask_GotoScanIdlePos.Run(GetStatusCommand());
                        CheckResult(check, SUCCESS: WORK.PREPARE_CAMERA);
                    }
                    break;
                #endregion

                #region PREPARE_CAMERA
                case WORK.PREPARE_CAMERA:
                    {
                        CameraDisplayService.SwitchToCameraDisplay(MachineContext.ScanCCD);
                        Deps.CCD.StartGrab(MachineContext.ScanCCD);

                        // 設定基準圖形
                        string path = AppDomain.CurrentDomain.BaseDirectory + $"Setting\\\\Package\\{RecipeName}\\TeachTemplate.bmp";
                        Matcher.SetTemplate(path);
                        Matcher.ScoreMin = ApplicationSetting.Get_Int_Recipe<eF_ScanParam>((int)eF_ScanParam.TxtBx_DieMatchScore);      // 設定比對分數下限
                        Matcher.MaxSearch = 500;    // 設定最大搜尋範圍

                        Transition(WORK.GET_IMAGE);
                    }
                    break;
                case WORK.GET_IMAGE:
                    {
                        Deps.CCD.SoftTrigger(MachineContext.ScanCCD);

                        string path = AppDomain.CurrentDomain.BaseDirectory + $"Setting\\\\Package\\{RecipeName}\\ScanImage.bmp";
                        using (IImageFrame image = Deps.CCD.GetImage(MachineContext.ScanCCD, path))
                        {
                            if (image == null)
                            {
                                Tool.SaveLogToFile("Scan 初始化取像失敗", level: "ERR");
                                Transition(WORK.FAIL);
                                break;
                            }

                            SetScanParam(image);
                        }

                        ScanMapBuilder.Initialize(ScanMapData, ScanParam);

                        Transition(WORK.GOTO_SCAN_POSITION);
                    }
                    break;
                #endregion

                #region GOTO_SCAN_POSITION
                case WORK.GOTO_SCAN_POSITION:
                    {
                        if(SubTask_GotoScanPos is SubTask_GotoScanPos_FixCircle task)
                        {
                            task.GoToNextPosition();
                        }
                            
                        SetSubTaskProcessing(true);
                        Transition(WORK.WAIT_GOTO_SCAN_POSITION);
                    }
                    break;
                case WORK.WAIT_GOTO_SCAN_POSITION:
                    {
                        TASK_STATUS check = SubTask_GotoScanPos.Run(GetStatusCommand());
                        
                        bool scan_complete = false;
                        if (SubTask_GotoScanPos is SubTask_GotoScanPos_FixCircle task)
                        {
                            scan_complete = task.IsScanComplete;  // 已走完所有拍攝位置
                        }
                        
                        CheckResult(check, SUCCESS: scan_complete ? WORK.RESET_MAPPING_ORIGIN : WORK.CAPTURE_IMAGE,
                                           ABORT: WORK.RESET_MAPPING_ORIGIN);
                    }
                    break;
                #endregion

                #region CAPTURE_IMAGE
                case WORK.CAPTURE_IMAGE:
                    {
                        SetSubTaskProcessing(false);
                        CaptureX = Deps.DML.GetPosition(MachineContext.Axis_X);
                        CaptureY = Deps.DML.GetPosition(MachineContext.Axis_Y);
                        Deps.CCD.SoftTrigger(MachineContext.ScanCCD);

                        string path = AppDomain.CurrentDomain.BaseDirectory + $"Setting\\\\Package\\{RecipeName}\\ScanImage1.bmp";
                        Image = Deps.CCD.GetImage(MachineContext.ScanCCD, path);

                        // 儲存影像
                        if (Image != null)
                        {
                            string savePath = Path.Combine(
                                AppDomain.CurrentDomain.BaseDirectory, "Setting\\ScanImage.bmp");

                            using (Bitmap bitmap = new Bitmap(
                                Image.Width, Image.Height, Image.Stride,
                                Image.Format, Image.ImageData))
                            {
                                // 8位元灰階影像需要設定灰階色盤。
                                if (Image.Format == PixelFormat.Format8bppIndexed)
                                {
                                    ColorPalette palette = bitmap.Palette;
                                    for (int i = 0; i < palette.Entries.Length; i++)
                                        palette.Entries[i] = Color.FromArgb(i, i, i);

                                    bitmap.Palette = palette;
                                }

                                bitmap.Save(savePath, ImageFormat.Bmp);
                            }
                        }
                        
                        Transition(WORK.SCAN);
                    }
                    break;
                #endregion

                #region SCAN
                case WORK.SCAN:
                    {
                        string path = AppDomain.CurrentDomain.BaseDirectory + $"Setting\\PatternMatchResult.bmp";
                        
                        try
                        {
                            Tool.ResetTimeCount(out long record);
                            List<MILServer.PatternMatchResult> res = Matcher.PatternMatch(Image, path);
                            Tool.SaveLogToFile($"Scan Time:{Tool.GetTime(record, "ms")}ms");
                            
                            var mapping = ScanMapBuilder.CreateMapping(res, CaptureX, CaptureY, Image.Width, Image.Height);  // 當張建圖結果
                            if (mapping.InitialView != null)
                                MappingDisplayService.Initialize(mapping.InitialView);
                            
                            MappingDisplayService.AddDies(mapping.NewDies);
                            
                            Transition(WORK.GOTO_SCAN_POSITION);
                        }
                        catch(Exception ex)
                        {
                            Tool.SaveLogToFile($"{ex}");
                            Transition(WORK.ABORT);
                        }
                        finally
                        {
                            Image?.Dispose();
                        }
                    }
                    break;
                #endregion

                case WORK.RESET_MAPPING_ORIGIN:
                    {
                        SetSubTaskProcessing(false);
                        if (!ScanMapBuilder.TryResetOrigin(out Point origin))
                        {
                            string reason = ScanMapData.Count == 0
                                ? "整片掃描未找到晶粒"
                                : $"無法由指定座標 ({ScanParam.OriginX}, {ScanParam.OriginY}) mm 及 Pitch ({ScanParam.PitchX}, {ScanParam.PitchY}) mm 推算原點索引";
                            Tool.SaveLogToFile($"{TaskName} 重設 Mapping 原點失敗，{reason}。", level: "ERR");
                            Transition(WORK.FAIL);
                            break;
                        }

                        MappingDisplayService.ResetOrigin(origin);
                        Transition(WORK.END);
                    }
                    break;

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
