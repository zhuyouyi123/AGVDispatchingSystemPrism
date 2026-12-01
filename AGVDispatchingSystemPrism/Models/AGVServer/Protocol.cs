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
    /// <summary>
    /// 车体私有通讯协议的报文组装/解析器（每条 API 通道一个实例，由 AGVWebAPI 创建并持有）。
    /// 报文结构（大端）：[0]=同步头 0x5A、[1]=协议版本 1、[2..3]=序号、[4..7]=数据区长度（4 字节）、
    /// [8..9]=命令编号（2 字节）、[10..15]=仙知协议预留 6 字节、[16..]=数据区（JSON 的 ASCII 字节）。
    /// 应答报文前 16 字节结构相同，第 8~9 字节回填“命令编号+10000”用于匹配请求；
    /// 数据区是 {ret_code, err_msg} 的 JSON，ret_code 为空或 "0" 视为成功。
    /// </summary>
    public class Protocol
    {
        /// <summary>日志对象，连接/发送/应答异常统一写这里</summary>
        LogClass LogClass { get; set; }
        /// <summary>底层 Socket 连接</summary>
        System.Net.Sockets.Socket socket;
        /// <summary>报文序号，请求时写入并递增，用于车体侧去重</summary>
        int index = 1;
        /// <summary>车体 IP</summary>
        string AGVIP { get; set; }
        /// <summary>本通道对应的车体 API 端口</summary>
        int API { get; set; }
        //public WebApiStruct apistruct { get; set; }

        //报文同步头
        /// <summary>报文同步头，固定 0x5A</summary>
        byte header = 0x5A;
        //协议版本
        /// <summary>协议版本号，固定 1</summary>
        byte edition = 1;

        /// <summary>
        /// 构造函数：保存 IP、端口与日志对象，并立即尝试建立连接。
        /// </summary>
        /// <param name="_AGVIP">车体 IP</param>
        /// <param name="_API">本通道的 API 端口</param>
        /// <param name="logClass">日志对象</param>
        public Protocol(string _AGVIP, int _API,LogClass logClass)
        {
            AGVIP = _AGVIP;
            API = _API;
            LogClass=logClass;
            InitObj();
        }

        /// <summary>
        /// 进行连接
        /// 创建阻塞式 TCP Socket 并连接到车体 API 端口（接收超时 500ms）。
        /// 连接后校验一次 Connected，若未连上且重试次数未超过 3 次则递归重连；异常写日志并返回 false。
        /// 每次调用都会先 Shutdown+Close 旧连接，避免句柄泄漏。
        /// </summary>
        /// <returns>连接成功返回 true；重试 3 次仍失败或发生异常返回 false</returns>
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
        /// 流程：确保连接可用 → 按协议拼报文头（同步头/版本/序号/长度/命令号/预留）→ 追加 JSON 数据区 →
        /// 先清空接收缓存里的残留数据 → 发送 → 调 DataValidation 校验应答。
        /// 命令号与数据区长度均按大端写入；json 为空时长度字段全写 0（无数据区命令，如确认定位）。
        /// </summary>
        /// <param name="number">编号（命令号，如 3066 下发站点、2003 确认定位）</param>
        /// <param name="json">数据区数据（JSON 字符串，按 ASCII 编码）</param>
        /// <returns>车体应答校验通过返回 true；连接失败、发送异常或应答 ret_code 非 0 返回 false</returns>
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
        /// 循环读 socket 中当前可用的字节（每次先等 MidTime=500ms，否则 Available 可能还是 0），
        /// 直到某次读取长度为 0 为止，最后返回累积的全部字节。
        /// </summary>
        /// <returns>本次收到的全部字节；无数据时返回空列表</returns>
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
        /// 校验三步：1）同步头与协议版本是否匹配；2）应答第 8~9 字节是否等于“请求命令号 + 10000”（确认是本次请求的应答）；
        /// 3）跳过 16 字节报文头取数据区，反序列化后看 ret_code 是否为空或 "0"。
        /// 任一步不通过均返回 false，ret_code 非 0 时会把错误码与描述写日志（提示 AGV 网络异常）。
        /// </summary>
        /// <param name="number">本次请求发送的命令号</param>
        /// <returns>应答合法且 ret_code 为 0/空返回 true，否则返回 false</returns>
        private bool DataValidation(int number)
        {
            Task.Delay(PineMath.MidTime).Wait();
            List<byte> listBytes = ReceiveBytes();
            if (listBytes.Count == 0 || listBytes[0] != header || listBytes[1] != edition) { return false; }
            // 应答里的命令号 = 请求命令号 + 10000，用于区分“这是哪条请求的回包”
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

        /// <summary>
        /// 关闭连接：仅在已连接时执行 Shutdown(双向) 再 Close/Dispose，释放端口资源。
        /// </summary>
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
