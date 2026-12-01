namespace AGVDispatchingSystemEFModel.Migrations
{
    using System;
    using System.Data.Entity;
    using System.Data.Entity.Migrations;
    using System.Linq;

    /// <summary>
    /// EF Code First 迁移配置：开启自动迁移后，实体新增字段/表时程序启动会自动同步数据库结构，
    /// 无需手工执行 Add-Migration。Seed 用于在迁移完成后写入初始数据（当前为空）。
    /// </summary>
    internal sealed class Configuration : DbMigrationsConfiguration<AGVDispatchingSystemEFModel.EFCoreContext>
    {
        /// <summary>
        /// 开启自动迁移（模型与库结构不一致时自动升级，不会自动删列）
        /// </summary>
        public Configuration()
        {
            AutomaticMigrationsEnabled = true;
        }

        /// <summary>
        /// 迁移到最新版本后调用，可在其中初始化基础数据；项目当前未使用种子数据，故留空。
        /// </summary>
        /// <param name="context">当前数据库上下文</param>
        protected override void Seed(AGVDispatchingSystemEFModel.EFCoreContext context)
        {
            //  This method will be called after migrating to the latest version.

            //  You can use the DbSet<T>.AddOrUpdate() helper extension method
            //  to avoid creating duplicate seed data.
        }
    }
}
