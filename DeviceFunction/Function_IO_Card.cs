using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Threading;
using System.Windows.Forms;

using ToolFunction;
using DeviceCore;

namespace DeviceFunction
{
    public class Function_IO_Card: IFunction_IO_Card
    {
        public Function_IO_Card(IEnumerable<IIOCard> cards)
        {
            Cards = cards;
        }

        #region parameter define
        private List<IIOCard> IO = new List<IIOCard>();
        private List<IOData> IO_List = new List<IOData>();
        private Dictionary<string, IOData> ioListDict;
        private IEnumerable<IIOCard> Cards;
        private IF_IO_Card F_IO;
        public bool InitialDone { get; private set; } = false;
        #endregion

        #region private function
        private void Process()
        {
            while (true)
            {
                //Thread持續讀取Input訊號
                for (int k = 0; k < IO.Count; k++)
                {
                    if(IO[k].GetName() == "MN200")
                    {
                        IO_PARAMETER info = IO[k].Get_IO_Info();

                        for (byte i = 0; i < info.IO_LineNo.Count; i++)
                        {
                            IO[k].UpdateInput(lineNo: info.IO_LineNo[i], devNo: info.IO_DevNo[i]);
                        }
                    }
                    else if(IO[k].GetName() == "PCI_9111DG" || IO[k].GetName() == "PCI_9111HR")
                    {
                        for (byte i = 0; i <= 15; i++)
                            IO[k].UpdateInput(port: i);
                    }
                    else if (IO[k].GetName() == "AMP_204C")
                    {
                        IO[k].UpdateInput();
                    }
                }

                Thread.Sleep(15);
            }
        }
        #endregion

        #region public function
        public void Set_IO_Form(IF_IO_Card f_io)
        {
            F_IO = f_io;
        }

        public bool Initial_All_IO()
        {
            bool UseMN200 = false, UseP32C32 = false, UsePcisDask = false, UseAPS = false, Virtual = false ;

            foreach(IIOCard card in Cards)
            {
                if(card.Open() == true)
                    IO.Add(card);
            }

            for (int i = 0; i < IO.Count; i++)
            {
                if (IO[i].GetName() == "MN200")
                    UseMN200 = true;
                if (IO[i].GetName() == "PCI_9111DG" || IO[i].GetName() == "PCI_9111HR")
                    UsePcisDask = true;
                if (IO[i].GetName() == "AMP_204C")
                    UseAPS = true;
                if (IO[i].GetName() == "Virtual")
                    Virtual = true;
            }

            if (!UseMN200 && !UseP32C32 && !UsePcisDask && !UseAPS && !Virtual)    //沒有任何一張IO卡
            {
                Tool.SaveLogToFile("IO卡Initial失敗");
                InitialDone = false;
                return false;
            }
            Task task = Task.Run(() => Process());

            F_IO.Update_IO_List();
            F_IO.UpdateOutputStatus_UI();

            InitialDone = true;

            return true;
        }
        
        public void LoadConfiguration(List<IOData> newIoDataList)
        {
            IO_List.Clear();
            IO_List.AddRange(newIoDataList);
            ioListDict = IO_List
                        .GroupBy(x => x.Title_Name)
                        .ToDictionary(g => g.Key, g => g.First());
        }

        public bool SetAOutputValue(EIOName name, double value)
        {
            ioListDict.TryGetValue(name.ToString(), out IOData iOData);

            if (iOData == null)
                return false;

            byte card = (byte)iOData.Title_CardNum;
            byte lineNo = (byte)iOData.Title_LineNum;
            byte devNo = (byte)iOData.Title_DevNum;
            byte port = (byte)iOData.Title_IO_Num;
            string range = iOData.Title_Range;

            for (int j = 0; j < IO.Count; j++)
            {
                if (IO[j].GetName() != iOData.Title_CardType)
                    continue;

                int res = IO[j].SetAOutput(card, lineNo, devNo, port, value, range);

                if (res != 0)
                {
                    Tool.SaveLogToFile($"SetAOutputValue失敗, Name:{name}, Value:{value}, CardType:{iOData.Title_CardType}, CardNum:{card}, LineNum:{lineNo}, DevNum:{devNo}, Port:{port}, Range:{range}", level: "ERR");
                    return false;
                }

                return true;
            }

            Tool.SaveLogToFile($"SetAOutputValue失敗, No Device", level: "ERR");
            return false;
        }

