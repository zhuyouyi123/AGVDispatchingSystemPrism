using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace AGVDispatchingSystemEFModel
{
    /// <summary>
    /// 字符串/时间处理工具：集中定义时间格式常量、界面标记符号、默认账号，
    /// 并提供时间取当前值、固定格式转换、MD5 加密，以及本项目统一的"分号分隔串"解析与拼装方法
    /// （站点串、点位串、动作串等都用 ';' 作为分隔符）。
    /// </summary>
    public class StringProcess
    {
        public static readonly int QuantityOfPreserveGroup = 3;
        public static readonly string SPLITERSTR_COMMA = ",";
        public static readonly string SPLITERSTR_SPACE = " ";
        public static readonly string UNKNOW = "?";
        public static readonly string TIMEFORMAT = "yyyy-MM-dd HH:mm:ss";
        public static readonly string TIMEFORMAT_TIME = "HH:mm:ss";
        public static readonly string TIMEFORMAT_DB_DATE = "yyyy-MM-dd";
        public static readonly string TIMEFORMAT_FILENAME = "yyyy-MM-dd HH_mm_ss";
        public static readonly string TIMEFORMAT_DB_TIME = "HH:mm:ss";
        public static readonly string TIMEFORMAT_MS = "yyyy-MM-dd HH:mm:ss.fff";
        public static readonly string ROLL_MARK_EMPTY_BOX = "□";
        public static readonly string ROLL_MARK_NONE = "_";
        public static readonly string ROLL_MARK_FULL = "●";
        public static readonly string ROLL_MARK_EmptyAxis = "⊙";
        public static readonly string ROLL_MARK_Halflings = "◑";
        public static readonly string VACTRAY = "△";
        public static readonly string HALFTRAY = "";
        public static readonly string TEMPTRAY = "⊙";
        public static readonly string COLDTRAY = "▲";
        public static readonly string HOTTRAY = "■";
        public static readonly string CELLTRAY = "●";
        public static readonly string VACTRAY_DOWN = "▽";
        public static readonly string VBLF = "\r\n";
        public static readonly string LEFTALLOW = "←";
        public static readonly string RIGHTALLOW = "→";
        public static readonly string BACKWARDSTR = "";
        public static readonly string FOREWARDSTR = "";
        public static readonly string STOPSTR = "||";
        public static readonly string ROBOTMOVING_Y = "|";
        public static readonly string CHARGING = "☇";
        public static readonly string UPWARDSTR = "▲";
        public static readonly string DOWNWARDSTR = "▼";

        public static readonly string TaskLock = "TaskLock";
        public static readonly string GetTask = "GetTask";
        public static readonly string CreateTask = "CreateTask";


        public static readonly string DefaultUser = "admin";
        public static readonly string DefaultPassword = "admin@123";
        /// <summary>
        /// 分隔符：站点串/点位串/动作串统一使用 ';'
        /// </summary>
        public static readonly char Delimiter = ';';
        public static readonly string TimeFormat = "yyyy-MM-dd HH:mm:ss:fff";
        public static readonly string TimeFormat1 = "HH:mm:ss";
        public static readonly string TimeFormat2 = "yyyyMMddHHmmssfff";
        public static readonly string TimeFormat3 = "yyyy-MM-dd HH:mm:ss";
        public static readonly string TimeFormat4 = "yyyy-MM-dd";
        public static readonly string TimeFormat5 = "yyyy.MM.dd-HH:mm:ss:fff";
        public static readonly string TimeFormat6 = "HHmmssfff";

        /// <summary>
        /// yyyyMMddHHmmssfff
        /// </summary>
        public static string NowTime
        {
            get
            {
                //return DateTime.Now.ToString(TimeFormat);
                return DateTime.Now.ToString(TimeFormat2);

            }
        }
        /// <summary>
        /// HH:mm:ss
        /// </summary>
        public static string NowTime1
        {
            get
            {
                return DateTime.Now.ToString(TimeFormat1);
            }
        }

        /// <summary>
        /// yyyyMMddHHmmssfff
        /// </summary>
        public static string NowTime2
        {
            get
            {
                return DateTime.Now.ToString(TimeFormat2);
            }
        }

        /// <summary>
        /// yyyy-MM-dd HH:mm:ss
        /// </summary>
        public static string NowTime3
        {
            get
            {
                return DateTime.Now.ToString(TimeFormat3);
            }
        }

        /// <summary>
        /// yyyy-MM-dd
        /// </summary>
        public static string NowTime4
        {
            get
            {
                return DateTime.Now.ToString(TimeFormat4);
            }
        }
        /// <summary>
        /// yyyy.MM.dd-HH:mm:ss:fff
        /// </summary>
        public static string NowTime5
        {
            get
            {
                return DateTime.Now.ToString(TimeFormat5);
            }
        }
        /// <summary>
        /// HHmmssfff
        /// </summary>
        public static string NowTime6
        {
            get
            {
                return DateTime.Now.ToString(TimeFormat6);
            }
        }

        /// <summary>
        /// 把 yyyy-MM-dd HH:mm:ss:fff 格式的字符串解析为时间；格式不符时返回 null 而不抛异常
        /// </summary>
        /// <param name="time">时间字符串</param>
        /// <returns>解析结果，失败为 null</returns>
        public static DateTime? RetNowTime(string time)
        {
            try
            {
                DateTime dt= DateTime.ParseExact(time, TimeFormat, System.Globalization.CultureInfo.InvariantCulture);
                return dt;
            }
            catch(Exception ex)
            {
                return null;
            }
        }

        /// <summary>
        /// MD5加密
        /// </summary>
        /// <param name="username">用户名，会与密码拼接成 "用户名@密码" 后再计算摘要，做到同名不同密码摘要不同</param>
        /// <param name="password">明文密码</param>
        /// <returns>32 位小写十六进制 MD5 串（SysUserInfo.password 存的就是这个值）</returns>
        public static string GetMD5String(string username,string password)
        {
            password = username + "@" + password;
            MD5 md5 = MD5.Create();
            //需要将字符串转成字节数组
            byte[] buffer = Encoding.Default.GetBytes(password);
            //加密后是一个字节类型的数组，这里要注意编码UTF8/Unicode等的选择
            byte[] md5buffer = md5.ComputeHash(buffer);
            string str = null;
            // 通过使用循环，将字节类型的数组转换为字符串，此字符串是常规字符格式化所得
            foreach (byte b in md5buffer)
            {
                str += b.ToString("x2");
            }
            return str;
        }

        /// <summary>
        /// 按 ';' 拆分字符串（自动去掉空项），用于解析站点组、点位串、动作串。
        /// 入参为 null/空串或解析异常时返回长度为 0 的数组，调用方可直接遍历而无需判空。
        /// </summary>
        /// <param name="str">待拆分的字符串</param>
        /// <returns>拆分后的字符串数组（永不为 null）</returns>
        public static string[] Split(string str)
        {
            try
            {
                return string.IsNullOrEmpty(str) ? new string[0] : str.Split(new char[] { Delimiter }, StringSplitOptions.RemoveEmptyEntries);
            }
            catch(Exception ex)
            {
                return new string[0];
            }
        }

        /// <summary>
        /// 按 ';' 拆分字符串并转为 int 列表，无法解析的项会被跳过（不抛异常）。
        /// </summary>
        /// <param name="str">待拆分的字符串；为 null 时返回空列表</param>
        /// <returns>整数列表</returns>
        public static List<int> SplitInt(string str)
        {
            List<int> lists = new List<int>();
            if (str == null) return lists;
            string[] strs = str.Split(new char[] { Delimiter }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < strs.Length; i++)
            {
                if (int.TryParse(strs[i], out int r))
                {
                    lists.Add(r);
                }

            }
            return lists;
        }

        /// <summary>
        /// 把整数集合拼成 ';' 分隔的字符串（SplitInt 的逆操作）。
        /// 注意：当前实现追加的是整个集合对象而非单个元素，实际使用前请确认输出是否符合预期。
        /// </summary>
        /// <param name="number">整数集合；为 null 时返回 null</param>
        /// <returns>拼接后的字符串</returns>
        public static string CombinationI(List<int> number)
        {
            string str = null;
            if (number == null) return null;
            foreach (var index in number)
            {
                str += $"{number}{Delimiter}";
            }
            return str;
        }

        /// <summary>
        /// 把字符串集合拼成 ';' 分隔的字符串。
        /// 注意：与 CombinationI 相同，当前实现追加的是整个集合对象而非单个元素。
        /// </summary>
        /// <param name="number">字符串集合；为 null 时返回 null</param>
        /// <returns>拼接后的字符串</returns>
        public static string CombinationS(List<string> number)
        {
            string str = null;
            if (number == null) return null;
            foreach (var index in number)
            {
                str += $"{number}{Delimiter}";
            }
            return str;
        }
    }
}
