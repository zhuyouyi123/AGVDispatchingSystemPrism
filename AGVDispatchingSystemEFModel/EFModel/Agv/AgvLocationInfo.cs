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
    /// 库位/缓存架配置表（表 agvlocationinfo）：缓存架空托、满托的存放位置及其取放点位。
    /// station 为缓存架站点，points 为用 ";" 分隔的点位号串、pointscount 为其数量（二者由后台维护，需保持一致）；
    /// devid 为缓存架设备编号，devid_bind 记录其绑定的车/设备，msg 保存当前状态提示信息。
    /// 与 TaskMaterialInfo.agvlocationinfoid 关联，用于判断某个库位上放的是什么物料。
    /// </summary>
    [Table("agvlocationinfo")]
    public class AgvLocationInfo
    {
        /// <summary>
        /// 自增主键
        /// </summary>
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("id")]
        public int id { get; set; }

        /// <summary>
        /// 设备编号
        /// </summary>
        public string devid { get; set; }
        /// <summary>
        /// 绑定的设备编号（缓存架与车/设备绑定关系）
        /// </summary>
        public string devid_bind { get; set; }

     
        /// <summary>
        /// 动作站点-满料
        /// </summary>
        public int station { get; set; }

        /// <summary>
        /// 动作站点-炭化车间-人工下料点1
        /// </summary>
        public int station1 { get; set; }

        /// <summary>
        /// 动作站点-炭化车间-人工下料点2
        /// </summary>
        public int station2 { get; set; }

        /// <summary>
        /// 动作站点-炭化车间-人工下料点3
        /// </summary>
        public int station3 { get; set; }

        /// <summary>
        /// 动作站点-炭化车间-人工下料点4
        /// </summary>
        public int station4 { get; set; }

        /// <summary>
        /// 所属区域
        /// </summary>
        public int areatype { get; set; }

        /// <summary>
        /// 物料类型
        /// </summary>
        public string sysmaterialtype { get; set; }

        /// <summary>
        /// 取料高度
        /// </summary>
        public decimal minheight { get; set; }

        /// <summary>
        /// 取完之后的高度
        /// </summary>
        public decimal maxheight { get; set; }

        /// <summary>
        /// 结束高度
        /// </summary>
        public decimal endheight { get; set; }

        /// <summary>
        /// 点位汇总：多个点位号用 ";" 分隔的字符串，由 StringProcess.Split 解析
        /// </summary>
        public string points { get; set; }

        /// <summary>
        /// 点位数量：应与 points 中的点位个数一致，用于校验配置是否完整
        /// </summary>
        public int pointscount { get; set; }

        /// <summary>
        /// 是否启用
        /// </summary>
        public bool isenable { get; set; } = true;

        /// <summary>
        /// 时间
        /// </summary>
        public string time { get; set; }

        /// <summary>
        /// 说明
        /// </summary>
        public string remark { get; set; }

        /// <summary>
        /// 提示
        /// </summary>
        public string msg { get; set; }
    }
}