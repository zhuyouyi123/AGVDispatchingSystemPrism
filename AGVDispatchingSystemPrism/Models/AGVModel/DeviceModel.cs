using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.ViewModels;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.Models
{
    /// <summary>
    /// 充电站/休息站的运行时占用模型。
    /// DeviceType 区分充电站(AGVCharger)与休息站(AGVRest)，AgvDevid 表示当前被哪台 AGV 占用（0=空闲）。
    /// 静态集合 DeviceModels 汇总所有设备实例，供任务分配判断"车是否停在充电桩上"等场景；
    /// 修改 AgvDevid 会同步刷新对应界面的占用状态（DeviceViewModel.isOccupy）。
    /// 每 new 一个实例都会自动加入 DeviceModels。
    /// </summary>
    public class DeviceModel
    {
        /// <summary>
        /// 所有充电站/休息站模型的全局集合（构造时自动注册）
        /// </summary>
        public static List<DeviceModel> DeviceModels { get; set; } = new List<DeviceModel>();
        // 对应界面视图模型
        public DeviceViewModel deviceViewModel { get; set; }
        // 记录主键
        public int id { get; set; }
        /// <summary>
        /// 设备编号
        /// </summary>
        public string Devid { get; set; }
        /// <summary>
        /// 站点
        /// </summary>
        public int Station { get; set; }
        /// <summary>
        /// 地图类型
        /// </summary>
        public int MapType { get; set; }
        /// <summary>
        /// 区域
        /// </summary>
        public int AreaType { get; set; }
        /// <summary>
        /// 设备类型
        /// </summary>
        public DeviceTypeEnum DeviceType { get; set; }
        /// <summary>
        /// 设置设备编号
        /// </summary>
        public int Agvdevid { get; set; }

        private int agvdevid;
        /// <summary>
        /// 占用AGV：值为对应 AGV 编号，0 表示空闲。
        /// 赋值时会同步写入界面视图模型 AgvDevid，并据此设置 isOccupy（非 0 即占用），驱动界面刷新。
        /// </summary>
        public int AgvDevid
        {
            get { return agvdevid; }
            set
            {
                agvdevid = value;
                deviceViewModel.AgvDevid = value;
                deviceViewModel.isOccupy = value != 0 ? true : false;
            }
        }
        /// <summary>
        /// 构造函数：创建设备模型并自动注册到静态集合 DeviceModels。
        /// </summary>
        public DeviceModel()
        {

            DeviceModels.Add(this);
        }
    }
}
