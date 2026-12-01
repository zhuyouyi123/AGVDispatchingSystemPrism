using AGVDispatchingSystemEFModel.Migrations;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemEFModel
{
    /// <summary>
    /// AGV 调度系统的 EF6 数据库上下文。
    /// 每张业务表对应一个 DbSet，分 Hardware（PLC/点位）、Sys（系统配置）、Agv（车辆与地图）、Task（任务）四组。
    /// 仓储层 EFServiceBase 每次操作都会新建一个本类实例（短生命周期，用完即释放），不做跨操作复用。
    /// </summary>
    public class EFCoreContext : DbContext
    {
        /// <summary>
        /// 使用 App.config / Web.config 中名为 AGVEFDbModel 的连接字符串创建上下文
        /// </summary>
        public EFCoreContext() : base("name=AGVEFDbModel")
        {
        }

        /// <summary>
        /// 使用指定的连接字符串创建上下文（便于测试或切换库）
        /// </summary>
        /// <param name="strconn">完整连接字符串</param>
        public EFCoreContext(string strconn) : base(strconn)
        {
        }
        /// <summary>
        /// 模型构建入口，当前全部使用实体上的 [Table]/[Key]/[Column] 特性映射，无需在此追加 Fluent 配置
        /// </summary>
        /// <param name="modelBuilder">EF 模型构建器</param>
        protected override void OnModelCreating(DbModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
        }

        #region Hardware
        /// <summary>
        /// PLC配置表
        /// </summary>
        public DbSet<HardwarePLCInfo> HardwarePLCInfo { get; set; }
        /// <summary>
        /// 点位配置表
        /// </summary>
        public DbSet<HardwarePointInfo> HardwarePointInfo { get; set; }
        #endregion

        #region sys
        /// <summary>
        /// 接口地址表
        /// </summary>
        public DbSet<SysAddressInfo> SysAddressInfos { get; set; }
        /// <summary>
        /// 系统参数配置表
        /// </summary>
        public DbSet<SysConfigurationInfo> SysConfigurationInfos { get; set; }
        /// <summary>
        /// 物料类型管理
        /// </summary>
        public DbSet<SysMaterialInfo> SysMaterialInfos { get; set; }
        /// <summary>
        /// 角色权限表
        /// </summary>
        public DbSet<SysRollInfo> SysRollInfos { get; set; }
        /// <summary>
        /// 用户表
        /// </summary>
        public DbSet<SysUserInfo> SysUserInfos { get; set; }
        #endregion

        #region agv

        /// <summary>
        /// AGV错误码
        /// </summary>
        public DbSet<AgvAlarmInfo> AgvAlarmInfos { get; set; }
        /// <summary>
        /// AGV错误记录表
        /// </summary>
        public DbSet<AgvAlarmRecordInfo> AgvAlarmRecordInfos { get; set; }
        /// <summary>
        /// 区域表
        /// </summary>
        public DbSet<AgvAreaTypeInfo> AgvAreaTypeInfos { get; set; }
        /// <summary>
        /// 自动门
        /// </summary>
        public DbSet<AgvAutomaticDoorInfo> AgvAutomaticDoorInfos { get; set; }
        /// <summary>
        /// 充电站
        /// </summary>
        public DbSet<AgvChargeInfo> AgvChargeInfos { get; set; }
        /// <summary>
        /// AGV表
        /// </summary>
        public DbSet<AgvInfo> AgvInfos { get; set; }
        /// <summary>
        /// 库位表
        /// </summary>
        public DbSet<AgvLocationInfo> AgvLocationInfos { get; set; }
        /// <summary>
        /// 地图表
        /// </summary>
        public DbSet<AgvMapTypeInfo> AgvMapInfos { get; set; }
        /// <summary>
        /// 队列表
        /// </summary>
        public DbSet<AgvQueueInfo> AgvQueueInfos { get; set; }
        /// <summary>
        /// AGV休息点表
        /// </summary>
        public DbSet<AgvRestInfo> AgvRestInfos { get; set; }
        /// <summary>
        /// 站点表
        /// </summary>
        public DbSet<AgvStationInfo> AgvStationInfos { get; set; }
        /// <summary>
        /// 路线表
        /// </summary>
        public DbSet<AgvStationNetInfo> AgvStationNetInfos { get; set; }
        #endregion

        #region task
        /// <summary>
        /// 任务动作明细表
        /// </summary>
        public DbSet<TaskActionDetailInfo> TaskActionDetailInfos { get; set; }
        /// <summary>
        /// 历史表
        /// </summary>
        public DbSet<TaskHisInfo> TaskHisInfos { get; set; }
        /// <summary>
        /// 任务表
        /// </summary>
        public DbSet<TaskInfo> TaskInfos { get; set; }
        /// <summary>
        /// 任务日志表
        /// </summary>
        public DbSet<TaskLogInfo> TaskLogInfos { get; set; }
        /// <summary>
        /// 库存
        /// </summary>
        public DbSet<TaskMaterialInfo> TaskMaterialInfos { get; set; }
        /// <summary>
        /// 任务动作类型表
        /// </summary>
        public DbSet<TaskTypeInfo> TaskTypeInfos { get; set; }
        #endregion

    }
}
