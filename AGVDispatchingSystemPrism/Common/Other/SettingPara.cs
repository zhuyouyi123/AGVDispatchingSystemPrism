using AGVDispatchingSystemEFModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemPrism.Common
{
    public class SettingPara
    {
        /// <summary>
        /// 地图名称
        /// </summary>
        public string MapName { get; set; } = "地图.smap";

        /// <summary>
        /// X轴放大的倍数
        /// </summary>
        public float StationProportionX { get; set; } = 8;

        /// <summary>
        /// Y轴放大的倍数
        /// </summary>
        public float StationProportionY { get; set; } = 8;

        /// <summary>
        /// X轴放大的倍数
        /// </summary>
        public float OffsetX { get; set; } = 0;

        /// <summary>
        /// Y轴放大的倍数
        /// </summary>
        public float OffsetY { get; set; } = 0;

        /// <summary>
        /// 维持下发站点的个数
        /// </summary>
        public int StationNumberDifference { get; set; } = 5;

        /// <summary>
        /// 常驻独占任务类型
        /// </summary>
        public string OccupyTaskType { get; set; } = "1;2";

        /// <summary>
        /// 常驻独占任务类型
        /// </summary>
        public List<string> OccupyTaskTypes = new List<string>();

        /// <summary>
        /// 地牛货叉顶升点位
        /// </summary>
        public ushort Do1Point { get; set; } = 60;

        /// <summary>
        /// 地牛货叉下降点位
        /// </summary>
        public ushort Do2Point { get; set; } = 61;

        /// <summary>
        /// AGV搜索多长时间后才去休息区
        /// 单位是秒
        /// </summary>
        public int SearchTime { get; set; } = 15;

        /// <summary>
        /// 避让停留时间(秒)
        /// </summary>
        public int AvoidTime { get; set; } = 5;

        /// <summary>
        /// AGV执行动作超时检测
        /// </summary>
        public int AgvTimeOut { get; set; } = 90;

        /// <summary>
        /// 显示条数
        /// </summary>
        public int ShowNumber { get; set; } = 100;

        /// <summary>
        /// 低电量阀门  低电量一定要充电且充到一定值才能进行判断是否执行其他任务
        /// </summary>
        public int Lowbatteryvalve { get; set; } = 30;

        /// <summary>
        /// 充满电量阀门
        /// </summary>
        public int Haverestvalve { get; set; } = 70;

        /// <summary>
        /// 可充电阀门
        /// </summary>
        public int Rechargeablevalve { get; set; } = 60;

        /// <summary>
        /// 可离开阀门
        /// </summary>
        public int Leachablevalve { get; set; } = 65;

        /// <summary>
        /// 电池温度默认50  20270725
        /// </summary>
        public int BatteryTemp { get; set; } = 50;

        /// <summary>
        /// 控制器温度默认70  20270725
        /// </summary>
        public int ControllerTemp { get; set; } = 70;

        /// <summary>
        /// 报警时长-秒
        /// </summary>
        public int AlarmTime { get; set; } = 10;

        /// <summary>
        /// AGV车体里，音频的名字，不含文件扩展名
        /// </summary>
        public string AudioName { get; set; } = "quliao";

        /// <summary>
        /// 开始任务
        /// </summary>
        public string AudioName1 { get; set; } = "quliao";

        /// <summary>
        /// 用于重复站点释放
        /// </summary>
        public double DistanceDifference { get; set; } = 0;

        public int SaveCount { get; set; } = 50000;

        #region 辊道agv

        /// <summary>
        /// 左到位光电
        /// </summary>
        public ushort di111 { get; set; } = 111;

        /// <summary>
        /// 右到位光电
        /// </summary>
        public ushort di112 { get; set; } = 112;

        /// <summary>
        /// agv滚筒
        /// </summary>
        public ushort di126 { get; set; } = 126;

        /// <summary>
        /// 充电口挡板
        /// </summary>
        public ushort di124 { get; set; } = 124;

        /// <summary>
        /// do5-滚筒出货停止
        /// </summary>
        public ushort do504 { get; set; } = 504;

        /// <summary>
        /// do6-滚筒进货停止
        /// </summary>
        public ushort do505 { get; set; } = 505;

        /// <summary>
        /// 挡块顶升do【打开】
        /// </summary>
        public ushort do606 { get; set; } = 606;

        /// <summary>
        /// 挡块顶升do【关闭】
        /// </summary>
        public ushort do506 { get; set; } = 506;

        /// <summary>
        /// 挡块下降do【打开】
        /// </summary>
        public ushort do607 { get; set; } = 607;

        /// <summary>
        /// 挡块下降do【关闭】
        /// </summary>
        public ushort do507 { get; set; } = 507;

        /// <summary>
        /// 门
        /// </summary>
        public ushort di123 { get; set; } = 123;

        /// <summary>
        /// 充电刷
        /// </summary>
        public ushort di122 { get; set; } = 122;

        /// <summary>
        /// 挡块
        /// </summary>
        public ushort di125 { get; set; } = 125;

        /// <summary>
        /// 充电刷伸出到位
        /// </summary>
        public ushort ReadyOnly109 { get; set; } = 109;

        /// <summary>
        /// 充电刷缩回到位
        /// </summary>
        public ushort ReadyOnly110 { get; set; } = 110;

        /// <summary>
        /// 左阻挡上升到位
        /// </summary>
        public ushort ReadyOnly111 { get; set; } = 111;

        /// <summary>
        /// 左阻挡下降到位
        /// </summary>
        public ushort ReadyOnly112 { get; set; } = 112;

        /// <summary>
        /// 右阻挡上升到位
        /// </summary>
        public ushort ReadyOnly113 { get; set; } = 113;

        /// <summary>
        /// 右阻挡下降到位
        /// </summary>
        public ushort ReadyOnly114 { get; set; } = 114;

        /// <summary>
        /// 左开门到位
        /// </summary>
        public ushort ReadyOnly115 { get; set; } = 115;

        /// <summary>
        /// 左关门到位
        /// </summary>
        public ushort ReadyOnly116 { get; set; } = 116;

        /// <summary>
        /// 右开门到位
        /// </summary>
        public ushort ReadyOnly117 { get; set; } = 117;

        /// <summary>
        /// 右关门到位
        /// </summary>
        public ushort ReadyOnly118 { get; set; } = 118;

        /// <summary>
        /// 可以进料
        /// </summary>
        public ushort ReadyOnly120 { get; set; } = 120;

        /// <summary>
        /// 可以出料
        /// </summary>
        public ushort ReadyOnly121 { get; set; } = 121;

        /// <summary>
        /// 进料完成
        /// </summary>
        public ushort ReadyOnly122 { get; set; } = 122;

        /// <summary>
        ///出料完成
        /// </summary>
        public ushort ReadyOnly123 { get; set; } = 123;

        /// <summary>
        /// AGV有无料
        /// </summary>
        public ushort ReadyOnly124 { get; set; } = 124;

        /// <summary>
        /// 充电挡板伸到位
        /// </summary>
        public ushort ReadyOnly125 { get; set; } = 125;

        /// <summary>
        /// 充电挡板降到位
        /// </summary>
        public ushort ReadyOnly126 { get; set; } = 126;

        #endregion 辊道agv

        public bool Save()
        {
            bool b = false;
            try
            {
                Type types = typeof(SettingPara);
                var ps = types.GetProperties();
                foreach (var p in ps)
                {
                    bool isAdd = false;
                    var sysConfigurationInfo = GlobalValues.GetData().FirstOrDefault<SysConfigurationInfo>(x => x.parameterkey == p.Name);
                    if (sysConfigurationInfo == null)
                    {
                        sysConfigurationInfo = new SysConfigurationInfo() { parameterkey = p.Name };
                        isAdd = true;
                    }
                    Type type = p.PropertyType;
                    object obj = p.GetValue(this);
                    if (type == typeof(string))
                    {
                        sysConfigurationInfo.parametervalue1 = $"{obj}";
                    }
                    if (type == typeof(bool))
                    {
                        sysConfigurationInfo.parametervalue2 = (bool)obj;
                    }
                    if (type == typeof(int))
                    {
                        sysConfigurationInfo.parametervalue3 = (int)obj;
                    }
                    if (type == typeof(ushort))
                    {
                        sysConfigurationInfo.parametervalue3 = (ushort)obj;
                    }
                    if (type == typeof(double))
                    {
                        sysConfigurationInfo.parametervalue4 = (double)obj;
                    }

                    if (type == typeof(float))
                    {
                        sysConfigurationInfo.parametervalue5 = (float)obj;
                    }
                    if (isAdd)
                    {
                        b = GlobalValues.GetData().Insert<SysConfigurationInfo>(sysConfigurationInfo);
                    }
                    else
                    {
                        b = GlobalValues.GetData().UpdateLog<SysConfigurationInfo>(sysConfigurationInfo);
                    }
                }
            }
            catch (Exception ex)
            {
                b = false;
                GrowlModel.Error($"保存配置参数数据报错：{ex.Message}！");
            }
            return b;
        }

        public static SettingPara LoadSetting()
        {
            SettingPara reval = new SettingPara();
            Type types = typeof(SettingPara);
            try
            {
                var sysConfigurationInfos = GlobalValues.GetData().Query<SysConfigurationInfo>();
                foreach (var sysConfigurationInfo in sysConfigurationInfos)
                {
                    var p = types.GetProperty(sysConfigurationInfo.parameterkey);
                    if (p != null)
                    {
                        Type type = p.PropertyType;
                        if (type == typeof(string))
                        {
                            p.SetValue(reval, sysConfigurationInfo.parametervalue1);
                        }
                        if (type == typeof(bool))
                        {
                            p.SetValue(reval, sysConfigurationInfo.parametervalue2);
                        }
                        if (type == typeof(int))
                        {
                            p.SetValue(reval, sysConfigurationInfo.parametervalue3);
                        }
                        if (type == typeof(ushort))
                        {
                            ushort value = (ushort)sysConfigurationInfo.parametervalue3;
                            p.SetValue(reval, value);
                        }
                        if (type == typeof(double))
                        {
                            p.SetValue(reval, sysConfigurationInfo.parametervalue4);
                        }
                        if (type == typeof(float))
                        {
                            p.SetValue(reval, sysConfigurationInfo.parametervalue5);
                        }
                    }
                }
                reval.OccupyTaskTypes = StringProcess.Split(reval?.OccupyTaskType).ToList();
            }
            catch (Exception ex)
            {
                GrowlModel.Error($"获取配置参数数据出现粗我：{ex.Message}！");
            }

            return reval;
        }
    }
}