        public double GetAInputStatus(EIOCardType CardType, byte card, byte lineNo, byte devNo, byte port,string range, int iList)
        {
            for (int i = 0; i < IO.Count; i++)
            {
                if (IO[i].GetName() != CardType.ToString())
                    continue;

                return IO[i].GetAInput(card, lineNo, devNo, port, range);
            }

            return -1;
        }
        public double GetAInputStatus(EIOName name)
        {
            ioListDict.TryGetValue(name.ToString(), out IOData iOData);

            if (iOData == null)
                return -1;

            byte card = (byte)iOData.Title_CardNum;
            byte lineNo = (byte)iOData.Title_LineNum;
            byte devNo = (byte)iOData.Title_DevNum;
            byte port = (byte)iOData.Title_IO_Num;
            string range = iOData.Title_Range;

            for (int j = 0; j < IO.Count; j++)
            {
                if (IO[j].GetName() != iOData.Title_CardType || range == "Digital")
                    continue;

                return IO[j].GetAInput(card, lineNo, devNo, port, range);
            }

            return -1;
        }
        
        public bool GetInputStatus(EIOCardType CardType, byte card, byte lineNo, byte devNo, byte port, int iList)
        {
            for (int i = 0; i < IO.Count; i++)
            {
                if (IO[i].GetName() != CardType.ToString())
                    continue;

                if (IO_List[iList].Title_Inverse == "True" || IO_List[iList].Title_Inverse == "true")
                    return !IO[i].GetInputStatus(card, lineNo, devNo, port);
                else if (IO_List[iList].Title_Inverse == "False" || IO_List[iList].Title_Inverse == "false")
                    return IO[i].GetInputStatus(card, lineNo, devNo, port);
            }

            return false;
        }
        public bool GetInputStatus(EIOName name)
        {
            ioListDict.TryGetValue(name.ToString(), out IOData iOData);

            if (iOData == null)
            {
                Tool.SaveLogToFile($"Input:{name}不存在", level: "WRN");
                return false;
            }

            byte card = (byte)iOData.Title_CardNum;
            byte lineNo = (byte)iOData.Title_LineNum;
            byte devNo = (byte)iOData.Title_DevNum;
            byte port = (byte)iOData.Title_IO_Num;
                    
            for (int j = 0; j < IO.Count; j++)
            {
                if (IO[j].GetName() != iOData.Title_CardType)
                    continue;

                if (iOData.Title_Inverse == "True" || iOData.Title_Inverse == "true")
                    return !IO[j].GetInputStatus(card, lineNo, devNo, port);
                else if (iOData.Title_Inverse == "False" || iOData.Title_Inverse == "false")
                    return IO[j].GetInputStatus(card, lineNo, devNo, port);
            }
            
            return false;
        }
        
        public bool GetOutputStatus(EIOCardType CardType,byte cardNo, byte lineNo, byte devNo, byte port, int iList)
        {
            for (int i = 0; i < IO.Count; i++)
            {
                if (IO[i].GetName() != CardType.ToString())
                    continue;

                IO[i].GetOutputStatus(cardNo, lineNo, devNo, port);

                if (IO_List[iList].Title_Inverse == "True" || IO_List[iList].Title_Inverse == "true")
                    return !IO[i].GetOutputStatus(cardNo, lineNo, devNo, port);
                else if (IO_List[iList].Title_Inverse == "False" || IO_List[iList].Title_Inverse == "false")
                    return IO[i].GetOutputStatus(cardNo, lineNo, devNo, port);
            }

            return false;
        }
        public bool SetOutputStatus(EIOCardType CardType, byte cardNo = 0, byte lineNo = 0, byte devNo = 0, byte port = 0, int iList = 0, bool truefalse = false)
        {
            for (int i = 0; i < IO.Count; i++)
            {
                if (IO[i].GetName() != CardType.ToString())
                    continue;

                if (IO_List[iList].Title_Inverse == "True" || IO_List[iList].Title_Inverse == "true")
                    return IO[i].SetOutputStatus(cardNo, lineNo, devNo, port, !truefalse);
                else if (IO_List[iList].Title_Inverse == "False" || IO_List[iList].Title_Inverse == "false")
                    return IO[i].SetOutputStatus(cardNo, lineNo, devNo, port, truefalse);
            }

            return true;
        }
        public bool SetOutputStatus(EIOName name, bool truefalse)
        {
            ioListDict.TryGetValue(name.ToString(), out IOData iOData);

            if(iOData == null)
            {
                Tool.SaveLogToFile($"Output:{name}不存在", level:"WRN");
                return false;
            }

            Tool.SaveLogToFile($"[Action] Output:{name}, Value:{truefalse}");

            byte cardNo = (byte)iOData.Title_CardNum;
            byte lineNo = (byte)iOData.Title_LineNum;
            byte devNo = (byte)iOData.Title_DevNum;
            byte port = (byte)iOData.Title_IO_Num;

            for (int j = 0; j < IO.Count; j++)
            {
                if (IO[j].GetName() != iOData.Title_CardType)
                    continue;

                if (iOData.Title_Inverse == "True" || iOData.Title_Inverse == "true")
                    IO[j].SetOutputStatus(cardNo, lineNo, devNo, port, !truefalse);
                else if (iOData.Title_Inverse == "False" || iOData.Title_Inverse == "false")
                    IO[j].SetOutputStatus(cardNo, lineNo, devNo, port, truefalse);
            }

            return true;
        }

