using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace AGVDispatchingSystemEFModel
{
    /// <summary>
    /// 调度通用常量与数学工具：集中定义线程等待时长、举升高度、日志保留天数等超时/阈值，
    /// 以及举升高度比较、数组转字符串、取下一个可用序号等小工具，避免各处散落魔法数字。
    /// </summary>
    public static class PineMath
    {
        /// <summary>
        /// 10毫秒
        /// </summary>
        public static readonly int MinMinTime = 10;
        /// <summary>
        /// 线程等待最小数值
        /// </summary>
        public static readonly int MinTime = 100;
        /// <summary>
        /// 线程等待中间数值
        /// </summary>
        public static readonly int MidTime = 500;
        /// <summary>
        ///1秒 线程等待最大数值 
        /// </summary>
        public static readonly int MaxTime = 1000;
        /// <summary>
        /// 2秒
        /// </summary>
        public static readonly int TwoTime = 2000;
        /// <summary>
        /// 5秒
        /// </summary>
        public static readonly int MaxMaxTime = 5000;
        /// <summary>
        /// 6秒
        /// </summary>
        public static readonly int SixTime = 6000;
        /// <summary>
        /// 10秒
        /// </summary>
        public static readonly int TenSeconds = 10000;
        /// <summary>
        /// 20秒
        /// </summary>
        public static readonly int TwoTenSeconds = 20000;
        /// <summary>
        /// 5分钟
        /// </summary>
        public static readonly int MaxMinutes = 200000;
        /// <summary>
        /// 堆垛AGV举升最小高度  680mm
        /// </summary>
        //public static readonly float MinHeight = 0.68f;
        public static readonly float MinHeight = 680f;


        /// <summary>
        /// 堆垛AGV举升最高高度  980mm
        /// </summary>
        //public static readonly float MaxHeight  = 0.98f;
        public static readonly float MaxHeight = 1030f;

        /// <summary>
        /// 设置高度与AGV实际高度相差数值 2mm
        /// </summary>
        //public static readonly float DifferenceHeight = 0.02f;
        public static readonly float DifferenceHeight = 3f;

        /// <summary>
        /// AGV避让在避让点停留时间
        /// </summary>
        public static readonly int AvoidTime = 15;
        /// <summary>
        /// log日志内存缓存个数（LogClass 保留最近条数）
        /// </summary>
        public static readonly int LogsNumber = 200;
        /// <summary>
        /// 日志内存缓存的最小保留条数
        /// </summary>
        public static readonly int MinLogsNumber = 100;
        /// <summary>
        /// log日志 保存在文件夹中只保存三十天
        /// </summary>
        public static readonly int SaveInfo = 30;
        /// <summary>
        /// 把 float 拆分成的两个 16 位无符号整数（PLC 只能按字读写浮点数）。
        /// 取 float 的 4 个字节，低 2 字节写入 upper、高 2 字节写入 lower。
        /// </summary>
        /// <param name="val">要拆分的浮点值</param>
        /// <param name="upper">输出的低 16 位</param>
        /// <param name="lower">输出的高 16 位</param>
        public static void ExGetUshort(this float val, ref ushort upper, ref ushort lower)
        {
            byte[] bytes = BitConverter.GetBytes(val);
            upper = (ushort)BitConverter.ToInt16(bytes, 0);
            lower = (ushort)BitConverter.ToInt16(bytes, 2);
        }

        /// <summary>
        /// 把数组拼成 "元素 , 元素 , " 形式的字符串（元素之间用逗号加空格分隔）
        /// </summary>
        /// <typeparam name="T">元素类型</typeparam>
        /// <param name="arr">源数组，为 null 时返回空串</param>
        /// <returns>拼接后的字符串</returns>
        public static string ConvertArr2Str<T>(T[] arr)
        {
            var reval = new StringBuilder();
            if(arr == null) { return reval.ToString(); }
            foreach (var item in arr?? Enumerable.Empty<T>())
            {
                reval.Append($"{item} , ");
            }
            return reval.ToString();
        }

        /// <summary>
        /// 取"当前最大序号 + 1"：遍历列表找出最大值再加一，用于生成下一个可用序号/编号。
        /// 列表为 null 时返回 1。
        /// </summary>
        /// <param name="lists">已有序号集合</param>
        /// <returns>下一个可用序号</returns>
        public static int GrowthItem(List<int> lists)
        {
            if (lists == null) return 1;
            int index = 0;
            foreach(int list in lists)
            {
                if (list > index) index = list;
            }
            index++;
            return index;
        }


        /// <summary>
        /// 求两个 float 之差的绝对值（用于判断举升高度是否已到位）
        /// </summary>
        /// <param name="f1">被减数</param>
        /// <param name="f2">减数</param>
        /// <returns>差值的绝对值</returns>
        public static float GetDifference(float f1,float f2)
        {
            f1 = f1 - f2;
            return Math.Abs(f1);
        }
        /// <summary>
        /// 求两个 double 之差的绝对值
        /// </summary>
        /// <param name="d1">被减数</param>
        /// <param name="d2">减数</param>
        /// <returns>差值的绝对值</returns>
        public static double GetDifference(double d1, double d2)
        {
            d1 = d1 - d2;
            return Math.Abs(d1);
        }

        /// <summary>
        /// 判断当天是否是月底
        /// </summary>
        /// <param name="days">向后偏移的天数，如传入当月剩余天数则表示"到了月底"</param>
        /// <returns>偏移后是否已进入下一个月</returns>
        public static bool IsMonthEnd(int days)
        {
            if (days <= 0) return false;
            DateTime dateTime1 = DateTime.Now;
            DateTime dateTime2 = dateTime1.AddDays(days);
            return dateTime1.Month == dateTime2.Month ? false : true;
        }

        /// <summary>
        /// 字符串转 int，转换失败或为 null 时返回 0（不抛异常）
        /// </summary>
        /// <param name="str">待转换字符串</param>
        /// <returns>转换结果，失败为 0</returns>
        public static int IsInt(string str)
        {
            int.TryParse(str, out int result);
            return result;
        }
    }
}
