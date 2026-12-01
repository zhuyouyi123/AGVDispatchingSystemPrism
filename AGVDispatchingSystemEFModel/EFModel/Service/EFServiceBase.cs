using System;
using System.Collections;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemEFModel
{
    /// <summary>
    /// 通用 EF 仓储基类：全项目（WPF 客户端、WebAPI）统一通过 GlobalValues.GetData() 取得本类的单例来读写数据库。
    /// <para>约定：</para>
    /// <para>1) 每个方法内部自行 new 一个 EFCoreContext 并用 using 释放，方法之间不共享上下文；</para>
    /// <para>2) 单表方法返回 bool（true 成功 / false 失败），失败时只写日志、不向调用方抛异常；</para>
    /// <para>3) 组合方法（方法名由 Update/Add/Delete 组合而成，前后顺序即执行顺序，如 UpdateAdd = 先更新再新增）
    ///        内部使用 BeginTransaction 显式事务，任一步失败就 Rollback，全部成功才 Commit 并返回 true；</para>
    /// <para>4) 查询类方法失败时返回空集合或 null，调用方无需 try/catch。</para>
    /// </summary>
    public class EFServiceBase
    {
        /// <summary>
        /// 数据库操作日志（写入 "数据库使用日志" 文件，按日期滚动）
        /// </summary>
        LogClass LogClass { get; set; }
        /// <summary>
        /// 构造时即创建日志对象，保证任何数据库异常都能落盘
        /// </summary>
        public EFServiceBase()
        {
            LogClass = new LogClass("数据库使用日志");
        }
        /// <summary>
        /// 向"数据库使用日志"写一条自定义信息（供调用方记录 SQL 相关上下文）
        /// </summary>
        /// <param name="msg">日志内容</param>
        public void Push(string msg)
        {
            LogClass.Push(msg);
        }
        /// <summary>
        /// 按主键更新实体的指定多个字段（批量字段更新）。
        /// 只把 fileds 中列出的属性标记为 Modified 并保存，其它字段保持数据库原值，
        /// 避免"读出来—改一个字段—整行写回"造成的并发覆盖。
        /// </summary>
        /// <typeparam name="T">实体类型</typeparam>
        /// <param name="t">待更新实体（必须带主键值）</param>
        /// <param name="fileds">需要更新的属性名集合；为空时直接返回 true，不执行任何 SQL</param>
        /// <returns>true 更新成功；false 更新失败（异常已记日志，不抛出）</returns>
        public bool UpdateEntityFields<T>(T t, List<string> fileds) where T : class
        {
            bool b = false;
            try
            {
                using (DbContext DbContext = new EFCoreContext())
                {
                    if (fileds == null || fileds.Count == 0) return true;
                    DbContext.Set<T>().Attach(t);
                    var SetEntry = ((IObjectContextAdapter)DbContext).ObjectContext.
                        ObjectStateManager.GetObjectStateEntry(t);
                    foreach (var filed in fileds)
                    {
                        SetEntry.SetModifiedProperty(filed);
                    }
                    DbContext.SaveChanges();
                    b = true;
                    return b;
                }
            }
            catch (Exception ex)
            {
                LogClass.Push($"UpdateEntityFields:msg:{ex.Message}");
                return b;
            }
        }


        /// <summary>
        /// 按主键更新实体的单个字段（UpdateEntityFields 的单字段版本）。
        /// 先 Attach 实体再只把该属性标记为 Modified，生成的 UPDATE 语句只包含这一个字段。
        /// </summary>
        /// <typeparam name="T">实体类型</typeparam>
        /// <param name="t">待更新实体（必须带主键值）</param>
        /// <param name="filed">需要更新的属性名；为空时直接返回 true，不执行任何 SQL</param>
        /// <returns>true 更新成功；false 更新失败（异常已记日志，不抛出）</returns>
        public bool UpdateEntityField<T>(T t, string filed) where T : class
        {
            bool b = false;
            try
            {
                using (DbContext DbContext = new EFCoreContext())
                {
                    if (string.IsNullOrEmpty(filed)) return true;
                    DbContext.Set<T>().Attach(t);
                    var SetEntry = ((IObjectContextAdapter)DbContext).ObjectContext.
                        ObjectStateManager.GetObjectStateEntry(t);
                    SetEntry.SetModifiedProperty(filed);
                    DbContext.SaveChanges();
                    b = true;
                    return b;
                }
            }
            catch (Exception ex)
            {
                LogClass.Push($"UpdateEntityField:msg:{ex.Message}");
                return b;
            }
        }

        /// <summary>
        /// 按主键删除一条记录：先按主键查出实体，查不到视为"已删除"直接返回 true。
        /// </summary>
        /// <typeparam name="T">实体类型</typeparam>
        /// <param name="id">主键值</param>
        /// <returns>true 删除成功或记录本就不存在；false 删除失败（异常已记日志，不抛出）</returns>
        public bool Delete<T>(int id) where T : class
        {
            bool b = false;
            try
            {
                using (DbContext DbContext = new EFCoreContext())
                {
                    T t = DbContext.Set<T>().Find(id);
                    if (t == null) return true;
                    DbContext.Set<T>().Remove(t);
                    DbContext.SaveChanges();
                    b = true;
                    return b;
                }
            }
            catch(Exception ex)
            {
                LogClass.Push($"方法Delete:id-{id};msg:{ex.Message}");
                return b;
            }
        }

        /// <summary>
        /// 删除单条实体（调用方已持有实体对象，无需再查一次库）。
        /// </summary>
        /// <typeparam name="T">实体类型</typeparam>
        /// <param name="t">待删除实体，为 null 时直接返回 true</param>
        /// <returns>true 删除成功；false 删除失败（异常已记日志，不抛出）</returns>
        public bool Delete<T>(T t) where T : class
        {
            bool b = false;
            try
            {
                using (DbContext DbContext = new EFCoreContext())
                {
                    if (t == null) return true;
                    DbContext.Set<T>().Attach(t);
                    DbContext.Set<T>().Remove(t);
                    DbContext.SaveChanges();
                    b = true;
                    return b;
                }
            }
            catch (Exception ex)
            {
                LogClass.Push($"方法Delete:T-{t};msg:{ex.Message}");
                return b;
            }
        }

        /// <summary>
        /// 批量删除一组实体（同一表）：逐个 Attach 后一次性 RemoveRange，只提交一次。
        /// 不显式开事务，但 RemoveRange + 一次 SaveChanges 本身即在一个隐式事务内完成。
        /// </summary>
        /// <typeparam name="T">实体类型</typeparam>
        /// <param name="lists">待删除实体集合；为 null 或空集合时直接返回 true</param>
        /// <returns>true 删除成功；false 删除失败（异常已记日志，不抛出）</returns>
        public bool Delete<T>(List<T> lists) where T : class
        {
            bool b = false;
            try
            {
                if (lists == null || lists.Count() == 0) return true;
                using (DbContext DbContext = new EFCoreContext())
                {
                    if (lists == null) return true;
                    foreach (var list in lists)
                    {
                        DbContext.Set<T>().Attach(list);
                    }
                    DbContext.Set<T>().RemoveRange(lists);
                    DbContext.SaveChanges();
                    b = true;
                    return b;
                }
            }
            catch (Exception ex)
            {
                LogClass.Push($"方法Delete:T集合 ;msg:{ex.Message}");
                return b;
            }
        }

        /// <summary>
        /// 按主键查询单条记录（EF 的 Find，已跟踪的实体会直接取自上下文缓存）。
        /// </summary>
        /// <typeparam name="T">实体类型</typeparam>
        /// <param name="id">主键值</param>
        /// <returns>查到的实体；不存在或查询异常时返回 null</returns>
        public T Find<T>(int id) where T : class
        {
            try
            {
                using (DbContext DbContext = new EFCoreContext())
                {
                    T t = DbContext.Set<T>().Find(id);
                    return t;
                }
            }
            catch (Exception ex)
            {
                LogClass.Push($"方法Find:id-{id};msg:{ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// 按条件取第一条记录（最常用的"按 xxx 查一条"入口）。
        /// </summary>
        /// <typeparam name="T">实体类型</typeparam>
        /// <param name="funcwhere">LINQ 条件表达式，会被翻译成 SQL 的 WHERE</param>
        /// <returns>命中的第一条实体；无命中或查询异常时返回 null</returns>
        public T FirstOrDefault<T>(Expression<Func<T, bool>> funcwhere) where T : class
        {
            try
            {
                using (DbContext DbContext = new EFCoreContext())
                {
                    T t = DbContext.Set<T>().FirstOrDefault(funcwhere);
                    return t;
                }
            }
            catch (Exception ex)
            {
                LogClass.Push($"方法FirstOrDefault:查询-{funcwhere};msg:{ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// 按条件取最后一条记录。
        /// 注意：与 FirstOrDefault 不同，这里没有排序依据，"最后一条"取决于数据库返回顺序，
        /// 需要按时间取最近记录时应使用 QueryByDescendingTake。
        /// </summary>
        /// <typeparam name="T">实体类型</typeparam>
        /// <param name="funcwhere">LINQ 条件表达式</param>
        /// <returns>命中的最后一条实体；无命中或查询异常时返回 null</returns>
        public T LastOrDefault<T>(Expression<Func<T, bool>> funcwhere) where T : class
        {
            try
            {
                using (DbContext DbContext = new EFCoreContext())
                {
                    T t = DbContext.Set<T>().LastOrDefault(funcwhere);
                    return t;
                }
            }
            catch (Exception ex)
            {
                LogClass.Push($"LastOrDefault:查询-{funcwhere};msg:{ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// 新增单条记录，成功后实体的自增主键会被回填。
        /// </summary>
        /// <typeparam name="T">实体类型</typeparam>
        /// <param name="t">待新增实体</param>
        /// <returns>true 新增成功；false 新增失败（异常已记日志，不抛出）</returns>
        public bool Insert<T>(T t) where T : class
        {
            bool b = false;
            try
            {
                using (DbContext DbContext = new EFCoreContext())
                {
                    DbContext.Set<T>().Add(t);
                    DbContext.SaveChanges();
                    b = true;
                    return b;
                }
            }
            catch (Exception ex)
            {
                LogClass.Push($"方法Insert:T-{t};msg:{ex.Message}");
                return b;
            }
        }

        /// <summary>
        /// 批量新增同一表的一组记录（AddRange + 一次 SaveChanges）。
        /// </summary>
        /// <typeparam name="T">实体类型</typeparam>
        /// <param name="lists">待新增实体集合；为 null 时直接返回 true</param>
        /// <returns>true 新增成功；false 新增失败（异常已记日志，不抛出）</returns>
        public bool Insert<T>(List<T> lists) where T : class
        {
            bool b = false;
            try
            {
                using (DbContext DbContext = new EFCoreContext())
                {
                    if (lists == null) return true;
                    DbContext.Set<T>().AddRange(lists);
                    DbContext.SaveChanges();
                    b = true;
                    return b;
                }
            }
            catch (Exception ex)
            {
                LogClass.Push($"方法Insert:T 集合;msg:{ex.Message}");
                return b;
            }
        }

        /// <summary>
        /// 查询整张表（无过滤条件，慎用大表）。
        /// </summary>
        /// <typeparam name="T">实体类型</typeparam>
        /// <returns>全部实体；查询异常时返回空集合而非 null</returns>
        public List<T> Query<T>() where T : class
        {
            try
            {
                using (DbContext DbContext = new EFCoreContext())
                {
                    return DbContext.Set<T>().ToList();
                }
            }
            catch(Exception ex)
            {
                LogClass.Push($"Query:查询;msg:{ex.Message}");
                return new List<T>();
            }
        }

        /// <summary>
        /// 按条件查询一组记录。
        /// </summary>
        /// <typeparam name="T">实体类型</typeparam>
        /// <param name="funcwhere">LINQ 条件表达式</param>
        /// <returns>命中的实体集合；无命中或查询异常时返回空集合而非 null</returns>
        public List<T> Query<T>(Expression<Func<T, bool>> funcwhere) where T : class
        {
            try
            {
                using (DbContext DbContext = new EFCoreContext())
                {
                    return DbContext.Set<T>().Where<T>(funcwhere).ToList();
                }
            }
            catch (Exception ex)
            {
                LogClass.Push($"Query:查询-{funcwhere};msg:{ex.Message}");
                return new List<T>();
            }
        }

        /// <summary>
        /// 按条件查询并用 Include 预加载一个导航属性（避免 N+1 查询）。
        /// </summary>
        /// <typeparam name="T">实体类型</typeparam>
        /// <param name="funcwhere">LINQ 条件表达式</param>
        /// <param name="include">导航属性名，如 "Stations"</param>
        /// <returns>命中的实体集合；无命中或查询异常时返回空集合而非 null</returns>
        public List<T> QueryInclude<T>(Expression<Func<T, bool>> funcwhere,string include) where T : class
        {
            try
            {
                using (DbContext DbContext = new EFCoreContext())
                {
                    return DbContext.Set<T>().Where<T>(funcwhere).Include(include).ToList();
                }
            }
            catch (Exception ex)
            {
                LogClass.Push($"QueryInclude:查询-{funcwhere};过载-{include};msg:{ex.Message}");
                return new List<T>();
            }
        }

        /// <summary>
        /// 更新单条实体（整行覆盖）。
        /// Attach 后把实体状态整体置为 Modified，因此实体的所有字段都会写回数据库；
        /// 若只想改部分字段，应改用 UpdateEntityField/UpdateEntityFields，避免把并发修改的其它字段覆盖掉。
        /// </summary>
        /// <typeparam name="T">实体类型</typeparam>
        /// <param name="t">待更新实体（必须带主键值）；为 null 时直接返回 true</param>
        /// <returns>true 更新成功；false 更新失败（异常已记日志，不抛出）</returns>
        public bool Update<T>(T t) where T : class
        {
            bool b = false;
            try
            {
                using (DbContext DbContext = new EFCoreContext())
                {
                    if (t == null) return true;
                    DbContext.Set<T>().Attach(t);
                    DbContext.Entry<T>(t).State = EntityState.Modified;
                    DbContext.SaveChanges();
                    b = true;
                    return b;
                }
            }
            catch (Exception ex)
            {
                LogClass.Push($"Update:T-{t};msg:{ex.Message}");
                return b;
            }
        }

        /// <summary>
        /// 与 Update 相同（整行更新），额外把 EF 生成的 SQL 语句输出到数据库日志，用于排查问题。
        /// 因每条 SQL 都会写日志，仅建议在调试或问题定位时使用。
        /// </summary>
        /// <typeparam name="T">实体类型</typeparam>
        /// <param name="t">待更新实体（必须带主键值）；为 null 时直接返回 true</param>
        /// <returns>true 更新成功；false 更新失败（异常已记日志，不抛出）</returns>
        public bool UpdateLog<T>(T t) where T : class
        {
            bool b = false;
            try
            {
                using (DbContext DbContext = new EFCoreContext())
                {
                    if (t == null) return true;
                    DbContext.Database.Log = LogClass.Push;
                    DbContext.Set<T>().Attach(t);
                    DbContext.Entry<T>(t).State = EntityState.Modified;
                    DbContext.SaveChanges();
                    b = true;
                    return b;
                }
            }
            catch (Exception ex)
            {
                LogClass.Push($"Update:T-{t};msg:{ex.Message}");
                return b;
            }
        }



        /// <summary>
        /// 批量更新同一表的一组实体（整行覆盖）：逐个 Attach 并置为 Modified，最后一次 SaveChanges 提交。
        /// </summary>
        /// <typeparam name="T">实体类型</typeparam>
        /// <param name="lists">待更新实体集合；为 null 或空集合时直接返回 true</param>
        /// <returns>true 更新成功；false 更新失败（异常已记日志，不抛出）</returns>
        public bool Update<T>(List<T> lists) where T : class
        {

            bool b = false;
            try
            {
                using (DbContext DbContext = new EFCoreContext())
                {
                    if (lists == null||lists.Count()==0) return true;
                    foreach (var list in lists)
                    {
                        DbContext.Set<T>().Attach(list);
                        DbContext.Entry<T>(list).State = EntityState.Modified;
                    }
                    DbContext.SaveChanges();
                    b = true;
                    return b;
                }
            }
            catch (Exception ex)
            {
                LogClass.Push($"Update:T 集合;msg:{ex.Message}");
                return b;
            }
        }

        /// <summary>
        /// 同一张表内"先更新、再新增"，两步在同一个事务里完成。
        /// 第一步 t1 整行更新（t1 为 null 则跳过），第二步 t2 新增（t2 为 null 则跳过）；
        /// 任一步异常则整体回滚，全部成功才提交并返回 true。
        /// </summary>
        /// <typeparam name="T">实体类型（两张操作对象同类型）</typeparam>
        /// <param name="t1">要更新的实体（可为 null）</param>
        /// <param name="t2">要新增的实体（可为 null）</param>
        /// <returns>true 事务提交成功；false 任一步失败已回滚（异常只记日志，不抛出）</returns>
        public bool UpdateAdd<T>(T t1, T t2) where T : class
        {
            bool b = false;
            try
            {
                using (DbContext DbContext = new EFCoreContext())
                {
                    using (var tran = DbContext.Database.BeginTransaction())
                    {
                        try
                        {
                            if (t1 != null)
                            {
                                DbContext.Set<T>().Attach(t1);
                                DbContext.Entry<T>(t1).State = EntityState.Modified;
                                DbContext.SaveChanges();
                            }
                            if (t2 != null)
                            {
                                DbContext.Set<T>().Add(t2);
                                DbContext.SaveChanges();
                            }
                            tran.Commit();
                            b = true;
                        }
                        catch (Exception ex)
                        {
                            tran.Rollback();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogClass.Push($"Update:T 集合;msg:{ex.Message}");
            }
            return b;
        }

        /// <summary>
        /// 两张不同表"先更新、再新增"，同一事务。
        /// 第一步更新 t1（T1 表，整行更新），第二步新增 t2（T2 表）；null 的一步自动跳过。
        /// </summary>
        /// <typeparam name="T1">要更新的实体类型</typeparam>
        /// <typeparam name="T2">要新增的实体类型</typeparam>
        /// <param name="t1">要更新的实体（可为 null）</param>
        /// <param name="t2">要新增的实体（可为 null）</param>
        /// <returns>true 提交成功；false 失败已回滚（异常只记日志，不抛出）</returns>
        public bool UpdateAdd<T1, T2>(T1 t1, T2 t2) where T1 : class where T2 : class
        {
            bool b = false;
            try
            {
                using (DbContext DbContext = new EFCoreContext())
                {
                    using (var tran = DbContext.Database.BeginTransaction())
                    {
                        try
                        {
                            if(t1!=null)
                            {
                                DbContext.Set<T1>().Attach(t1);
                                DbContext.Entry<T1>(t1).State = EntityState.Modified;
                                DbContext.SaveChanges();
                            }
                            if(t2!=null)
                            {
                                DbContext.Set<T2>().Add(t2);
                                DbContext.SaveChanges();
                            }
                            tran.Commit();
                            b = true;
                        }
                        catch (Exception ex)
                        {
                            tran.Rollback();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogClass.Push($"Update:T 集合;msg:{ex.Message}");
            }
            return b;
        }

        /// <summary>
        /// 两张表"先批量更新 T1、再新增一条 T2"，同一事务。
        /// 第一步逐条整行更新 t1s（列表为空则不做），第二步新增 t2（可为 null）。
        /// </summary>
        /// <typeparam name="T1">批量更新的实体类型</typeparam>
        /// <typeparam name="T2">新增的实体类型</typeparam>
        /// <param name="t1s">待更新实体集合（逐条 SaveChanges）</param>
        /// <param name="t2">待新增实体（可为 null）</param>
        /// <returns>true 提交成功；false 失败已回滚（异常只记日志，不抛出）</returns>
        public bool UpdatesAdd<T1, T2>(List<T1> t1s, T2 t2) where T1 : class where T2 : class
        {
            bool b = false;
            try
            {
                using (DbContext DbContext = new EFCoreContext())
                {
                    using (var tran = DbContext.Database.BeginTransaction())
                    {
                        try
                        {
                            foreach(var t1 in t1s)
                            {
                                DbContext.Set<T1>().Attach(t1);
                                DbContext.Entry<T1>(t1).State = EntityState.Modified;
                                DbContext.SaveChanges();
                            }
                            if (t2 != null)
                            {
                                DbContext.Set<T2>().Add(t2);
                                DbContext.SaveChanges();
                            }
                            tran.Commit();
                            b = true;
                        }
                        catch (Exception ex)
                        {
                            tran.Rollback();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogClass.Push($"Update:T 集合;msg:{ex.Message}");
            }
            return b;
        }


        /// <summary>
        /// 两张表"先批量更新 T1、再批量新增 T2"，同一事务。
        /// 第一步逐条整行更新 t1s，第二步 AddRange 新增 t2s；最后统一 Commit。
        /// </summary>
        /// <typeparam name="T1">批量更新的实体类型</typeparam>
        /// <typeparam name="T2">批量新增的实体类型</typeparam>
        /// <param name="t1s">待更新实体集合</param>
        /// <param name="t2s">待新增实体集合</param>
        /// <returns>true 提交成功；false 失败已回滚（异常只记日志，不抛出）</returns>
        public bool UpdatesAdds<T1, T2>(List<T1> t1s, List<T2> t2s) where T1 : class where T2 : class
        {
            bool b = false;
            try
            {
                using (DbContext DbContext = new EFCoreContext())
                {
                    using (var tran = DbContext.Database.BeginTransaction())
                    {
                        try
                        {
                            foreach (var t1 in t1s)
                            {
                                DbContext.Set<T1>().Attach(t1);
                                DbContext.Entry<T1>(t1).State = EntityState.Modified;
                                DbContext.SaveChanges();
                            }

                            DbContext.Set<T2>().AddRange(t2s);
                            DbContext.SaveChanges();

                            tran.Commit();
                            b = true;
                        }
                        catch (Exception ex)
                        {
                            tran.Rollback();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogClass.Push($"Update:T 集合;msg:{ex.Message}");
            }
            return b;
        }

        /// <summary>
        /// 三张表"批量更新 T1 → 新增 T2 → 新增 T3"，同一事务。
        /// 典型场景：更新任务状态列表的同时，写入一条任务日志和一条物料记录。
        /// </summary>
        /// <typeparam name="T1">批量更新的实体类型</typeparam>
        /// <typeparam name="T2">第一个新增的实体类型</typeparam>
        /// <typeparam name="T3">第二个新增的实体类型</typeparam>
        /// <param name="t1s">待更新实体集合</param>
        /// <param name="t2">待新增实体（可为 null）</param>
        /// <param name="t3">待新增实体（可为 null）</param>
        /// <returns>true 提交成功；false 失败已回滚（异常只记日志，不抛出）</returns>
        public bool UpdatesAddAdd<T1, T2,T3>(List<T1> t1s, T2 t2,T3 t3) where T1 : class where T2 : class where T3 : class
        {
            bool b = false;
            try
            {
                using (DbContext DbContext = new EFCoreContext())
                {
                    using (var tran = DbContext.Database.BeginTransaction())
                    {
                        try
                        {
                            foreach (var t1 in t1s)
                            {
                                DbContext.Set<T1>().Attach(t1);
                                DbContext.Entry<T1>(t1).State = EntityState.Modified;
                                DbContext.SaveChanges();
                            }
                            if (t2 != null)
                            {
                                DbContext.Set<T2>().Add(t2);
                                DbContext.SaveChanges();
                            }
                            if (t3 != null)
                            {
                                DbContext.Set<T3>().Add(t3);
                                DbContext.SaveChanges();
                            }
                            tran.Commit();
                            b = true;
                        }
                        catch (Exception ex)
                        {
                            tran.Rollback();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogClass.Push($"UpdatesAddAdd:T 集合;msg:{ex.Message}");
            }
            return b;
        }


        /// <summary>
        /// 三张表"批量更新 T1 → 更新 T2 → 新增 T3"，同一事务。
        /// 与 UpdatesAddAdd 的区别：第二个参数 t2 是更新而不是新增。
        /// </summary>
        /// <typeparam name="T1">批量更新的实体类型</typeparam>
        /// <typeparam name="T2">单条更新的实体类型</typeparam>
        /// <typeparam name="T3">新增的实体类型</typeparam>
        /// <param name="t1s">待更新实体集合</param>
        /// <param name="t2">待更新实体（可为 null）</param>
        /// <param name="t3">待新增实体（可为 null）</param>
        /// <returns>true 提交成功；false 失败已回滚（异常只记日志，不抛出）</returns>
        public bool UpdatesUpdateAdd<T1, T2, T3>(List<T1> t1s, T2 t2, T3 t3) where T1 : class where T2 : class where T3 : class
        {
            bool b = false;
            try
            {
                using (DbContext DbContext = new EFCoreContext())
                {
                    using (var tran = DbContext.Database.BeginTransaction())
                    {
                        try
                        {
                            foreach (var t1 in t1s)
                            {
                                DbContext.Set<T1>().Attach(t1);
                                DbContext.Entry<T1>(t1).State = EntityState.Modified;
                                DbContext.SaveChanges();
                            }
                            if (t2 != null)
                            {
                                DbContext.Set<T2>().Attach(t2);
                                DbContext.Entry<T2>(t2).State = EntityState.Modified;
                                DbContext.SaveChanges();
                            }
                            if (t3 != null)
                            {
                                DbContext.Set<T3>().Add(t3);
                                DbContext.SaveChanges();
                            }
                            tran.Commit();
                            b = true;
                        }
                        catch (Exception ex)
                        {
                            tran.Rollback();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogClass.Push($"UpdatesAddAdd:T 集合;msg:{ex.Message}");
            }
            return b;
        }


        /// <summary>
        /// 三张表"批量更新 T1 → 更新 T2 → 批量新增 T3"，同一事务。
        /// </summary>
        /// <typeparam name="T1">批量更新的实体类型</typeparam>
        /// <typeparam name="T2">单条更新的实体类型</typeparam>
        /// <typeparam name="T3">批量新增的实体类型</typeparam>
        /// <param name="t1s">待更新实体集合</param>
        /// <param name="t2">待更新实体（可为 null）</param>
        /// <param name="t3s">待新增实体集合（可为 null）</param>
        /// <returns>true 提交成功；false 失败已回滚（异常只记日志，不抛出）</returns>
        public bool UpdatesUpdateAdds<T1, T2, T3>(List<T1> t1s, T2 t2, List<T3> t3s) where T1 : class where T2 : class where T3 : class
        {
            bool b = false;
            try
            {
                using (DbContext DbContext = new EFCoreContext())
                {
                    using (var tran = DbContext.Database.BeginTransaction())
                    {
                        try
                        {
                            foreach (var t1 in t1s)
                            {
                                DbContext.Set<T1>().Attach(t1);
                                DbContext.Entry<T1>(t1).State = EntityState.Modified;
                                DbContext.SaveChanges();
                            }
                            if (t2 != null)
                            {
                                DbContext.Set<T2>().Attach(t2);
                                DbContext.Entry<T2>(t2).State = EntityState.Modified;
                                DbContext.SaveChanges();
                            }
                            if (t3s != null)
                            {
                                DbContext.Set<T3>().AddRange(t3s);
                                DbContext.SaveChanges();
                            }
                            tran.Commit();
                            b = true;
                        }
                        catch (Exception ex)
                        {
                            tran.Rollback();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogClass.Push($"UpdatesAddAdd:T 集合;msg:{ex.Message}");
            }
            return b;
        }


        /// <summary>
        /// 三张表"更新 T1 → 更新 T2 → 新增 T3"，同一事务。
        /// 典型场景：任务完成时同时更新任务表状态、更新任务日志、把任务写入历史表。
        /// </summary>
        /// <typeparam name="T1">第一个更新的实体类型</typeparam>
        /// <typeparam name="T2">第二个更新的实体类型</typeparam>
        /// <typeparam name="T3">新增的实体类型</typeparam>
        /// <param name="t1">待更新实体（可为 null）</param>
        /// <param name="t2">待更新实体（可为 null）</param>
        /// <param name="t3">待新增实体（可为 null）</param>
        /// <returns>true 提交成功；false 失败已回滚（异常只记日志，不抛出）</returns>
        public bool UpdateUpdateAdd<T1, T2, T3>(T1 t1, T2 t2, T3 t3) where T1 : class where T2 : class where T3 : class
        {
            bool b = false;
            try
            {
                using (DbContext DbContext = new EFCoreContext())
                {
                    using (var tran = DbContext.Database.BeginTransaction())
                    {
                        try
                        {
                            if (t1 != null)
                            {
                                DbContext.Set<T1>().Attach(t1);
                                DbContext.Entry<T1>(t1).State = EntityState.Modified;
                                DbContext.SaveChanges();
                            }
                            if (t2 != null)
                            {
                                DbContext.Set<T2>().Attach(t2);
                                DbContext.Entry<T2>(t2).State = EntityState.Modified;
                                DbContext.SaveChanges();
                            }
                            if (t3 != null)
                            {
                                DbContext.Set<T3>().Add(t3);
                                DbContext.SaveChanges();
                            }
                            tran.Commit();
                            b = true;
                        }
                        catch (Exception ex)
                        {
                            tran.Rollback();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogClass.Push($"UpdatesAddAdd:T 集合;msg:{ex.Message}");
            }
            return b;
        }

        /// <summary>
        /// 两张表"更新 T1 → 更新 T2"，同一事务。
        /// </summary>
        /// <typeparam name="T1">第一个更新的实体类型</typeparam>
        /// <typeparam name="T2">第二个更新的实体类型</typeparam>
        /// <param name="t1">待更新实体（可为 null）</param>
        /// <param name="t2">待更新实体（可为 null）</param>
        /// <returns>true 提交成功；false 失败已回滚（异常只记日志，不抛出）</returns>
        public bool Updates<T1, T2>(T1 t1, T2 t2) where T1 : class where T2 : class
        {
            bool b = false;
            try
            {
                using (DbContext DbContext = new EFCoreContext())
                {
                    using (var tran = DbContext.Database.BeginTransaction())
                    {
                        try
                        {
                            if (t1 != null)
                            {
                                DbContext.Set<T1>().Attach(t1);
                                DbContext.Entry<T1>(t1).State = EntityState.Modified;
                                DbContext.SaveChanges();
                            }
                            if (t2 != null)
                            {
                                DbContext.Set<T2>().Attach(t2);
                                DbContext.Entry<T2>(t2).State = EntityState.Modified;
                                DbContext.SaveChanges();
                            }
                            tran.Commit();
                            b = true;
                        }
                        catch (Exception ex)
                        {
                            tran.Rollback();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogClass.Push($"Update:T 集合;msg:{ex.Message}");
            }
            return b;
        }

        /// <summary>
        /// 两张表"更新单条 T1 → 批量更新 T2"，同一事务。
        /// 第二步把 t2s 逐条置为 Modified 后只提交一次。
        /// </summary>
        /// <typeparam name="T1">单条更新的实体类型</typeparam>
        /// <typeparam name="T2">批量更新的实体类型</typeparam>
        /// <param name="t1">待更新实体（可为 null）</param>
        /// <param name="t2s">待更新实体集合（可为 null）</param>
        /// <returns>true 提交成功；false 失败已回滚（异常只记日志，不抛出）</returns>
        public bool Updates<T1, T2>(T1 t1, List<T2> t2s) where T1 : class where T2 : class
        {
            bool b = false;
            try
            {
                using (DbContext DbContext = new EFCoreContext())
                {
                    using (var tran = DbContext.Database.BeginTransaction())
                    {
                        try
                        {
                            if (t1 != null)
                            {
                                DbContext.Set<T1>().Attach(t1);
                                DbContext.Entry<T1>(t1).State = EntityState.Modified;
                                DbContext.SaveChanges();
                            }
                            if (t2s != null)
                            {
                                foreach (var t2 in t2s)
                                {
                                    DbContext.Set<T2>().Attach(t2);
                                    DbContext.Entry<T2>(t2).State = EntityState.Modified;
                                }
                                DbContext.SaveChanges();
                            }
                            tran.Commit();
                            b = true;
                        }
                        catch (Exception ex)
                        {
                            tran.Rollback();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogClass.Push($"Update:T 集合;msg:{ex.Message}");
            }
            return b;
        }


        /// <summary>
        /// 三张表"更新 T1 → 批量更新 T2 → 更新 T3"，同一事务（全为更新，无新增）。
        /// </summary>
        /// <typeparam name="T1">第一个更新的实体类型</typeparam>
        /// <typeparam name="T2">批量更新的实体类型</typeparam>
        /// <typeparam name="T3">第三个更新的实体类型</typeparam>
        /// <param name="t1">待更新实体（可为 null）</param>
        /// <param name="t2s">待更新实体集合（可为 null）</param>
        /// <param name="t3">待更新实体（可为 null）</param>
        /// <returns>true 提交成功；false 失败已回滚（异常只记日志，不抛出）</returns>
        public bool Updates<T1, T2,T3>(T1 t1, List<T2> t2s,T3 t3) where T1 : class where T2 : class where T3 : class
        {
            bool b = false;
            try
            {
                using (DbContext DbContext = new EFCoreContext())
                {
                    using (var tran = DbContext.Database.BeginTransaction())
                    {
                        try
                        {
                            if (t1 != null)
                            {
                                DbContext.Set<T1>().Attach(t1);
                                DbContext.Entry<T1>(t1).State = EntityState.Modified;
                                DbContext.SaveChanges();
                            }
                            if (t2s != null)
                            {
                                foreach (var t2 in t2s)
                                {
                                    DbContext.Set<T2>().Attach(t2);
                                    DbContext.Entry<T2>(t2).State = EntityState.Modified;
                                }
                                DbContext.SaveChanges();
                            }
                            if (t3 != null)
                            {
                                DbContext.Set<T3>().Attach(t3);
                                DbContext.Entry<T3>(t3).State = EntityState.Modified;
                                DbContext.SaveChanges();
                            }
                            tran.Commit();
                            b = true;
                        }
                        catch (Exception ex)
                        {
                            tran.Rollback();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogClass.Push($"Update:T 集合;msg:{ex.Message}");
            }
            return b;
        }
        /// <summary>
        /// 同一张表"批量删除 → 新增一条"，同一事务。
        /// 典型场景：清空某组站点缓存后重建。
        /// </summary>
        /// <typeparam name="T">实体类型（删除与新增同类型）</typeparam>
        /// <param name="t1s">待删除实体集合（可为 null）</param>
        /// <param name="t2">待新增实体（可为 null）</param>
        /// <returns>true 提交成功；false 失败已回滚（异常只记日志，不抛出）</returns>
        public bool DeletesAdd<T>(List<T> t1s,T t2)
            where T : class
        {
            bool b = false;
            try
            {
                using (DbContext DbContext = new EFCoreContext())
                {
                    using (var tran = DbContext.Database.BeginTransaction())
                    {
                        try
                        {
                            if (t1s != null)
                            {
                                foreach (var t1 in t1s)
                                {
                                    DbContext.Set<T>().Attach(t1);
                                }
                                DbContext.Set<T>().RemoveRange(t1s);
                                DbContext.SaveChanges();
                            }
                            if (t2 != null)
                            {
                                DbContext.Set<T>().Add(t2);
                                DbContext.SaveChanges();
                            }
                            tran.Commit();
                            b = true;
                        }
                        catch (Exception ex)
                        {
                            tran.Rollback();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogClass.Push($"Update:T 集合;msg:{ex.Message}");
            }
            return b;
        }
        /// <summary>
        /// 三张表"删除 T → 新增 T（同表）→ 新增 T1"，同一事务。
        /// 第一步删 t1，第二步在同一张表插入 t11，第三步向 T1 表插入 t2；
        /// 典型场景：删除旧任务记录后立即以新任务号重建，同时写一条日志。
        /// </summary>
        /// <typeparam name="T">删除与新增所操作的表实体类型</typeparam>
        /// <typeparam name="T1">另一个新增的实体类型</typeparam>
        /// <param name="t1">待删除实体（可为 null）</param>
        /// <param name="t11">待新增实体（与 t1 同表，可为 null）</param>
        /// <param name="t2">待新增实体（另一张表，可为 null）</param>
        /// <returns>true 提交成功；false 失败已回滚（异常只记日志，不抛出）</returns>
        public bool DeleteAdd<T, T1>(T t1, T t11, T1 t2)
            where T : class
            where T1 : class
        {
            bool b = false;
            try
            {
                using (DbContext DbContext = new EFCoreContext())
                {
                    using (var tran = DbContext.Database.BeginTransaction())
                    {
                        try
                        {
                            if (t1 != null)
                            {
                                DbContext.Set<T>().Attach(t1);
                                DbContext.Set<T>().Remove(t1);
                                DbContext.SaveChanges();
                            }
                            if (t11 != null)
                            {
                                DbContext.Set<T>().Add(t11);
                                DbContext.SaveChanges();
                            }
                            if (t2 != null)
                            {
                                DbContext.Set<T1>().Add(t2);
                                DbContext.SaveChanges();
                            }
                            tran.Commit();
                            b = true;
                        }
                        catch (Exception ex)
                        {
                            tran.Rollback();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogClass.Push($"Update:T 集合;msg:{ex.Message}");
            }
            return b;
        }
        /// <summary>
        /// 两张表"新增 T1 → 新增 T2"，同一事务。
        /// 典型场景：新建任务主记录的同时写入任务日志。
        /// </summary>
        /// <typeparam name="T1">第一个新增的实体类型</typeparam>
        /// <typeparam name="T2">第二个新增的实体类型</typeparam>
        /// <param name="t1">待新增实体（可为 null）</param>
        /// <param name="t2">待新增实体（可为 null）</param>
        /// <returns>true 提交成功；false 失败已回滚（异常只记日志，不抛出）</returns>
        public bool AddAdd<T1, T2>(T1 t1, T2 t2)
        where T1 : class
         where T2 : class
        {
            bool b = false;
            try
            {
                using (DbContext DbContext = new EFCoreContext())
                {
                    using (var tran = DbContext.Database.BeginTransaction())
                    {
                        try
                        {
                            if (t1 != null)
                            {
                                DbContext.Set<T1>().Add(t1);
                                DbContext.SaveChanges();
                            }
                            if (t2 != null)
                            {
                                DbContext.Set<T2>().Add(t2);
                                DbContext.SaveChanges();
                            }
                            tran.Commit();
                            b = true;
                        }
                        catch (Exception ex)
                        {
                            tran.Rollback();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogClass.Push($"Update:T 集合;msg:{ex.Message}");
            }
            return b;
        }
        /// <summary>
        /// 三张表"删除 T → 新增 T1 → 新增 T2"，同一事务。
        /// 典型场景：任务完成时把活动任务从 TaskInfo 删除并归档到 TaskHisInfo，同时写任务日志。
        /// </summary>
        /// <typeparam name="T">待删除实体类型</typeparam>
        /// <typeparam name="T1">第一个新增的实体类型</typeparam>
        /// <typeparam name="T2">第二个新增的实体类型</typeparam>
        /// <param name="t">待删除实体（可为 null）</param>
        /// <param name="t1">待新增实体（可为 null）</param>
        /// <param name="t2">待新增实体（可为 null）</param>
        /// <returns>true 提交成功；false 失败已回滚（异常只记日志，不抛出）</returns>
        public bool DeleteAddAdd<T, T1,T2>(T t, T1 t1, T2 t2)
           where T : class
           where T1 : class
            where T2 : class
        {
            bool b = false;
            try
            {
                using (DbContext DbContext = new EFCoreContext())
                {
                    using (var tran = DbContext.Database.BeginTransaction())
                    {
                        try
                        {
                            if (t != null)
                            {
                                DbContext.Set<T>().Attach(t);
                                DbContext.Set<T>().Remove(t);
                                DbContext.SaveChanges();
                            }
                            if (t1 != null)
                            {
                                DbContext.Set<T1>().Add(t1);
                                DbContext.SaveChanges();
                            }
                            if (t2 != null)
                            {
                                DbContext.Set<T2>().Add(t2);
                                DbContext.SaveChanges();
                            }
                            tran.Commit();
                            b = true;
                        }
                        catch (Exception ex)
                        {
                            tran.Rollback();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogClass.Push($"Update:T 集合;msg:{ex.Message}");
            }
            return b;
        }

        /// <summary>
        /// 三张表"删除 T → 更新 T1 → 新增 T2"，同一事务。
        /// 典型场景：删除一条过期记录、更新关联表状态、再补写一条流水。
        /// </summary>
        /// <typeparam name="T">待删除实体类型</typeparam>
        /// <typeparam name="T1">待更新实体类型</typeparam>
        /// <typeparam name="T2">待新增实体类型</typeparam>
        /// <param name="t">待删除实体（可为 null）</param>
        /// <param name="t1">待更新实体（可为 null）</param>
        /// <param name="t2">待新增实体（可为 null）</param>
        /// <returns>true 提交成功；false 失败已回滚（异常只记日志，不抛出）</returns>
        public bool DeleteUpdateAdd<T, T1, T2>(T t, T1 t1, T2 t2)
          where T : class
          where T1 : class
           where T2 : class
        {
            bool b = false;
            try
            {
                using (DbContext DbContext = new EFCoreContext())
                {
                    using (var tran = DbContext.Database.BeginTransaction())
                    {
                        try
                        {
                            if (t != null)
                            {
                                DbContext.Set<T>().Attach(t);
                                DbContext.Set<T>().Remove(t);
                                DbContext.SaveChanges();
                            }
                            if (t1 != null)
                            {
                                DbContext.Set<T1>().Attach(t1);
                                DbContext.Entry<T1>(t1).State = EntityState.Modified;
                                DbContext.SaveChanges();
                            }
                            if (t2 != null)
                            {
                                DbContext.Set<T2>().Add(t2);
                                DbContext.SaveChanges();
                            }
                            tran.Commit();
                            b = true;
                        }
                        catch (Exception ex)
                        {
                            tran.Rollback();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogClass.Push($"Update:T 集合;msg:{ex.Message}");
            }
            return b;
        }

        /// <summary>
        /// 两张表"删除 T → 新增 T1"，同一事务。
        /// 注意第一步的判空用的是 t1 而不是 t，即 t1 为 null 时不会执行删除（保持原有行为，调用时需两个参数都传）。
        /// </summary>
        /// <typeparam name="T">待删除实体类型</typeparam>
        /// <typeparam name="T1">待新增实体类型</typeparam>
        /// <param name="t">待删除实体</param>
        /// <param name="t1">待新增实体</param>
        /// <returns>true 提交成功；false 失败已回滚（异常只记日志，不抛出）</returns>
        public bool DeleteAdd<T, T1>(T t, T1 t1)
            where T : class
            where T1 : class
        {
            bool b = false;
            try
            {
                using (DbContext DbContext = new EFCoreContext())
                {
                    using (var tran = DbContext.Database.BeginTransaction())
                    {
                        try
                        {
                            if (t1 != null)
                            {
                                DbContext.Set<T>().Attach(t);
                                DbContext.Set<T>().Remove(t);
                                DbContext.SaveChanges();
                            }
                            if (t1 != null)
                            {
                                DbContext.Set<T1>().Add(t1);
                                DbContext.SaveChanges();
                            }
                            tran.Commit();
                            b = true;
                        }
                        catch (Exception ex)
                        {
                            tran.Rollback();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogClass.Push($"Update:T 集合;msg:{ex.Message}");
            }
            return b;
        }

        
        /// <summary>
        /// 按指定字段降序取最近 N 条（列表界面"最近 xx 条"的通用查询）。
        /// </summary>
        /// <typeparam name="T">实体类型</typeparam>
        /// <typeparam name="TKey">排序字段类型</typeparam>
        /// <param name="keySelector">排序字段表达式，如 x => x.createtime</param>
        /// <param name="showNumber">要取的条数</param>
        /// <returns>最多 showNumber 条记录（已按 keySelector 降序）；查询异常时返回空集合</returns>
        public List<T> QueryByDescendingTake<T,TKey>(Expression<Func<T, TKey>> keySelector,int showNumber) where T : class
        {
            try
            {
                using (DbContext DbContext = new EFCoreContext())
                {
                    return DbContext.Set<T>().OrderByDescending(keySelector).Take(showNumber).OrderByDescending(keySelector).ToList();
                }
            }
            catch (Exception ex)
            {
                LogClass.Push($"QueryByDescendingTake:查询-{keySelector};msg:{ex.Message}");
                return new List<T>();
            }
        }
        /// <summary>
        /// 按指定字段降序取最近 N 条，同时用两个 Include 预加载导航属性。
        /// </summary>
        /// <typeparam name="T">实体类型</typeparam>
        /// <typeparam name="TKey">排序字段类型</typeparam>
        /// <param name="keySelector">排序字段表达式</param>
        /// <param name="showNumber">要取的条数</param>
        /// <param name="include">第一个导航属性名</param>
        /// <param name="include1">第二个导航属性名</param>
        /// <returns>最多 showNumber 条记录；查询异常时返回空集合</returns>
        public List<T> IncludeQueryByDescendingTake<T, TKey>(Expression<Func<T, TKey>> keySelector, int showNumber, string include, string include1) where T : class
        {
            try
            {
                using (DbContext DbContext = new EFCoreContext())
                {
                    return DbContext.Set<T>().OrderByDescending(keySelector).Take(showNumber).Include(include).Include(include1).ToList();
                }
            }
            catch (Exception ex)
            {
                LogClass.Push($"QueryByDescendingTake:查询-{keySelector};过载-{include}-{include1};msg:{ex.Message}");
                return new List<T>();
            }
        }

        /// <summary>
        /// 按条件查询，并用两个 Include 预加载导航属性（QueryInclude 的双 Include 版本）。
        /// </summary>
        /// <typeparam name="T">实体类型</typeparam>
        /// <param name="funcwhere">LINQ 条件表达式</param>
        /// <param name="include">第一个导航属性名</param>
        /// <param name="include1">第二个导航属性名</param>
        /// <returns>命中的实体集合；无命中或查询异常时返回空集合</returns>
        public List<T> QueryIncludes<T>(Expression<Func<T, bool>> funcwhere, string include, string include1) where T : class
        {
            try
            {
                using (DbContext DbContext = new EFCoreContext())
                {
                    return DbContext.Set<T>().Where<T>(funcwhere).Include(include).Include(include1).ToList();
                }
            }
            catch (Exception ex)
            {
                LogClass.Push($"QueryInclude:查询-{funcwhere};过载-{include}-{include1};msg:{ex.Message}");
                return new List<T>();
            }
        }

        /// <summary>
        /// 清空整张表（无参数 Delete 重载）。
        /// 注意：会把该表的全部数据物理删除，属高危操作，仅用于清缓存类表（如实时状态表）。
        /// </summary>
        /// <typeparam name="T">实体类型</typeparam>
        /// <returns>true 清空成功；false 失败（异常已记日志，不抛出）</returns>
        public bool Delete<T>() where T : class
        {
            bool b = false;
            try
            {
                using (DbContext DbContext = new EFCoreContext())
                {
                    var lists = DbContext.Set<T>();
                    foreach (var list in lists)
                    {
                        DbContext.Set<T>().Attach(list);
                    }
                    DbContext.Set<T>().RemoveRange(lists);
                    DbContext.SaveChanges();
                    b = true;
                    return b;
                }
            }
            catch (Exception ex)
            {
                LogClass.Push($"Update:T 集合;msg:{ex.Message}");
                return b;
            }
        }
    }
}
