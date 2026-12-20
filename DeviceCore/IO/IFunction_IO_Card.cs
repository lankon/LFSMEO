using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DeviceCore
{
    public enum EIOCardType
    {
        None = 0,
        Virtual,
        PCI_9111DG,
        MN200,
        AMP_204C,
        P32C32,
        PCI_9111HR,
    }

    public enum EIOName
    {
        #region Common Input
        SphereUpSensor,
        SphereDownSensor,
        
        #endregion

        #region Common Output
        Sphere,
        SphereUp,
        SphereDown,
        CCD_LightSwitch,
        TowerYellow,

        #endregion

        #region AAMachine

        #region BDSA
        // Input
        ToolZSafePosition,

        // Output

        #endregion


        #endregion

        #region VFP
        // Input
        DustcoverWorkSensor,
        DustcoverIdleSensor,

        // Output
        DustCoverWork,
        DustCoverIdle,
        ShowerWork,
        ChamberLock,
        CCD_Up,
        CCD_Down,

        #endregion


        #region Analog Input
        Iin,
        
        Left_Vin,
        Left_Iin_HCM,
        Left_Iin_LCM,
        Left_VLED,
        Left_VLED_R,
        Left_VLED_G,
        Left_VLED_B,
        Left_ILED,

        Right_Vin,
        Right_Iin_HCM,
        Right_Iin_LCM,
        Right_VLED,
        Right_VLED_R,
        Right_VLED_G,
        Right_VLED_B,
        Right_ILED,

        Left_6V,
        Left_1V2,
        Left_V_R,
        Left_V_G,
        Left_V_B1,
        Left_V_B2,
        Left_V_FB1,
        Left_V_FB2,

        Right_6V,
        Right_1V2,
        Right_V_R,
        Right_V_G,
        Right_V_B1,
        Right_V_B2,
        Right_V_FB1,
        Right_V_FB2,

        #endregion

        #region Analog Output
        LIGHT,
        #endregion

        #region Input
        SphereLeftSensor,
        SphereRightSensor,
        ChuckUpSensor,
        ChuckDownSensor,
        ChuckLeftSensor,
        ChuckRightSensor,

        SafePos_Sensor_In,
        SafePos_Sensor_Out,

        CCD_FiducialMaskWork_Sensor,
        CCD_FiducialMaskIdle_Sensor,
        SafePos_Sensor,
        GoToSafePos,
        
        NestVacuumValue,
        ILLJigVacuumValue,

        SideCCDLightInSensor,
        UVLightInSensor,
        PAMaskInSensor,
        DispensingMaskInSensor,
        GZSafetyPosition,
        FZSafetyPosition,
        TableZSafetyPosition,
        EXSafetyPosition,
        CCDX_SafePosition,
        UpPA_SafePosition,
        MirrorZ_SafePosition,
        #endregion

        #region Output
        Vacuum,
        SideCCDLightStretch,
        SideCCDLightReStretch,
        UVLightStretch,
        UVLightReStretch,
        PAMaskStretch,
        PAMaskReStretch,
        DispensingMaskStretch,
        DispensingMaskReStretch,
        GlueCleanStretch,
        GlueCleanReStretch,

        
        Sphere_LR,
        ChuckUp,
        ChuckDown,
        ChuckLeft,
        ChuckRight,

        Vacuum_Pump,
        CCD_FiducialMaskWork,
        CCD_FiducialMaskIdle,
        #endregion
    }

    public class IOData
    {
        public string Title_IO { get; set; }
        public string Title_Name { get; set; }
        public string Title_Description { get; set; }
        public string Title_CardType { get; set; }
        public int Title_CardNum { get; set; }
        public int Title_LineNum { get; set; }
        public int Title_DevNum { get; set; }
        public int Title_IO_Num { get; set; }
        public string Title_Status { get; set; }
        public string Title_Inverse { get; set; }
        public string Title_Range { get; set; }
    }

    /// <summary>
    /// 定義 IO 卡的初始化、設定與輸入輸出操作。
    /// </summary>
    public interface IFunction_IO_Card
    {
        /// <summary>取得初始化是否完成。</summary>
        bool InitialDone { get; }


        /// <summary>設定 IO 操作表單。</summary>
        void Set_IO_Form(IF_IO_Card f_io);


        /// <summary>初始化所有 IO 卡。</summary>
        bool Initial_All_IO();


        /// <summary>載入 IO 設定資料。</summary>
        void LoadConfiguration(List<IOData> newIoDataList);


        /// <summary>依 IO 名稱設定類比輸出值。</summary>
        bool SetAOutputValue(EIOName name, double value);


        /// <summary>依卡片類型與位置取得類比輸入值。</summary>
        double GetAInputStatus(EIOCardType CardType, byte cardNo, byte lineNo, byte devNo, byte port,string range, int iList);
        /// <summary>依 IO 名稱取得類比輸入值。</summary>
        double GetAInputStatus(EIOName name);


        /// <summary>依卡片類型與位置取得數位輸入狀態。</summary>
        bool GetInputStatus(EIOCardType CardType, byte cardNo, byte lineNo, byte devNo, byte port, int iList);
        /// <summary>依 IO 名稱取得數位輸入狀態。</summary>
        bool GetInputStatus(EIOName name);


        /// <summary>依卡片類型與位置取得數位輸出狀態。</summary>
        bool GetOutputStatus(EIOCardType CardType, byte cardNo, byte lineNo, byte devNo, byte port, int iList);
        /// <summary>依卡片類型與位置設定數位輸出狀態。</summary>
        bool SetOutputStatus(EIOCardType CardType, byte cardNo = 0, byte lineNo = 0, byte devNo = 0, byte port = 0, int iList = 0, bool truefalse = false);
        /// <summary>依 IO 名稱設定數位輸出狀態。</summary>
        bool SetOutputStatus(EIOName name, bool truefalse);
        

        /// <summary>新增指定 IO 的虛擬類比輸入資料。</summary>
        int Add_AI_VirtualData(EIOName name, double truefalse);
        /// <summary>清除虛擬類比輸入資料。</summary>
        int Clear_AI_VirtualData();
        /// <summary>依輸出位置新增虛擬 IO 輸入連動規則。</summary>
        void AddIORule(int outputCardNo, int outputLineNo, int outputDevNo, int outputPort, bool outputValue,
                              params (int inputCardNo, int inputLineNo, int inputDevNo, int inputPort, bool inputValue)[] effects);
        /// <summary>依 IO 名稱新增虛擬 IO 輸入連動規則。</summary>
        int AddIORule(EIOName out_name, bool out_value, params (EIOName in_name, bool int_value)[] effects);
    }
}
