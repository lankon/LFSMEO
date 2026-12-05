using DeviceCore;
using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Linq;
using System.Security.Policy;
using System.Text;
using System.Threading.Tasks;

namespace Device_Virtual
{
    public class Virtual_IO : IIOCard, IIOCardVirtual
    {
        public Virtual_IO()
        {
            _Param.CardType = 1;
            _Param.Input_Status = new bool[lineMaxCount, devMaxCount, portMaxCount];
            _Param.Output_Status = new bool[lineMaxCount, devMaxCount, portMaxCount];

            if (UseGodotEngine)
            {
                GodotTransmitter = new GodotUdpTransmitter();
            }
        }

        #region parameter define
        private bool UseGodotEngine = true;     //是否使用Godot Engine模擬運動
        Queue<double>[,] AI_Virtual;            //紀錄[DevNo,Port]對應的AI訊號
        private List<IORule> IO_Rules = new List<IORule>();
        Device_Parameter _Param = new Device_Parameter();
        private int lineMaxCount = 5;
        private int devMaxCount = 2;
        private int portMaxCount = 16;
        private GodotUdpTransmitter GodotTransmitter;

        struct Device_Parameter
        {
            public ushort CardType;
            public bool[,,] Output_Status;  //紀錄[LineNo,DevNo,Port]對應的Output訊號
            public bool[,,] Input_Status;   //紀錄[LineNo,DevNo,Port]對應的Input訊號
        }

        private class IORule
        {
            // 觸發條件 (Cause)
            public int OutputAddress { get; set; }
            public bool OutputValue { get; set; }

            // 結果 (Effect) 支援多個 Input
            public List<(int InputAddress, bool InputValue)> Effects { get; set; } = new List<(int, bool)>();
        }
        private bool CheckCondition(byte cardNo= 0, byte lineNo = 0, byte DevNo = 0, byte port = 0)
        {
            if(DevNo < 0 || port < 0)
                return false;
            
            if(DevNo >= devMaxCount || port >= portMaxCount)
                return false;

            return true;
        }
        #endregion

        #region public function
        public bool GetInputStatus(byte cardNo, byte lineNo, byte DevNo, byte port)
        {
            if(CheckIOValid(lineNo, DevNo, port) == false)
                return false;

            return _Param.Input_Status[lineNo, DevNo, port];
        }

        public string GetName()
        {
            return EIOCardType.Virtual.ToString();
        }

        public bool GetOutputStatus(byte cardNo, byte lineNo, byte DevNo, byte port)
        {
            if(CheckIOValid(lineNo, DevNo, port) == false)
                return false;

            bool res = _Param.Output_Status[lineNo, DevNo, port];

            return res;
        }

        public bool Open()
        {
            AI_Virtual = new Queue<double>[devMaxCount, portMaxCount];

            for (int i = 0; i < AI_Virtual.GetLength(0); i++)
            {
                for (int j = 0; j < AI_Virtual.GetLength(1); j++)
                {
                    AI_Virtual[i, j] = new Queue<double>();
                }
            }

            return true;
        }

        public bool SetOutputStatus(byte cardNo = 0, byte lineNo = 0, byte devNo = 0, byte port = 0, bool truefalse = false)
        {
            if(CheckIOValid(lineNo, devNo, port) == false)
                return false;

            _Param.Output_Status[lineNo, devNo, port] = truefalse;

            // 將多維座標轉成唯一 OutputAddress（你可根據專案需求自訂算法）
            int outputAddress = GetAddress(lineNo, devNo, port);

            if (UseGodotEngine)
                GodotTransmitter.SendIO(outputAddress, truefalse);

            // 檢查規則並觸發對應 Input       
            foreach (var rule in IO_Rules)
            {
                if (rule.OutputAddress == outputAddress && rule.OutputValue == truefalse)
                {
                    foreach (var effect in rule.Effects)
                    {
                        // 反推 inputAddress 回 lineNo, devNo, port
                        var (inputLine, inputDev, inputPort) = ParseAddress(effect.InputAddress);
                        _Param.Input_Status[inputLine, inputDev, inputPort] = effect.InputValue;
                    }
                }
            }

            return true;
        }

        public void UpdateInput(byte cardNo = 0, byte lineNo = 0, byte devNo = 0, byte port = 0)
        {

        }

        public void UpdateOutput(byte cardNo = 0, byte lineNo = 0, byte devNo = 0, byte port = 0)
        {

        }

        public double GetAInput(byte cardNo = 0, byte lineNo = 0, byte devNo = 0, byte port = 0, string range = "")
        {
            long targetTicks = Stopwatch.Frequency / 1000_000;//us
            //var sw = Stopwatch.StartNew();
            //while (sw.ElapsedTicks < targetTicks * 40) { }

            if (!CheckCondition())
                return 5;

            if (port >= AI_Virtual.Length || port < 0)
                return 5;

            if (AI_Virtual[devNo, port] == null)
                return 5;
            
            if(AI_Virtual[devNo, port].Count <= 0)
                return 5;
            else
                return AI_Virtual[devNo, port].Dequeue();
        }

        //[Virtual IO Card Function]
        public int Add_AI_VirtualData(byte devNo, byte port, double value)
        {
            if (!CheckCondition())
                return -1;
            
            AI_Virtual[devNo, port].Enqueue(value);

            return 0;
        }

        public int Clear_AI_VirtualData()
        {
            for (int i = 0; i < AI_Virtual.GetLength(0); i++)
            {
                for (int j = 0; j < AI_Virtual.GetLength(1); j++)
                {
                    AI_Virtual[i, j].Clear();
                }
            }

            return 0;
        }

        public void AddIORule(int outputCardNo, int outputLineNo, int outputDevNo, int outputPort, bool outputValue,
                              params (int inputCardNo, int inputLineNo, int inputDevNo, int inputPort, bool inputValue)[] effects)
        {
            int outputAddress = GetAddress(outputLineNo, outputDevNo, outputPort);

            var effectList = effects
                .Select(e => (GetAddress(e.inputLineNo, e.inputDevNo, e.inputPort), e.inputValue))
                .ToList();

            IO_Rules.Add(new IORule
            {
                OutputAddress = outputAddress,
                OutputValue = outputValue,
                Effects = effectList
            });
        }
        #endregion

        #region private function
        private int GetAddress(int lineNo, int devNo, int port)
        {
            return lineNo * devMaxCount * portMaxCount + devNo * portMaxCount + port;
        }

        private (int lineNo, int devNo, int port) ParseAddress(int address)
        {
            int port = address % portMaxCount;
            int devNo = (address / portMaxCount) % devMaxCount;
            int lineNo = address / (devMaxCount * portMaxCount);
            return (lineNo, devNo, port);
        }

        private bool CheckIOValid(byte lineNo, byte devNo, byte port)
        {
            if (port < 0 || port >= portMaxCount)
                return false;
            if (devNo < 0 || devNo >= devMaxCount)
                return false;
            if (lineNo < 0 || lineNo >= lineMaxCount)
                return false;
            return true;
        }

        public IO_PARAMETER Get_IO_Info()
        {
            throw new NotImplementedException();
        }

        public int SetAOutput(byte cardNo = 0, byte lineNo = 0, byte devNo = 0, byte port = 0, double voltage = 0, string range = "")
        {
            return 0;
        }
        #endregion
    }
}
