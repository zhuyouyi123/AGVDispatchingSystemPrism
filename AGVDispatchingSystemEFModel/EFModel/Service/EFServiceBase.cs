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
    public class EFServiceBase
    {
        LogClass LogClass { get; set; }
        public EFServiceBase()
        {
            LogClass = new LogClass("数据库使用日志");
        }
        public void Push(string msg)
        {
            LogClass.Push(msg);
        }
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
        /// 同一个表的数据更新添加
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="t1"></param>
        /// <param name="t2"></param>
        /// <returns></returns>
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


        public bool UpdatesAdd<T1, T2, T3>(T1 t1, List<T2> t2s, T3 t3) where T1 : class where T2 : class where T3 : class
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
                LogClass.Push($"Update:T 集合;msg:{ex.Message}");
            }
            return b;
        }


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

        public bool UpdatesAddsAdd<T1, T2,T3>(List<T1> t1s, List<T2> t2s, T3 t3) where T1 : class where T2 : class where T3 : class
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
