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


        public void InitObj(string agvIP, int controlAPI, int navigationAPI,LogClass logClass, int otherAPI)
        {
            navigationProtocol = new Protocol(agvIP, navigationAPI, logClass);
            controlProtocol = new Protocol(agvIP, controlAPI, logClass);
            otherProtocol = new Protocol(agvIP, otherAPI, logClass);//20240910
        }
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
        /// </summary>
        /// <param name="name">音频文件名(不含文件扩展名)</param>
        /// <param name="loop">是否循环播放 (true = 循环,false = 不循环,如果缺省则默认不循环)</param>
        /// <returns></returns>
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
        /// </summary>
        /// <param name="path"></param>
        /// <returns></returns>
        public bool SendPath(int path, int currentStation, string task_id)
        {
            if (navigationProtocol == null) return false;
            string json = move_task_listJson(path, currentStation, task_id);
            return navigationProtocol.SendBytes(3066, json);
        }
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

        public bool SendAction(string operation, int script_stage = 2)
        {
            if (navigationProtocol == null) return false;
            string json = SendActionJson(operation, script_stage);
            return navigationProtocol.SendBytes(3051, json);
        }

        private string SendActionJson(string operation,int script_stage)
        {
            SendActionClass sendActionClass = new SendActionClass();
            sendActionClass.script_args.operation = operation;
            //sendActionClass.script_stage = script_stage;
            return Newtonsoft.Json.JsonConvert.SerializeObject(sendActionClass, Formatting.Indented);
        }


        /// <summary>
        /// 重定位
        /// </summary>
        /// <param name="x"></param>
        /// <param name="y"></param>
        /// <param name="angle"></param>
        /// <returns></returns>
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
        /// </summary>
        /// <returns></returns>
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

    class RobotHomeClass
    {
        public double x { get; set; }
        public double y { get; set; }
        public double angle { get; set; }
    }
    class RobotReq
    {
        public List<Station> move_task_list { get; set; } = new List<Station>();
    }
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
    class robot_task_gotargetlist_res
    {
        public string ret_code { get; set; }
        public string err_msg { get; set; }
    }

    class SendActionClass
    {
        public string operation { get; set; } = "Script";
        public SendActionArgClass script_args { get; set; }=new SendActionArgClass();
        public string script_name { get; set; } = "clean_robot_2000.py";
        //public int script_stage { get; set; }
    }

    class SendActionArgClass
    {
        public string operation { get; set; }
    }
}
