using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemEFModel
{
    [Table("agvstationinfo")]
    public class AgvStationInfo
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("id")]
        public int id { get; set; }
        public int station { get; set; }
        public double x { get; set; }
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
        /// 站点组
        /// </summary>
        public string groups
        {
            get
            {
                return gps;
            }
            set
            {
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

        public List<int> grps;
        /// <summary>
        /// 站点动作集合
        /// </summary>
        public string actions { get; set; }
        /// <summary>
        /// 是否到位
        /// </summary>
        public bool isplace { get; set; } = true;
        /// <summary>
        /// 【可用字段1，室外agv满托中转动作站点】/【agv申请站点】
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
        /// 可用字段3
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
