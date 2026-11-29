using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DeviceCore
{
    /// <summary>
    /// 儲存 IO 裝置資訊與輸入輸出狀態。
    /// </summary>
    public struct IO_PARAMETER
    {
        /// <summary>各線路與裝置對應的類型。</summary>
        public byte[,] DevNoType;       //紀錄[LineNo,DevNo]對應的Type
        /// <summary>各線路、裝置與埠的輸入狀態。</summary>
        public bool[,,] Input_Status;   //紀錄[LineNo,DevNo,Port]對應的Input訊號
        /// <summary>各線路、裝置與埠的輸出狀態。</summary>
        public bool[,,] Output_Status;  //紀錄[LineNo,DevNo,Port]對應的Output訊號
        /// <summary>IO 裝置的線路編號清單。</summary>
        public List<byte> IO_LineNo;    //紀錄IO Type Line No.
        /// <summary>IO 裝置的裝置編號清單。</summary>
        public List<byte> IO_DevNo;     //紀錄IO Type Device No.
    }

    /// <summary>
    /// 定義 IO 卡的連線與數位、類比輸入輸出操作。
    /// </summary>
    public interface IIOCard
    {
        /// <summary>開啟 IO 卡連線。</summary>
        bool Open();
        
        /// <summary>取得 IO 卡名稱。</summary>
        string GetName();
        
        /// <summary>取得 IO 裝置資訊與輸入輸出狀態。</summary>
        IO_PARAMETER Get_IO_Info();
        
        /// <summary>更新指定位置的數位輸入狀態。</summary>
        void UpdateInput(byte cardNo = 0, byte lineNo = 0, byte devNo = 0, byte port = 0);
        /// <summary>取得指定位置的數位輸入狀態。</summary>
        bool GetInputStatus(byte cardNo, byte lineNo, byte DevNo, byte port);
        
        /// <summary>更新指定位置的數位輸出狀態。</summary>
        void UpdateOutput(byte cardNo = 0, byte lineNo = 0, byte devNo = 0, byte port = 0);
        /// <summary>取得指定位置的數位輸出狀態。</summary>
        bool GetOutputStatus(byte cardNo, byte lineNo, byte DevNo, byte port);
        /// <summary>設定指定位置的數位輸出狀態。</summary>
        bool SetOutputStatus(byte cardNo = 0, byte lineNo = 0, byte devNo = 0, byte port = 0, bool truefalse = false);
        
        /// <summary>設定指定位置的類比輸出電壓。</summary>
        int SetAOutput(byte cardNo = 0, byte lineNo = 0, byte devNo = 0, byte port = 0, double voltage = 0, string range = "");
        /// <summary>取得指定位置的類比輸入值。</summary>
        double GetAInput(byte cardNo = 0, byte lineNo = 0, byte devNo = 0, byte port = 0, string range = "");
    }
}
