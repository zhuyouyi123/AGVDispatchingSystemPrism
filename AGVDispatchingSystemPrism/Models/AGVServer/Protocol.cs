using AGVDispatchingSystemEFModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.Models
{
    public class Protocol
    {
        LogClass LogClass { get; set; }
        System.Net.Sockets.Socket socket;
        int index = 1;
        string AGVIP { get; set; }
        int API { get; set; }
        //public WebApiStruct apistruct { get; set; }

        //报文同步头
        byte header = 0x5A;
        //协议版本
        byte edition = 1;

        public Protocol(string _AGVIP, int _API,LogClass logClass)
        {
            AGVIP = _AGVIP;
            API = _API;
            LogClass=logClass;
            InitObj();
        }

        /// <summary>
        /// 进行连接
        /// </summary>
        /// <returns></returns>
        private bool InitObj()
        {
            try
            {
                if (socket != null && socket.Connected)
                {
                    socket.Shutdown(SocketShutdown.Both);
                    Task.Delay(PineMath.MinTime).Wait();
                    socket.Close();
                }
                socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                socket.Blocking = true;
                socket.ReceiveTimeout = 500;
                IPEndPoint iPEndPoint = new IPEndPoint(IPAddress.Parse(AGVIP), API);
                socket.Connect(iPEndPoint);
                Task.Delay(PineMath.MinTime).Wait();
                if (socket != null && socket.Connected) { return true; }
                //进行三次连接验证
                if (index <= 3)
                {
                    index++;
                    return InitObj();
                }
                index = 1;
                return false;
            }
            catch (Exception ex)
            {
                LogClass.Push($"AGVIP-{AGVIP}:{ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 发送并接收验证数据信息
        /// </summary>
        /// <param name="number">编号</param>
        /// <param name="json">数据区数据</param>
        /// <returns></returns>
        public bool SendBytes(int number, string json)
        {
            try
            {
                if (socket == null)
                {
                    InitObj();
                }
                if (!socket.Connected)
                {
                    if (!InitObj()) { return false; }
                }
                List<byte> byteArray = new List<byte>();
                //默认两个位置的字节
                byteArray.Add(header);
                byteArray.Add(edition);
                //序号两个字节
                byteArray.Add(0);
                byteArray.Add((byte)index);
                //写入数据区的字节长度，共四个字节
                byte[] jsonBytes = Encoding.ASCII.GetBytes(json);
                int length = jsonBytes.Length;
                byte[] arr = BitConverter.GetBytes(length);
                if (String.IsNullOrEmpty(json))
                {
                    jsonBytes = new byte[0];
                    for (int i = 0; i < arr.Length; i++)
                    {
                        arr[i] = 0;
                    }
                }
                for (int i = arr.Length - 1; i >= 0; i--)
                {
                    byteArray.Add(arr[i]);
                }
                //编号两个字节
                arr = BitConverter.GetBytes(number);
                for (int i = arr.Length - 3; i >= 0; i--)
                {
                    byteArray.Add(arr[i]);
                }
                //仙知预留6个字节位置
                byteArray.Add(0); byteArray.Add(0); byteArray.Add(0); byteArray.Add(0); byteArray.Add(0); byteArray.Add(0);
                //数据区
                byteArray.AddRange(jsonBytes);
                //发送数据之前先接收一下缓存区里的数据
                ReceiveBytes();
                //发送数据
                socket.Send(byteArray.ToArray(), byteArray.ToArray().Length, 0);
                return DataValidation(number);
            }
            catch (Exception ex)
            {
                LogClass.Push($"AGVIP【{AGVIP}】，发送并接收验证数据信息，异常【{ex.Message}】");
                return false;
            }
        }

        /// <summary>
        /// 接收数据
        /// </summary>
        /// <returns></returns>
        public List<byte> ReceiveBytes()
        {
            //接收数据
            byte[] prevBytes = new byte[1024];//单次最多可接收的字节
            List<byte> listByte = new List<byte>();
            int len = 1;
            while (len > 0)
            {
                //这里一定要给延长时间不然会list返回数据个数为0
                Task.Delay(PineMath.MidTime).Wait();
                len = socket.Available;
                if (len == 0) break;
                len = socket.Receive(prevBytes, prevBytes.Length, SocketFlags.None);
                var bytes = prevBytes.Take(len).ToArray();//实际接收的字节
                listByte.AddRange(bytes);
            }
            return listByte;
        }

        /// <summary>
        /// 验证接收数据信息
        /// </summary>
        /// <param name="number"></param>
        /// <returns></returns>
        private bool DataValidation(int number)
        {
            Task.Delay(PineMath.MidTime).Wait();
            List<byte> listBytes = ReceiveBytes();
            if (listBytes.Count == 0 || listBytes[0] != header || listBytes[1] != edition) { return false; }
            number += 10000;
            byte[] arr = BitConverter.GetBytes(number);
            for (int i = arr.Length - 3; i >= 0; i--)
            {
                if (arr[i] != listBytes[9 - i]) { return false; }
            }
            int len = listBytes.Count;
            //排除报文长度16，取出后面数据区
            List<byte> listb = new List<byte>();
            for (int i = 16; i < len; i++)
            {
                listb.Add(listBytes[i]);
            }
            string msg = Encoding.ASCII.GetString(listb.ToArray());
            robot_task_gotargetlist_res res = Newtonsoft.Json.JsonConvert.DeserializeObject<robot_task_gotargetlist_res>(msg);
            if (string.IsNullOrEmpty(res.ret_code) || res.ret_code == "0") { return true; }
            //LogClass.Push($"AGVIP【{AGVIP}】-下发站点出现问题-【{res.ret_code}】-【{res.err_msg}】，AGV网络异常");
            LogClass.Push($"AGVIP【{AGVIP}】-控制器反馈编号【{res.ret_code}】-【{res.err_msg}】，AGV网络异常");

            return false;
        }

        public void Close()
        {
            if (socket.Connected)
            {
                socket.Shutdown(SocketShutdown.Both);
                Task.Delay(PineMath.MinTime).Wait();
                socket.Close();
                socket.Dispose();
            }
        }
    }
}
