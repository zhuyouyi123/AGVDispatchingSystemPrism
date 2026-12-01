using AGVDispatchingSystemEFModel;
using Newtonsoft.Json;
using S7.Net.Types;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.Models
{
    /// <summary>
    /// AGV 车体自带 HTTP 接口（私有二进制协议 + JSON 数据区，见 <see cref="Protocol"/>）的封装。
    /// 车体按用途开了三个端口：导航 API、控制 API、其他 API（语音等）；
    /// 本类为每路各持有一个 Protocol 连接对象，业务方法只负责拼 JSON 与选择 API 编号，
    /// 真正的打包、发送、应答校验、断线重连都由 Protocol 完成。
    /// 被 AGVStateServer 以 AGVWebAPI 属性持有（每台车一份）。
    /// </summary>
    public class AGVWebAPI 
    {
        /// <summary>
        /// 导航API对象
        /// </summary>
        Protocol navigationProtocol = null;
        /// <summary>
        /// 控制API对象
        /// </summary>
        Protocol controlProtocol = null;

        /// <summary>
        /// 其他API对象  20240910
        /// </summary>
        Protocol otherProtocol = null;


        /// <summary>
        /// 按车体 IP 与三个端口号初始化三路 HTTP 接口连接。
        /// </summary>
        /// <param name="agvIP">车体 IP</param>
        /// <param name="controlAPI">控制 API 端口（重定位、确认定位等）</param>
        /// <param name="navigationAPI">导航 API 端口（下发站点、执行脚本等）</param>
        /// <param name="logClass">日志对象，通讯异常统一写这里</param>
        /// <param name="otherAPI">其他 API 端口（语音播放等）</param>
        public void InitObj(string agvIP, int controlAPI, int navigationAPI,LogClass logClass, int otherAPI)
        {
            navigationProtocol = new Protocol(agvIP, navigationAPI, logClass);
            controlProtocol = new Protocol(agvIP, controlAPI, logClass);
            otherProtocol = new Protocol(agvIP, otherAPI, logClass);//20240910
        }
        /// <summary>
        /// 关闭三路接口连接（对象为空时跳过），用于停止服务时释放 Socket。
        /// </summary>
        public void Close()
        {
            if (navigationProtocol != null)
            {
                navigationProtocol.Close();
            }
            if (controlProtocol != null)
            {
                controlProtocol.Close();
            }
            if (otherProtocol != null)
            {
                otherProtocol.Close();
            }
        }

        /// <summary>
        /// 播放音频  20240910
        /// 把音频文件名与循环标志序列化成 JSON，走“其他 API”通道以 6000 号命令发给车体。
        /// 车体侧按文件名播放音频库中同名音频（不含扩展名）。
        /// </summary>
        /// <param name="name">音频文件名(不含文件扩展名)</param>
        /// <param name="loop">是否循环播放 (true = 循环,false = 不循环,如果缺省则默认不循环)</param>
        /// <returns>发送并校验成功返回 true；otherProtocol 未初始化或失败返回 false</returns>
        public bool OpenAudio(string name, bool loop)
        {
            if (otherProtocol == null) return false;
            audio robotAudio = new audio();
            robotAudio.name = name;
            robotAudio.loop = loop;
            string json = Newtonsoft.Json.JsonConvert.SerializeObject(robotAudio, Formatting.Indented);
            return otherProtocol.SendBytes(6000, json);
        }

        /// <summary>
        /// 下发站点
        /// 组装单个 move_task 的 JSON，走导航 API 以 3066 号命令发给车体，让车体从当前站点行驶到目标站点。
        /// </summary>
        /// <param name="path">目标站点号（作为 move_task_list[0].id）</param>
        /// <param name="currentStation">起始站点号（作为 source_id，供车体校验路径起点）</param>
        /// <param name="task_id">任务唯一编号，用于车体侧回传执行结果时对号</param>
        /// <returns>发送并校验成功返回 true；连接未初始化或应答异常返回 false</returns>
        public bool SendPath(int path, int currentStation, string task_id)
        {
            if (navigationProtocol == null) return false;
            string json = move_task_listJson(path, currentStation, task_id);
            return navigationProtocol.SendBytes(3066, json);
        }
        /// <summary>
        /// 构造下发站点的请求 JSON：任务列表里只放一条路线（起点 source_id → 终点 id）。
        /// </summary>
        /// <param name="p">目标站点号</param>
        /// <param name="currentStation">起始站点号</param>
        /// <param name="task_id">任务唯一编号</param>
        /// <returns>序列化后的 JSON 字符串</returns>
        private string move_task_listJson(int p, int currentStation, string task_id)
        {
            RobotReq robotReq = new RobotReq();
            Station station = new Station();
            station.id = $"{p}";
            station.source_id = $"{currentStation}";
            station.task_id = task_id;
            robotReq.move_task_list.Add(station);
            return Newtonsoft.Json.JsonConvert.SerializeObject(robotReq, Formatting.Indented);
        }

        /// <summary>
        /// 执行车体脚本动作：把操作名（operation）作为参数，走导航 API 以 3051 号命令下发给车体脚本引擎。
        /// </summary>
        /// <param name="operation">脚本参数中的操作名</param>
        /// <param name="script_stage">脚本阶段（当前未参与报文，保留参数）</param>
        /// <returns>发送并校验成功返回 true；连接未初始化或应答异常返回 false</returns>
        public bool SendAction(string operation, int script_stage = 2)
        {
            if (navigationProtocol == null) return false;
            string json = SendActionJson(operation, script_stage);
            return navigationProtocol.SendBytes(3051, json);
        }

        /// <summary>
        /// 构造脚本动作参数 JSON：script_name 固定为 clean_robot_2000.py，具体操作名放进 script_args.operation。
        /// </summary>
        /// <param name="operation">操作名</param>
        /// <param name="script_stage">脚本阶段（未使用）</param>
        /// <returns>序列化后的 JSON 字符串</returns>
        private string SendActionJson(string operation,int script_stage)
        {
            SendActionClass sendActionClass = new SendActionClass();
            sendActionClass.script_args.operation = operation;
            //sendActionClass.script_stage = script_stage;
            return Newtonsoft.Json.JsonConvert.SerializeObject(sendActionClass, Formatting.Indented);
        }


        /// <summary>
        /// 重定位
        /// 把指定坐标与角度写入 JSON，走控制 API 以 2002 号命令让车体把当前位置强行校正到给定位姿。
        /// </summary>
        /// <param name="x">目标 X 坐标（m）</param>
        /// <param name="y">目标 Y 坐标（m）</param>
        /// <param name="angle">目标姿态角（度）</param>
        /// <returns>发送并校验成功返回 true；连接未初始化或应答异常返回 false</returns>
        public bool RobotHome(double x, double y, double angle)
        {
            if (controlProtocol == null) return false;
            RobotHomeClass robotHomeClass = new RobotHomeClass();
            robotHomeClass.x = x;
            robotHomeClass.y = y;
            robotHomeClass.angle = angle;
            string json = Newtonsoft.Json.JsonConvert.SerializeObject(robotHomeClass, Formatting.Indented);
            return controlProtocol.SendBytes(2002, json);

        }
        /// <summary>
        /// 确认定位
        /// 走控制 API 以 2003 号命令通知车体“照当前定位继续”，数据区为空字符串（协议里长度字段会置 0）。
        /// </summary>
        /// <returns>发送并校验成功返回 true；连接未初始化或应答异常返回 false</returns>
        public bool QueHome()
        {
            if (controlProtocol == null) return false;
            string json = "";
            return controlProtocol.SendBytes(2003, json);
        }


    }

    /// <summary>
    /// 音频 20240910
    /// </summary>
    class audio
    {
        /// <summary>
        /// 需要播放的音频文件名(不含文件扩展名)
        /// </summary>
        public string name { get; set; }

        /// <summary>
        /// 是否循环播放 (true = 循环,false = 不循环,如果缺省则默认不循环)
        /// </summary>
        public bool loop { get; set; } = false;
    }

    /// <summary>
    /// 重定位（2002 命令）的请求体：给车体一个目标位姿。
    /// </summary>
    class RobotHomeClass
    {
        /// <summary>目标 X 坐标（m）</summary>
        public double x { get; set; }
        /// <summary>目标 Y 坐标（m）</summary>
        public double y { get; set; }
        /// <summary>目标姿态角（度）</summary>
        public double angle { get; set; }
    }
    /// <summary>
    /// 下发站点（3066 命令）的请求体，move_task_list 中每一项是一条“起点→终点”的行驶路线。
    /// </summary>
    class RobotReq
    {
        /// <summary>行驶路线列表（本系统每次只放一条）</summary>
        public List<Station> move_task_list { get; set; } = new List<Station>();
    }
    /// <summary>
    /// 单条行驶路线：从 source_id 站到 id 站，带任务编号。
    /// </summary>
    class Station
    {
        /// <summary>
        /// 线路的终点
        /// </summary>
        public string id { get; set; }
        /// <summary>
        /// 线路的起点
        /// </summary>
        public string source_id { get; set; }
        /// <summary>
        /// 任务的唯一编号
        /// </summary>
        public string task_id { get; set; }
    }
    /// <summary>
    /// 车体返回结果的通用结构（Protocol.DataValidation 用它判断命令是否被接受）。
    /// </summary>
    class robot_task_gotargetlist_res
    {
        /// <summary>返回码，"0" 或空表示成功，其他值表示车体拒绝/出错</summary>
        public string ret_code { get; set; }
        /// <summary>错误描述，失败时写入日志</summary>
        public string err_msg { get; set; }
    }

    /// <summary>
    /// 执行脚本动作（3051 命令）的请求体。
    /// </summary>
    class SendActionClass
    {
        /// <summary>固定为 "Script"，表示走脚本执行通道</summary>
        public string operation { get; set; } = "Script";
        /// <summary>脚本参数（真正要执行的操作名放在这里）</summary>
        public SendActionArgClass script_args { get; set; }=new SendActionArgClass();
        /// <summary>车体侧脚本文件名，固定 clean_robot_2000.py</summary>
        public string script_name { get; set; } = "clean_robot_2000.py";
        //public int script_stage { get; set; }
    }

    /// <summary>
    /// 脚本参数体，目前只有操作名一个字段。
    /// </summary>
    class SendActionArgClass
    {
        /// <summary>操作名</summary>
        public string operation { get; set; }
    }
}
