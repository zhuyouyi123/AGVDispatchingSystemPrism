using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemEFModel
{
    /// <summary>
    /// AGV 站点配置表（表 agvstationinfo）：地图上每一个可停靠点的定义。
    /// station 为站点号（全地图唯一），x/y 为坐标；frontsite/backsite/finalsite 描述站点之间的前后关系；
    /// groups 为所属排队组（写入落到 grps 列表），actions 为该站点需要执行的动作串（对应 AGVActionEnum）；
    /// isplace 表示车辆是否必须精确到位才允许执行动作。
    /// 任务的动作明细 TaskActionDetailInfo 就是"任务类型模板 + 站点配置"展开而来的。
    /// </summary>
    [Table("agvstationinfo")]
    public class AgvStationInfo
    {
        /// <summary>
        /// 自增主键
        /// </summary>
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("id")]
        public int id { get; set; }
        /// <summary>
        /// 站点号（地图内唯一）
        /// </summary>
        public int station { get; set; }
        /// <summary>
        /// 站点 X 坐标
        /// </summary>
        public double x { get; set; }
        /// <summary>
        /// 站点 Y 坐标
        /// </summary>
        public double y { get; set; }
        /// <summary>
        /// 插拔轴站点
        /// </summary>
        public int frontfrontsite { get; set; }
        /// <summary>
        /// 前置站点
        /// </summary>
        public int frontsite { get; set; }
        /// <summary>
        /// 后置站点
        /// </summary>
        public int backsite { get; set; }
        /// <summary>
        /// 最终站点
        /// </summary>
        public int finalsite { get; set; }

        private string gps;
        /// <summary>
        /// 站点组：数据库中存放的原始字符串（多个组号用 ";" 分隔）
        /// </summary>
        public string groups
        {
            get
            {
                return gps;
            }
            set
            {
                // 刻意把字符串解析放在 setter 里：EF 从库里加载站点时会自动给 groups 赋值，
                // 从而顺带把 grps 解析好，调用方无需手工调用解析方法；直接改 grps 字段则不会回写本字符串。
                gps = value;
                string[] groupids = StringProcess.Split(gps);
                int number = 0;
                grps = new List<int>();
                foreach (string groupid in groupids)
                {
                    if (int.TryParse(groupid, out number))
                    {
                        grps.Add(number);
                    }
                }
            }
        }

        /// <summary>
        /// 站点所属排队组号集合（由 groups 字符串解析得到的内存副本，不参与数据库映射）
        /// </summary>
        public List<int> grps;
        /// <summary>
        /// 站点动作集合：动作用 ";" 分隔的字符串，每个动作取值对应 AGVActionEnum
        /// </summary>
        public string actions { get; set; }
        /// <summary>
        /// 是否需精确到位：true 表示车必须到达站点坐标并判定到位后才执行动作
        /// </summary>
        public bool isplace { get; set; } = true;
        /// <summary>
        /// 可用字段1：【室外agv满托中转动作站点】/【agv申请站点】
        /// </summary>
        public int availableint1 { get; set; }
        /// <summary>
        /// 可用字段2
        /// </summary>
        public int availableint2 { get; set; }
        /// <summary>
        /// 可用字段3
        /// </summary>
        public int availableint3 { get; set; }
        /// <summary>
        /// 可用字符串字段1：绑定的设备编号
        /// </summary>
        public string availablestring1 { get; set; }
        /// <summary>
        ///避让点
        /// </summary>
        public string availablestring2 { get; set; }
        /// <summary>
        ///预留
        /// </summary>
        public string availablestring3 { get; set; }
    }
}
