using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.Models
{
    public class PLCParentServer
    {
        public string lockobj { get; set; }
        public HardwarePLCInfo hardwarePLCInfo { get; set; }
        public LogClass LogClass { get; set; }
        public PLCParentServer(HardwarePLCInfo list)
        {
            lockobj = $"{list.devid}-{list.id}";
            hardwarePLCInfo = list;
            LogClass = new LogClass($"PLC-{hardwarePLCInfo.devid}-日志记录");

        }
        public virtual bool Connected()
        {
            return false;
        }
        public virtual void Close()
        {

        }
        public virtual bool? ReadValue(HardwarePointInfo hardwarePointInfo, object value, out object result)
        {
            result = null;
            return false;
        }
        public virtual void WriteValue(HardwarePointInfo hardwarePointInfo, object value)
        {

        }

        public bool IsPing()
        {
            using (var ping = new Ping())
            {
                var reply = ping.Send(hardwarePLCInfo.plcip);
                return reply.Status == IPStatus.Success;
            }
        }


        public string RetCode(char c, string result)
        {
            int index = result.IndexOf(c);
            if (index >= 0)
            {
                result = result.Remove(index);

            }
            return result;
        }
        /// <summary>
        /// Modbus16点位
        /// </summary>
        /// <param name="result"></param>
        /// <param name="bitpoint"></param>
        /// <returns></returns>
        public bool BinarySystem(ushort result, int bitpoint)
        {
            bool b = false;
            string binaryString = Convert.ToString(result, 2);
            int length = binaryString.Length;
            for (int i = 0; i < 16 - length; i++)
            {
                binaryString = '0' + binaryString;
            }
            char c = binaryString[15 - bitpoint];
            b = c == '1';
            return b;
        }

        public bool SystemBinary(ushort result, int bitpoint, bool writevalue, out int wresult)
        {
            bool b = false;
            wresult = result;
            char wv = writevalue ? '1' : '0';
            string binaryString = Convert.ToString(result, 2);
            int length = binaryString.Length;
            for (int i = 0; i < 16 - length; i++)
            {
                binaryString = '0' + binaryString;
            }
            var lists = binaryString.ToList();
            lists[15 - bitpoint] = wv;
            string str = null;
            lists.Reverse();
            foreach (var list in lists)
            {
                str = list + str;
            }
            wresult = Convert.ToInt32(str, 2);
            b = true;
            return b;
        }

        public int Conversion(byte[] bs)
        {
            int num = 256 * bs[0] + bs[1];
            return num;
        }
        public string ByteConvertS7String(byte[] bs, int startlength)
        {
            try
            {
                string message = "";
                if (bs == null || bs.Count() < startlength) return message;
                int length = bs[1];
                if (length == 0) return message;
                message = Encoding.ASCII.GetString(bs, startlength, length);
                return message;
            }
            catch (Exception ex)
            {
                LogClass.Push($"字节数组转S7字符串出现问题：{ex.Message}");
                return null;
            }
        }

        public string ByteConvertString(byte[] bs)
        {
            try
            {
                string message = "";
                if (bs == null) return message;
                message = Encoding.ASCII.GetString(bs);
                return message;
            }
            catch (Exception ex)
            {
                LogClass.Push($"字节数组转字符串出现问题：{ex.Message}");
                return null;
            }
        }

        public byte[] WriteS7String(string value, int length)
        {
            byte[] bs = new byte[length];
            var temp = Encoding.ASCII.GetBytes(value);
            temp.CopyTo(bs, 2);
            bs[0] = (byte)(length - 2);
            bs[1] = (byte)(temp.Length);
            return bs;
        }

        public byte[] WriteString(string value)
        {
            var bytes = Encoding.ASCII.GetBytes(value);
            return bytes;
        }

        public byte[] WriteInt(int value)
        {
            byte[] bytes = new byte[2];
            bytes[0] = (byte)(value / 256);
            bytes[1] = (byte)(value % 256);
            return bytes;
        }

        public string ByteConvertS7String(byte[] bs)
        {
            try
            {
                string message = "";
                if (bs == null || bs.Count() < 2) return message;
                int length = bs[1];
                if (length == 0) return message;
                message = Encoding.ASCII.GetString(bs, 2, length);
                return message;
            }
            catch (Exception ex)
            {
                LogClass.Push($"字节数组转S7字符串出现问题：{ex.Message}");
                return null;
            }
        }


        public string ByteModbusStringOne(ushort[] data)
        {
            bool iszero = true;
            List<byte> bs = new List<byte>();
            foreach (var d in data)
            {
                var b = BitConverter.GetBytes(d);
                if (d != 0)
                {
                    bs.AddRange(b.ToList());
                }
                if (d != 0 && iszero)
                {
                    iszero = false;
                }
            }
            string result = iszero ? string.Empty : Encoding.ASCII.GetString(bs.ToArray()); //strData;
            result = RetCode('\0', result);
            result = RetCode('\r', result);
            result = RetCode(' ', result);
            return result;
        }

        public string ByteModbusStringOne(int[] data)
        {
            bool iszero = true;
            List<byte> bs = new List<byte>();
            foreach (var d in data)
            {
                var b = BitConverter.GetBytes(d);
                if (d != 0)
                {
                    bs.AddRange(b.ToList());
                }
                if (d != 0 && iszero)
                {
                    iszero = false;
                }
            }
            string result = iszero ? string.Empty : Encoding.ASCII.GetString(bs.ToArray()); //strData;
            result = RetCode('\0', result);
            result = RetCode('\r', result);
            result = RetCode(' ', result);
            return result;
        }

        public string ByteModbusStringTwo(ushort[] data)
        {
            bool iszero = true;
            List<byte> bs = new List<byte>();
            foreach (var d in data)
            {
                ushort swappedValue = (ushort)(((d & 0xFF) << 8) | ((d & 0xFF00) >> 8));
                var b = BitConverter.GetBytes(swappedValue);
                if (d != 0)
                {
                    bs.AddRange(b.ToList());
                }
                if (d != 0 && iszero)
                {
                    iszero = false;
                }
            }
            string result = iszero ? string.Empty : Encoding.ASCII.GetString(bs.ToArray()); //strData;
            result = RetCode('\0', result);
            result = RetCode('\r', result);
            result = RetCode(' ', result);
            return result;
        }
    }
}
