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
        /// 第二个地图名称
        /// </summary>
        public string MapName1 { get; set; } = "地图.smap";
        /// <summary>
        /// 高度
        /// </summary>
        public int MapNameHeight { get; set; }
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
        public float OffsetX { get; set; } = 20;
        /// <summary>
        /// Y轴放大的倍数
        /// </summary>
        public float OffsetY { get; set; } = 10;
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
        /// 下发站点超时
        /// </summary>
        public int IssuseTime { get; set; } = 10;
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
        /// 任务超过一定时长优先执行
        /// </summary>
        public int TaskTimeOut { get; set; } = 600;
        /// <summary>
        /// 动作音频名称
        /// </summary>
        public string ActionName { get; set; } 
        /// <summary>
        /// 报警音频名称
        /// </summary>
        public string AudioName { get; set; }
        /// <summary>
        /// 用于重复站点释放
        /// </summary>
        public double DistanceDifference { get; set; } = 0;
        /// <summary>
        /// 加密密钥
        /// </summary>
        public string Encryption { get; set; }
        /// <summary>
        /// 是否启用加密
        /// </summary>
        public bool IsEncryption { get; set; } = true;
        /// <summary>
        /// 是否硬件检测
        /// </summary>
        public bool IsHardWare { get; set; } = true;
        /// <summary>
        /// 搜索任务数
        /// </summary>
        public int TaskCount { get; set; } = 1;
        /// <summary>
        /// 导出文件路径
        /// </summary>
        public string FileName { get; set; }
        /// <summary>
        /// 删除超过设定数量的数据
        /// </summary>
        public int DeleteTaskCount { get; set; } = 1000000;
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
