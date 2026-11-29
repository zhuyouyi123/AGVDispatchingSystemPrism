using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.ViewModels;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.Models
{
    public class DeviceModel
    {
        public static List<DeviceModel> DeviceModels { get; set; } = new List<DeviceModel>();
        public DeviceViewModel deviceViewModel { get; set; }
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
        /// 占用AGV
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
        public DeviceModel()
        {

            DeviceModels.Add(this);
        }
    }
}
