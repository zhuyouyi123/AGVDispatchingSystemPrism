using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Common;
using AGVDispatchingSystemPrism.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.Models
{
    public class MainModel
    {
        /// <summary>
        /// 和设备建立连接,PLC
        /// </summary>
        public PLCServerModel PLCServerModel { get; set; }

        public MainModel()
        {
            if (GlobalValues.isClosing)
            {
                GlobalValues.GetTaskProcessModel();//任务处理                
                PLCServerModel = new PLCServerModel();//读取点位信息
            }
        }
    }
}
