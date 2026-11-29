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
    /// ViewModel主模板
    /// </summary>
    public class BaseViewModel<T> : BindableBase, INavigationAware where T : class
    {
        public readonly IRegionManager regionManager;
        public readonly IDialogService dialogService;
        public DelegateCommand BtnOneCommand { get; set; }
        public DelegateCommand BtnTwoCommand { get; set; }
        public DelegateCommand BtnThreeCommand { get; set; }
        public DelegateCommand BtnFourCommand { get; set; }

        public DelegateCommand BtnFiveCommand { get; set; }
        public DelegateCommand BtnSixCommand { get; set; }
        public DelegateCommand<object> BtnElevenCommand { get; set; }

        public DelegateCommand<object> BtnTwelveCommand { get; set; }
        public DelegateCommand<object> BtnThirteenCommand { get; set; }

        private ObservableCollection<T> lists;
        public ObservableCollection<T> Lists
        {
            get { return lists; }
            set { lists = value; RaisePropertyChanged(); }
        }

        public ObservableCollection<T> hisls { get; set; }

        private T list;

        public T List
        {
            get { return list; }
            set { list = value; RaisePropertyChanged(); }
        }

        private string title;

        public string Title
        {
            get { return title; }
            set { title = value; RaisePropertyChanged(); }
        }

        public BaseViewModel(IRegionManager regionManager, IDialogService dialogService)
        {
            BtnOneCommand = new DelegateCommand(BtnOne);
            BtnTwoCommand = new DelegateCommand(BtnTwo);
            BtnThreeCommand = new DelegateCommand(BtnThree);
            BtnFourCommand = new DelegateCommand(BtnFour);
            BtnFiveCommand = new DelegateCommand(BtnFive);
            BtnFiveCommand = new DelegateCommand(BtnFive);
            BtnSixCommand = new DelegateCommand(BtnSix);
            BtnElevenCommand = new DelegateCommand<object>(BtnEleven);
            BtnTwelveCommand = new DelegateCommand<object>(BtnTwelve);
            BtnThirteenCommand = new DelegateCommand<object>(BtnThirteen);
            this.regionManager = regionManager;
            this.dialogService = dialogService;
            Lists = new ObservableCollection<T>();
            hisls = new ObservableCollection<T>();
        }
        public virtual void BtnThirteen(object obj)
        {

        }


        public virtual void BtnTwelve(object obj)
        {

        }


        /// <summary>
        /// 搜索框
        /// </summary>
        /// <param name="obj"></param>
        public virtual void BtnEleven(object obj)
        {

        }
        public virtual void BtnSix()
        {

        }
        public virtual void BtnFive()
        {

        }
        /// <summary>
        /// 默认删除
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
        /// 默认添加
        /// </summary>
        public virtual void BtnThree()
        {
            try
            {
                if (!GlobalValues.RollEntity.dataaddmanagement) { GrowlModel.Warning("当前用户没有添加数据权限！"); return; }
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
        /// 默认复制
        /// </summary>
        public virtual void BtnTwo()
        {
            try
            {
                if (List == null) { GrowlModel.Info("请先选择复制的数据再点击复制按钮！"); return; }
                if (!GlobalValues.RollEntity.dataaddmanagement) { GrowlModel.Warning("当前用户没有添加数据权限！"); return; }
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
        /// 默认刷新
        /// </summary>
        public virtual void BtnOne()
        {
            try
            {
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
        /// 单元格更新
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

        public void OnNavigatedTo(NavigationContext navigationContext)
        {
            string key = "Title";
            if (navigationContext.Parameters.ContainsKey(key))
            {
                Title = navigationContext.Parameters.GetValue<string>(key);
            }
            BtnOne();
        }

        public bool IsNavigationTarget(NavigationContext navigationContext)
        {
            return true;
        }

        public void OnNavigatedFrom(NavigationContext navigationContext)
        {

        }
    }
}