        public int Add_AI_VirtualData(EIOName name, double value)
        {
            ioListDict.TryGetValue(name.ToString(), out IOData iOData);

            if (iOData == null)
            {
                Tool.SaveLogToFile($"未設定AnalogInput:{name}", level: "WRN");
                return 0;
            }

            byte cardNo = (byte)iOData.Title_CardNum;
            byte lineNo = (byte)iOData.Title_LineNum;
            byte devNo = (byte)iOData.Title_DevNum;
            byte port = (byte)iOData.Title_IO_Num;

            for (int j = 0; j < IO.Count; j++)
            {
                if (IO[j].GetName() != iOData.Title_CardType)
                    continue;

                if (IO[j] is IIOCardVirtual card_virtual)
                    card_virtual.Add_AI_VirtualData(devNo, port, value);
            }

            return 0;
        }
        public int Clear_AI_VirtualData()
        {
            for (int j = 0; j < IO.Count; j++)
            {
                if (IO[j].GetName() != EIOCardType.Virtual.ToString())
                    continue;

                if (IO[j] is IIOCardVirtual card_virtual)
                    card_virtual.Clear_AI_VirtualData();
            }

            return 0;
        }
        public void AddIORule(int outputCardNo, int outputLineNo, int outputDevNo, int outputPort, bool outputValue,
                              params (int inputCardNo, int inputLineNo, int inputDevNo, int inputPort, bool inputValue)[] effects)
        {
            for (int j = 0; j < IO.Count; j++)
            {
                if (IO[j].GetName() != EIOCardType.Virtual.ToString())
                    continue;

                if (IO[j] is IIOCardVirtual card_virtual)
                    card_virtual.AddIORule(outputCardNo, outputLineNo, outputDevNo, outputPort, outputValue, effects);
            }
        }
        public int AddIORule(EIOName out_name, bool out_value, params(EIOName in_name, bool int_value)[] effects)
        {
            ioListDict.TryGetValue(out_name.ToString(), out IOData iOData);

            if (iOData == null)
                return -1;

            byte cardNo = (byte)iOData.Title_CardNum;
            byte lineNo = (byte)iOData.Title_LineNum;
            byte devNo = (byte)iOData.Title_DevNum;
            byte port = (byte)iOData.Title_IO_Num;

            //[Input Data]
            IOData[] effects_io = new IOData[effects.Length];
            (int,int,int,int,bool)[] effects_data = new (int, int, int, int, bool)[effects.Length];
            for (int i=0; i<effects.Length; i++)
            {
                ioListDict.TryGetValue(effects[i].in_name.ToString(), out effects_io[i]);

                if (effects_io[i] == null)
                    continue;

                effects_data[i] = (effects_io[i].Title_CardNum,
                                    effects_io[i].Title_LineNum,
                                    effects_io[i].Title_DevNum,
                                    effects_io[i].Title_IO_Num,
                                    effects[i].int_value);
            }
                
            for (int j = 0; j < IO.Count; j++)
            {
                if (IO[j].GetName() != iOData.Title_CardType)
                    continue;

                if (IO[j] is IIOCardVirtual card_virtual)
                    card_virtual.AddIORule(cardNo, lineNo, devNo, port, out_value, effects_data);
            }

            return 0;
        }
        #endregion
    }
}
