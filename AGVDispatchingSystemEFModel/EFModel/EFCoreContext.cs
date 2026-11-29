using AGVDispatchingSystemEFModel.Migrations;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemEFModel
{
    public class EFCoreContext : DbContext
    {
        // 数据库已存在且结构固定（由外部管理），禁用 EF 的初始化与模型一致性检查，
        // 避免 "The model backing the context has changed since the database was created" 错误。
        static EFCoreContext()
        {
            Database.SetInitializer<EFCoreContext>(null);
        }

        public EFCoreContext() : base("name=AGVEFDbModel")
        {
        }

        public EFCoreContext(string strconn) : base(strconn)
        {
        }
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
