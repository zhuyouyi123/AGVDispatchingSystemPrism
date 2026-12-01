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
    /// 角色权限表（表 sysrollinfo）：一个角色一条记录，每个布尔字段对应菜单/功能页的可见（可操作）权限。
    /// SysUserInfo.sysrollinfoid 指向本表 id，登录后据此决定左侧菜单显示哪些模块、能否新增/修改/删除数据。
    /// </summary>
    [Table("sysrollinfo")]
    public class SysRollInfo
    {
        /// <summary>
        /// 自增主键
        /// </summary>
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("id")]
        public int id { get; set; }
        /// <summary>
        /// 接口地址权限
        /// </summary>
        public bool sysaddressmanagement { get; set; }
        /// <summary>
        /// 参数配置表权限
        /// </summary>
        public bool sysconfmanagement { get; set; }
        /// <summary>
        /// 物料类型表权限
        /// </summary>
        public bool sysmaterialmanagement { get; set; }
        /// <summary>
        /// 用户权限管理权限
        /// </summary>
        public bool sysrollmanagement { get; set; }
        /// <summary>
        /// 用户管理权限
        /// </summary>
        public bool sysusermanagement { get; set; }


        /// <summary>
        /// 历史任务管理
        /// </summary>
        public bool histaskmanagement { get; set; }
        /// <summary>
        /// 任务详细动作
        /// </summary>
        public bool taskactiondetailmanagement { get; set; }
        /// <summary>
        /// 任务
        /// </summary>
        public bool taskmanagement { get; set; }
        /// <summary>
        /// 任务日志
        /// </summary>
        public bool tasklogmanagement { get; set; }
        /// <summary>
        /// 物料信息
        /// </summary>
        public bool taskmaterialmanagement { get; set; }
        /// <summary>
        /// 任务类型
        /// </summary>
        public bool tasktypemanagement { get; set; }



        /// <summary>
        /// agv错误码
        /// </summary>
        public bool agvalarmmanagement { get; set; }
        /// <summary>
        /// agv错误码记录
        /// </summary>
        public bool agvalarmrecordmanagement { get; set; }
        /// <summary>
        /// agv区域管理
        /// </summary>
        public bool agvareatypemanagement { get; set; }
        /// <summary>
        /// 自动门管理
        /// </summary>
        public bool agvautomaticdoormanagement { get; set; }
        /// <summary>
        /// agv充电站
        /// </summary>
        public bool agvchargemanagement { get; set; }
        /// <summary>
        /// agv管理
        /// </summary>
        public bool agvmanagement { get; set; }
        /// <summary>
        /// 库位管理
        /// </summary>
        public bool agvlocationmanagement { get; set; }
        /// <summary>
        /// agv地图管理
        /// </summary>
        public bool agvmapmanagement { get; set; }
        /// <summary>
        /// 地图资源
        /// </summary>
        public bool agvmapresourcemanagement { get; set; }
        /// <summary>
        /// agv队列管理
        /// </summary>
        public bool agvqueuemanagement { get; set; }
        /// <summary>
        /// agv休息区
        /// </summary>
        public bool agvrestmanagement { get; set; }
        /// <summary>
        /// 站点管理
        /// </summary>
        public bool agvstationmanagement { get; set; }
        /// <summary>
        /// 路线管理
        /// </summary>
        public bool agvstationnetmanagement { get; set; }
        /// <summary>
        /// PLC管理
        /// </summary>
        public bool hardwareplcmanagement { get; set; }
        /// <summary>
        /// 点位管理
        /// </summary>
        public bool hardwarepointmanagement { get; set; }


        /// <summary>
        /// 权限角色名
        /// </summary>       
        public string rollname { get; set; }
        /// <summary>
        /// 用户登录权限
        /// </summary>
        public bool loginmanagement { get; set; }
        /// <summary>
        /// 关闭软件权限
        /// </summary>
        public bool closemanagement { get; set; }
        /// <summary>
        /// pda登录权限20240313
        /// </summary>
        public bool pdaloginmanagement { get; set; }
        /// <summary>
        /// 数据新增20240313
        /// </summary>
        public bool dataaddmanagement { get; set; }
        /// <summary>
        /// 数据更新20240313
        /// </summary>
        public bool dataupdatemanagement { get; set; }
        /// <summary>
        /// 数据删除20240313
        /// </summary>
        public bool datadeletemanagement { get; set; }
        /// <summary>
        ///设备状态
        /// </summary>
        public bool devidstatusmanagement { get; set; }
        /// <summary>
        /// 是否启用
        /// </summary>
        public bool isenable { get; set; }
    }
}
