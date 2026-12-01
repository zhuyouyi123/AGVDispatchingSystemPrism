using AGVDispatchingSystemEFModel;
using AGVDispatchingSystemPrism.Models;
using Prism.Commands;
using Prism.Mvvm;
using Prism.Regions;
using Prism.Services.Dialogs;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.Common
{
    /// <summary>
    /// 列表管理页 ViewModel 通用基类。
    /// 所有"表格增删改查"页面（站点、路线、任务、AGV 等）都继承本类，复用一套统一的按钮语义与权限校验：
    /// 各按钮对应的 Command 已在构造函数中绑定到同名 virtual 方法，子类按需重写即可。
    /// 同时实现 Prism 的 INavigationAware，可从导航参数 "Title" 中取出页签标题。
    /// </summary>
    /// <typeparam name="T">列表所管理的实体类型（对应 EF 模型表）</typeparam>
    public class BaseViewModel<T> : BindableBase, INavigationAware where T : class
    {
        /// <summary>区域管理器，子类用于把 View 导航/注入到指定区域（如弹窗、详情页）</summary>
        public readonly IRegionManager regionManager;
        /// <summary>弹窗服务，子类用于弹出对话框</summary>
        public readonly IDialogService dialogService;
        /// <summary>按钮一：刷新（重新从数据库查询列表）</summary>
        public DelegateCommand BtnOneCommand { get; set; }
        /// <summary>按钮二：复制选中行（先把主键 id 置 0 再 Insert 生成一条新记录）</summary>
        public DelegateCommand BtnTwoCommand { get; set; }
        /// <summary>按钮三：新增（创建一条空实体并写库）</summary>
        public DelegateCommand BtnThreeCommand { get; set; }
        /// <summary>按钮四：删除选中行</summary>
        public DelegateCommand BtnFourCommand { get; set; }

        /// <summary>按钮五：备用，子类按页面需要重写</summary>
        public DelegateCommand BtnFiveCommand { get; set; }
        /// <summary>按钮十一：搜索（带参数 CommandParameter，一般用于接收搜索关键字）</summary>
        public DelegateCommand<object> BtnElevenCommand { get; set; }

        /// <summary>按钮十二：页面特有操作（如导入/同步等），由子类重写</summary>
        public DelegateCommand<object> BtnTwelveCommand { get; set; }
        /// <summary>按钮十三：页面特有操作（如导出/打印等），由子类重写</summary>
        public DelegateCommand<object> BtnThirteenCommand { get; set; }

        private ObservableCollection<T> lists;
        /// <summary>绑定到 DataGrid 的列表数据源</summary>
        public ObservableCollection<T> Lists
        {
            get { return lists; }
            set { lists = value; RaisePropertyChanged(); }
        }

        /// <summary>历史列表（备用集合，部分页面用于保存临时/历史数据）</summary>
        public ObservableCollection<T> hisls;

        private T list;

        /// <summary>当前 DataGrid 选中的行实体，删除/复制/单元格编辑操作均以它为操作对象</summary>
        public T List
        {
            get { return list; }
            set { list = value; RaisePropertyChanged(); }
        }

        private string title;

        /// <summary>页签标题（导航时从参数 "Title" 赋值）</summary>
        public string Title
        {
            get { return title; }
            set { title = value; RaisePropertyChanged(); }
        }

        /// <summary>
        /// 构造函数：把 8 个按钮 Command 统一绑定到对应方法，并初始化列表集合。
        /// </summary>
        /// <param name="regionManager">Prism 区域管理器</param>
        /// <param name="dialogService">Prism 弹窗服务</param>
        public BaseViewModel(IRegionManager regionManager, IDialogService dialogService)
        {
            BtnOneCommand = new DelegateCommand(BtnOne);
            BtnTwoCommand = new DelegateCommand(BtnTwo);
            BtnThreeCommand = new DelegateCommand(BtnThree);
            BtnFourCommand = new DelegateCommand(BtnFour);
            BtnFiveCommand = new DelegateCommand(BtnFive);
            BtnElevenCommand = new DelegateCommand<object>(BtnEleven);
            BtnTwelveCommand = new DelegateCommand<object>(BtnTwelve);
            BtnThirteenCommand = new DelegateCommand<object>(BtnThirteen);
            this.regionManager = regionManager;
            this.dialogService = dialogService;
            Lists = new ObservableCollection<T>();
            hisls = new ObservableCollection<T>();
        }
        /// <summary>
        /// 按钮十三：页面特有操作钩子，基类空实现，子类按页面需求重写。
        /// </summary>
        /// <param name="obj">CommandParameter 传入的对象</param>
        public virtual void BtnThirteen(object obj)
        {

        }


        /// <summary>
        /// 按钮十二：页面特有操作钩子，基类空实现，子类按页面需求重写。
        /// </summary>
        /// <param name="obj">CommandParameter 传入的对象</param>
        public virtual void BtnTwelve(object obj)
        {

        }


        /// <summary>
        /// 按钮十一：搜索钩子，基类空实现，子类重写后按关键字过滤列表。
        /// </summary>
        /// <param name="obj">搜索参数（通常为搜索框文本）</param>
        public virtual void BtnEleven(object obj)
        {

        }

        /// <summary>
        /// 按钮五：备用操作钩子，基类空实现，子类按页面需求重写。
        /// </summary>
        public virtual void BtnFive()
        {

        }
        /// <summary>
        /// 默认删除：删除当前选中行，需具备 datadeletemanagement 权限。
        /// </summary>
        public virtual void BtnFour()
        {
            try
            {
                if (List == null) { GrowlModel.Warning("请先选择删除的数据再点击删除按钮！"); return; }
                if (!GlobalValues.RollEntity.datadeletemanagement) { GrowlModel.Warning("当前用户没有删除数据权限！"); return; }


                bool b = GlobalValues.GetData().Delete<T>(List);
                if (b) GrowlModel.Success($"删除数据成功！");
                else GrowlModel.Error($"删除数据失败！");
                BtnOne();
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"删除数据报错：{ex.Message}!");
            }
        }
        /// <summary>
        /// 默认添加：反射创建一条空实体 T 并插入数据库，需具备 dataaddmanagement 权限。
        /// </summary>
        public virtual void BtnThree()
        {
            try
            {
                if (!GlobalValues.RollEntity.dataaddmanagement) { GrowlModel.Warning("当前用户没有添加数据权限！"); return; }
                // 用无参构造创建空白实体，交由数据库默认值/后续单元格编辑填充
                T t = System.Activator.CreateInstance<T>();
                bool b = GlobalValues.GetData().Insert<T>(t);
                if (b) GrowlModel.Success($"新增数据成功！");
                else GrowlModel.Error($"新增数据失败！");
                BtnOne();
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"新增数据报错：{ex.Message}!");
            }
        }
        /// <summary>
        /// 默认复制：把选中行主键 id 重置为 0 后重新 Insert，从而生成一条内容相同的新记录。
        /// 需具备 dataaddmanagement 权限。
        /// </summary>
        public virtual void BtnTwo()
        {
            try
            {
                if (List == null) { GrowlModel.Info("请先选择复制的数据再点击复制按钮！"); return; }
                if (!GlobalValues.RollEntity.dataaddmanagement) { GrowlModel.Warning("当前用户没有添加数据权限！"); return; }
                // 通过反射拿到实体的 id 属性并置 0，让数据库视为新行（自增主键重新分配）
                var type = typeof(T);
                var p = type.GetProperty("id");
                if (p != null)
                {
                    p.SetValue(List, 0);
                }
                bool b = GlobalValues.GetData().Insert<T>(List);
                if (b) GrowlModel.Success($"复制数据成功！");
                else GrowlModel.Error($"复制数据失败！");
                BtnOne();
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"复制数据报错：{ex.Message}!");
            }
        }
        /// <summary>
        /// 默认刷新：清空列表后重新从数据库全量查询实体 T 并回填。
        /// </summary>
        public virtual void BtnOne()
        {
            try
            {
                // 先清空再追加，避免重复数据累积
                Lists.Clear();
                var ls = GlobalValues.GetData().Query<T>();
                Lists.AddRange(ls);
                GrowlModel.Success($"刷新数据成功！");
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"刷新数据报错：{ex.Message}！");
            }
        }
        /// <summary>
        /// DataGrid 单元格编辑结束：把当前选中行整体更新落库，需具备 dataupdatemanagement 权限。
        /// </summary>
        public virtual void DataGrid_CellEditEnding()
        {
            try
            {
                if (List == null) return;
                if (!GlobalValues.RollEntity.dataupdatemanagement) { GrowlModel.Warning("当前用户没有修改数据权限！"); return; }
                bool b = GlobalValues.GetData().UpdateLog<T>(List);
                //BtnOne();
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"单元格修改报错：{ex.Message}!");
            }
        }

        /// <summary>
        /// 导航进入本页时调用：若导航参数包含 "Title"，则用它作为页签标题。
        /// </summary>
        /// <param name="navigationContext">Prism 导航上下文</param>
        public void OnNavigatedTo(NavigationContext navigationContext)
        {
            string key = "Title";
            if (navigationContext.Parameters.ContainsKey(key))
            {
                Title = navigationContext.Parameters.GetValue<string>(key);
            }
        }

        /// <summary>
        /// 是否复用当前已有视图实例。此处固定返回 true，即同一页面再次导航时复用同一 View/ViewModel。
        /// </summary>
        /// <param name="navigationContext">Prism 导航上下文</param>
        /// <returns>恒为 true，表示复用已有实例</returns>
        public bool IsNavigationTarget(NavigationContext navigationContext)
        {
            return true;
        }

        /// <summary>
        /// 导航离开本页时调用，基类无额外处理。
        /// </summary>
        /// <param name="navigationContext">Prism 导航上下文</param>
        public void OnNavigatedFrom(NavigationContext navigationContext)
        {

        }
    }
}
